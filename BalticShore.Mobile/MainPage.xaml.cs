using BalticShore.Mobile.Services;

namespace BalticShore.Mobile;

public partial class MainPage : ContentPage
{
    private readonly ApiConnectionService _apiConnectionService;

    public MainPage(ApiConnectionService apiConnectionService)
    {
        InitializeComponent();
        _apiConnectionService = apiConnectionService;
    }

    private async void OnCheckConnectionClicked(object sender, EventArgs e)
    {
        ConnectionButton.IsEnabled = false;
        ConnectionStatusLabel.Text = "Подключение к серверу...";

        try
        {
            var result = await _apiConnectionService.CheckConnectionAsync();

            ConnectionStatusLabel.Text =
                $"Подключение успешно!\n{result}";
        }
        catch (Exception ex)
        {
            ConnectionStatusLabel.Text =
                $"Ошибка подключения:\n{ex.Message}";
        }
        finally
        {
            ConnectionButton.IsEnabled = true;
        }
    }
}