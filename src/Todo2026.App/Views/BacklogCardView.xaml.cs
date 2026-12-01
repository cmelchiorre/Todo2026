using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using Todo2026.App.ViewModels;

namespace Todo2026.App.Views;

public partial class BacklogCardView : UserControl
{
    private static readonly TimeSpan HoldTime = TimeSpan.FromMilliseconds(400);

    public BacklogCardView()
    {
        InitializeComponent();
    }

    // Backlog.OpenEditItem, "also Enter on the focused card" (UI-07, D-08): Enter is the card's activation key, the way a button
    // takes Enter, not a registry shortcut. Only when the card itself has keyboard focus: Enter on the Status or Archive/Delete
    // button inside it is that button's own action, so an event that started on a child is left alone. The command decides
    // whether it can run.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled
            || e.Key != Key.Enter
            || Keyboard.Modifiers != ModifierKeys.None
            || !ReferenceEquals(e.OriginalSource, this)
            || DataContext is not BacklogCardViewModel { OpenCommand: { } open }
            || !open.CanExecute(null))
        {
            return;
        }

        open.Execute(null);
        e.Handled = true;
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
