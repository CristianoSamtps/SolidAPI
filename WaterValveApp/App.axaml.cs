using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using WaterValveApp.Services;
using WaterValveApp.ViewModels;
using WaterValveApp.Views;

namespace WaterValveApp;

public partial class App : Application
{
    private SolidNotificationClient? _notificationClient;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var viewModel = new MainViewModel();

            desktop.MainWindow = new MainWindow
            {
                DataContext = viewModel
            };

            desktop.Exit += async (_, _) =>
            {
                if (_notificationClient != null)
                    await _notificationClient.DisposeAsync();
            };

            _ = InitializeServicesAsync(viewModel);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private async Task InitializeServicesAsync(MainViewModel viewModel)
    {
        try
        {
            _notificationClient = new SolidNotificationClient();

            // Receber notificações e encaminhá-las para o ViewModel.
            _notificationClient.NotificationReceived +=
                viewModel.ProcessNotification;

            // Primeiro ligar ao MQTT e subscrever o tópico.
            await _notificationClient.ConnectAsync();

            Dispatcher.UIThread.Post(() =>
            {
                viewModel.StatusMessage = "Ligação MQTT estabelecida.";
            });

            // Depois registar a subscrição no middleware.
            var subscriptionService = new SolidSubscriptionService();

            await subscriptionService.CreateSubscriptionAsync();

            Dispatcher.UIThread.Post(() =>
            {
                viewModel.StatusMessage =
                    "Ligação MQTT estabelecida e subscrição criada.";
            });
        }
        catch (Exception ex)
        {
            Dispatcher.UIThread.Post(() =>
            {
                viewModel.StatusMessage =
                    $"Erro na ligação aos serviços: {ex.Message}";
            });
        }
    }
}
