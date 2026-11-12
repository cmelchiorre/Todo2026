using CommunityToolkit.Mvvm.ComponentModel;
using LiteDB;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App.ViewModels;
using Todo2026.App.Services;
using Todo2026.App.Views;
using Todo2026.Core.Actions;
using Todo2026.Core.Backlog;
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

        var ready = startup.Status == StoreStatus.Ready && startup.Database is not null;
        if (ready)
        {
            services.AddSingleton<LiteDatabase>(startup.Database!);
            services.AddSingleton<BacklogRepository>();
            services.AddSingleton<ItemRepository>();
            services.AddSingleton<DataStore>();
            services.AddSingleton<BacklogService>();
            services.AddTransient<BacklogPageViewModel>();
        }

        services.AddTransient<ArchivePageViewModel>();
        services.AddTransient<SettingsPageViewModel>();
        services.AddSingleton<NotificationCenter>();
        services.AddSingleton<DialogHost>();
        services.AddSingleton<TimeProvider>(TimeProvider.System);

        // Page factories live here only (no service locator in view models). Unavailable entries carry no factory.
        services.AddSingleton(provider =>
        {
            Func<ObservableObject>? backlogPage = ready ? () => provider.GetRequiredService<BacklogPageViewModel>() : null;
            Func<ObservableObject>? archivePage = ready ? () => provider.GetRequiredService<ArchivePageViewModel>() : null;

            var entries = new List<NavigationEntry>
            {
                new(ActionRegistry.DashboardShowBacklog, "Icon.Backlog", "Nav.Backlog", ready, backlogPage),
                new(ActionRegistry.DashboardShowArchive, "Icon.Archive", "Nav.Archive", ready, archivePage),
                new(ActionRegistry.DashboardShowSetting, "Icon.Settings", "Nav.Settings", true,
                    () => provider.GetRequiredService<SettingsPageViewModel>()),
            };

            var initial = ready ? ActionRegistry.DashboardShowBacklog.Id : ActionRegistry.DashboardShowSetting.Id;
            return new DashboardViewModel(
                entries,
                initial,
                provider.GetRequiredService<NotificationCenter>(),
                provider.GetRequiredService<DialogHost>());
        });

        services.AddSingleton(provider => new MainWindow(provider.GetRequiredService<DashboardViewModel>()));

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
    }
}
