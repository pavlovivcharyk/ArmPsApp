using Microsoft.Extensions.Logging;
using System.Net.NetworkInformation;

namespace ArmPsApp
{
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
            builder.Logging.AddDebug();
#endif

            // DI
            builder.Services.AddSingleton<AppState>();
            builder.Services.AddSingleton<Database>();

            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<MainMenuPage>();
            builder.Services.AddTransient<WorkersPage>();
            builder.Services.AddTransient<SoftwarePage>();
            builder.Services.AddTransient<OrdersPage>();

            return builder.Build();
        }
    }
}