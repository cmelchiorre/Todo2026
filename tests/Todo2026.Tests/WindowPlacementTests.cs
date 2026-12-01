using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App;
using Todo2026.App.Views;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// D-30: the first window fits the work area of the monitor it opens on (STATE "[Phase 2, product, open]": on a mixed-DPI desk
// the 1280x800 DIP window was created at DPI 96 on a 200 % monitor and came out oversized, partly outside every monitor).
// The pure rows pin WindowPlacement.Fit; the window row shows the real MainWindow placing itself once and then keeping what
// it is given.
[TestClass]
public sealed class WindowPlacementTests
{
    private const double Tolerance = 0.5;

    [TestMethod, TestCategory("Unit")]
    public void AWindowTallerThanTheWorkArea_IsClampedToIt()
    {
        var fitted = WindowPlacement.Fit(new Rect(0, 0, 1280, 800), new Rect(0, 0, 1280, 760));

        Assert.AreEqual(new Rect(0, 0, 1280, 760), fitted);
    }

    [TestMethod, TestCategory("Unit")]
    public void AWindowOutsideTheWorkArea_IsCenteredInIt_AtItsOwnSize()
    {
        var fitted = WindowPlacement.Fit(new Rect(2560, 0, 1280, 800), new Rect(0, 0, 1920, 1040));

        Assert.AreEqual(new Rect(320, 120, 1280, 800), fitted);
    }

    [TestMethod, TestCategory("Unit")]
    public void AWindowLargerThanTheWorkAreaInBothDirections_FillsItExactly()
    {
        var fitted = WindowPlacement.Fit(new Rect(-100, -50, 5120, 3200), new Rect(0, 0, 1920, 1032));

        Assert.AreEqual(new Rect(0, 0, 1920, 1032), fitted);
    }

    [TestMethod, TestCategory("Unit")]
    public void AWindowPartlyOutsideTheWorkArea_IsMovedInside()
    {
        var workArea = new Rect(1280, 0, 1920, 1032);

        var fitted = WindowPlacement.Fit(new Rect(2800, 600, 1280, 800), workArea);

        Assert.IsTrue(workArea.Contains(fitted), $"{fitted} lies inside {workArea}");
        Assert.AreEqual(new Size(1280, 800), fitted.Size, "a window that fits keeps its size");
    }

    [TestMethod, TestCategory("Unit")]
    public void AWindowInsideTheWorkArea_IsReturnedUnchanged()
    {
        var window = new Rect(100, 40, 1280, 700);

        Assert.AreEqual(window, WindowPlacement.Fit(window, new Rect(0, 0, 1920, 1040)));
    }

    [TestMethod, TestCategory("Unit")]
    public void AnEmptyWorkArea_LeavesTheWindowAlone()
    {
        var window = new Rect(100, 40, 1280, 700);

        Assert.AreEqual(window, WindowPlacement.Fit(window, Rect.Empty));
    }

    // The real MainWindow, given a size larger than the primary work area, ends inside it after its first placement. What the
    // test sets afterwards (the USER's own size and position) is kept: the placement runs once.
    [TestMethod, TestCategory("Wpf")]
    public void TheMainWindow_LargerThanTheWorkArea_EndsInsideIt_AndALaterSizeIsKept()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            WpfTestHost.Run(() =>
            {
                using var provider = CompositionRoot.Build(startup);
                var window = provider.GetRequiredService<MainWindow>();
                var workArea = SystemParameters.WorkArea;
                window.WindowStartupLocation = WindowStartupLocation.Manual;
                window.Left = workArea.Left + 10;
                window.Top = workArea.Top + 10;
                window.Width = workArea.Width + 200;
                window.Height = workArea.Height + 150;
                window.Show();
                try
                {
                    Settle();

                    var placed = new Rect(window.Left, window.Top, window.ActualWidth, window.ActualHeight);
                    Assert.IsTrue(placed.Left >= workArea.Left - Tolerance, $"left edge inside: {placed} in {workArea}");
                    Assert.IsTrue(placed.Top >= workArea.Top - Tolerance, $"top edge inside: {placed} in {workArea}");
                    Assert.IsTrue(placed.Right <= workArea.Right + Tolerance, $"right edge inside: {placed} in {workArea}");
                    Assert.IsTrue(placed.Bottom <= workArea.Bottom + Tolerance, $"bottom edge inside: {placed} in {workArea}");

                    var width = workArea.Width - 200;
                    var left = workArea.Left + 50;
                    window.Width = width;
                    window.Left = left;
                    Settle();

                    Assert.AreEqual(width, window.Width, Tolerance, "a later size is kept");
                    Assert.AreEqual(left, window.Left, Tolerance, "a later position is kept");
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

    private static void Settle()
    {
        for (var round = 0; round < 3; round++)
        {
            WpfTestHost.DoEvents();
            WpfTestHost.DoIdle();
        }
    }
}
