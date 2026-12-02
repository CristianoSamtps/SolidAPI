using System.Net.Http.Json;
using SolidApi.Models;

namespace SolidApi.Services;

public class HttpNotificationService
{
    private readonly HttpClient _httpClient;

    public HttpNotificationService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task SendAsync(
        string endpoint,
        Notification notification)
    {
        var response = await _httpClient.PostAsJsonAsync(
            endpoint,
            notification
        );

        response.EnsureSuccessStatusCode();
    }
}