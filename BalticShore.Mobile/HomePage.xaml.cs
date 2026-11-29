using BalticShore.Mobile.Models;
using BalticShore.Mobile.Services;
using Microsoft.Maui.Storage;

namespace BalticShore.Mobile;

public partial class HomePage : ContentPage
{
    private readonly AuthService _authService;
    private readonly MapService _mapService;
    private readonly PollutionReportService _pollutionReportService;
    private readonly NotificationService _notificationService;
    private readonly ModerationService _moderationService;
    private readonly PollutionTypeService _pollutionTypeService;
    private readonly SyncService _syncService;
    public HomePage(
        AuthResponse user,
        AuthService authService,
        MapService mapService,
        PollutionReportService pollutionReportService,
        NotificationService notificationService,
        ModerationService moderationService,
        PollutionTypeService pollutionTypeService,
        SyncService syncService)
    {
        InitializeComponent();

        _authService = authService;
        _mapService = mapService;
        _pollutionReportService = pollutionReportService;
        _notificationService = notificationService;
        _moderationService = moderationService;
        _pollutionTypeService = pollutionTypeService;
        _syncService = syncService;

        WelcomeLabel.Text = $"Добро пожаловать, {user.Name}!";

        if (user.Role == "RegisteredUser")
        {
            RoleLabel.Text = "Зарегистрированный пользователь";
            UserMenu.IsVisible = true;
        }
        else if (user.Role == "Moderator")
        {
            RoleLabel.Text = "Модератор";
            ModeratorMenu.IsVisible = true;
        }
        else
        {
            RoleLabel.Text = "Неизвестная роль";
        }
    }

    private async void OnMapClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new MapPage(_mapService));
    }

    private async void OnCreateReportClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(
            new CreateReportPage(
                _pollutionReportService,
                _syncService));
    }

    private async void OnMyReportsClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(
            new MyReportsPage(
                _pollutionReportService,
                _syncService));
    }

    private async void OnNotificationsClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(
            new NotificationsPage(_notificationService));
    }

    private async void OnModerationClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(
            new ModerationPage(_moderationService));
    }

    private async void OnProcessedReportsClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(
            new ProcessedReportsPage(_moderationService));
    }

    private async void OnPollutionTypesClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(
            new PollutionTypesPage(_pollutionTypeService));
    }

    private async void OnFeatureClicked(object sender, EventArgs e)
    {
        if (sender is Button button)
        {
            await DisplayAlert(
                button.Text,
                "Этот раздел будет подключён на следующем этапе разработки.",
                "ОК");
        }
    }

    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlert(
            "Выход",
            "Вы действительно хотите выйти из аккаунта?",
            "Выйти",
            "Отмена");

        if (!confirm)
            return;

        SecureStorage.Default.Remove("auth_token");

        Application.Current!.MainPage = new NavigationPage(
    new LoginPage(
        _authService,
        _mapService,
        _pollutionReportService,
        _notificationService,
        _moderationService,
        _pollutionTypeService,
        _syncService));
    }
}