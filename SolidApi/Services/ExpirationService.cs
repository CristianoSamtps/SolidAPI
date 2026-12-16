using SolidApi.Helpers;
using SolidApi.Repositories;

namespace SolidApi.Services;

/// <summary>
/// Remoção automática de recursos expirados.
/// Corre em segundo plano enquanto a API estiver ligada e, de 5 em 5 segundos,
/// apaga os data-records e as subscriptions cujo dt-expiration já passou.
/// Os recursos sem dt-expiration (NULL na BD) nunca são apagados.
/// </summary>
public class ExpirationService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ExpirationService> _logger;

    public ExpirationService(IServiceScopeFactory scopeFactory, ILogger<ExpirationService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <summary>Ciclo principal: repete até a API ser desligada.</summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RemoveExpiredAsync();
            }
            catch (Exception ex)
            {
                // Um erro numa volta não pode parar o serviço: tenta outra vez na próxima
                _logger.LogError(ex, "Erro ao remover recursos expirados.");
            }

            try
            {
                await Task.Delay(Interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // A API está a ser desligada
            }
        }
    }

    private async Task RemoveExpiredAsync()
    {
        // Data-records: um a um, pelo DataRecordService, e com um aviso de
        // eliminação (evt = 2) para cada um, tal como num DELETE normal
        using var scope = _scopeFactory.CreateScope();
        var recordRepository = scope.ServiceProvider.GetRequiredService<DataRecordRepository>();
        var recordService = scope.ServiceProvider.GetRequiredService<DataRecordService>();
        var subscriptionRepository = scope.ServiceProvider.GetRequiredService<SubscriptionRepository>();
        var notificationService = scope.ServiceProvider.GetRequiredService<NotificationService>();

        string now = Clock.NowIso();

        // Data-records: um a um, pelo DataRecordService, para que a eliminação
        // passe pelo mesmo caminho que um DELETE normal (e dispare as notificações)
        foreach (var (app, channel, record) in recordRepository.GetExpired(now))
        {
            try
            {
                var deleted = recordService.Delete(app, channel, record);
                _logger.LogInformation("Data-record expirado removido: /api/solid/{App}/{Channel}/{Record}", app, channel, record);
                
                // Avisar as subscriptions de eliminação (evt = 2), tal como num DELETE do cliente
                await notificationService.NotifyAsync(app, channel, 2, deleted);

            }
            catch (KeyNotFoundException)
            {
                // Já tinha sido apagado entretanto (ex.: por um DELETE do cliente)
            }
        }

        // Subscriptions: não geram notificações, por isso apagam-se todas de uma vez
        int subscriptions = subscriptionRepository.DeleteExpired(now);
        if (subscriptions > 0)
            _logger.LogInformation("{Count} subscription(s) expirada(s) removida(s).", subscriptions);
    }
}
