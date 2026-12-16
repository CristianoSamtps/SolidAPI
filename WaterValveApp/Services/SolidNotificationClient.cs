using System;
using System.Threading.Tasks;
using MQTTnet;

namespace WaterValveApp.Services;

public class SolidNotificationClient : IAsyncDisposable
{
    private readonly IMqttClient _mqttClient;
    private const string Topic = "api/solid/moisture-sensor/humidity";

    public event Action<string>? NotificationReceived;

    public SolidNotificationClient()
    {
        var factory = new MqttClientFactory();
        _mqttClient = factory.CreateMqttClient();

        _mqttClient.ApplicationMessageReceivedAsync += e =>
        {
            string message = e.ApplicationMessage.ConvertPayloadToString() ?? string.Empty;

            NotificationReceived?.Invoke(message);

            return Task.CompletedTask;
        };
    }

    public async Task ConnectAsync()
    {
        var options = new MqttClientOptionsBuilder()
            .WithTcpServer("localhost", 1883)
            .Build();

        await _mqttClient.ConnectAsync(options);

        var subscription = new MqttClientSubscribeOptionsBuilder()
            .WithTopicFilter(f => f.WithTopic(Topic))
            .Build();

        await _mqttClient.SubscribeAsync(subscription);
    }

    public async ValueTask DisposeAsync()
    {
        if (_mqttClient.IsConnected)
            await _mqttClient.DisconnectAsync();

        _mqttClient.Dispose();
    }
}
