using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.App.Views.Reorder;
using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Dragging the TAG badges of the ITEM PAGE tag bar (ITEM-05, Order TAGs). A real mouse capture cannot be produced in the test
// host, so the tests raise the mouse events themselves with a scripted pointer, like CardReorderControllerTests; the real mouse
// drag belongs to the plan 04-11 smoke scenario and the human check.
[TestClass]
public sealed class TagReorderControllerTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] HomeWorkUrgent = ["home", "work", "urgent"];
    private static readonly string[] UrgentHomeWork = ["urgent", "home", "work"];
    private static readonly string[] HomeUrgent = ["home", "urgent"];
    private static readonly string[] WorkUrgentHome = ["work", "urgent", "home"];
    private static readonly (string, int)[] UrgentToFirst = [("urgent", 0)];

    // Runs the body over a real laid-out ITEM PAGE whose draft holds the three TAGs, with a controller on its tag bar that reads
    // the scripted pointer.
    private static void WithThreeTags(Action<Rig> body)
    {
        using var fixture = BacklogFixture.Create(Today, new Random(7));
        fixture.SeedTag("home", "#FBF0B2");
        fixture.SeedTag("work", "#E3EBFB");
        fixture.SeedTag("urgent", "#C5EBE6");
        var item = Item.Create("Pay rent", "", Today);
        item.Tags = [.. HomeWorkUrgent];
        fixture.Seed(item);
        using var page = fixture.NewItemPage(item.Id);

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

    private static string[] Names(ItemPageViewModel page) => [.. page.Draft.Tags.Names];

    // ITEM-05 tracer: pressing the body of "urgent" and dragging it before "home" reorders the draft as one "Move tag" step, Save
    // stores the order and the BACKLOG card shows it.
    [TestMethod, TestCategory("Wpf")]
    public void Tracer_DraggingUrgentToTheFirstSlot_ReordersTheDraft_SaveStoresIt_AndTheCardShowsIt()
    {
        WithThreeTags(rig =>
        {
            rig.Press(2);
            rig.MoveTo(rig.Rect(0).Left + 2, rig.Rect(0).Top + 3);
            Assert.IsTrue(rig.Controller.IsDragging);
            rig.Release();

            CollectionAssert.AreEqual(UrgentHomeWork, Names(rig.Page));
            CollectionAssert.AreEqual(UrgentToFirst, rig.Moves);
            Assert.AreEqual("Undo: Move tag 'urgent'", rig.Page.History.UndoToolTip);
            Assert.AreEqual(1, rig.Page.PageUndoCount);

            Assert.IsTrue(rig.Page.TrySave());
            CollectionAssert.AreEqual(UrgentHomeWork, rig.Fixture.Items.FindById(rig.ItemId)!.Tags);
            var card = rig.Fixture.NewPage().Items.Single();
            CollectionAssert.AreEqual(UrgentHomeWork, card.Badges.Select(badge => badge.Name).ToArray());
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void DraggingAcrossTheBadgesToTheEnd_PutsTheTagLast()
    {
        WithThreeTags(rig =>
        {
            rig.Press(0);
            rig.MoveTo(rig.Rect(2).Right + 30, rig.Rect(2).Top + 3);
            rig.Release();

            CollectionAssert.AreEqual(WorkUrgentHome, Names(rig.Page));
            Assert.AreEqual("Undo: Move tag 'home'", rig.Page.History.UndoToolTip);
        });
    }

    // D-13 feedback: the source is dimmed, a ghost follows, an accent line marks the slot, the cursor is the move cursor; one
    // EndDrag takes all of it away.
    [TestMethod, TestCategory("Wpf")]
    public void DuringADrag_SourceIsDimmed_GhostAndLineShown_CursorIsMove_AndAfterTheDropAllIsGone()
    {
        WithThreeTags(rig =>
        {
            var dragged = (double)rig.Bar.FindResource("Opacity.Dragged");

            rig.Press(2);
            rig.MoveTo(rig.Rect(0).Left + 2, rig.Rect(0).Top + 3);

            Assert.IsTrue(rig.Controller.IsDragging);
            Assert.AreEqual(dragged, rig.Container(2).Opacity, "the source badge is dimmed");
            Assert.AreEqual(1.0, rig.Container(0).Opacity, "the others are not");
            Assert.AreEqual(1, rig.Adorners().OfType<TagDragAdorner>().Count(), "one ghost and line adorner");
            Assert.AreEqual(Cursors.SizeAll, Mouse.OverrideCursor);

            rig.Release();

            Assert.IsFalse(rig.Controller.IsDragging);
            Assert.AreEqual(1.0, rig.Container(2).Opacity);
            Assert.AreEqual(0, rig.Adorners().OfType<TagDragAdorner>().Count());
            Assert.IsNull(Mouse.OverrideCursor);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void APressWithoutMovingFarEnough_IsNoDrag_AndAReleaseThereChangesNothing()
    {
        WithThreeTags(rig =>
        {
            rig.Press(1);
            rig.MoveTo(rig.Center(1).X + 1, rig.Center(1).Y);

            Assert.IsFalse(rig.Controller.IsDragging, "a click-sized movement does not start a drag");
            rig.Release();

            Assert.AreEqual(0, rig.Moves.Count);
            Assert.AreEqual(0, rig.Page.PageUndoCount);
        });
    }

    // ----- Every way a drag can end (Order TAGs 1a, 1b; ui-ux-specs 1.10) -----

    // Raises PreviewKeyDown only on the window and tells whether something handled it.
    private static bool EscapeHandled(Window window)
    {
        var source = PresentationSource.FromVisual(window) ?? throw new InvalidOperationException("Not connected to a source.");
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Escape) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
        window.RaiseEvent(args);
        return args.Handled;
    }

    private static void AssertNothingLeft(Rig rig)
    {
        Assert.IsFalse(rig.Controller.IsDragging, "the drag has ended");
        for (var i = 0; i < 3; i++)
        {
            Assert.AreEqual(1.0, rig.Container(i).Opacity, "no badge is left dimmed");
        }

        Assert.AreEqual(0, rig.Adorners().OfType<TagDragAdorner>().Count(), "no ghost or line is left");
        Assert.IsNull(Mouse.OverrideCursor, "the cursor is back");
        Assert.AreEqual(0, rig.Moves.Count, "nothing was moved");
        Assert.AreEqual(0, rig.Page.PageUndoCount, "no page step was recorded");
        CollectionAssert.AreEqual(HomeWorkUrgent, Names(rig.Page));
    }

    private static void StartDraggingUrgent(Rig rig)
    {
        rig.Press(2);
        rig.MoveTo(rig.Rect(0).Left + 2, rig.Rect(0).Top + 3);
        Assert.IsTrue(rig.Controller.IsDragging, "precondition: the drag is running");
    }

    [TestMethod, TestCategory("Wpf")]
    public void Esc_DuringADrag_CancelsIt_IsConsumed_AndChangesNothing()
    {
        WithThreeTags(rig =>
        {
            StartDraggingUrgent(rig);

            Assert.IsTrue(EscapeHandled(rig.Window), "the first Esc is consumed by the drag, so the ITEM PAGE does not close");
            AssertNothingLeft(rig);

            rig.Release();
            AssertNothingLeft(rig);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Esc_WithoutADrag_IsNotHandledByTheController()
    {
        WithThreeTags(rig =>
        {
            Assert.IsFalse(EscapeHandled(rig.Window), "Esc keeps its other meanings when nothing is dragged");

            rig.Press(2);
            Assert.IsFalse(EscapeHandled(rig.Window), "a press that has not become a drag does not take Esc either");
            rig.Release();
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ReleaseOutsideTheTagBar_ChangesNothing_AndTheLineIsHiddenWhileOutside()
    {
        WithThreeTags(rig =>
        {
            StartDraggingUrgent(rig);

            rig.MoveTo(rig.Bar.ActualWidth + 80, rig.Rect(0).Top + 3);
            Assert.IsTrue(rig.Adorners().OfType<TagDragAdorner>().Single().Line.IsEmpty, "no slot is offered outside the bar");
            rig.Release();

            AssertNothingLeft(rig);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ReleaseOnTheSourceSlot_ChangesNothing_AndSaveStaysDisabled()
    {
        WithThreeTags(rig =>
        {
            rig.Press(1);
            rig.MoveTo(rig.Rect(1).Left + 20, rig.Rect(1).Top + 3);
            Assert.IsTrue(rig.Controller.IsDragging);
            rig.MoveTo(rig.Rect(2).Left + 2, rig.Rect(2).Top + 3);
            rig.Release();

            AssertNothingLeft(rig);
            Assert.IsFalse(rig.Page.HasChanges);
            Assert.IsFalse(rig.Page.SaveCommand.CanExecute(null));
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ADialogOpeningDuringADrag_EndsItWithNoChange()
    {
        WithThreeTags(rig =>
        {
            StartDraggingUrgent(rig);

            rig.Page.EditReminderCommand.Execute(null);
            WpfTestHost.DoEvents();
            Assert.IsTrue(rig.Fixture.Dialogs.IsOpen, "precondition: a dialog is open");

            AssertNothingLeft(rig);
            rig.Release();
            AssertNothingLeft(rig);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ALostMouseCapture_EndsTheDrag_WithNoChange()
    {
        WithThreeTags(rig =>
        {
            StartDraggingUrgent(rig);

            rig.Bar.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, Environment.TickCount)
            {
                RoutedEvent = Mouse.LostMouseCaptureEvent,
                Source = rig.Bar,
            });
            WpfTestHost.DoEvents();

            AssertNothingLeft(rig);
        });
    }

    // A page Undo that leaves the badges as they are still replaces the draft under the drag: the drag ends.
    [TestMethod, TestCategory("Wpf")]
    public void APageUndoDuringADrag_EndsTheDrag_EvenWhenTheBadgesDoNotChange()
    {
        WithThreeTags(rig =>
        {
            rig.Page.SetPriorityCommand.Execute(Priority.Highest);
            Assert.AreEqual(1, rig.Page.PageUndoCount);
            StartDraggingUrgent(rig);

            rig.Page.History.UndoCommand.Execute(null);
            WpfTestHost.DoEvents();

            Assert.IsFalse(rig.Controller.IsDragging, "the drag has ended");
            Assert.AreEqual(1.0, rig.Container(2).Opacity);
            Assert.AreEqual(0, rig.Adorners().OfType<TagDragAdorner>().Count());
            Assert.IsNull(Mouse.OverrideCursor);
            rig.Release();
            Assert.AreEqual(0, rig.Moves.Count);
            CollectionAssert.AreEqual(HomeWorkUrgent, Names(rig.Page));
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ABadgeRemovedDuringADrag_EndsTheDrag_WithNoMove()
    {
        WithThreeTags(rig =>
        {
            StartDraggingUrgent(rig);

            rig.Page.RemoveTagCommand.Execute("work");
            WpfTestHost.DoEvents();

            Assert.IsFalse(rig.Controller.IsDragging);
            Assert.AreEqual(0, rig.Adorners().OfType<TagDragAdorner>().Count());
            Assert.IsNull(Mouse.OverrideCursor);
            rig.Release();
            Assert.AreEqual(0, rig.Moves.Count);
            CollectionAssert.AreEqual(HomeUrgent, Names(rig.Page));
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TheBarUnloading_DuringADrag_CleansUp()
    {
        WithThreeTags(rig =>
        {
            var layer = AdornerLayer.GetAdornerLayer(rig.Bar)!;
            StartDraggingUrgent(rig);

            rig.Window.Content = null;
            WpfTestHost.DoEvents();

            Assert.IsFalse(rig.Controller.IsDragging, "the page unloading ends the drag");
            Assert.IsNull(Mouse.OverrideCursor);
            Assert.AreEqual(0, layer.GetAdorners(rig.Bar)?.OfType<TagDragAdorner>().Count() ?? 0);
            Assert.AreEqual(0, rig.Moves.Count);
        });
    }

    // Remove TAG from ITEM: the "x" is a button inside the badge; a press on it never starts a drag, and its click still removes.
    [TestMethod, TestCategory("Wpf")]
    public void APressOnTheRemoveButton_NeverStartsADrag_AndItsClickStillRemovesTheTag()
    {
        WithThreeTags(rig =>
        {
            var remove = rig.Inside<Button>(1);
            var at = remove.TranslatePoint(new Point(remove.ActualWidth / 2, remove.ActualHeight / 2), rig.Bar);

            rig.PressOn(remove, at);
            rig.MoveTo(at.X + 60, at.Y);
            Assert.IsFalse(rig.Controller.IsDragging, "the x starts no drag");
            rig.Release();

            Assert.AreEqual(0, rig.Moves.Count);
            WpfTestHost.Click(remove);
            CollectionAssert.AreEqual(HomeUrgent, Names(rig.Page));
        });
    }

    // Test support: the scripted pointer and the raising of the mouse events a real drag produces.
    private sealed class Rig
    {
        private Rig(ItemPageView view, Window window, ItemPageViewModel page, BacklogFixture fixture, Guid itemId)
        {
            View = view;
            Window = window;
            Page = page;
            Fixture = fixture;
            ItemId = itemId;
            Bar = WpfTestHost.Find<TagBarView>(view, "ItemPage.TagBar");
            Badges = WpfTestHost.Find<ItemsControl>(view, "ItemPage.Tags");
        }

        public ItemPageView View { get; }

        public Window Window { get; }

        public ItemPageViewModel Page { get; }

        public BacklogFixture Fixture { get; }

        public Guid ItemId { get; }

        public TagBarView Bar { get; }

        public ItemsControl Badges { get; }

        public TagReorderController Controller { get; private set; } = null!;

        // The pointer in the tag bar's coordinates.
        public Point Pointer { get; set; }

        public List<(string Name, int Target)> Moves { get; } = [];

        public static Rig Create(ItemPageView view, Window window, ItemPageViewModel page, BacklogFixture fixture, Guid itemId)
        {
            var rig = new Rig(view, window, page, fixture, itemId);
            rig.Bar.Reorder?.Detach();
            rig.Controller = new TagReorderController(
                rig.Bar,
                rig.Badges,
                (name, target) =>
                {
                    rig.Moves.Add((name, target));
                    page.MoveTag(name, target);
                },
                () => rig.Pointer,
                page);
            return rig;
        }

        public FrameworkElement Container(int index) =>
            (FrameworkElement)Badges.ItemContainerGenerator.ContainerFromIndex(index);

        public Rect Rect(int index)
        {
            var container = Container(index);
            return new Rect(container.TranslatePoint(new Point(0, 0), Bar), new Size(container.ActualWidth, container.ActualHeight));
        }

        public Point Center(int index)
        {
            var rect = Rect(index);
            return new Point(rect.Left + (rect.Width / 2), rect.Top + (rect.Height / 2));
        }

        public Adorner[] Adorners() => AdornerLayer.GetAdornerLayer(Bar)?.GetAdorners(Bar) ?? [];

        // The first element of the badge that is a T (the name, or the "x" button).
        public T Inside<T>(int index) where T : DependencyObject =>
            Descendants(Container(index)).OfType<T>().First();

        private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                yield return child;
                foreach (var nested in Descendants(child))
                {
                    yield return nested;
                }
            }
        }

        // The left button goes down on the body (the name) of badge `index`. The general tunnelling event is raised, as the mouse
        // does: it is what makes WPF raise the direct PreviewMouseLeftButtonDown on every element of the route.
        public void Press(int index) => PressOn(Inside<TextBlock>(index), Center(index));

        public void PressOn(UIElement source, Point at)
        {
            Pointer = at;
            source.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
            {
                RoutedEvent = Mouse.PreviewMouseDownEvent,
                Source = source,
            });
            WpfTestHost.DoEvents();
        }

        public void MoveTo(double x, double y)
        {
            Pointer = new Point(x, y);
            Bar.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, Environment.TickCount)
            {
                RoutedEvent = Mouse.MouseMoveEvent,
                Source = Bar,
            });
            WpfTestHost.DoEvents();
        }

        public void Release()
        {
            Bar.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
            {
                RoutedEvent = Mouse.MouseUpEvent,
                Source = Bar,
            });
            WpfTestHost.DoEvents();
        }
    }
}
