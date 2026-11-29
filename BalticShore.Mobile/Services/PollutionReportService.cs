using System.Net.Http.Headers;
using System.Net.Http.Json;
using BalticShore.Mobile.Models;
using Microsoft.Maui.Storage;

namespace BalticShore.Mobile.Services;

public class PollutionReportService
{
    private readonly HttpClient _httpClient;

    public PollutionReportService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<PollutionTypeItem>> GetPollutionTypesAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            "api/pollution-types",
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                "Не удалось загрузить справочник загрязнений.");
        }

        var types = await response.Content.ReadFromJsonAsync<
            List<PollutionTypeItem>>(
            cancellationToken: cancellationToken);

        return types ?? new List<PollutionTypeItem>();
    }

    public async Task<CreatePollutionReportResponse> CreateReportAsync(
        CreatePollutionReportRequest report,
        CancellationToken cancellationToken = default)
    {
        var token = await SecureStorage.Default.GetAsync("auth_token");

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException(
                "Необходимо войти в аккаунт.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "api/reports");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        request.Content = JsonContent.Create(report);

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                "Не удалось отправить сообщение.");
        }

        var result = await response.Content.ReadFromJsonAsync<
            CreatePollutionReportResponse>(
            cancellationToken: cancellationToken);

        if (result == null)
        {
            throw new InvalidOperationException(
                "Сервер не вернул данные сообщения.");
        }

        return result;
    }

    public async Task<List<MyPollutionReport>> GetMyReportsAsync(
        CancellationToken cancellationToken = default)
    {
        var token = await SecureStorage.Default.GetAsync("auth_token");

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException(
                "Необходимо войти в аккаунт.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "api/reports/my");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                "Не удалось загрузить сообщения.");
        }

        var reports = await response.Content.ReadFromJsonAsync<
            List<MyPollutionReport>>(
            cancellationToken: cancellationToken);

        return reports ?? new List<MyPollutionReport>();
    }
}