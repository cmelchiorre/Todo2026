using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Delete or Archive ITEM through the real composition root and the real window (BKLG-06, BKLG-07, APP-07).
[TestClass]
public sealed class ArchiveDeleteFlowTests
{
    private static readonly string[] OneTwoThree = ["one", "two", "three"];
    private static readonly string[] OneThree = ["one", "three"];

    [TestMethod, TestCategory("Wpf")]
    public void ArchiveButton_ArchivesTheMiddleItem_AndUndoBringsItBack()
    {
        Run(OneTwoThree, (window, database) =>
        {
            var items = new ItemRepository(database);
            var cards = BacklogCardViewTests.Cards(window);
            CollectionAssert.AreEqual(OneTwoThree, Titles(window));
            var middleId = ((BacklogCardViewModel)cards[1].DataContext).Id;

            WpfTestHost.Click(WpfTestHost.Find<Button>(cards[1], "Card.ArchiveDelete"));
            Assert.IsTrue(WpfTestHost.Exists(window, "ArchiveDialog.Archive"), "the dialog is open");
            Assert.AreEqual("two", WpfTestHost.Find<TextBlock>(window, "ArchiveDialog.ItemTitle").Text);

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ArchiveDialog.Archive"));

            Assert.IsFalse(WpfTestHost.Exists(window, "ArchiveDialog.Archive"), "the dialog closed");
            CollectionAssert.AreEqual(OneThree, Titles(window));
            var stored = items.FindById(middleId)!;
            Assert.AreEqual(ItemStatus.Archived, stored.Status);
            Assert.AreEqual(DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().DateTime), stored.ArchivedDate);

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "History.Undo"));

            CollectionAssert.AreEqual(OneTwoThree, Titles(window), "the card is back in the middle");
            Assert.AreEqual(ItemStatus.Open, items.FindById(middleId)!.Status);
            Assert.IsNull(items.FindById(middleId)!.ArchivedDate);
        });
    }

    private static string[] Titles(MainWindow window) =>
        [.. BacklogCardViewTests.Cards(window).Select(card => ((BacklogCardViewModel)card.DataContext).Title)];

    // The real composition over a fresh store; the titles are created through the service so the first title is first.
    private static void Run(string[] titles, Action<MainWindow, LiteDB.LiteDatabase> body)
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            WpfTestHost.Run(() =>
            {
                using var provider = CompositionRoot.Build(startup);
                var service = provider.GetRequiredService<BacklogService>();
                foreach (var title in Enumerable.Reverse(titles))
                {
                    service.Create(title, "");
                }

                var window = provider.GetRequiredService<MainWindow>();
                window.Show();
                try
                {
                    WpfTestHost.DoEvents();
                    body(window, startup.Database!);
                }
                finally
                {
                    window.Close();
                }
            });
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }
}
