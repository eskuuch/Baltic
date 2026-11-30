
using System.Collections.ObjectModel;
using BalticShore.Mobile.Models;
using BalticShore.Mobile.Services;

namespace BalticShore.Mobile;

public partial class MyReportsPage : ContentPage
{
    private readonly PollutionReportService _reportService;
    private readonly SyncService _syncService;

    private readonly ObservableCollection<MyPollutionReport> _reports = new();

    private List<MyPollutionReport> _allReports = new();

    private bool _serverAvailable = true;

    public MyReportsPage(
        PollutionReportService reportService,
        SyncService syncService)
    {
        InitializeComponent();

        _reportService = reportService;
        _syncService = syncService;

        ReportsCollection.ItemsSource = _reports;

        StatusFilterPicker.ItemsSource = new List<string>
        {
            "Все сообщения",
            "Черновик",
            "Ожидает синхронизации",
            "Ожидает модерации",
            "Одобрено",
            "Отклонено",
            "Архивировано"
        };

        StatusFilterPicker.SelectedIndex = 0;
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

            _allReports = new List<MyPollutionReport>();
            _serverAvailable = true;

            try
            {
                var serverReports =
                    await _reportService.GetMyReportsAsync();

                _allReports.AddRange(serverReports);
            }
            catch
            {
                _serverAvailable = false;
            }

            var localReports =
                await _syncService.GetCurrentUserReportsAsync();

            foreach (var local in localReports)
            {
                var existingReport = local.ServerReportId.HasValue
                    ? _allReports.FirstOrDefault(
                        x => x.ReportId == local.ServerReportId.Value)
                    : null;

                if (existingReport != null)
                {
                    existingReport.LocalId = local.LocalId;
                    existingReport.LocalPhotoPath = local.PhotoPath;
                    existingReport.LocalPhotoFileName = local.PhotoFileName;
                    existingReport.IsDraft = local.IsDraft;

                    if (local.SyncStatus != "Отправлено")
                    {
                        existingReport.SyncStatus = local.SyncStatus;
                    }

                    continue;
                }

                _allReports.Add(new MyPollutionReport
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
                    IsDraft = local.IsDraft,
                    HasCoordinates = local.HasCoordinates,
                    Location = local.HasCoordinates
                        ? new ReportLocation
                        {
                            Latitude = (decimal)local.Latitude,
                            Longitude = (decimal)local.Longitude,
                            Description = local.LocationDescription
                        }
                        : null,
                    LocalPhotoPath = local.PhotoPath,
                    LocalPhotoFileName = local.PhotoFileName
                });
            }

            ApplyFilter();
        }
        catch (Exception ex)
        {
            StatusLabel.Text =
                $"Не удалось загрузить сообщения: {ex.Message}";
        }
        finally
        {
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;
            RefreshButton.IsEnabled = true;
        }
    }

    private void ApplyFilter()
    {
        var selectedFilter =
            StatusFilterPicker.SelectedItem?.ToString()
            ?? "Все сообщения";

        IEnumerable<MyPollutionReport> filteredReports = _allReports;

        if (selectedFilter == "Черновик")
        {
            filteredReports = filteredReports.Where(x => x.IsDraft);
        }
        else if (selectedFilter == "Ожидает синхронизации")
        {
            filteredReports = filteredReports.Where(
                x => !x.IsDraft &&
                     x.SyncStatus == "Ожидает синхронизации");
        }
        else if (selectedFilter != "Все сообщения")
        {
            filteredReports = filteredReports.Where(
                x => !x.IsDraft &&
                     x.Status == selectedFilter);
        }

        var result = filteredReports
            .OrderByDescending(x => x.CreatedAt)
            .ToList();

        _reports.Clear();

        foreach (var report in result)
        {
            _reports.Add(report);
        }

        StatusLabel.Text = _serverAvailable
            ? $"Показано: {_reports.Count} из {_allReports.Count}"
            : $"Нет связи с сервером. Локально найдено: {_reports.Count}";
    }

    private void OnStatusFilterChanged(
        object sender,
        EventArgs e)
    {
        ApplyFilter();
    }

    private async void OnEditDraftClicked(
        object sender,
        EventArgs e)
    {
        if (sender is not Button button ||
            button.BindingContext is not MyPollutionReport report)
        {
            return;
        }

        if (!report.IsDraft || report.LocalId <= 0)
            return;

        await Navigation.PushAsync(
            new CreateReportPage(
                _reportService,
                _syncService,
                report.LocalId));
    }

    private async void OnOpenPhotoClicked(
        object sender,
        EventArgs e)
    {
        if (sender is not Button button ||
            button.BindingContext is not MyPollutionReport report)
        {
            return;
        }

        try
        {
            byte[] photoData;
            string fileName;

            if (!string.IsNullOrWhiteSpace(report.LocalPhotoPath) &&
                File.Exists(report.LocalPhotoPath))
            {
                photoData = await File.ReadAllBytesAsync(
                    report.LocalPhotoPath);

                fileName = report.LocalPhotoFileName ??
                    Path.GetFileName(report.LocalPhotoPath);
            }
            else
            {
                var photo = report.Photos.FirstOrDefault();

                if (photo == null || report.ReportId <= 0)
                {
                    await DisplayAlert(
                        "Фотография недоступна",
                        "Не удалось найти фотографию этого сообщения.",
                        "ОК");

                    return;
                }

                photoData = await _reportService.DownloadPhotoAsync(
                    report.ReportId,
                    photo.PhotoId);

                fileName = photo.FileName;
            }

            await Navigation.PushAsync(
                new PhotoViewerPage(photoData, fileName));
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Ошибка",
                $"Не удалось открыть фотографию: {ex.Message}",
                "ОК");
        }
    }

    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        await LoadReportsAsync();
    }
}
