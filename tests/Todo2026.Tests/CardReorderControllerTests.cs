using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.App.Views.Reorder;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The drag controller in a real visual tree. A real mouse capture cannot be produced in the test host, so the tests raise the
// Thumb's DragStarted, DragDelta and DragCompleted events themselves with a scripted pointer; the real mouse drag belongs to
// the plan 02-08 smoke scenario and the UAT.
[TestClass]
public sealed class CardReorderControllerTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);

    [TestMethod, TestCategory("Wpf")]
    public void DraggingTheFirstCardBelowTheThirdMidpoint_MovesItThere_AsOneStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three", "four", "five");
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var rig = Rig.Create(view, page);

                rig.Start(0);
                rig.PointerBelowTheMidpointOf(2);
                rig.Delta();
                rig.Complete();

                CollectionAssert.AreEqual(
                    new[] { seeded[1].Id, seeded[2].Id, seeded[0].Id, seeded[3].Id, seeded[4].Id },
                    fixture.Backlog.GetCurrentOrdering().ToArray());
                CollectionAssert.AreEqual(
                    new[] { seeded[1].Id, seeded[2].Id, seeded[0].Id, seeded[3].Id, seeded[4].Id },
                    page.Items.Select(card => card.Id).ToArray());
                Assert.AreEqual(1, fixture.History.UndoCount);
                Assert.AreEqual("Move 'one'", fixture.History.NextUndo!.Description);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void DraggingACardUp_MovesItAboveTheOthers_AndUndoPutsItBack()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");
        var page = fixture.NewPage();
        var before = fixture.StoreSnapshot();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var rig = Rig.Create(view, page);

                rig.Start(2);
                rig.PointerAboveTheMidpointOf(0);
                rig.Delta();
                rig.Complete();

                CollectionAssert.AreEqual(
                    new[] { seeded[2].Id, seeded[0].Id, seeded[1].Id },
                    fixture.Backlog.GetCurrentOrdering().ToArray());

                Assert.IsTrue(fixture.History.Undo());
                Assert.AreEqual(before, fixture.StoreSnapshot());
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void DropOnTheSameSlot_DoesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one", "two", "three");
        var page = fixture.NewPage();
        var before = fixture.StoreSnapshot();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var rig = Rig.Create(view, page);

                rig.Start(1);
                rig.PointerBelowTheMidpointOf(0);
                rig.Delta();
                rig.Complete();

                Assert.AreEqual(0, rig.Moves.Count, "no move is reported");
                Assert.AreEqual(before, fixture.StoreSnapshot());
                Assert.AreEqual(0, fixture.History.UndoCount);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void CancelledCompletion_DoesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one", "two", "three");
        var page = fixture.NewPage();
        var before = fixture.StoreSnapshot();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var rig = Rig.Create(view, page);

                rig.Start(0);
                rig.PointerBelowTheMidpointOf(2);
                rig.Delta();
                rig.Complete(canceled: true);

                Assert.AreEqual(0, rig.Moves.Count);
                Assert.AreEqual(before, fixture.StoreSnapshot());
                Assert.AreEqual(0, fixture.History.UndoCount);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // A controller over the page's own scroller and list with a scripted pointer. The view's own controller (created on
    // Loaded with the real mouse) is detached first so only this one reacts.
    private sealed class Rig
    {
        private readonly BacklogPageView _view;
        private Thumb? _thumb;

        private Rig(BacklogPageView view, ScrollViewer scroller, ItemsControl list)
        {
            _view = view;
            Scroller = scroller;
            List = list;
        }

        public ScrollViewer Scroller { get; }

        public ItemsControl List { get; }

        public Point Pointer { get; set; }

        public List<(Guid Id, int Target)> Moves { get; } = [];

        public CardReorderController Controller { get; private set; } = null!;

        public static Rig Create(BacklogPageView view, BacklogPageViewModel page)
        {
            view.Reorder?.Detach();
            var rig = new Rig(view, (ScrollViewer)view.FindName("Scroller"), (ItemsControl)view.FindName("CardList"));
            rig.Controller = new CardReorderController(
                rig.Scroller,
                rig.List,
                (id, target) =>
                {
                    rig.Moves.Add((id, target));
                    page.MoveItemCommand.Execute(new MoveRequest(id, target));
                },
                () => rig.Pointer);
            return rig;
        }

        public Thumb Grip(int index) =>
            WpfTestHost.Find<Thumb>(BacklogCardViewTests.Cards(_view)[index], "Card.Grip");

        public void Start(int index)
        {
            Pointer = new Point(10, Top(index) + 5);
            _thumb = Grip(index);
            _thumb.RaiseEvent(new DragStartedEventArgs(0, 0));
            WpfTestHost.DoEvents();
        }

        public void Delta() => _thumb!.RaiseEvent(new DragDeltaEventArgs(0, 1));

        public void Complete(bool canceled = false)
        {
            _thumb!.RaiseEvent(new DragCompletedEventArgs(0, 0, canceled));
            WpfTestHost.DoEvents();
        }

        public void PointerBelowTheMidpointOf(int index) => Pointer = new Point(10, Top(index) + (Height(index) / 2) + 1);

        public void PointerAboveTheMidpointOf(int index) => Pointer = new Point(10, Top(index) + (Height(index) / 2) - 1);

        private double Top(int index) =>
            BacklogCardViewTests.Cards(_view)[index].TranslatePoint(new Point(0, 0), Scroller).Y;

        private double Height(int index) => BacklogCardViewTests.Cards(_view)[index].ActualHeight;
    }
}
