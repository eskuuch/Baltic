using System.Collections.ObjectModel;
using BalticShore.Mobile.Models;
using BalticShore.Mobile.Services;

namespace BalticShore.Mobile;

public partial class NotificationsPage : ContentPage
{
    private readonly NotificationService _notificationService;
    private readonly ObservableCollection<NotificationItem> _notifications = new();

    public NotificationsPage(NotificationService notificationService)
    {
        InitializeComponent();

        _notificationService = notificationService;
        NotificationsCollection.ItemsSource = _notifications;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadNotificationsAsync();
    }

    private async Task LoadNotificationsAsync()
    {
        RefreshButton.IsEnabled = false;
        StatusLabel.Text = "Загрузка уведомлений...";

        try
        {
            var items = await _notificationService.GetMyNotificationsAsync();

            _notifications.Clear();

            foreach (var item in items)
            {
                _notifications.Add(item);
            }

            StatusLabel.Text = $"Всего уведомлений: {_notifications.Count}";
        }
        catch
        {
            StatusLabel.Text = "Не удалось загрузить уведомления.";
        }
        finally
        {
            RefreshButton.IsEnabled = true;
        }
    }

    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        await LoadNotificationsAsync();
    }

    private async void OnMarkAsReadClicked(object sender, EventArgs e)
    {
        if (sender is not Button button ||
            button.BindingContext is not NotificationItem notification)
        {
            return;
        }

        if (notification.IsRead)
        {
            await DisplayAlert("Уведомление", "Оно уже прочитано.", "ОК");
            return;
        }

        button.IsEnabled = false;

        try
        {
            await _notificationService.MarkAsReadAsync(
                notification.NotificationId);

            await LoadNotificationsAsync();
        }
        catch
        {
            await DisplayAlert(
                "Ошибка",
                "Не удалось отметить уведомление прочитанным.",
                "ОК");
        }
        finally
        {
            button.IsEnabled = true;
        }
    }
}