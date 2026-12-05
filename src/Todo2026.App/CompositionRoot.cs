using CommunityToolkit.Mvvm.ComponentModel;
using LiteDB;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App.ViewModels;
using Todo2026.App.Services;
using Todo2026.App.Services.Email;
using Todo2026.App.Services.Export;
using Todo2026.App.Services.Links;
using Todo2026.App.Views;
using Todo2026.Core.Actions;
using Todo2026.Core.Archive;
using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;
using Todo2026.Core.Tags;

namespace Todo2026.App;

// The only composition root (arch §1.2). Registers the LiteDatabase instance that startup opened (DC-08).
public static class CompositionRoot
{
    // reloader: the App-level owner of this root (D-28), offered to the SETTINGS PAGE for Change Data Path; null in tests that
    // build a root on their own. initialActionId: the page to show first when it is usable (a reload asks for SETTINGS);
    // otherwise BACKLOG when the store is ready, else SETTINGS.
    public static ServiceProvider Build(StartupResult startup, AppReloader? reloader = null, string? initialActionId = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton(startup);
        if (reloader is not null)
        {
            // An instance registration: disposing this root never disposes the reloader that owns it.
            services.AddSingleton(reloader);
        }

        var ready = startup.Status == StoreStatus.Ready && startup.Database is not null;
        if (ready)
        {
            services.AddSingleton<LiteDatabase>(startup.Database!);
            services.AddSingleton<BacklogRepository>();
            services.AddSingleton<ItemRepository>();
            services.AddSingleton<TagRepository>();
            services.AddSingleton<DataStore>();
            services.AddSingleton<TagService>();
            services.AddSingleton<BacklogService>();
            services.AddSingleton<ItemEditService>();
            services.AddSingleton<ArchiveService>();
            services.AddTransient<BacklogPageViewModel>();

            // Export ARCHIVE (ARCH-05, D-22): the file write of an export, over the Data Path startup settled on (DOCX LINK targets).
            services.AddSingleton<ArchiveExporter>();

            // Opening LINK targets (Open LINK, D-01, D-04, D-17): the shell launcher and the association query are the only
            // Windows parts; the opener resolves managed targets against the Data Path startup settled on.
            services.AddSingleton<ITargetLauncher, ShellTargetLauncher>();
            services.AddSingleton<IFileAssociation, ShellFileAssociation>();
            services.AddSingleton(provider => new TargetOpener(
                provider.GetRequiredService<ITargetLauncher>(),
                provider.GetRequiredService<IFileAssociation>(),
                provider.GetRequiredService<DialogHost>(),
                provider.GetRequiredService<NotificationCenter>(),
                startup.DataPath));

            // The managed LINK files under <DataPath>\Files\ that Save deletes after its commit (D-13, D-26).
            services.AddSingleton(_ => new ManagedFileStore(startup.DataPath));

            // The converter of dragged emails into the .eml copy (ITEM-13, D-20): stateless, in memory only.
            services.AddSingleton<IEmailConverter, MsgEmailConverter>();
        }

        services.AddTransient<SettingsPageViewModel>();
        // The folder and Save As dialogs: outside the ready block, because the SETTINGS PAGE browses for a Data Path while the
        // store is unavailable (D-24); the archive export reuses the Save As dialog.
        services.AddSingleton<IFileDialogs, WindowsFileDialogs>();
        services.AddSingleton<NotificationCenter>();
        services.AddSingleton<DialogHost>();
        services.AddSingleton<PageNavigator>();
        services.AddSingleton<TimeProvider>(TimeProvider.System);

        // One session history for the whole run (D-18): it outlives the transient pages, starts empty and is lost at close.
        services.AddSingleton(_ => new ChangeHistory());
        services.AddSingleton<SessionHistoryCommands>();

        // Page factories live here only (no service locator in view models). Unavailable entries carry no factory.
        services.AddSingleton(provider =>
        {
            // ActivatorUtilities, not a transient resolution: the root provider would keep every disposable page alive.
            // The DASHBOARD disposes a replaced page itself.
            Func<ObservableObject>? backlogPage = ready ? () => ActivatorUtilities.CreateInstance<BacklogPageViewModel>(provider) : null;
            // The ARCHIVE page listens to the session history too (it re-reads after Undo and Redo), so it is created the same way.
            Func<ObservableObject>? archivePage = ready ? () => ActivatorUtilities.CreateInstance<ArchivePageViewModel>(provider) : null;

            // The SETTINGS page is disposable too (it listens to the session history), so it is created the same way. Its
            // TagService is optional: it is not registered while the store is unavailable.
            Func<ObservableObject> settingsPage = () => ActivatorUtilities.CreateInstance<SettingsPageViewModel>(provider);

            var entries = new List<NavigationEntry>
            {
                new(ActionRegistry.DashboardShowBacklog, "Icon.Backlog", "Nav.Backlog", ready, backlogPage),
                new(ActionRegistry.DashboardShowArchive, "Icon.Archive", "Nav.Archive", ready, archivePage),
                new(ActionRegistry.DashboardShowSetting, "Icon.Settings", "Nav.Settings", true, settingsPage),
            };

            // One ITEM PAGE type with a mode (D-09): the BACKLOG opens it editable, the ARCHIVE for viewing (Pitfall 8).
            ItemPageViewModel CreateItemPage(Item item, bool readOnly, Func<Guid, ItemDraft, Item>? create = null) => new(
                item,
                provider.GetRequiredService<ItemEditService>(),
                provider.GetRequiredService<DialogHost>(),
                provider.GetRequiredService<NotificationCenter>(),
                provider.GetRequiredService<PageNavigator>(),
                provider.GetRequiredService<TagService>(),
                provider.GetRequiredService<TargetOpener>(),
                provider.GetRequiredService<ManagedFileStore>(),
                provider.GetRequiredService<IEmailConverter>())
            {
                IsReadOnly = readOnly,
                Create = create,
            };

            Item Stored(Guid id) => provider.GetRequiredService<ItemRepository>().FindById(id)
                ?? throw new InvalidOperationException("The ITEM no longer exists.");

            Func<Guid, ObservableObject>? itemPage = ready ? id => CreateItemPage(Stored(id), readOnly: false) : null;
            Func<Guid, ObservableObject>? viewPage = ready ? id => CreateItemPage(Stored(id), readOnly: true) : null;
            Func<ObservableObject>? newPage = ready
                ? () =>
                {
                    var service = provider.GetRequiredService<BacklogService>();
                    return CreateItemPage(Item.Create("", "", service.Today()), readOnly: false, service.Create);
                }
                : null;

            var initial = entries.Any(entry => entry.ActionId == initialActionId && entry.IsEnabled)
                ? initialActionId!
                : ready ? ActionRegistry.DashboardShowBacklog.Id : ActionRegistry.DashboardShowSetting.Id;
            return new DashboardViewModel(
                entries,
                initial,
                provider.GetRequiredService<NotificationCenter>(),
                provider.GetRequiredService<DialogHost>(),
                provider.GetRequiredService<PageNavigator>(),
                itemPage,
                provider.GetRequiredService<SessionHistoryCommands>(),
                viewPage,
                newPage);
        });

        // The first build creates the window; a reload resolves only the DASHBOARD and rebinds the same window to it (D-28).
        services.AddSingleton(provider => new MainWindow(provider.GetRequiredService<DashboardViewModel>()));

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
    }
}
