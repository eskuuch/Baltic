using BalticShore.Mobile.Services;

namespace BalticShore.Mobile;

public partial class App : Application
{
    public App(LoginPage loginPage, SyncService syncService)
    {
        InitializeComponent();

        syncService.Start();

        MainPage = new NavigationPage(loginPage);
    }
}