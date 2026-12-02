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
    private static readonly string[] BacLinks = ["B", "A", "C"];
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
                fixture.TagService, fixture.Opener, fixture.FileStore)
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

    // ----- D-05: the grip -----

    [TestMethod, TestCategory("Wpf")]
    public void TheGrip_SitsLeftOfTheRow_HasTheCardGripLook_AndIsNeverATabStop()
    {
        WithThreeLinks(rig =>
        {
            var grip = rig.Grip(0);
            var icon = WpfTestHost.Find<System.Windows.Shapes.Path>(rig.Container(0), "ItemPage.Link.Icon");

            Assert.AreEqual("Drag to reorder", grip.ToolTip);
            Assert.IsFalse(grip.Focusable, "the grip is never a Tab stop");
            Assert.IsTrue(grip.IsEnabled);
            Assert.AreEqual(Cursors.SizeAll, grip.Cursor, "the card grip's move cursor");
            Assert.AreEqual((double)rig.Scroller.FindResource("Size.Icon"), grip.ActualWidth, "the card grip's width");
            Assert.IsTrue(
                grip.TranslatePoint(new Point(0, 0), rig.Row(0)).X < icon.TranslatePoint(new Point(0, 0), rig.Row(0)).X,
                "the grip is left of the kind icon");
        });
    }

    // D-05: a page opened for viewing can only open LINKs; the grip is disabled and no drag starts from it.
    [TestMethod, TestCategory("Wpf")]
    public void OnAReadOnlyPage_TheGripIsDisabled_AndNoDragStarts()
    {
        WithLinks(Abc, readOnly: true, rig =>
        {
            Assert.IsFalse(rig.Grip(2).IsEnabled, "the grip is disabled");

            rig.Start(2);
            Assert.IsFalse(rig.Controller.IsDragging, "no drag starts on a read-only page");
            rig.PointerAboveTheMidpointOf(0);
            rig.Delta();
            rig.Complete();

            AssertNothingLeft(rig);
        });
    }

    // ----- D-07 feedback (ui-ux-specs 1.10) -----

    [TestMethod, TestCategory("Wpf")]
    public void DuringADrag_SourceIsDimmed_GhostAndLineShown_CursorIsMove_AndAfterTheDropAllIsGone()
    {
        WithThreeLinks(rig =>
        {
            var dragged = (double)rig.Scroller.FindResource("Opacity.Dragged");

            rig.Start(2);
            rig.PointerAboveTheMidpointOf(0);
            rig.Delta();

            Assert.IsTrue(rig.Controller.IsDragging);
            Assert.AreEqual(dragged, rig.Container(2).Opacity, "the source row is dimmed");
            Assert.AreEqual(1.0, rig.Container(0).Opacity, "the others are not");
            var adorner = rig.Adorners().OfType<LinkDragAdorner>().Single();
            Assert.IsFalse(adorner.Line.IsEmpty, "the insertion line is shown");
            Assert.AreEqual((double)rig.Scroller.FindResource("Size.InsertionLine"), adorner.Line.Height, 0.001, "a 2 DIP line");
            Assert.IsTrue(adorner.Line.Bottom <= rig.Top(0) + 0.5, "the line is above the first row");
            Assert.AreEqual(Cursors.SizeAll, Mouse.OverrideCursor);

            rig.Complete();

            Assert.IsFalse(rig.Controller.IsDragging);
            for (var i = 0; i < 3; i++)
            {
                Assert.AreEqual(1.0, rig.Container(i).Opacity);
            }

            Assert.AreEqual(0, rig.Adorners().OfType<LinkDragAdorner>().Count());
            Assert.IsNull(Mouse.OverrideCursor);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void PointerNearTheEdges_ScrollsTheList_AndNothingScrollsAfterTheDrag()
    {
        WithLinks([.. Enumerable.Range(1, 20).Select(i => "Link " + i)], readOnly: false, rig =>
        {
            Assert.AreEqual(0, rig.Scroller.VerticalOffset);
            Assert.IsTrue(rig.Scroller.ScrollableHeight > 0, "the 20 rows do not fit in the reserved height");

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
            var offset = rig.Scroller.VerticalOffset;
            rig.Pointer = new Point(10, rig.Scroller.ViewportHeight - 5);
            Pump(150);
            Assert.AreEqual(offset, rig.Scroller.VerticalOffset, "the auto-scroll timer is stopped");
            Assert.AreEqual(0, rig.Page.PageUndoCount);
        });
    }

    // ----- Every way a drag can end (Order LINKS 1a, 1b; ui-ux-specs 1.10, 2.4 EditItem.MoveLink) -----

    // Raises PreviewKeyDown (Key.Escape) on the window and tells whether something handled it.
    private static bool EscapeHandled(Window window)
    {
        var source = PresentationSource.FromVisual(window) ?? throw new InvalidOperationException("Not connected to a source.");
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Escape) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
        window.RaiseEvent(args);
        WpfTestHost.DoEvents();
        return args.Handled;
    }

    // The drag is over and has left nothing behind: no dimming, no copy or line, no move cursor, no move, no step, the draft as it was.
    private static void AssertNothingLeft(Rig rig, string[]? captions = null, int steps = 0)
    {
        Assert.IsFalse(rig.Controller.IsDragging, "the drag has ended");
        for (var i = 0; i < rig.Rows.Items.Count; i++)
        {
            Assert.AreEqual(1.0, rig.Container(i).Opacity, $"row {i} is not left dimmed");
        }

        Assert.AreEqual(0, rig.Adorners().OfType<LinkDragAdorner>().Count(), "no ghost or line is left");
        Assert.IsNull(Mouse.OverrideCursor, "the cursor is back");
        Assert.AreEqual(0, rig.Moves.Count, "nothing was moved");
        Assert.AreEqual(steps, rig.Page.PageUndoCount, "no page step was recorded");
        CollectionAssert.AreEqual(captions ?? Abc, DraftCaptions(rig.Page));
    }

    private static void StartDraggingC(Rig rig)
    {
        rig.Start(2);
        rig.PointerAboveTheMidpointOf(0);
        rig.Delta();
        Assert.IsTrue(rig.Controller.IsDragging, "precondition: the drag is running");
    }

    // EditItem.MoveLink: Esc while dragging cancels and is consumed, so EditItem.Close never sees it (the page stays open, no
    // unsaved-changes dialog).
    [TestMethod, TestCategory("Wpf")]
    public void Esc_DuringADrag_CancelsIt_IsConsumed_AndChangesNothing()
    {
        WithThreeLinks(rig =>
        {
            StartDraggingC(rig);

            Assert.IsTrue(EscapeHandled(rig.Window), "the first Esc is consumed by the drag, so the ITEM PAGE does not close");
            AssertNothingLeft(rig);
            Assert.IsNull(rig.Fixture.Dialogs.Current, "no unsaved-changes dialog");
            Assert.IsFalse(rig.Page.HasChanges);

            // A completion that still arrives for the cancelled drag is ignored.
            rig.Complete();
            AssertNothingLeft(rig);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Esc_WithoutADrag_IsNotHandledByTheController()
    {
        WithThreeLinks(rig =>
        {
            Assert.IsFalse(EscapeHandled(rig.Window), "Esc keeps its other meanings when nothing is dragged");

            StartDraggingC(rig);
            rig.Complete(canceled: true);
            Assert.IsFalse(EscapeHandled(rig.Window), "nor after the drag has ended");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    [DataRow(true)]
    [DataRow(false)]
    public void ReleaseOutsideTheList_ChangesNothing_AndTheLineIsHiddenWhileOutside(bool below)
    {
        WithThreeLinks(rig =>
        {
            StartDraggingC(rig);

            rig.Pointer = new Point(10, below ? rig.Scroller.ActualHeight + 40 : -40);
            rig.Delta();
            Assert.IsTrue(rig.Adorners().OfType<LinkDragAdorner>().Single().Line.IsEmpty, "no slot is offered outside the list");
            rig.Complete();

            AssertNothingLeft(rig);
        });
    }

    // Order LINKS 1a: a drop on the LINK's own slot records no step and does not mark the draft.
    [TestMethod, TestCategory("Wpf")]
    public void DropOnTheOwnSlot_ChangesNothing_AndSaveStaysDisabled()
    {
        WithThreeLinks(rig =>
        {
            rig.Start(2);
            rig.PointerAboveTheMidpointOf(0);
            rig.Delta();
            rig.PointerBelowTheMidpointOf(1);
            rig.Delta();
            rig.Complete();

            AssertNothingLeft(rig);
            Assert.IsFalse(rig.Page.HasChanges);
            Assert.IsFalse(rig.Page.SaveCommand.CanExecute(null));
        });
    }

    // A lost mouse capture makes the Thumb complete the drag as cancelled: no change.
    [TestMethod, TestCategory("Wpf")]
    public void ACancelledCompletion_ChangesNothing()
    {
        WithThreeLinks(rig =>
        {
            StartDraggingC(rig);

            rig.Complete(canceled: true);

            AssertNothingLeft(rig);
        });
    }

    // ui-ux-specs 1.10: a dialog that opens ends any drag in progress.
    [TestMethod, TestCategory("Wpf")]
    public void ADialogOpeningDuringADrag_EndsItWithNoChange()
    {
        WithThreeLinks(rig =>
        {
            StartDraggingC(rig);

            rig.Page.EditReminderCommand.Execute(null);
            WpfTestHost.DoEvents();
            Assert.IsTrue(rig.Fixture.Dialogs.IsOpen, "precondition: a dialog is open");

            AssertNothingLeft(rig);
            rig.Complete();
            AssertNothingLeft(rig);

            rig.Fixture.Dialogs.Current!.CancelCommand.Execute(null);
        });
    }

    // A page Undo that leaves the rows as they are still replaces the draft under the drag: the drag ends.
    [TestMethod, TestCategory("Wpf")]
    public void APageUndoDuringADrag_EndsTheDrag_EvenWhenTheRowsDoNotChange()
    {
        WithThreeLinks(rig =>
        {
            rig.Page.SetPriorityCommand.Execute(Priority.Highest);
            Assert.AreEqual(1, rig.Page.PageUndoCount);
            StartDraggingC(rig);

            rig.Page.History.UndoCommand.Execute(null);
            WpfTestHost.DoEvents();

            AssertNothingLeft(rig, steps: 0);
            rig.Complete();
            AssertNothingLeft(rig, steps: 0);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void APageRedoDuringADrag_EndsTheDrag_EvenWhenTheRowsDoNotChange()
    {
        WithThreeLinks(rig =>
        {
            rig.Page.SetPriorityCommand.Execute(Priority.Highest);
            rig.Page.History.UndoCommand.Execute(null);
            WpfTestHost.DoEvents();
            StartDraggingC(rig);

            rig.Page.History.RedoCommand.Execute(null);
            WpfTestHost.DoEvents();

            AssertNothingLeft(rig, steps: 1);
            rig.Complete();
            AssertNothingLeft(rig, steps: 1);
        });
    }

    // T-5-18: the rows changing under the drag end it, so a stale source index never moves the wrong LINK.
    [TestMethod, TestCategory("Wpf")]
    public void TheRowsChangingDuringADrag_EndTheDrag_WithNoMove()
    {
        WithThreeLinks(rig =>
        {
            StartDraggingC(rig);

            rig.Page.MoveLink(0, 1);
            WpfTestHost.DoEvents();

            AssertNothingLeft(rig, BacLinks, steps: 1);
            rig.Complete();
            AssertNothingLeft(rig, BacLinks, steps: 1);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TheListUnloading_DuringADrag_CleansUp()
    {
        WithThreeLinks(rig =>
        {
            var layer = AdornerLayer.GetAdornerLayer(rig.Scroller)!;
            StartDraggingC(rig);

            rig.Window.Content = null;
            WpfTestHost.DoEvents();

            Assert.IsFalse(rig.Controller.IsDragging, "the page unloading ends the drag");
            Assert.IsNull(Mouse.OverrideCursor);
            Assert.AreEqual(1.0, rig.Container(2).Opacity);
            Assert.AreEqual(0, layer.GetAdorners(rig.Scroller)?.OfType<LinkDragAdorner>().Count() ?? 0);
            Assert.AreEqual(0, rig.Moves.Count);
            CollectionAssert.AreEqual(Abc, DraftCaptions(rig.Page));
        });
    }

    // The view's own controller lives as long as the page is attached: detached on unload, so nothing reacts afterwards.
    [TestMethod, TestCategory("Wpf")]
    public void TheView_CreatesItsController_AndDropsItOnUnload()
    {
        WithThreeLinks(rig =>
        {
            var links = new LinksView { DataContext = rig.Page };
            rig.Window.Content = links;
            WpfTestHost.DoEvents();
            Assert.IsNotNull(links.Reorder, "attached with the page");

            rig.Window.Content = null;
            WpfTestHost.DoEvents();
            Assert.IsNull(links.Reorder, "released on unload");
        });
    }

    // ----- D-30 (Phase 5 UAT observation, UI-07): a grip drag takes the focus out of a text field -----

    // The mouse press on a grip does not move the keyboard focus, so the caret stayed in the Description and Ctrl+Z went to the
    // field instead of the move. A drag that starts while a text field of the page has the focus moves the focus to the dragged
    // row's caption button; the field's typing is committed as its own step first, so after the drop Ctrl+Z undoes the move and
    // the next one the typing.
    [TestMethod, TestCategory("Wpf")]
    public void ADragStartedInATextField_MovesTheFocusToTheRowCaption_SoUndoUndoesTheMove()
    {
        WithThreeLinks(rig =>
        {
            Foreground.Ensure(rig.Window);
            var description = WpfTestHost.Find<TextBox>(rig.View, "ItemPage.Description");
            Keyboard.Focus(description);
            Assert.IsTrue(description.IsKeyboardFocused, "the Description has the keyboard focus");
            description.Text = "Monthly rent";
            WpfTestHost.DoEvents();
            Assert.AreEqual("Monthly rent", rig.Page.Description);
            Assert.IsTrue(rig.Page.IsTextFieldFocused);

            rig.Start(1);

            var open = WpfTestHost.Find<Button>(rig.Container(1), "ItemPage.Link.Open");
            Assert.AreSame(open, Keyboard.FocusedElement, "the focus is on the caption of the dragged row");
            Assert.IsFalse(rig.Page.IsTextFieldFocused, "no text field visit is open any more");
            Assert.AreEqual(1, rig.Page.PageUndoCount, "the typing is its own step");
            Assert.AreEqual("Undo: Edit description", rig.Page.History.UndoToolTip);

            rig.PointerAboveTheMidpointOf(0);
            rig.Delta();
            rig.Complete();
            CollectionAssert.AreEqual(BacLinks, DraftCaptions(rig.Page));
            Assert.AreEqual("Undo: Move LINK 'B'", rig.Page.History.UndoToolTip);

            rig.Page.UndoFromShortcut();
            CollectionAssert.AreEqual(Abc, DraftCaptions(rig.Page), "the first Ctrl+Z undoes the move");
            Assert.AreEqual("Monthly rent", rig.Page.Description, "the typing stays");
            Assert.AreEqual("Undo: Edit description", rig.Page.History.UndoToolTip);

            rig.Page.UndoFromShortcut();
            Assert.AreEqual("Pay rent", rig.Page.Title);
            Assert.AreEqual("", rig.Page.Description, "the next Ctrl+Z undoes the typing");
        });
    }

    // Only a text field gives up the focus: a drag that starts while something else has it leaves it there.
    [TestMethod, TestCategory("Wpf")]
    public void ADragStartedWhileNoTextFieldHasTheFocus_LeavesTheFocusWhereItWas()
    {
        WithThreeLinks(rig =>
        {
            Foreground.Ensure(rig.Window);
            var other = WpfTestHost.Find<Button>(rig.Container(0), "ItemPage.Link.Open");
            Keyboard.Focus(other);
            Assert.AreSame(other, Keyboard.FocusedElement);

            rig.Start(2);

            Assert.IsTrue(rig.Controller.IsDragging);
            Assert.AreSame(other, Keyboard.FocusedElement, "the focus stays where it was");
        });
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
