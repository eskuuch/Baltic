using System.Net.Http.Headers;
using System.Net.Http.Json;
using BalticShore.Mobile.Models;
using Microsoft.Maui.Storage;

namespace BalticShore.Mobile.Services;

public class NotificationService
{
    private readonly HttpClient _httpClient;

    public NotificationService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<NotificationItem>> GetMyNotificationsAsync()
    {
        var token = await SecureStorage.Default.GetAsync("auth_token");

        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOperationException("Необходимо войти в аккаунт.");

        using var request = new HttpRequestMessage(
            HttpMethod.Get, "api/notifications/my");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        using var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<NotificationItem>>()
               ?? new List<NotificationItem>();
    }

    public async Task MarkAsReadAsync(long notificationId)
    {
        var token = await SecureStorage.Default.GetAsync("auth_token");

        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOperationException("Необходимо войти в аккаунт.");

        using var request = new HttpRequestMessage(
            HttpMethod.Put,
            $"api/notifications/{notificationId}/read");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        using var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
    }
}