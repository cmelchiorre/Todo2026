using LiteDB;
using Todo2026.App.Services;
using Todo2026.App.Services.Email;
using Todo2026.App.Services.Links;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Archive;
using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Core.Storage;
using Todo2026.Core.Tags;

namespace Todo2026.Tests.Support;

// One wired BACKLOG for tests: store, repositories, service, dialog host and notices over a real LiteDB file.
// Later plans extend this fixture when constructors change.
internal sealed class BacklogFixture : IDisposable
{
    private readonly TempFolder _folder;
    private readonly StoreOpenResult? _store;

    private BacklogFixture(LiteDatabase database, DateOnly today, TempFolder folder, StoreOpenResult? store, Random? tagRandom = null)
    {
        _folder = folder;
        _store = store;
        Database = database;
        Items = new ItemRepository(database);
        Backlog = new BacklogRepository(database);
        Data = new DataStore(database);
        Time = new FixedTimeProvider(today);
        History = new ChangeHistory();
        Service = new BacklogService(Data, Items, Backlog, History, Time);
        Dialogs = new DialogHost();
        Navigator = new PageNavigator();
        Notifications = new NotificationCenter();
        SessionHistory = new SessionHistoryCommands(History, Dialogs, Notifications);
        EditService = new ItemEditService(Data, Items, History, Time);
        Tags = new TagRepository(database);
        TagService = new TagService(Data, Tags, Items, History, tagRandom);
        ArchiveService = new ArchiveService(Data, Items, Backlog, Tags, History, Time);

        // Opening LINK targets never launches anything in a test: the fakes record the targets and answer the association
        // questions. The Data Path is the fixture's own temp folder (Create: the folder of the store).
        DataPath = folder.Path;
        Launcher = new FakeTargetLauncher();
        Associations = new FakeFileAssociation();
        Opener = new TargetOpener(Launcher, Associations, Dialogs, Notifications, DataPath);
        FileStore = new ManagedFileStore(DataPath);
    }

    public LiteDatabase Database { get; }

    public ItemRepository Items { get; }

    public BacklogRepository Backlog { get; }

    public DataStore Data { get; }

    public FixedTimeProvider Time { get; }

    public ChangeHistory History { get; }

    public SessionHistoryCommands SessionHistory { get; }

    public BacklogService Service { get; }

    public ItemEditService EditService { get; }

    public TagRepository Tags { get; }

    public TagService TagService { get; }

    public ArchiveService ArchiveService { get; }

    public DialogHost Dialogs { get; }

    public PageNavigator Navigator { get; }

    public NotificationCenter Notifications { get; }

    // The Data Path managed LINK targets resolve against (<DataPath>\Files\...).
    public string DataPath { get; }

    public FakeTargetLauncher Launcher { get; }

    public FakeFileAssociation Associations { get; }

    public TargetOpener Opener { get; }

    // Deletes the managed files a Save leaves staged, or that "Delete ITEM and files" lists, over the same Data Path (real files
    // in the temp folder).
    public ManagedFileStore FileStore { get; }

    // The converter of dragged emails the ITEM PAGE gets (ITEM-13): the real one, which works in memory only; a test replaces it
    // with a fake to make the subject read or the conversion fail (flow 5a). Set it before NewItemPage.
    public IEmailConverter EmailConverter { get; set; } = new MsgEmailConverter();

    // The open Undo/Redo confirmation, or null when no confirmation is open.
    public ConfirmationDialogViewModel? ConfirmationDialog => Dialogs.Current as ConfirmationDialogViewModel;

    // Answers the open confirmation: Confirm when true, Cancel otherwise. Fails when none is open.
    public void AnswerConfirmation(bool confirm)
    {
        var dialog = ConfirmationDialog ?? throw new AssertFailedException("No confirmation dialog is open.");
        if (confirm)
        {
            dialog.ConfirmCommand.Execute(null);
        }
        else
        {
            dialog.CancelCommand.Execute(null);
        }
    }

    // The open unsaved-changes dialog of Close ITEM PAGE, or null when none is open.
    public UnsavedChangesDialogViewModel? UnsavedChangesDialog => Dialogs.Current as UnsavedChangesDialogViewModel;

    // Answers the open unsaved-changes dialog with the given choice. Fails when none is open.
    public void AnswerUnsavedChanges(UnsavedChangesChoice choice)
    {
        var dialog = UnsavedChangesDialog ?? throw new AssertFailedException("No unsaved-changes dialog is open.");
        switch (choice)
        {
            case UnsavedChangesChoice.Save:
                dialog.SaveCommand.Execute(null);
                break;
            case UnsavedChangesChoice.Discard:
                dialog.DiscardCommand.Execute(null);
                break;
            default:
                dialog.CancelCommand.Execute(null);
                break;
        }
    }

    // A fresh store in its own temp folder; the fixture owns and disposes both.
    // tagRandom seeds the colors of TAGs created through the ITEM PAGE tag bar (null: Random.Shared).
    public static BacklogFixture Create(DateOnly today, Random? tagRandom = null)
    {
        var folder = new TempFolder();
        var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false);
        return new BacklogFixture(store.Database!, today, folder, store, tagRandom);
    }

    // Over a database somebody else owns (it is not disposed here). The fixture still owns a temp folder as its Data Path.
    public static BacklogFixture Over(LiteDatabase database, DateOnly today) =>
        new(database, today, new TempFolder(), null);

    public BacklogPageViewModel NewPage() => new(Service, Backlog, Dialogs, Navigator, SessionHistory, Notifications, TagService, FileStore);

    // The one place that constructs the ARCHIVE PAGE in tests.
    public ArchivePageViewModel NewArchivePage() => new(ArchiveService, TagService, SessionHistory, Notifications, Dialogs, Navigator);

    // The one place that constructs the ITEM PAGE in tests.
    public ItemPageViewModel NewItemPage(Guid id) =>
        NewItemPage(Items.FindById(id) ?? throw new AssertFailedException($"The ITEM {id} is not in the store."));

    public ItemPageViewModel NewItemPage(Item item) =>
        new(item, EditService, Dialogs, Notifications, Navigator, TagService, Opener, FileStore, EmailConverter);

    // The ITEM PAGE in Viewing mode (Open ITEM for Viewing), built as the composition root's view-page factory builds it.
    public ItemPageViewModel NewViewPage(Guid id) =>
        new(Items.FindById(id) ?? throw new AssertFailedException($"The ITEM {id} is not in the store."),
            EditService, Dialogs, Notifications, Navigator, TagService, Opener, FileStore, EmailConverter)
        {
            IsReadOnly = true,
        };

    // Inserts ITEMs dated today and saves the ordering as given: the first title is first on the BACKLOG.
    public IReadOnlyList<Item> Seed(params string[] titles)
    {
        var today = Service.Today();
        var seeded = titles.Select(title => Item.Create(title, "", today)).ToList();
        foreach (var item in seeded)
        {
            Items.Insert(item);
        }

        Backlog.SaveCurrentOrdering(seeded.Select(item => item.Id).ToList());
        return seeded;
    }

    // Inserts the given ITEMs as they are and saves the ordering in the given order.
    public IReadOnlyList<Item> Seed(params Item[] seeded)
    {
        foreach (var item in seeded)
        {
            Items.Insert(item);
        }

        Backlog.SaveCurrentOrdering(seeded.Select(item => item.Id).ToList());
        return seeded;
    }

    // Inserts a TAG straight into the store (no history step) and returns it.
    public Tag SeedTag(string name, string color)
    {
        var tag = Tag.Create(name, color);
        Tags.Insert(tag);
        return tag;
    }

    // Deterministic text of everything a BACKLOG or TAG mutation can touch.
    public string StoreSnapshot() =>
        StoreHelpers.Snapshot(Database, StoreCollections.Items) + "\n--\n"
        + StoreHelpers.Snapshot(Database, StoreCollections.BacklogOrder) + "\n--\n"
        + StoreHelpers.Snapshot(Database, StoreCollections.Tags);

    public void Dispose()
    {
        _store?.Dispose();
        _folder.Dispose();
    }
}
