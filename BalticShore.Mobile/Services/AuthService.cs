using System.Net.Http.Json;
using BalticShore.Mobile.Models;
using Microsoft.Maui.Storage;

namespace BalticShore.Mobile.Services;

public class AuthService
{
    private readonly HttpClient _httpClient;

    public AuthService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<AuthResponse> LoginAsync(
        string email,
        string password)
    {
        var request = new LoginRequest
        {
            Email = email,
            Password = password
        };

        using var response = await _httpClient.PostAsJsonAsync(
            "api/auth/login", request);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                "Неверная электронная почта или пароль.");
        }

        var result = await response.Content.ReadFromJsonAsync<AuthResponse>();

        if (result == null || string.IsNullOrWhiteSpace(result.Token))
        {
            throw new InvalidOperationException(
                "Сервер не вернул токен авторизации.");
        }

        await SecureStorage.Default.SetAsync("auth_token", result.Token);
        await SecureStorage.Default.SetAsync(
    "auth_user_id",
    result.UserId.ToString());
        return result;
    }

    public async Task<AuthResponse> RegisterAsync(
        string name,
        string email,
        string password)
    {
        var request = new RegisterRequest
        {
            Name = name,
            Email = email,
            Password = password
        };

        using var response = await _httpClient.PostAsJsonAsync(
            "api/auth/register", request);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                "Не удалось зарегистрироваться. Проверьте введённые данные.");
        }

        var result = await response.Content.ReadFromJsonAsync<AuthResponse>();

        if (result == null)
        {
            throw new InvalidOperationException(
                "Сервер не вернул данные пользователя.");
        }

        return result;
    }
}