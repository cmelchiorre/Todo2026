using LiteDB;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;

namespace Todo2026.App;

// The only composition root (arch §1.2). Registers the LiteDatabase instance that startup opened (DC-08).
public static class CompositionRoot
{
    public static ServiceProvider Build(StartupResult startup)
    {
        var services = new ServiceCollection();
        services.AddSingleton(startup);

        if (startup.Status == StoreStatus.Ready && startup.Database is not null)
        {
            services.AddSingleton<LiteDatabase>(startup.Database);
            services.AddSingleton<BacklogRepository>();
            services.AddTransient<BacklogPageViewModel>();
        }

        services.AddSingleton(provider =>
        {
            var window = new MainWindow();
            window.DataContext = startup.Status == StoreStatus.Ready
                ? provider.GetRequiredService<BacklogPageViewModel>()
                : null;
            return window;
        });

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
    }
}
