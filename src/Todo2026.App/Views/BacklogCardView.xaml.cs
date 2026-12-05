using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.Core.Actions;

namespace Todo2026.App.Views;

public partial class BacklogCardView : UserControl
{
    private static readonly TimeSpan HoldTime = TimeSpan.FromMilliseconds(400);

    private static readonly KeyGesture OpenGesture =
        ActionKeyBindings.ParseGesture(ActionRegistry.BacklogOpenEditItem.Shortcuts[0]);

    private static readonly KeyGesture DeleteGesture =
        ActionKeyBindings.ParseGesture(ActionRegistry.BacklogArchiveOrDelete.Shortcuts[0]);

    private static readonly KeyGesture ToggleStatusGesture =
        ActionKeyBindings.ParseGesture(ActionRegistry.BacklogToggleStatus.Shortcuts[0]);

    public BacklogCardView()
    {
        InitializeComponent();
    }

    // Ctrl+Enter (Backlog.OpenEditItem) acts on the selected card, also while one of its own buttons has the focus. It is
    // taken on the way down: a focused button would otherwise treat it as a click. A held key acts once.
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        if (!e.Handled && OpenGesture.Matches(this, e))
        {
            if (!e.IsRepeat && DataContext is BacklogCardViewModel { OpenCommand: { } open } && open.CanExecute(null))
            {
                open.Execute(null);
            }

            e.Handled = true;
        }
    }

    // Backlog.OpenEditItem, "also Enter on the focused card" (UI-07, D-08): Enter is the card's activation key, the way a button
    // takes Enter, not a registry shortcut. Only when the card itself has keyboard focus: Enter on the Status or Archive/Delete
    // button inside it is that button's own action, so an event that started on a child is left alone. The command decides
    // whether it can run.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        // Ctrl+Delete acts on the selected card, also while one of its own buttons has the focus.
        if (!e.Handled && DeleteGesture.Matches(this, e))
        {
            if (!e.IsRepeat && DataContext is BacklogCardViewModel { ArchiveOrDeleteCommand: { } delete } && delete.CanExecute(null))
            {
                delete.Execute(null);
            }

            e.Handled = true;
            return;
        }

        // Ctrl+P acts on the selected card in the same way; a held key toggles once.
        if (!e.Handled && ToggleStatusGesture.Matches(this, e))
        {
            if (!e.IsRepeat && DataContext is BacklogCardViewModel { ToggleStatusCommand: { } toggle } && toggle.CanExecute(null))
            {
                toggle.Execute(null);
            }

            e.Handled = true;
            return;
        }

        if (e.Handled
            || Keyboard.Modifiers != ModifierKeys.None
            || !ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        // Up and Down select the previous or next card. The key is consumed at both ends too, so WPF's directional
        // navigation never moves the focus to the card's own buttons.
        if (e.Key is Key.Up or Key.Down)
        {
            CardSelection.SelectNeighbor(this, e.Key == Key.Down ? 1 : -1);
            e.Handled = true;
            return;
        }

        if (e.Key != Key.Enter
            || DataContext is not BacklogCardViewModel { OpenCommand: { } open }
            || !open.CanExecute(null))
        {
            return;
        }

        open.Execute(null);
        e.Handled = true;
    }

    // A click anywhere on the card selects it. A click on one of its buttons then moves the focus on to that button.
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
        Focus();
    }

    // A card TAG badge has no action (P4-05): marking the left button handled keeps the card's double-click binding from
    // opening the ITEM PAGE when a badge is clicked or double-clicked.
    private void OnTagsMouseLeftButtonDown(object sender, MouseButtonEventArgs e) => e.Handled = true;

    // Brief and soft (§1.10): up to Opacity.Highlight over Duration.Fast, hold, back to nothing over Duration.Normal.
    // A second call restarts the glow instead of stacking animations.
    public void PlayHighlight()
    {
        var peak = (double)FindResource("Opacity.Highlight");
        var rise = (Duration)FindResource("Duration.Fast");
        var fall = (Duration)FindResource("Duration.Normal");

        var animation = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
        animation.KeyFrames.Add(new LinearDoubleKeyFrame(peak, KeyTime.FromTimeSpan(rise.TimeSpan)));
        animation.KeyFrames.Add(new LinearDoubleKeyFrame(peak, KeyTime.FromTimeSpan(rise.TimeSpan + HoldTime)));
        animation.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(rise.TimeSpan + HoldTime + fall.TimeSpan)));

        HighlightOverlay.BeginAnimation(OpacityProperty, animation, HandoffBehavior.SnapshotAndReplace);
    }
}
