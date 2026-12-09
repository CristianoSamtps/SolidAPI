using System.Globalization;
using SolidApi.Helpers;
using SolidApi.Models;
using SolidApi.Repositories;

namespace SolidApi.Services;

public class NotificationService
{
    private readonly SubscriptionRepository _subscriptions;
    private readonly HttpNotificationService _http;
    private readonly MqttNotificationService _mqtt;
    private readonly ILogger<NotificationService> _logger;
    

    public NotificationService(
        SubscriptionRepository subscriptions,
        HttpNotificationService http,
        MqttNotificationService mqtt,
        ILogger<NotificationService> logger)
    {
        _subscriptions = subscriptions;
        _http = http;
        _mqtt = mqtt;
        _logger = logger;
    }

    public async Task NotifyAsync(
        string app,
        string channel,
        int evt,
        DataRecordResource record)
    {
        var subscriptions =
            _subscriptions.GetSubscriptionsByChannel(app, channel);

        var notification = new Notification
        {
            Event = evt == 1 ? "creation" : "deletion",
            DataRecord = record,
            Path = $"/api/solid/{app}/{channel}/{record.ResourceName}"
        };

        foreach (var subscription in subscriptions)
        {
            // Verificar se a subscrição está interessada neste evento
            if (subscription.Evt != evt)
                continue;

            // Ignorar subscrições expiradas
            if (IsExpired(subscription.DtExpiration))
                continue;

            try
            {
                var uri = new Uri(subscription.Endpoint!);

                if (uri.Scheme == "http" || uri.Scheme == "https")
                {
                    await _http.SendAsync(subscription.Endpoint!, notification);
                }
                else if (uri.Scheme == "mqtt" || uri.Scheme == "mqtts")
                {
                    string topic = $"api/solid/{app}/{channel}";

                    await _mqtt.SendAsync(
                        subscription.Endpoint!,
                        topic,
                        notification);
                }
            }
            catch (Exception ex)
            {
                // Uma falha não deve impedir o envio às restantes subscrições
                _logger.LogError(
                    ex,
                    "Erro ao enviar notificação para a subscrição {Subscription}",
                    subscription.ResourceName);
            }
        }
    }

    private static bool IsExpired(string? expiration)
    {
        if (string.IsNullOrWhiteSpace(expiration))
            return false;

        if (!DateTime.TryParseExact(
                expiration,
                Clock.Format,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
            return false;

        return DateTime.Now > date;
    }
}