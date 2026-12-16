using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Solid.Notifications;

namespace WaterValveApp.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly NotificationXmlStore _xmlStore;

    [ObservableProperty]
    private string humidityThreshold = "40";

    [ObservableProperty]
    private string savedThreshold = "40";

    [ObservableProperty]
    private string statusMessage = "Limite ainda não alterado.";

    [ObservableProperty]
    private string humidityDisplay = "-- %";

    [ObservableProperty]
    private string humidityDescription = "À espera de medições...";

    [ObservableProperty]
    private bool isValveOn;

    [ObservableProperty]
    private string valveStatus = "OFF";

    [ObservableProperty]
    private string valveDescription = "Válvula desligada";

    public string ValveStatusColor => IsValveOn ? "#22C55E" : "#DC5555";

    public ObservableCollection<string> RecentNotifications { get; } = new();

    public string NotificationsDescription =>
        RecentNotifications.Count == 0
            ? "Histórico de eventos recebidos"
            : "Últimas notificações recebidas";

    public MainViewModel()
    {
        string basePath = AppContext.BaseDirectory;

        string xmlPath = System.IO.Path.Combine(basePath, "notifications.xml");
        string xsdPath = System.IO.Path.Combine(basePath, "notifications.xsd");

        _xmlStore = new NotificationXmlStore(xmlPath, xsdPath);
    }

    [RelayCommand]
    private void SaveThreshold()
    {
        if (!double.TryParse(
                HumidityThreshold,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out double value) &&
            !double.TryParse(
                HumidityThreshold,
                NumberStyles.Number,
                CultureInfo.GetCultureInfo("pt-PT"),
                out value))
        {
            StatusMessage = "Introduz um valor válido entre 0 e 100.";
            return;
        }

        if (value < 0 || value > 100)
        {
            StatusMessage = "Introduz um valor entre 0 e 100.";
            return;
        }

        SavedThreshold = value.ToString(
            "0.##",
            CultureInfo.InvariantCulture);

        HumidityThreshold = SavedThreshold;
        StatusMessage = $"Limite guardado: {SavedThreshold}%";

        if (double.TryParse(
                HumidityDisplay.Replace("%", "").Trim(),
                CultureInfo.InvariantCulture,
                out double humidity))
        {
            UpdateValve(humidity, value);
        }
    }

    // Chamado quando chega uma mensagem através do MQTT.
    public void ProcessNotification(string json)
    {
        try
        {
            var notification =
                JsonSerializer.Deserialize<MqttNotification>(json);

            if (notification == null ||
                notification.DataRecord == null)
            {
                return;
            }

            Dispatcher.UIThread.Post(() =>
                HandleNotification(notification));
        }
        catch (JsonException ex)
        {
            Dispatcher.UIThread.Post(() =>
                StatusMessage = $"Notificação inválida: {ex.Message}");
        }
    }

    private void HandleNotification(MqttNotification notification)
    {
        var record = notification.DataRecord!;

        string eventType = notification.Event ?? "";
        string resourcePath = notification.Path ?? "";

        decimal? humidity = null;
        ValveDecision? decision = null;

        if (eventType == "creation" &&
            decimal.TryParse(
                record.Content,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out decimal measuredHumidity))
        {
            if (measuredHumidity < 0 || measuredHumidity > 100)
                return;

            if (!decimal.TryParse(
                    SavedThreshold,
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out decimal threshold))
            {
                return;
            }

            humidity = measuredHumidity;

            bool valveOn = measuredHumidity < threshold;

            decision = new ValveDecision(
                measuredHumidity,
                threshold,
                valveOn);

            HumidityDisplay = $"{measuredHumidity:0.##} %";
            HumidityDescription = "Última medição recebida";

            UpdateValve((double)measuredHumidity, (double)threshold);
        }

        var resource = new DataRecordInfo(
            record.ResourceName ?? "",
            record.ContentType ?? "",
            record.Content ?? "",
            record.DtCreation ?? "",
            record.DtExpiration);

        var valveNotification = new ValveNotification(
            eventType,
            resourcePath,
            resource,
            decision);

        XmlSaveResult result = _xmlStore.Append(valveNotification);

        string message =
            $"{DateTime.Now:HH:mm:ss} | {eventType} | " +
            $"{record.ResourceName}";

        if (humidity.HasValue)
        {
            message += $" | Humidade: {humidity.Value:0.##}%";
        }

        if (!result.Saved)
        {
            StatusMessage = "Erro ao guardar XML: " +
                            string.Join("; ", result.Errors);
            return;
        }

        RecentNotifications.Insert(0, message);

        while (RecentNotifications.Count > 5)
            RecentNotifications.RemoveAt(RecentNotifications.Count - 1);

        OnPropertyChanged(nameof(NotificationsDescription));
    }

    private void UpdateValve(double humidity, double threshold)
    {
        IsValveOn = humidity < threshold;

        ValveStatus = IsValveOn ? "ON" : "OFF";
        OnPropertyChanged(nameof(ValveStatusColor));

        ValveDescription = IsValveOn
            ? "Válvula ligada — a regar"
            : "Válvula desligada";
    }

    private sealed class MqttNotification
    {
        [JsonPropertyName("event")]
        public string? Event { get; set; }

        [JsonPropertyName("data-record")]
        public MqttDataRecord? DataRecord { get; set; }

        [JsonPropertyName("path")]
        public string? Path { get; set; }
    }

    private sealed class MqttDataRecord
    {
        [JsonPropertyName("resource-name")]
        public string? ResourceName { get; set; }

        [JsonPropertyName("content-type")]
        public string? ContentType { get; set; }

        [JsonPropertyName("content")]
        public string? Content { get; set; }

        [JsonPropertyName("dt-creation")]
        public string? DtCreation { get; set; }

        [JsonPropertyName("dt-expiration")]
        public string? DtExpiration { get; set; }
    }
}
