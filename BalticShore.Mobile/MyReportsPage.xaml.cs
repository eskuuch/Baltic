using System.Collections.ObjectModel;
using BalticShore.Mobile.Models;
using BalticShore.Mobile.Services;

namespace BalticShore.Mobile;

public partial class MyReportsPage : ContentPage
{
    private readonly PollutionReportService _reportService;
    private readonly SyncService _syncService;

    private readonly ObservableCollection<MyPollutionReport> _reports = new();

    public MyReportsPage(
        PollutionReportService reportService,
        SyncService syncService)
    {
        InitializeComponent();

        _reportService = reportService;
        _syncService = syncService;

        ReportsCollection.ItemsSource = _reports;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadReportsAsync();
    }

    private async Task LoadReportsAsync()
    {
        RefreshButton.IsEnabled = false;
        LoadingIndicator.IsVisible = true;
        LoadingIndicator.IsRunning = true;
        StatusLabel.Text = "Загрузка сообщений...";

        try
        {
            await _syncService.SyncPendingReportsAsync();

            var combinedReports = new List<MyPollutionReport>();
            var serverAvailable = true;

            try
            {
                var serverReports = await _reportService.GetMyReportsAsync();
                combinedReports.AddRange(serverReports);
            }
            catch
            {
                serverAvailable = false;
            }

            var localReports = await _syncService.GetCurrentUserReportsAsync();

            foreach (var local in localReports)
            {
                var alreadyOnServer = local.ServerReportId.HasValue &&
                    combinedReports.Any(
                        x => x.ReportId == local.ServerReportId.Value);

                if (alreadyOnServer)
                    continue;

                combinedReports.Add(new MyPollutionReport
                {
                    LocalId = local.LocalId,
                    ReportId = local.ServerReportId ?? -local.LocalId,
                    TypeId = local.TypeId,
                    TypeName = local.TypeName,
                    Description = local.Description,
                    DetectedAt = local.DetectedAt,
                    CreatedAt = local.CreatedAt,
                    Status = local.Status,
                    SyncStatus = local.SyncStatus,
                    Location = new ReportLocation
                    {
                        Latitude = (decimal)local.Latitude,
                        Longitude = (decimal)local.Longitude,
                        Description = local.LocationDescription
                    }
                });
            }

            _reports.Clear();

            foreach (var report in combinedReports.OrderByDescending(x => x.CreatedAt))
                _reports.Add(report);

            StatusLabel.Text = serverAvailable
                ? $"Всего сообщений: {_reports.Count}"
                : $"Нет связи с сервером. Локальных и полученных сообщений: {_reports.Count}";
        }
        catch
        {
            StatusLabel.Text = "Не удалось загрузить локальные сообщения.";
        }
        finally
        {
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;
            RefreshButton.IsEnabled = true;
        }
    }

    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        await LoadReportsAsync();
    }
}