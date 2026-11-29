using System.Collections.ObjectModel;
using BalticShore.Mobile.Models;
using BalticShore.Mobile.Services;

namespace BalticShore.Mobile;

public partial class MapPage : ContentPage
{
    private readonly MapService _mapService;

    private readonly ObservableCollection<MapReport> _reports = new();

    public MapPage(MapService mapService)
    {
        InitializeComponent();

        _mapService = mapService;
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
            var reports = await _mapService.GetReportsAsync();

            _reports.Clear();

            foreach (var report in reports)
            {
                _reports.Add(report);
            }

            StatusLabel.Text = $"Найдено наблюдений: {_reports.Count}";
        }
        catch (HttpRequestException)
        {
            StatusLabel.Text = "Не удалось подключиться к серверу.";
        }
        catch (TaskCanceledException)
        {
            StatusLabel.Text = "Превышено время ожидания ответа сервера.";
        }
        catch (Exception)
        {
            StatusLabel.Text = "Не удалось загрузить наблюдения.";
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