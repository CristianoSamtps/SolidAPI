using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace WaterValveApp.Services;

public class SolidSubscriptionService
{
    private readonly HttpClient _httpClient;

    private const string MiddlewareUrl = "http://localhost:8765";
    private const string ApplicationName = "moisture-sensor";
    private const string ChannelName = "humidity";
    private const string SubscriptionName = "water-valve-sub";

    public SolidSubscriptionService()
    {
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(MiddlewareUrl)
        };
    }

    public async Task CreateSubscriptionAsync()
    {
        // Verificar se a subscrição já existe.
        using var existingResponse = await _httpClient.GetAsync(
            $"/api/solid/{ApplicationName}/{ChannelName}/subs/{SubscriptionName}");

        if (existingResponse.IsSuccessStatusCode)
            return;

        if (existingResponse.StatusCode != System.Net.HttpStatusCode.NotFound)
            existingResponse.EnsureSuccessStatusCode();

        // Criar apenas se ainda não existir.
        var subscription = new SubscriptionRequest
        {
            ResType = "subscription",
            ResourceName = SubscriptionName,
            Evt = 1,
            Endpoint = "mqtt://localhost:1883",
            DtExpiration = ""
        };

        using var response = await _httpClient.PostAsJsonAsync(
            $"/api/solid/{ApplicationName}/{ChannelName}",
            subscription);

        response.EnsureSuccessStatusCode();
    }

    private class SubscriptionRequest
    {
        [JsonPropertyName("res-type")]
        public string ResType { get; set; } = "";

        [JsonPropertyName("resource-name")]
        public string ResourceName { get; set; } = "";

        [JsonPropertyName("evt")]
        public int Evt { get; set; }

        [JsonPropertyName("endpoint")]
        public string Endpoint { get; set; } = "";

        [JsonPropertyName("dt-expiration")]
        public string DtExpiration { get; set; } = "";
    }
}
