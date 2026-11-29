using System.Net.Http.Json;
using BalticShore.Mobile.Models;

namespace BalticShore.Mobile.Services;

public class MapService
{
    private readonly HttpClient _httpClient;

    public MapService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<MapReport>> GetReportsAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            "api/map/reports",
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Не удалось получить сообщения. Код ответа: {(int)response.StatusCode}");
        }

        var reports = await response.Content.ReadFromJsonAsync<List<MapReport>>(
            cancellationToken: cancellationToken);

        return reports ?? new List<MapReport>();
    }
}