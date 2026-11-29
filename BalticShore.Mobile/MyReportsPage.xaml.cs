using System.Collections.ObjectModel;
using BalticShore.Mobile.Models;
using BalticShore.Mobile.Services;

namespace BalticShore.Mobile;

public partial class MyReportsPage : ContentPage
{
    private readonly PollutionReportService _reportService;

    private readonly ObservableCollection<MyPollutionReport> _reports = new();

    public MyReportsPage(PollutionReportService reportService)
    {
        InitializeComponent();

        _reportService = reportService;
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
            var reports = await _reportService.GetMyReportsAsync();

            _reports.Clear();

            foreach (var report in reports)
            {
                _reports.Add(report);
            }

            StatusLabel.Text = $"Всего сообщений: {_reports.Count}";
        }
        catch
        {
            StatusLabel.Text = "Не удалось загрузить сообщения.";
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