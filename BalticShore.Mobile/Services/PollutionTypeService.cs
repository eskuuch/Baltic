using System.Net.Http.Headers;
using System.Net.Http.Json;
using BalticShore.Mobile.Models;
using Microsoft.Maui.Storage;

namespace BalticShore.Mobile.Services;

public class PollutionTypeService
{
    private readonly HttpClient _httpClient;

    public PollutionTypeService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<PollutionTypeItem>> GetAllAsync()
    {
        using var response = await _httpClient.GetAsync("api/pollution-types");

        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<List<PollutionTypeItem>>()
            ?? new List<PollutionTypeItem>();
    }

    public Task CreateAsync(PollutionTypeRequest type)
    {
        return SendAuthorizedAsync(
            HttpMethod.Post,
            "api/pollution-types",
            type);
    }

    public Task UpdateAsync(long id, PollutionTypeRequest type)
    {
        return SendAuthorizedAsync(
            HttpMethod.Put,
            $"api/pollution-types/{id}",
            type);
    }

    public Task DeleteAsync(long id)
    {
        return SendAuthorizedAsync(
            HttpMethod.Delete,
            $"api/pollution-types/{id}");
    }

    private async Task SendAuthorizedAsync(
        HttpMethod method,
        string url,
        object? body = null)
    {
        var token = await SecureStorage.Default.GetAsync("auth_token");

        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOperationException("Необходимо войти в аккаунт.");

        using var request = new HttpRequestMessage(method, url);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        if (body != null)
            request.Content = JsonContent.Create(body);

        using var response = await _httpClient.SendAsync(request);

        await EnsureSuccessAsync(response);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();

            throw new InvalidOperationException(
                string.IsNullOrWhiteSpace(error)
                    ? $"Ошибка сервера: {(int)response.StatusCode}"
                    : error);
        }
    }
}