
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BalticShore.Mobile.Models;
using Microsoft.Maui.Networking;
using Microsoft.Maui.Storage;

namespace BalticShore.Mobile.Services;

public class PollutionReportService
{
    private readonly HttpClient _httpClient;

    private const string TypesCacheKey = "cached_pollution_types";

    public PollutionReportService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<PollutionTypeItem>> GetPollutionTypesAsync(
        CancellationToken cancellationToken = default)
    {
        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
        {
            return GetCachedPollutionTypes();
        }

        try
        {
            using var response = await _httpClient.GetAsync(
                "api/pollution-types",
                cancellationToken);

            response.EnsureSuccessStatusCode();

            var types = await response.Content.ReadFromJsonAsync<
                List<PollutionTypeItem>>(
                cancellationToken: cancellationToken)
                ?? new List<PollutionTypeItem>();

            Preferences.Default.Set(
                TypesCacheKey,
                JsonSerializer.Serialize(types));

            return types;
        }
        catch (OperationCanceledException) when (
            cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            if (TryGetCachedPollutionTypes(out var cachedTypes))
                return cachedTypes;

            if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet ||
                ex is HttpRequestException ||
                ex is IOException ||
                ex is TaskCanceledException)
            {
                throw new InvalidOperationException(
                    "Нет подключения к серверу и сохранённого справочника типов загрязнений.",
                    ex);
            }

            throw;
        }
    }

    private static List<PollutionTypeItem> GetCachedPollutionTypes()
    {
        if (TryGetCachedPollutionTypes(out var types))
            return types;

        throw new InvalidOperationException(
            "Нет подключения к серверу и сохранённого справочника типов загрязнений.");
    }

    private static bool TryGetCachedPollutionTypes(
        out List<PollutionTypeItem> types)
    {
        types = new List<PollutionTypeItem>();

        var cachedData = Preferences.Default.Get(
            TypesCacheKey,
            string.Empty);

        if (string.IsNullOrWhiteSpace(cachedData))
            return false;

        try
        {
            var cachedTypes = JsonSerializer.Deserialize<
                List<PollutionTypeItem>>(cachedData);

            if (cachedTypes == null)
                return false;

            types = cachedTypes;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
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
            var error = await response.Content.ReadAsStringAsync(
                cancellationToken);

            throw new InvalidOperationException(
                string.IsNullOrWhiteSpace(error)
                    ? "Не удалось отправить сообщение."
                    : error);
        }

        var result = await response.Content.ReadFromJsonAsync<
            CreatePollutionReportResponse>(
            cancellationToken: cancellationToken);

        if (result == null)
        {
            throw new InvalidOperationException(
                "Сервер не вернул данные созданного сообщения.");
        }

        return result;
    }

    public async Task UploadPhotoAsync(
        long reportId,
        string photoPath,
        string photoFileName,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(photoPath))
        {
            throw new FileNotFoundException(
                "Фотография не найдена на устройстве.",
                photoPath);
        }

        var extension = Path.GetExtension(photoFileName)
            .ToLowerInvariant();

        if (extension != ".jpg" &&
            extension != ".jpeg" &&
            extension != ".png")
        {
            throw new InvalidOperationException(
                "Допускаются только фотографии JPG, JPEG и PNG.");
        }

        var fileInfo = new FileInfo(photoPath);

        if (fileInfo.Length > 10 * 1024 * 1024)
        {
            throw new InvalidOperationException(
                "Размер фотографии не должен превышать 10 МБ.");
        }

        var token = await SecureStorage.Default.GetAsync("auth_token");

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException(
                "Необходимо войти в аккаунт.");
        }

        var safeFileName = Path.GetFileName(photoFileName);

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/reports/{reportId}/photos");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        using var multipart = new MultipartFormDataContent();

        await using var fileStream = File.OpenRead(photoPath);

        using var fileContent = new StreamContent(fileStream);

        fileContent.Headers.ContentType = new MediaTypeHeaderValue(
            extension == ".png" ? "image/png" : "image/jpeg");

        multipart.Add(fileContent, "File", safeFileName);

        request.Content = multipart;

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(
                cancellationToken);

            throw new InvalidOperationException(
                string.IsNullOrWhiteSpace(error)
                    ? "Не удалось загрузить фотографию."
                    : error);
        }
    }

    public async Task<byte[]> DownloadPhotoAsync(
        long reportId,
        long photoId,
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
            $"api/reports/{reportId}/photos/{photoId}");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(
                cancellationToken);

            throw new InvalidOperationException(
                string.IsNullOrWhiteSpace(error)
                    ? "Не удалось загрузить фотографию с сервера."
                    : error);
        }

        return await response.Content.ReadAsByteArrayAsync(
            cancellationToken);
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
