using System.Text;
using System.Text.Json;
using MQTTnet;
using SolidApi.Models;

namespace SolidApi.Services;

public class MqttNotificationService
{
    public async Task SendAsync(
        string endpoint,
        string topic,
        Notification notification)
    {
        var uri = new Uri(endpoint);

        var factory = new MqttClientFactory();
        using var mqttClient = factory.CreateMqttClient();

        var options = new MqttClientOptionsBuilder()
            .WithTcpServer(uri.Host, uri.Port > 0 ? uri.Port : 1883)
            .Build();

        await mqttClient.ConnectAsync(options);

        var payload = JsonSerializer.Serialize(notification);

        var message = new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(Encoding.UTF8.GetBytes(payload))
            .Build();

        await mqttClient.PublishAsync(message);

        await mqttClient.DisconnectAsync();
    }
}