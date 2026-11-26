using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
using Todo2026.Core.Domain;
using Todo2026.Core.Links;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// One click on a LINK caption opens it (EditItem.OpenLink, Open LINK; ITEM-18, INTEG-01, D-04, D-05). Opening is a page command
// that is never a history step and touches no draft field, in both page modes; it is off behind an open dialog. The launcher is
// the fixture's fake: nothing is ever launched.
[TestClass]
public sealed class ItemPageOpenLinkTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);

    private static (BacklogFixture Fixture, ItemPageViewModel Page, Guid Id) OpenWithLinks(params (string Caption, string Target)[] links)
    {
        var fixture = BacklogFixture.Create(Today);
        var item = Item.Create("Pay rent", "", Today.AddDays(-1));
        item.Links = [.. links.Select(l => new Link { Caption = l.Caption, Target = l.Target })];
        var id = fixture.Seed(item)[0].Id;
        return (fixture, fixture.NewItemPage(id), id);
    }

    // ITEM-18 tracer (view model): the row's target goes to the opener, the web address is handed to the shell, and the draft,
    // its changed mark and the page history are exactly as before.
    [TestMethod, TestCategory("Unit")]
    public async Task OpeningAWebLink_StartsItsTarget_AndLeavesTheDraftAndHistoryAlone()
    {
        var (fixture, page, _) = OpenWithLinks(("Example", "https://example.com"));
        using var f = fixture;
        using var p = page;
        var before = page.Draft;

        Assert.IsTrue(page.OpenLinkCommand.CanExecute(page.LinkRows[0].Target));
        await page.OpenLinkCommand.ExecuteAsync(page.LinkRows[0].Target);

        Assert.AreEqual("https://example.com", string.Join("|", fixture.Launcher.Started));
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
        Assert.AreEqual(before, page.Draft);
        Assert.IsFalse(page.HasChanges);
        Assert.AreEqual(0, page.PageUndoCount, "opening is never a history step");
    }

    // D-04: with unsaved changes the draft and the steps stay as they are, whatever the outcome.
    [TestMethod, TestCategory("Unit")]
    [DataRow("https://example.com")]
    [DataRow("javascript:alert(1)")]
    public async Task OpeningWithUnsavedChanges_KeepsTheDraftTheMarkAndTheSteps(string target)
    {
        var (fixture, page, _) = OpenWithLinks(("Example", target));
        using var f = fixture;
        using var p = page;
        page.AddLinkCommand.Execute(null);
        var dialog = (Todo2026.App.ViewModels.Dialogs.LinkDialogViewModel)fixture.Dialogs.Current!;
        dialog.Caption = "Docs";
        dialog.Target = @"C:\docs";
        dialog.ConfirmCommand.Execute(null);
        var before = page.Draft;
        var steps = page.PageUndoCount;

        await page.OpenLinkCommand.ExecuteAsync(page.LinkRows[0].Target);

        Assert.AreEqual(before, page.Draft);
        Assert.IsTrue(page.HasChanges);
        Assert.AreEqual(steps, page.PageUndoCount);
    }

    // D-01: a stored target with a refused scheme is never launched; the USER sees the three-part notice.
    [TestMethod, TestCategory("Unit")]
    public async Task ARefusedStoredTarget_ShowsTheNotice_AndLaunchesNothing()
    {
        var (fixture, page, _) = OpenWithLinks(("Looks like a bank", "javascript:alert(1)"));
        using var f = fixture;
        using var p = page;

        await page.OpenLinkCommand.ExecuteAsync(page.LinkRows[0].Target);

        Assert.AreEqual(0, fixture.Launcher.Started.Count);
        Assert.AreEqual(1, fixture.Notifications.Items.Count);
        Assert.AreEqual("The link could not be opened", fixture.Notifications.Items[0].Title);
        Assert.AreEqual(TargetClassifier.SchemeNotAllowed + " Your data is unchanged.", fixture.Notifications.Items[0].Detail);
        Assert.IsFalse(page.HasChanges);
    }

    // D-04, D-05: opening stays available on a page opened for viewing.
    [TestMethod, TestCategory("Unit")]
    public async Task AReadOnlyPage_CanStillOpenALink()
    {
        var (fixture, editable, id) = OpenWithLinks(("Example", "https://example.com"));
        using var f = fixture;
        editable.Dispose();
        using var page = new ItemPageViewModel(
            fixture.Items.FindById(id)!, fixture.EditService, fixture.Dialogs, fixture.Notifications, fixture.Navigator,
            fixture.TagService, fixture.Opener, fixture.FileStore)
        {
            IsReadOnly = true,
        };

        Assert.IsTrue(page.OpenLinkCommand.CanExecute("https://example.com"));
        await page.OpenLinkCommand.ExecuteAsync("https://example.com");

        Assert.AreEqual("https://example.com", string.Join("|", fixture.Launcher.Started));
    }

    // ITEM-18 concurrency edge: opening cannot run behind an open dialog, and is available again once it closes.
    [TestMethod, TestCategory("Unit")]
    public void WhileADialogIsOpen_OpeningIsUnavailable()
    {
        var (fixture, page, _) = OpenWithLinks(("Example", "https://example.com"));
        using var f = fixture;
        using var p = page;
        var changes = 0;
        page.OpenLinkCommand.CanExecuteChanged += (_, _) => changes++;

        page.AddLinkCommand.Execute(null);
        Assert.IsFalse(page.OpenLinkCommand.CanExecute("https://example.com"));
        Assert.IsTrue(changes > 0, "the command is told when the dialog opens");

        ((Todo2026.App.ViewModels.Dialogs.LinkDialogViewModel)fixture.Dialogs.Current!).CancelCommand.Execute(null);
        Assert.IsTrue(page.OpenLinkCommand.CanExecute("https://example.com"));
        Assert.AreEqual(0, fixture.Launcher.Started.Count);
    }

    // Open LINK 3d tracer (page): a click on a LINK to an existing setup.EXE asks "Open this file?" through the page's dialog
    // host; Cancel starts nothing, leaves the draft alone and makes opening available again.
    [TestMethod, TestCategory("Unit")]
    public async Task OpeningALinkToAProgram_AsksFirst_AndCancelStartsNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var setup = CreateFile(fixture, "tools", "setup.EXE");
        using var page = PageWithLinks(fixture, ("Installer", setup));
        Assert.AreEqual(setup, page.LinkRows[0].Target);
        var shown = ConfirmationShown(fixture.Dialogs);
        var before = page.Draft;

        var opening = page.OpenLinkCommand.ExecuteAsync(page.LinkRows[0].Target);
        var dialog = await shown.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.AreEqual("Open this file?", dialog.Heading);
        StringAssert.Contains(dialog.Message, "setup.EXE");
        Assert.AreEqual("Open", dialog.ConfirmLabel);
        Assert.IsTrue(dialog.FocusCancelFirst);
        Assert.IsFalse(page.OpenLinkCommand.CanExecute(setup), "no second open behind the confirmation");

        fixture.AnswerConfirmation(false);
        await opening.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.AreEqual(0, fixture.Launcher.Started.Count, "Cancel starts nothing");
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
        Assert.AreEqual(before, page.Draft);
        Assert.IsFalse(page.HasChanges);
        Assert.AreEqual(0, page.PageUndoCount);
        Assert.IsTrue(page.OpenLinkCommand.CanExecute(setup));
    }

    // D-04, Open LINK Additional Information: whatever the outcome (Launched, Refused, Missing, NoApplication, Cancelled, Failed),
    // the page's draft, its changed mark and its steps are exactly as before; opening is never a history step.
    [TestMethod, TestCategory("Unit")]
    [DataRow("Launched")]
    [DataRow("Refused")]
    [DataRow("Missing")]
    [DataRow("NoApplication")]
    [DataRow("Cancelled")]
    [DataRow("Failed")]
    public async Task EveryOpenOutcome_LeavesTheDraftTheMarkAndTheStepsAlone(string outcome)
    {
        using var fixture = BacklogFixture.Create(Today);
        var target = outcome switch
        {
            "Launched" or "Failed" => "https://example.com",
            "Refused" => "javascript:alert(1)",
            "Missing" => Path.Combine(fixture.DataPath, "gone", "a.txt"),
            "NoApplication" => "mailto:a@b.c",
            _ => CreateFile(fixture, "tools", "setup.EXE"),
        };
        if (outcome == "NoApplication")
        {
            fixture.Associations.Missing.Add("mailto");
        }

        if (outcome == "Failed")
        {
            fixture.Launcher.ThrowOnStart = new InvalidOperationException("The shell refused.");
        }

        using var page = PageWithLinks(fixture, ("Target", target));
        page.AddLinkCommand.Execute(null);
        var link = (LinkDialogViewModel)fixture.Dialogs.Current!;
        link.Caption = "Docs";
        link.Target = @"C:\docs";
        link.ConfirmCommand.Execute(null);
        var before = page.Draft;
        var steps = page.PageUndoCount;
        Assert.IsTrue(page.HasChanges, "the draft has an unsaved change");
        var shown = ConfirmationShown(fixture.Dialogs);

        var opening = page.OpenLinkCommand.ExecuteAsync(page.LinkRows[0].Target);
        if (outcome == "Cancelled")
        {
            await shown.WaitAsync(TimeSpan.FromSeconds(10));
            fixture.AnswerConfirmation(false);
        }

        await opening.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.AreEqual(outcome == "Launched" ? 1 : 0, fixture.Launcher.Started.Count, "only Launched starts something");
        Assert.AreEqual(outcome is "Launched" or "Cancelled" ? 0 : 1, fixture.Notifications.Items.Count, "the failures show the notice");
        Assert.IsNull(fixture.Dialogs.Current, "no dialog stays open");
        Assert.AreEqual(before, page.Draft);
        Assert.IsTrue(page.HasChanges);
        Assert.AreEqual(steps, page.PageUndoCount, "opening is never a history step");
    }

    // A page over a fresh ITEM of the given fixture with the given LINKs.
    private static ItemPageViewModel PageWithLinks(BacklogFixture fixture, params (string Caption, string Target)[] links)
    {
        var item = Item.Create("Pay rent", "", Today.AddDays(-1));
        item.Links = [.. links.Select(l => new Link { Caption = l.Caption, Target = l.Target })];
        return fixture.NewItemPage(fixture.Seed(item)[0].Id);
    }

    // Creates a file (and its folders) under the fixture's Data Path and returns its full path.
    private static string CreateFile(BacklogFixture fixture, params string[] parts)
    {
        var path = Path.Combine([fixture.DataPath, .. parts]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "x");
        return path;
    }

    // Completes with the first confirmation the host shows; the test answers it after ShowAsync has returned.
    private static Task<ConfirmationDialogViewModel> ConfirmationShown(DialogHost dialogs)
    {
        var shown = new TaskCompletionSource<ConfirmationDialogViewModel>(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(DialogHost.Current) && dialogs.Current is ConfirmationDialogViewModel dialog)
            {
                dialogs.PropertyChanged -= OnChanged;
                shown.TrySetResult(dialog);
            }
        }

        dialogs.PropertyChanged += OnChanged;
        return shown.Task;
    }

    // ITEM-18 tracer (real view): the caption of a row is an accent-coloured underlined button named "Open LINK '<caption>'"
    // whose tooltip is the target; invoking it hands that target to the (fake) shell.
    [TestMethod, TestCategory("Wpf")]
    public void ClickingTheCaption_OpensTheTargetOfItsRow()
    {
        var (fixture, page, _) = OpenWithLinks(("Docs", @"C:\docs\a.txt"), ("Example", "https://example.com"));
        using var f = fixture;
        using var p = page;

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var links = WpfTestHost.Find<LinksView>(view, "ItemPage.Links");
                var buttons = DescendantsWithId<Button>(links, "ItemPage.Link.Open");
                Assert.AreEqual(2, buttons.Count, "one caption button per row");

                var second = buttons[1];
                Assert.AreEqual("Open LINK 'Example'", AutomationProperties.GetName(second));
                Assert.AreEqual("https://example.com", second.ToolTip);
                Assert.AreSame(page.OpenLinkCommand, second.Command);
                Assert.AreEqual("https://example.com", second.CommandParameter);
                Assert.IsTrue(second.IsTabStop && second.Focusable, "the caption is a Tab stop: Space and Enter open it");

                var caption = DescendantsWithId<TextBlock>(second, "ItemPage.Link.Caption").Single();
                Assert.AreEqual("Example", caption.Text);
                Assert.IsTrue(
                    caption.TextDecorations.Count == 1 && caption.TextDecorations[0].Location == TextDecorationLocation.Underline,
                    "the caption text is underlined");
                Assert.AreEqual(((SolidColorBrush)view.FindResource("Brush.Accent")).Color, ((SolidColorBrush)caption.Foreground).Color);

                WpfTestHost.Click(second);
                var clock = Stopwatch.StartNew();
                while (fixture.Launcher.Started.Count == 0 && clock.Elapsed < TimeSpan.FromSeconds(5))
                {
                    WpfTestHost.DoEvents();
                }

                Assert.AreEqual("https://example.com", string.Join("|", fixture.Launcher.Started));
                Assert.IsFalse(page.HasChanges);
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static List<T> DescendantsWithId<T>(DependencyObject root, string automationId) where T : DependencyObject
    {
        var found = new List<T>();
        void Walk(DependencyObject node)
        {
            if (node is T match && AutomationProperties.GetAutomationId(node) == automationId)
            {
                found.Add(match);
            }

            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
            {
                Walk(VisualTreeHelper.GetChild(node, i));
            }
        }

        if (root is UIElement element)
        {
            element.UpdateLayout();
        }

        Walk(root);
        return found;
    }
}
