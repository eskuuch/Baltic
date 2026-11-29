namespace BalticShore.Mobile.Services;

public class ApiConnectionService
{
    private readonly HttpClient _httpClient;

    public ApiConnectionService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> CheckConnectionAsync()
    {
        using var response = await _httpClient.GetAsync("db-check");

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync();
    }
}