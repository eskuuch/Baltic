using BalticShore.Mobile.Services;

namespace BalticShore.Mobile;

public partial class RegisterPage : ContentPage
{
    private readonly AuthService _authService;

    public RegisterPage(AuthService authService)
    {
        InitializeComponent();
        _authService = authService;
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        ErrorLabel.Text = string.Empty;

        var name = NameEntry.Text?.Trim() ?? string.Empty;
        var email = EmailEntry.Text?.Trim() ?? string.Empty;
        var password = PasswordEntry.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            ErrorLabel.Text = "Заполните все поля.";
            return;
        }

        if (password.Length < 8)
        {
            ErrorLabel.Text = "Пароль должен содержать не менее 8 символов.";
            return;
        }

        RegisterButton.IsEnabled = false;
        RegisterButton.Text = "Выполняется регистрация...";

        try
        {
            var user = await _authService.RegisterAsync(
                name, email, password);

            await DisplayAlert(
                "Регистрация завершена",
                $"Аккаунт для {user.Name} успешно создан. Теперь войдите в систему.",
                "Продолжить");

            await Navigation.PopAsync();
        }
        catch (Exception)
        {
            ErrorLabel.Text =
                "Не удалось зарегистрироваться. Возможно, эта почта уже используется.";
        }
        finally
        {
            RegisterButton.IsEnabled = true;
            RegisterButton.Text = "Зарегистрироваться";
        }
    }
}