using System.Collections.ObjectModel;
using BalticShore.Mobile.Models;
using BalticShore.Mobile.Services;

namespace BalticShore.Mobile;

public partial class ModerationPage : ContentPage
{
    private readonly ModerationService _moderationService;

    private readonly ObservableCollection<ModerationReport> _reports = new();

    public ModerationPage(ModerationService moderationService)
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
        LoadingIndicator.IsVisible = true;
        LoadingIndicator.IsRunning = true;
        StatusLabel.Text = "Загрузка сообщений...";

        try
        {
            var reports = await _moderationService.GetPendingReportsAsync();

            _reports.Clear();

            foreach (var report in reports)
            {
                _reports.Add(report);
            }

            StatusLabel.Text = $"Ожидают проверки: {_reports.Count}";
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

    private async void OnViewPhotoClicked(object sender, EventArgs e)
    {
        if (sender is not Button button ||
            button.BindingContext is not ModerationPhoto photo)
        {
            return;
        }

        button.IsEnabled = false;

        try
        {
            var photoData = await _moderationService.GetPhotoAsync(
                photo.ReportId,
                photo.PhotoId);

            await Navigation.PushAsync(
                new PhotoViewerPage(photoData, photo.FileName));
        }
        catch
        {
            await DisplayAlert(
                "Ошибка",
                "Не удалось загрузить фотографию.",
                "ОК");
        }
        finally
        {
            button.IsEnabled = true;
        }
    }
    private async void OnApproveClicked(object sender, EventArgs e)
    {
        if (sender is not Button button ||
            button.BindingContext is not ModerationReport report)
        {
            return;
        }

        var confirmed = await DisplayAlert(
            "Одобрение сообщения",
            $"Одобрить сообщение №{report.ReportId}?",
            "Одобрить",
            "Отмена");

        if (!confirmed)
            return;

        button.IsEnabled = false;

        try
        {
            await _moderationService.ApproveReportAsync(report.ReportId);

            _reports.Remove(report);
            StatusLabel.Text = $"Ожидают проверки: {_reports.Count}";

            await DisplayAlert(
                "Готово",
                "Сообщение одобрено.",
                "ОК");
        }
        catch
        {
            await DisplayAlert(
                "Ошибка",
                "Не удалось одобрить сообщение.",
                "ОК");
        }
        finally
        {
            button.IsEnabled = true;
        }
    }

    private async void OnRejectClicked(object sender, EventArgs e)
    {
        if (sender is not Button button ||
            button.BindingContext is not ModerationReport report)
        {
            return;
        }

        var reason = await DisplayPromptAsync(
            "Отклонение сообщения",
            "Укажите причину отклонения:",
            "Отклонить",
            "Отмена",
            maxLength: 500);

        if (reason == null)
            return;

        reason = reason.Trim();

        if (reason.Length < 3)
        {
            await DisplayAlert(
                "Ошибка",
                "Причина должна содержать не менее трёх символов.",
                "ОК");
            return;
        }

        button.IsEnabled = false;

        try
        {
            await _moderationService.RejectReportAsync(
                report.ReportId,
                reason);

            _reports.Remove(report);
            StatusLabel.Text = $"Ожидают проверки: {_reports.Count}";

            await DisplayAlert(
                "Готово",
                "Сообщение отклонено.",
                "ОК");
        }
        catch
        {
            await DisplayAlert(
                "Ошибка",
                "Не удалось отклонить сообщение.",
                "ОК");
        }
        finally
        {
            button.IsEnabled = true;
        }
    }
}