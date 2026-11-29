using System.Collections.ObjectModel;
using BalticShore.Mobile.Models;
using BalticShore.Mobile.Services;

namespace BalticShore.Mobile;

public partial class ProcessedReportsPage : ContentPage
{
    private readonly ModerationService _moderationService;

    private readonly ObservableCollection<ModerationReport> _reports = new();

    public ProcessedReportsPage(ModerationService moderationService)
    {
        InitializeComponent();

        _moderationService = moderationService;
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
        StatusLabel.Text = "Загрузка сообщений...";

        try
        {
            var reports = await _moderationService.GetProcessedReportsAsync();

            _reports.Clear();

            foreach (var report in reports)
                _reports.Add(report);

            StatusLabel.Text = $"Всего сообщений: {_reports.Count}";
        }
        catch
        {
            StatusLabel.Text = "Не удалось загрузить сообщения.";
        }
        finally
        {
            RefreshButton.IsEnabled = true;
        }
    }

    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        await LoadReportsAsync();
    }

    private async void OnArchiveClicked(object sender, EventArgs e)
    {
        if (sender is not Button button ||
            button.BindingContext is not ModerationReport report)
            return;

        var confirmed = await DisplayAlert(
            "Архивация",
            $"Переместить сообщение №{report.ReportId} в архив?",
            "Переместить",
            "Отмена");

        if (!confirmed)
            return;

        button.IsEnabled = false;

        try
        {
            await _moderationService.ArchiveReportAsync(report.ReportId);

            _reports.Remove(report);

            StatusLabel.Text = $"Всего сообщений: {_reports.Count}";

            await DisplayAlert(
                "Готово",
                "Сообщение перемещено в архив.",
                "ОК");
        }
        catch
        {
            await DisplayAlert(
                "Ошибка",
                "Не удалось переместить сообщение в архив.",
                "ОК");
        }
        finally
        {
            button.IsEnabled = true;
        }
    }
}