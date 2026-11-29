using BalticShore.Mobile.Services;

namespace BalticShore.Mobile;

public partial class LoginPage : ContentPage
{
    private readonly AuthService _authService;
    private readonly MapService _mapService;
    private readonly PollutionReportService _pollutionReportService;
    private readonly NotificationService _notificationService;
    private readonly ModerationService _moderationService;
    private readonly PollutionTypeService _pollutionTypeService;
    private readonly SyncService _syncService;
    public LoginPage(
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
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        ErrorLabel.Text = string.Empty;

        var email = EmailEntry.Text?.Trim() ?? string.Empty;
        var password = PasswordEntry.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            ErrorLabel.Text = "Заполните электронную почту и пароль.";
            return;
        }

        LoginButton.IsEnabled = false;
        LoginButton.Text = "Выполняется вход...";

        try
        {
            var user = await _authService.LoginAsync(email, password);
            await _syncService.SyncPendingReportsAsync();

            await Navigation.PushAsync(
      new HomePage(
          user,
          _authService,
          _mapService,
          _pollutionReportService,
          _notificationService,
          _moderationService,
          _pollutionTypeService,
          _syncService));

            Navigation.RemovePage(this);
        }
        catch
        {
            ErrorLabel.Text =
                "Не удалось войти. Проверьте данные и подключение к серверу.";
        }
        finally
        {
            LoginButton.IsEnabled = true;
            LoginButton.Text = "Войти";
        }
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new RegisterPage(_authService));
    }
}