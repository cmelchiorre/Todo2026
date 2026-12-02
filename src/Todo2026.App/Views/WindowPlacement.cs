using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Todo2026.App.Views;

// The first placement of the main window (D-30, Start APPLICATION: the DASHBOARD shows usable on the monitor it opens on).
// Fit is pure: the window is clamped to the work area and, when any edge lies outside it, centered in it; a window that
// already lies inside is returned unchanged. WorkAreaOf reads the work area (the monitor minus the taskbar) of the monitor
// the window is on, in the window's own DIPs, so both rects share one coordinate space on a mixed-DPI desk.
public static class WindowPlacement
{
    // MONITOR_DEFAULTTONEAREST (winuser.h): a window outside every monitor still gets the nearest one.
    private const uint MonitorDefaultToNearest = 0x00000002;

    public static Rect Fit(Rect window, Rect workArea)
    {
        if (window.IsEmpty || workArea.IsEmpty || workArea.Width <= 0 || workArea.Height <= 0)
        {
            return window;
        }

        var width = Math.Min(window.Width, workArea.Width);
        var height = Math.Min(window.Height, workArea.Height);
        var clamped = new Rect(window.Left, window.Top, width, height);
        if (workArea.Contains(clamped))
        {
            return clamped;
        }

        return new Rect(
            workArea.Left + ((workArea.Width - width) / 2),
            workArea.Top + ((workArea.Height - height) / 2),
            width,
            height);
    }

    // The work area of the monitor nearest to the window, in DIPs of the window's current DPI. GetMonitorInfo gives physical
    // pixels (the app is PerMonitorV2, app.manifest); WPF's Left/Top/Width/Height are those pixels divided by the window's DPI
    // scale, so the same division puts the work area in the window's coordinates. Before the window has a handle, or when the
    // monitor cannot be read, the primary work area is the fallback.
    internal static Rect WorkAreaOf(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            return SystemParameters.WorkArea;
        }

        var monitor = NativeMethods.MonitorFromWindow(handle, MonitorDefaultToNearest);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor == IntPtr.Zero || !NativeMethods.GetMonitorInfoW(monitor, ref info))
        {
            return SystemParameters.WorkArea;
        }

        var dpi = VisualTreeHelper.GetDpi(window);
        var work = info.Work;
        return new Rect(
            work.Left / dpi.DpiScaleX,
            work.Top / dpi.DpiScaleY,
            (work.Right - work.Left) / dpi.DpiScaleX,
            (work.Bottom - work.Top) / dpi.DpiScaleY);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    // MONITORINFO (winuser.h).
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect Monitor;
        public NativeRect Work;
        public uint Flags;
    }

    private static class NativeMethods
    {
        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetMonitorInfoW(IntPtr monitor, ref MonitorInfo info);
    }
}
