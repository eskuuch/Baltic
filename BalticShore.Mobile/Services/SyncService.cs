
using BalticShore.Mobile.Models;
using Microsoft.Maui.Networking;
using Microsoft.Maui.Storage;

namespace BalticShore.Mobile.Services;

public class SyncService
{
    private readonly LocalDatabase _localDatabase;
    private readonly PollutionReportService _reportService;
    private readonly SemaphoreSlim _syncLock = new(1, 1);

    private bool _started;

    public SyncService(
        LocalDatabase localDatabase,
        PollutionReportService reportService)
    {
        _localDatabase = localDatabase;
        _reportService = reportService;
    }

    public async Task<List<LocalPollutionReport>> GetCurrentUserReportsAsync()
    {
        var userIdValue = await SecureStorage.Default.GetAsync("auth_user_id");

        if (!long.TryParse(userIdValue, out var userId))
            return new List<LocalPollutionReport>();

        return await _localDatabase.GetReportsByUserAsync(userId);
    }

    public void Start()
    {
        if (_started)
            return;

        _started = true;

        Connectivity.Current.ConnectivityChanged +=
            OnConnectivityChanged;

        if (Connectivity.Current.NetworkAccess == NetworkAccess.Internet)
        {
            _ = SyncPendingReportsAsync();
        }
    }

    private async void OnConnectivityChanged(
        object? sender,
        ConnectivityChangedEventArgs e)
    {
        if (e.NetworkAccess == NetworkAccess.Internet)
        {
            await SyncPendingReportsAsync();
        }
    }

    public async Task<bool> SaveAndSyncAsync(
        LocalPollutionReport report)
    {
        await _localDatabase.SaveReportAsync(report);

        await SyncPendingReportsAsync();

        var savedReport = await _localDatabase.GetReportAsync(
            report.LocalId);

        if (savedReport != null)
        {
            report.ServerReportId = savedReport.ServerReportId;
            report.Status = savedReport.Status;
            report.SyncStatus = savedReport.SyncStatus;
            report.SyncError = savedReport.SyncError;
            report.PhotoPath = savedReport.PhotoPath;
            report.PhotoFileName = savedReport.PhotoFileName;
        }

        return savedReport?.SyncStatus == "Отправлено";
    }

    public async Task SyncPendingReportsAsync()
    {
        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            return;

        if (!await _syncLock.WaitAsync(0))
            return;

        try
        {
            var token = await SecureStorage.Default.GetAsync("auth_token");
            var userIdValue = await SecureStorage.Default.GetAsync("auth_user_id");

            if (string.IsNullOrWhiteSpace(token) ||
                !long.TryParse(userIdValue, out var userId))
                return;

            var reports = await _localDatabase.GetPendingReportsAsync();

            foreach (var report in reports)
            {
                if (report.AuthorId != userId)
                    continue;

                try
                {
                    if (!report.ServerReportId.HasValue)
                    {
                        var request = new CreatePollutionReportRequest
                        {
                            ClientSyncId = Guid.Parse(report.ClientSyncId),
                            TypeId = report.TypeId,
                            Description = report.Description,
                            DetectedAt = DateTime.SpecifyKind(
                                report.DetectedAt,
                                DateTimeKind.Utc),
                            Latitude = (decimal)report.Latitude,
                            Longitude = (decimal)report.Longitude,
                            LocationDescription = report.LocationDescription
                        };

                        var result = await _reportService.CreateReportAsync(
                            request);

                        report.ServerReportId = result.ReportId;
                        report.Status = result.Status;

                        await _localDatabase.UpdateReportAsync(report);
                    }

                    if (!string.IsNullOrWhiteSpace(report.PhotoPath))
                    {
                        if (!report.ServerReportId.HasValue)
                        {
                            throw new InvalidOperationException(
                                "Не удалось определить номер сообщения на сервере.");
                        }

                        if (string.IsNullOrWhiteSpace(report.PhotoFileName))
                        {
                            throw new InvalidOperationException(
                                "Не удалось определить имя фотографии.");
                        }

                        await _reportService.UploadPhotoAsync(
                            report.ServerReportId.Value,
                            report.PhotoPath,
                            report.PhotoFileName);

                        var uploadedPhotoPath = report.PhotoPath;

                        report.PhotoPath = null;
                        report.PhotoFileName = null;
                        report.SyncStatus = "Отправлено";
                        report.SyncError = null;

                        await _localDatabase.UpdateReportAsync(report);

                        try
                        {
                            File.Delete(uploadedPhotoPath);
                        }
                        catch
                        {
                        }
                    }
                    else
                    {
                        report.SyncStatus = "Отправлено";
                        report.SyncError = null;

                        await _localDatabase.UpdateReportAsync(report);
                    }
                }
                catch (Exception ex)
                {
                    report.SyncError = ex.Message;

                    await _localDatabase.UpdateReportAsync(report);
                }
            }
        }
        finally
        {
            _syncLock.Release();
        }
    }
}
