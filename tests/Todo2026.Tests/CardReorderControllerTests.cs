using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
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
    private static readonly bool[] BothWays = [false, true];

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

    // D-13: while dragging, the source card is dimmed, a translucent copy follows the pointer and the cursor is the move cursor.
    [TestMethod, TestCategory("Wpf")]
    public void DuringADrag_SourceIsDimmed_AdornerShown_CursorIsMove()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one", "two", "three");
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var rig = Rig.Create(view, page);
                var dragged = (double)view.FindResource("Opacity.Dragged");

                rig.Start(1);
                rig.PointerBelowTheMidpointOf(2);
                rig.Delta();

                Assert.IsTrue(rig.Controller.IsDragging);
                Assert.AreEqual(dragged, rig.Container(1).Opacity, "the source card is dimmed");
                Assert.AreEqual(1.0, rig.Container(0).Opacity, "the other cards are not");
                Assert.AreEqual(1, rig.Adorners().OfType<DragAdorner>().Count(), "one adorner on the scroller's adorner layer");
                Assert.AreEqual(Cursors.SizeAll, Mouse.OverrideCursor, "the move cursor for the whole drag");

                rig.Complete(canceled: true);
            }
            finally
            {
                Mouse.OverrideCursor = null;
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void AfterCompletionOrCancel_EverythingIsRestored()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed(Enumerable.Range(1, 30).Select(i => "card " + i).ToArray());
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view, 1000, 500);
            try
            {
                var rig = Rig.Create(view, page);

                foreach (var canceled in BothWays)
                {
                    rig.Start(0);
                    rig.PointerBelowTheMidpointOf(1);
                    rig.Delta();
                    Assert.IsTrue(rig.Controller.IsDragging);
                    Assert.AreEqual(1, rig.Adorners().OfType<DragAdorner>().Count());

                    rig.Complete(canceled);

                    Assert.IsFalse(rig.Controller.IsDragging, "canceled=" + canceled);
                    foreach (var container in Enumerable.Range(0, 3).Select(rig.Container))
                    {
                        Assert.AreEqual(1.0, container.Opacity, "canceled=" + canceled);
                    }

                    Assert.AreEqual(0, rig.Adorners().OfType<DragAdorner>().Count(), "canceled=" + canceled);
                    Assert.IsNull(Mouse.OverrideCursor, "canceled=" + canceled);
                }

                // The auto-scroll timer is stopped: a pointer parked in the bottom band no longer scrolls the list.
                var offset = rig.Scroller.VerticalOffset;
                rig.Pointer = new Point(10, rig.Scroller.ViewportHeight - 5);
                Pump(150);
                Assert.AreEqual(offset, rig.Scroller.VerticalOffset, "nothing scrolls after the drag");
            }
            finally
            {
                Mouse.OverrideCursor = null;
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Esc_CancelsTheDrag_WithNoChangeAndNoStep()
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
                Assert.IsTrue(rig.Controller.IsDragging);

                WpfTestHost.PressKey(window, Key.Escape);

                Assert.IsFalse(rig.Controller.IsDragging, "Esc ends the drag");
                Assert.AreEqual(1.0, rig.Container(0).Opacity);
                Assert.AreEqual(0, rig.Adorners().OfType<DragAdorner>().Count());
                Assert.IsNull(Mouse.OverrideCursor);

                // A completion that still arrives for the cancelled drag is ignored.
                rig.Complete();

                Assert.AreEqual(0, rig.Moves.Count, "no move is reported");
                Assert.AreEqual(before, fixture.StoreSnapshot());
                Assert.AreEqual(0, fixture.History.UndoCount, "no history step");
            }
            finally
            {
                Mouse.OverrideCursor = null;
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Esc_WithoutADrag_IsNotHandledByTheController()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one", "two");
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var rig = Rig.Create(view, page);
                var handledByTheController = false;
                window.PreviewKeyDown += (_, e) => handledByTheController |= e.Handled;

                WpfTestHost.PressKey(window, Key.Escape);

                Assert.IsFalse(rig.Controller.IsDragging);
                Assert.IsFalse(handledByTheController, "Esc keeps its other meanings when nothing is dragged");
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void PointerNearTheBottom_ScrollsTheList()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed(Enumerable.Range(1, 30).Select(i => "card " + i).ToArray());
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view, 1000, 500);
            try
            {
                var rig = Rig.Create(view, page);
                Assert.AreEqual(0, rig.Scroller.VerticalOffset);
                Assert.IsTrue(rig.Scroller.ScrollableHeight > 0, "the 30 cards do not fit");

                rig.Start(0);
                rig.Pointer = new Point(10, rig.Scroller.ViewportHeight - 5);
                rig.Delta();
                Pump(200);

                Assert.IsTrue(rig.Scroller.VerticalOffset > 0, "the list scrolls down while the pointer is in the bottom band");

                var scrolled = rig.Scroller.VerticalOffset;
                rig.Pointer = new Point(10, 5);
                Pump(200);

                Assert.IsTrue(rig.Scroller.VerticalOffset < scrolled, "and back up in the top band");

                rig.Complete(canceled: true);
            }
            finally
            {
                Mouse.OverrideCursor = null;
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Unloaded_DuringADrag_CleansUp()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one", "two", "three");
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var rig = Rig.Create(view, page);
                var layer = System.Windows.Documents.AdornerLayer.GetAdornerLayer(rig.Scroller)!;
                rig.Start(0);
                rig.PointerBelowTheMidpointOf(2);
                rig.Delta();
                Assert.IsTrue(rig.Controller.IsDragging);
                Assert.AreEqual(Cursors.SizeAll, Mouse.OverrideCursor);

                window.Content = null;
                WpfTestHost.DoEvents();

                Assert.IsFalse(rig.Controller.IsDragging, "the page unloading ends the drag");
                Assert.IsNull(Mouse.OverrideCursor);
                Assert.AreEqual(1.0, rig.Container(0).Opacity);
                Assert.AreEqual(0, layer.GetAdorners(rig.Scroller)?.OfType<DragAdorner>().Count() ?? 0);
                Assert.AreEqual(0, rig.Moves.Count);
            }
            finally
            {
                Mouse.OverrideCursor = null;
                window.Close();
            }
        });
    }

    // Review WR-03: an Undo during a drag changes the list under it; the drag ends at once and nothing is moved, so a drop
    // can never be placed according to an earlier state of the list.
    [TestMethod, TestCategory("Wpf")]
    public void UndoDuringADrag_EndsTheDragWithoutMoving()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");
        fixture.Service.MoveItem(seeded[2].Id, 0);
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
                Assert.IsTrue(rig.Controller.IsDragging);

                Assert.IsTrue(fixture.History.Undo());

                AssertDragEnded(rig);
                rig.Complete();

                Assert.AreEqual(0, rig.Moves.Count, "no move is reported");
                CollectionAssert.AreEqual(
                    new[] { seeded[0].Id, seeded[1].Id, seeded[2].Id },
                    fixture.Backlog.GetCurrentOrdering().ToArray());
                Assert.AreEqual(1, fixture.History.RedoCount);
                Assert.AreEqual(0, fixture.History.UndoCount);
            }
            finally
            {
                Mouse.OverrideCursor = null;
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ListChangeDuringADrag_EndsTheDragWithoutMoving()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");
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

                var added = fixture.Service.Create("four", "");
                page.Refresh();

                AssertDragEnded(rig);
                rig.Complete();

                Assert.AreEqual(0, rig.Moves.Count, "no move is reported");
                CollectionAssert.AreEqual(
                    new[] { added.Id, seeded[0].Id, seeded[1].Id, seeded[2].Id },
                    fixture.Backlog.GetCurrentOrdering().ToArray());
                Assert.AreEqual(1, fixture.History.UndoCount, "only the creation is a step");
            }
            finally
            {
                Mouse.OverrideCursor = null;
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void AnUnchangedRefreshDuringADrag_KeepsTheDrag()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");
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

                page.Refresh();

                Assert.IsTrue(rig.Controller.IsDragging, "a refresh that changes no card does not end the drag");

                rig.Complete();

                CollectionAssert.AreEqual(
                    new[] { seeded[1].Id, seeded[2].Id, seeded[0].Id },
                    fixture.Backlog.GetCurrentOrdering().ToArray());
                Assert.AreEqual(1, fixture.History.UndoCount, "one step");
            }
            finally
            {
                Mouse.OverrideCursor = null;
                window.Close();
            }
        });
    }

    // Review WR-03: a drop that completes while a dialog is open writes nothing and adds no history step.
    [TestMethod, TestCategory("Wpf")]
    public void DropWhileADialogIsOpen_MovesNothing()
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

                _ = fixture.Dialogs.ShowAsync(new ArchiveDeleteDialogViewModel("Stand-in"));
                rig.Complete();

                Assert.AreEqual(before, fixture.StoreSnapshot(), "nothing was written behind the dialog");
                Assert.AreEqual(0, fixture.History.UndoCount, "no history step");
                Assert.AreEqual(0, fixture.Notifications.Items.Count, "no notice");

                fixture.Dialogs.Current!.CancelCommand.Execute(null);
            }
            finally
            {
                Mouse.OverrideCursor = null;
                window.Close();
            }
        });
    }

    // Review WR-04: whatever fails while a drag starts, builds its feedback or ticks, the single cleanup runs.
    [TestMethod, TestCategory("Wpf")]
    public void FailureWhileStartingADrag_LeavesNothingBehind()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one", "two", "three");
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var rig = Rig.Create(view, page);
                rig.FailFromRead = 1;

                Assert.ThrowsExactly<InvalidOperationException>(() => rig.Start(0));

                AssertDragEnded(rig);
                AssertNoTimerRuns(rig);
            }
            finally
            {
                Mouse.OverrideCursor = null;
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void FailureInTheFirstFeedback_EndsTheDrag()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one", "two", "three");
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var rig = Rig.Create(view, page);
                rig.FailFromRead = 2;

                Assert.ThrowsExactly<InvalidOperationException>(() => rig.Start(0));

                AssertDragEnded(rig);
                AssertNoTimerRuns(rig);
            }
            finally
            {
                Mouse.OverrideCursor = null;
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void FailureInATimerTick_EndsTheDragOnce()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one", "two", "three");
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var rig = Rig.Create(view, page);
                rig.Start(0);
                Assert.IsTrue(rig.Controller.IsDragging);

                rig.FailFromRead = rig.Reads + 1;

                // The tick's exception comes out of the dispatcher loop: the first one is expected.
                var first = PumpUntilFailure(2000);
                Assert.IsNotNull(first, "the failing tick surfaced");
                Assert.IsInstanceOfType<InvalidOperationException>(first);

                Assert.IsNull(PumpUntilFailure(200), "the failure surfaces only once");
                AssertDragEnded(rig);
            }
            finally
            {
                Mouse.OverrideCursor = null;
                window.Close();
            }
        });
    }

    // The auto-scroll timer is stopped: nothing runs, so the (still failing) scripted pointer is never read again and nothing is raised.
    private static void AssertNoTimerRuns(Rig rig)
    {
        var reads = rig.Reads;
        Assert.IsNull(PumpUntilFailure(100), "no timer raises anything");
        Assert.AreEqual(reads, rig.Reads, "no timer reads the pointer");
    }

    // Pumps the dispatcher for at most the given time; returns the first exception that comes out of it, or null.
    private static Exception? PumpUntilFailure(int milliseconds)
    {
        var until = DateTime.UtcNow.AddMilliseconds(milliseconds);
        while (DateTime.UtcNow < until)
        {
            try
            {
                WpfTestHost.DoEvents();
            }
            catch (Exception ex)
            {
                return ex;
            }

            Thread.Sleep(15);
        }

        return null;
    }

    // The drag is over and has left nothing behind: no dimming, no copy, no move cursor.
    private static void AssertDragEnded(Rig rig)
    {
        Assert.IsFalse(rig.Controller.IsDragging, "the drag has ended");
        for (var i = 0; i < rig.List.Items.Count; i++)
        {
            Assert.AreEqual(1.0, rig.Container(i).Opacity, $"container {i} is not dimmed");
        }

        Assert.AreEqual(0, rig.Adorners().OfType<DragAdorner>().Count(), "no copy on the adorner layer");
        Assert.IsNull(Mouse.OverrideCursor, "no move cursor");
    }

    // Lets the dispatcher run timers for about the given time.
    private static void Pump(int milliseconds)
    {
        var until = DateTime.UtcNow.AddMilliseconds(milliseconds);
        while (DateTime.UtcNow < until)
        {
            WpfTestHost.DoEvents();
            Thread.Sleep(15);
        }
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

        // The number of times the controller has read the pointer, and the read (counted from 1) from which the scripted
        // pointer throws; null, the default, never throws.
        public int Reads { get; private set; }

        public int? FailFromRead { get; set; }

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
                rig.ReadPointer);
            return rig;
        }

        private Point ReadPointer()
        {
            Reads++;
            if (FailFromRead is { } from && Reads >= from)
            {
                throw new InvalidOperationException("scripted pointer failure");
            }

            return Pointer;
        }

        public FrameworkElement Container(int index) =>
            (FrameworkElement)List.ItemContainerGenerator.ContainerFromIndex(index);

        public Adorner[] Adorners() =>
            AdornerLayer.GetAdornerLayer(Scroller)?.GetAdorners(Scroller) ?? [];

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
