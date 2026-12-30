using SolidApi.Repositories;
namespace SolidApi.Services;

/// <summary>
/// Discovery (header solid-discovery): devolve os paths dos recursos do tipo pedido
/// dentro do âmbito do URI (raiz, aplicação ou canal).
/// É o ponto único de discovery: os controladores de cada nível chamam-no
/// quando o pedido GET traz o header, em vez de terem rotas próprias.
/// </summary>
public class DiscoveryService
{
    public static readonly string[] ValidTypes = { "application", "channel", "data-record", "subscription" };
    private readonly SubscriptionService _subscriptions;
    private readonly DiscoveryRepository _repositories;
    private readonly ApplicationRepository _applications;
    private readonly ChannelRepository _channels;

    public DiscoveryService(SubscriptionService subscriptions, DiscoveryRepository repository, ApplicationRepository application, ChannelRepository channel)
    {
        _subscriptions = subscriptions;
        _repositories = repository;
        _applications = application;
        _channels = channel;
    }

    /// <summary>
    /// Procura recursos do tipo <paramref name="type"/> dentro do âmbito dado.
    /// app = null: todo o middleware; channel = null: toda a aplicação.
    /// Tipo inválido lança ArgumentException (400); aplicação ou canal inexistente
    /// lança KeyNotFoundException (404).
    /// </summary>
    public List<string> Find(string? type, string? app = null, string? channel = null)
    {
        if (type == null || !ValidTypes.Contains(type))
            throw new ArgumentException(
                "solid-discovery inválido: use application, channel, data-record ou subscription.");

        if (app != null && !_applications.Exists(app))
            throw new KeyNotFoundException("Aplicação não encontrada.");

        if (channel != null && !_channels.Exists(app!, channel))
            throw new KeyNotFoundException("Canal não encontrado.");

        // Um recurso nunca contém recursos do seu nível ou de níveis acima:
        // nesse caso o enunciado pede uma lista vazia com 200 OK
        return type switch
        {
            "application" => app == null ? _repositories.GetApplications() : new List<string>(),
            "channel" => channel == null ? _repositories.GetChannels(app) : new List<string>(),
            "data-record" => _repositories.GetDataRecords(app, channel),
            _ => FindSubscriptions(app, channel)
        };
    }

    // As subscrições usam os métodos de discovery do SubscriptionService (inclui o nó "subs")
    private List<string> FindSubscriptions(string? app, string? channel)
    {
        if (app == null)
            return _subscriptions.DiscoverAll();

        if (channel == null)
            return _subscriptions.DiscoverByApplication(app);

        return _subscriptions.DiscoverByChannel(app, channel);
    }
}
