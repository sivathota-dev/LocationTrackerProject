using Microsoft.Extensions.Logging;

namespace LocationTrackerProject;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>().UseMauiMaps();

        builder.Services.AddSingleton<Services.LocationRepository>();
        builder.Services.AddSingleton<MainPage>();

#if DEBUG
        
#endif
        return builder.Build();
    }
}
