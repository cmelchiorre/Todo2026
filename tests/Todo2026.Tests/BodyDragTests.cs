using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.App.Views.Reorder;
using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Dragging a card or a LINK row by its body (ui-ux-specs 1.10). The tests drive BodyDrag's Press, Move and Release with scripted
// positions, over the real views; the controller reads its own scripted pointer.
[TestClass]
public sealed class BodyDragTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);

    private static readonly int[] ToTheEnd = [2];
    private static readonly string[] CardButtons = ["Card.Toggle", "Card.ArchiveDelete"];
    private static readonly string[] RowButtons = ["ItemPage.Link.Open", "ItemPage.Link.Edit", "ItemPage.Link.Remove"];
    private static readonly string[] Captions = ["A", "B", "C"];
    private static readonly (int, int)[] FirstToLast = [(0, 2)];

    [TestMethod, TestCategory("Wpf")]
    public void ACard_DraggedByItsTitle_Moves()
    {
        WithCards((rig, title, _) =>
        {
            rig.Body.Press(title, new Point(0, 0));
            rig.Body.Move(Far, leftButtonDown: true);
            Assert.IsTrue(rig.IsDragging());

            rig.PointToTheEnd();
            rig.Body.Move(Far, leftButtonDown: true);
            Assert.IsTrue(rig.Body.Release(), "the release ends a drag");

            Assert.IsFalse(rig.IsDragging());
            CollectionAssert.AreEqual(ToTheEnd, rig.Targets);
            Assert.IsNull(Mouse.Captured);
            Assert.IsNull(Mouse.OverrideCursor);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void APressReleasedWithinTheDragDistance_IsAClick()
    {
        WithCards((rig, title, _) =>
        {
            rig.Body.Press(title, new Point(0, 0));
            rig.Body.Move(new Point(1, 1), leftButtonDown: true);

            Assert.IsFalse(rig.IsDragging());
            Assert.IsFalse(rig.Body.Release());
            rig.Body.Move(Far, leftButtonDown: true);
            Assert.IsFalse(rig.IsDragging(), "the press is forgotten");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ACardButton_StartsNoDrag()
    {
        WithCards((rig, _, view) =>
        {
            foreach (var id in CardButtons)
            {
                rig.Body.Press(WpfTestHost.Find<Button>(BacklogCardViewTests.Cards(view)[0], id), new Point(0, 0));
                rig.Body.Move(Far, leftButtonDown: true);
                Assert.IsFalse(rig.IsDragging(), id);
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void EscDuringABodyDrag_CancelsIt_AndReleasesTheCapture()
    {
        WithCards((rig, title, view) =>
        {
            rig.Body.Press(title, new Point(0, 0));
            rig.Body.Move(Far, leftButtonDown: true);
            rig.PointToTheEnd();

            var window = Window.GetWindow(view)!;
            window.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(window)!, 0, Key.Escape)
            {
                RoutedEvent = Keyboard.PreviewKeyDownEvent,
            });

            Assert.IsFalse(rig.IsDragging());
            Assert.IsNull(Mouse.Captured);
            Assert.IsFalse(rig.Body.Release());
            Assert.AreEqual(0, rig.Targets.Count);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    [DataRow(false)]
    [DataRow(true)]
    public void ALinkRow_DraggedByItsIcon_Moves_UnlessThePageIsReadOnly(bool readOnly)
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = Item.Create("Pay rent", "", Today);
        item.Links = [.. Captions.Select(c => new Link { Caption = c, Target = $"https://{c}.example" })];
        fixture.Seed(item);
        using var page = new ItemPageViewModel(
            fixture.Items.FindById(item.Id)!, fixture.EditService, fixture.Dialogs, fixture.Notifications, fixture.Navigator,
            fixture.TagService, fixture.Opener, fixture.FileStore)
        {
            IsReadOnly = readOnly,
        };

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                WpfTestHost.DoEvents();
                var links = WpfTestHost.Find<LinksView>(view, "ItemPage.Links");
                var scroller = WpfTestHost.Find<ScrollViewer>(links, "ItemPage.LinkScroller");
                var rows = WpfTestHost.Find<ItemsControl>(links, "ItemPage.LinkRows");
                links.Reorder?.Detach();

                var pointer = new Point(10, 5);
                var moves = new List<(int, int)>();
                var controller = new LinkReorderController(scroller, rows, (from, to) => moves.Add((from, to)), () => pointer, page);
                var row = (FrameworkElement)rows.ItemContainerGenerator.ContainerFromIndex(0);

                foreach (var id in RowButtons)
                {
                    controller.Body.Press(WpfTestHost.Find<Button>(row, id), new Point(0, 0));
                    controller.Body.Move(Far, leftButtonDown: true);
                    Assert.IsFalse(controller.IsDragging, id);
                }

                controller.Body.Press(WpfTestHost.Find<System.Windows.Shapes.Path>(row, "ItemPage.Link.Icon"), new Point(0, 0));
                controller.Body.Move(Far, leftButtonDown: true);
                Assert.AreEqual(!readOnly, controller.IsDragging);

                pointer = new Point(10, scroller.ActualHeight - 1);
                controller.Body.Release();
                CollectionAssert.AreEqual(readOnly ? [] : FirstToLast, moves);
                Assert.IsNull(Mouse.Captured);
                controller.Detach();
            }
            finally
            {
                Mouse.OverrideCursor = null;
                window.Close();
            }
        });
    }

    private static Point Far => new(0, 100);

    private static void WithCards(Action<CardRig, DependencyObject, BacklogPageView> body)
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
                WpfTestHost.DoEvents();
                view.Reorder?.Detach();
                var scroller = (ScrollViewer)view.FindName("Scroller");
                var rig = new CardRig(scroller, (ItemsControl)view.FindName("CardList"));
                body(rig, WpfTestHost.Find<TextBlock>(BacklogCardViewTests.Cards(view)[0], "Card.Title"), view);
                rig.Controller.Detach();
            }
            finally
            {
                Mouse.OverrideCursor = null;
                window.Close();
            }
        });
    }

    private sealed class CardRig
    {
        private readonly ScrollViewer _scroller;
        private Point _pointer = new(10, 5);

        public CardRig(ScrollViewer scroller, ItemsControl list)
        {
            _scroller = scroller;
            Controller = new CardReorderController(scroller, list, (_, target) => Targets.Add(target), () => _pointer);
        }

        public CardReorderController Controller { get; }

        public BodyDrag Body => Controller.Body;

        public List<int> Targets { get; } = [];

        public bool IsDragging() => Controller.IsDragging;

        public void PointToTheEnd() => _pointer = new Point(10, _scroller.ActualHeight - 1);
    }
}
