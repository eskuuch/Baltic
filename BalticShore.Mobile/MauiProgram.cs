using BalticShore.Mobile.Services;
using Microsoft.Extensions.Logging;

namespace BalticShore.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

#if DEBUG
        builder.Services.AddSingleton<HttpClient>(_ =>
        {
            return new HttpClient
            {
                BaseAddress = new Uri("http://10.0.2.2:5177/")
            };
        });
#else
        builder.Services.AddSingleton<HttpClient>();
#endif

        builder.Services.AddSingleton<AuthService>();
        builder.Services.AddSingleton<MapService>();
        builder.Services.AddSingleton<PollutionReportService>();
        builder.Services.AddSingleton<NotificationService>();
        builder.Services.AddSingleton<ModerationService>();
        builder.Services.AddSingleton<PollutionTypeService>();
        builder.Services.AddSingleton<LocalDatabase>();
        builder.Services.AddSingleton<SyncService>();
        builder.Services.AddSingleton<LoginPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}