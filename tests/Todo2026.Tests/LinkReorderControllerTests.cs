using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.App.Views.Reorder;
using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Dragging the LINK rows of the ITEM PAGE by their grips (ITEM-17, Order LINKS, D-07). A real mouse capture cannot be produced in
// the test host, so the tests raise the grip Thumb's DragStarted, DragDelta and DragCompleted themselves with a scripted pointer,
// like CardReorderControllerTests; the real mouse drag belongs to the Links smoke scenario (plan 05-14) and the human check.
[TestClass]
public sealed class LinkReorderControllerTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] Abc = ["A", "B", "C"];
    private static readonly string[] Cab = ["C", "A", "B"];
    private static readonly string[] Bca = ["B", "C", "A"];
    private static readonly (int, int)[] CToTheTop = [(2, 0)];

    // Runs the body over a real laid-out ITEM PAGE whose draft holds the LINKs A, B and C, with a controller on its Links list that
    // reads the scripted pointer.
    private static void WithThreeLinks(Action<Rig> body) => WithLinks(Abc, readOnly: false, body);

    private static void WithLinks(string[] captions, bool readOnly, Action<Rig> body)
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = Item.Create("Pay rent", "", Today);
        item.Links = [.. captions.Select(caption => new Link { Caption = caption, Target = $"https://{caption.ToLowerInvariant()}.example" })];
        fixture.Seed(item);
        using var page = readOnly
            ? new ItemPageViewModel(
                fixture.Items.FindById(item.Id)!, fixture.EditService, fixture.Dialogs, fixture.Notifications, fixture.Navigator,
                fixture.TagService, fixture.Opener)
            {
                IsReadOnly = true,
            }
            : fixture.NewItemPage(item.Id);

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                WpfTestHost.DoEvents();
                body(Rig.Create(view, window, page, fixture, item.Id));
            }
            finally
            {
                Mouse.OverrideCursor = null;
                window.Close();
            }
        });
    }

    private static string[] DraftCaptions(ItemPageViewModel page) => [.. page.Draft.Links.Items.Select(link => link.Caption)];

    private static string[] RowCaptions(ItemPageViewModel page) => [.. page.LinkRows.Select(row => row.Caption)];

    // ITEM-17 tracer: dragging the grip of C above A moves it to the top of the draft as one "Move LINK 'C'" step, the rows show
    // the new order, and Save keeps it for the next page over the ITEM.
    [TestMethod, TestCategory("Wpf")]
    public void Tracer_DraggingTheThirdLinkAboveTheFirst_MovesItToTheTop_AsOneStep_AndSaveKeepsTheOrder()
    {
        WithThreeLinks(rig =>
        {
            rig.Start(2);
            Assert.IsTrue(rig.Controller.IsDragging, "the grip starts a drag");
            rig.PointerAboveTheMidpointOf(0);
            rig.Delta();
            rig.Complete();

            CollectionAssert.AreEqual(Cab, DraftCaptions(rig.Page));
            CollectionAssert.AreEqual(Cab, RowCaptions(rig.Page), "the rows show the new order");
            CollectionAssert.AreEqual(CToTheTop, rig.Moves);
            Assert.AreEqual(1, rig.Page.PageUndoCount, "one page step");
            Assert.AreEqual("Undo: Move LINK 'C'", rig.Page.History.UndoToolTip);
            Assert.IsTrue(rig.Page.HasChanges);

            Assert.IsTrue(rig.Page.TrySave());
            CollectionAssert.AreEqual(Cab, rig.Fixture.Items.FindById(rig.ItemId)!.Links.Select(link => link.Caption).ToArray());
            using var reopened = rig.Fixture.NewItemPage(rig.ItemId);
            CollectionAssert.AreEqual(Cab, RowCaptions(reopened), "the stored order is kept");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void DraggingTheFirstLinkBelowTheLast_PutsItLast()
    {
        WithThreeLinks(rig =>
        {
            rig.Start(0);
            rig.PointerBelowTheMidpointOf(2);
            rig.Delta();
            rig.Complete();

            CollectionAssert.AreEqual(Bca, DraftCaptions(rig.Page));
            Assert.AreEqual("Undo: Move LINK 'A'", rig.Page.History.UndoToolTip);
        });
    }

    // D-08: the step name cuts a long caption like a TAG name (39 characters plus an ellipsis beyond 40).
    [TestMethod, TestCategory("Wpf")]
    public void TheStepName_CutsALongCaption()
    {
        var longCaption = new string('x', 45);
        WithLinks(["A", longCaption], readOnly: false, rig =>
        {
            rig.Start(1);
            rig.PointerAboveTheMidpointOf(0);
            rig.Delta();
            rig.Complete();

            Assert.AreEqual($"Undo: Move LINK '{new string('x', 39)}…'", rig.Page.History.UndoToolTip);
        });
    }

    // Test support: the scripted pointer and the Thumb events a real drag of a grip produces.
    private sealed class Rig
    {
        private Thumb? _thumb;

        private Rig(ItemPageView view, Window window, ItemPageViewModel page, BacklogFixture fixture, Guid itemId)
        {
            View = view;
            Window = window;
            Page = page;
            Fixture = fixture;
            ItemId = itemId;
            Links = WpfTestHost.Find<LinksView>(view, "ItemPage.Links");
            Scroller = WpfTestHost.Find<ScrollViewer>(Links, "ItemPage.LinkScroller");
            Rows = WpfTestHost.Find<ItemsControl>(Links, "ItemPage.LinkRows");
        }

        public ItemPageView View { get; }

        public Window Window { get; }

        public ItemPageViewModel Page { get; }

        public BacklogFixture Fixture { get; }

        public Guid ItemId { get; }

        public LinksView Links { get; }

        public ScrollViewer Scroller { get; }

        public ItemsControl Rows { get; }

        public LinkReorderController Controller { get; private set; } = null!;

        // The pointer in the scroller's coordinates.
        public Point Pointer { get; set; }

        public List<(int From, int Target)> Moves { get; } = [];

        // The view's own controller (created with the real mouse) is detached first, so only this one reacts.
        public static Rig Create(ItemPageView view, Window window, ItemPageViewModel page, BacklogFixture fixture, Guid itemId)
        {
            var rig = new Rig(view, window, page, fixture, itemId);
            rig.Links.Reorder?.Detach();
            rig.Controller = new LinkReorderController(
                rig.Scroller,
                rig.Rows,
                (from, target) =>
                {
                    rig.Moves.Add((from, target));
                    page.MoveLink(from, target);
                },
                () => rig.Pointer,
                page);
            return rig;
        }

        public FrameworkElement Container(int index) =>
            (FrameworkElement)Rows.ItemContainerGenerator.ContainerFromIndex(index);

        // The row view inside the container (the Grid of the template).
        public FrameworkElement Row(int index)
        {
            var container = Container(index);
            return VisualTreeHelper.GetChildrenCount(container) > 0 && VisualTreeHelper.GetChild(container, 0) is FrameworkElement row
                ? row
                : container;
        }

        public Thumb Grip(int index) => WpfTestHost.Find<Thumb>(Container(index), "ItemPage.Link.Grip");

        public Adorner[] Adorners() => AdornerLayer.GetAdornerLayer(Scroller)?.GetAdorners(Scroller) ?? [];

        public void Start(int index)
        {
            Pointer = new Point(10, Top(index) + 5);
            _thumb = Grip(index);
            _thumb.RaiseEvent(new DragStartedEventArgs(0, 0));
            WpfTestHost.DoEvents();
        }

        public void Delta()
        {
            _thumb!.RaiseEvent(new DragDeltaEventArgs(0, 1));
            WpfTestHost.DoEvents();
        }

        public void Complete(bool canceled = false)
        {
            _thumb!.RaiseEvent(new DragCompletedEventArgs(0, 0, canceled));
            WpfTestHost.DoEvents();
        }

        public void PointerBelowTheMidpointOf(int index) => Pointer = new Point(10, Top(index) + (Height(index) / 2) + 1);

        public void PointerAboveTheMidpointOf(int index) => Pointer = new Point(10, Top(index) + (Height(index) / 2) - 1);

        public double Top(int index) => Row(index).TranslatePoint(new Point(0, 0), Scroller).Y;

        public double Height(int index) => Row(index).ActualHeight;
    }
}
