using System.Net.Http.Headers;
using System.Net.Http.Json;
using BalticShore.Mobile.Models;
using Microsoft.Maui.Storage;

namespace BalticShore.Mobile.Services;

public class ModerationService
{
    private readonly HttpClient _httpClient;

    public ModerationService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    private async Task<string> GetTokenAsync()
    {
        var token = await SecureStorage.Default.GetAsync("auth_token");

        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOperationException("Необходимо войти в аккаунт.");

        return token;
    }

    private async Task<T> GetAsync<T>(string url)
    {
        var token = await GetTokenAsync();

        using var request = new HttpRequestMessage(HttpMethod.Get, url);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        using var response = await _httpClient.SendAsync(request);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<T>()
            ?? throw new InvalidOperationException("Сервер вернул пустой ответ.");
    }

    private async Task PostAsync(string url, object? body = null)
    {
        var token = await GetTokenAsync();

        using var request = new HttpRequestMessage(HttpMethod.Post, url);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        if (body != null)
            request.Content = JsonContent.Create(body);

        using var response = await _httpClient.SendAsync(request);

        response.EnsureSuccessStatusCode();
    }

    private static void SetReportIds(List<ModerationReport> reports)
    {
        foreach (var report in reports)
        {
            foreach (var photo in report.Photos)
            {
                photo.ReportId = report.ReportId;
            }
        }
    }

    public async Task<List<ModerationReport>> GetPendingReportsAsync()
    {
        var reports = await GetAsync<List<ModerationReport>>(
            "api/moderation/reports/pending");

        SetReportIds(reports);

        return reports;
    }

    public async Task<List<ModerationReport>> GetProcessedReportsAsync()
    {
        var reports = await GetAsync<List<ModerationReport>>(
            "api/moderation/reports/processed");

        SetReportIds(reports);

        return reports;
    }

    public Task ApproveReportAsync(long reportId)
    {
        return PostAsync(
            $"api/moderation/reports/{reportId}/approve");
    }

    public Task RejectReportAsync(long reportId, string reason)
    {
        return PostAsync(
            $"api/moderation/reports/{reportId}/reject",
            new { reason });
    }

    public Task ArchiveReportAsync(long reportId)
    {
        return PostAsync(
            $"api/moderation/reports/{reportId}/archive");
    }

    public async Task<byte[]> GetPhotoAsync(
        long reportId,
        long photoId)
    {
        var token = await GetTokenAsync();

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/reports/{reportId}/photos/{photoId}");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        using var response = await _httpClient.SendAsync(request);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsByteArrayAsync();
    }
}