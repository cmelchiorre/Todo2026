using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace Todo2026.Tests.Support;

// The one foreground helper of the WPF tests (D-30, STATE "[Phase 2, tests, open]"). Tests of real keyboard focus need their
// window to be the foreground window: on an inactive window WPF has no keyboard focus, UIElement.Focus() does not move the
// logical focus of a scope that already has one, and the dialog host's focus restore (DialogOverlay.RestoreFocus) lands on
// the wrong element. On an in-use desktop (the USER typing in another application, other test runs in parallel worktrees)
// Window.Activate() alone is refused by the foreground lock: Windows only flashes the taskbar button. Ensure therefore
// attaches the test thread's input to the thread that holds the foreground (AttachThreadInput), which lifts the lock for
// this thread, raises the window and sets it as foreground, and detaches again. It then waits, pumping the dispatcher,
// until WPF reports the window active with the keyboard focus inside it.
//
// Test-only by design: product code gets no foreground tricks. Call from inside WpfTestHost.Run, on the window's thread.
internal static class Foreground
{
    private static readonly TimeSpan RequiredTimeout = TimeSpan.FromSeconds(2);

    // The best-effort form of the hosts waits less: a test that does not depend on focus must not pay two seconds when the
    // session cannot give the foreground (a locked workstation).
    private static readonly TimeSpan BestEffortTimeout = TimeSpan.FromMilliseconds(500);

    private static readonly TimeSpan RetryInterval = TimeSpan.FromMilliseconds(200);

    // Brings the window to the foreground and gives it the keyboard focus, or fails the test with a clear message.
    public static void Ensure(Window window) => Ensure(window, required: true);

    // required: false is the form of the window hosts (WpfTestHost.Show, MainWindowHost.Run): every shown window is brought to
    // the foreground, but a test that does not depend on focus still runs when the OS refuses; the tests that do depend on it
    // call Ensure(window) right before their focus steps and fail there, by name, instead of on a later assertion.
    public static bool Ensure(Window window, bool required)
    {
        ArgumentNullException.ThrowIfNull(window);
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            throw new InvalidOperationException("The test window has no handle yet: show it before bringing it to the foreground.");
        }

        var timeout = required ? RequiredTimeout : BestEffortTimeout;
        var clock = Stopwatch.StartNew();
        var lastAttempt = -RetryInterval;
        while (true)
        {
            if (IsForeground(window, handle))
            {
                if (HasKeyboardFocusInside(window))
                {
                    return true;
                }

                // Active but with no keyboard focus inside (a window activated with nothing focused yet): the focus goes back
                // to the element the window's scope already remembers, or to the window. Logical focus is unchanged.
                Keyboard.Focus(FocusManager.GetFocusedElement(window) ?? window);
                if (HasKeyboardFocusInside(window))
                {
                    return true;
                }
            }

            if (clock.Elapsed >= timeout)
            {
                break;
            }

            if (clock.Elapsed - lastAttempt >= RetryInterval)
            {
                lastAttempt = clock.Elapsed;
                BringToFront(window, handle);
            }

            WpfTestHost.DoEvents();
            Thread.Sleep(10);
        }

        if (!required)
        {
            return false;
        }

        throw new InvalidOperationException(
            $"The test window could not be brought to the foreground: {Describe(NativeMethods.GetForegroundWindow())} kept it for "
            + $"{timeout.TotalSeconds:0.#} s (window active: {window.IsActive}, keyboard focus: {Keyboard.FocusedElement?.GetType().Name ?? "none"}). "
            + "Is the workstation locked, or does an elevated or full-screen application hold the foreground?");
    }

    // The handle of the window that holds the foreground now (zero while the foreground is in transition). For tests of the helper.
    public static IntPtr Current() => NativeMethods.GetForegroundWindow();

    private static bool IsForeground(Window window, IntPtr handle) =>
        NativeMethods.GetForegroundWindow() == handle && window.IsActive;

    private static bool HasKeyboardFocusInside(Window window) =>
        Keyboard.FocusedElement is DependencyObject focused && (ReferenceEquals(focused, window) || window.IsAncestorOf(focused));

    private static void BringToFront(Window window, IntPtr handle)
    {
        window.Activate();
        var foreground = NativeMethods.GetForegroundWindow();
        if (foreground == handle)
        {
            return;
        }

        var current = NativeMethods.GetCurrentThreadId();
        var holder = foreground == IntPtr.Zero ? 0u : NativeMethods.GetWindowThreadProcessId(foreground, out _);

        // Attaching fails for a thread of an elevated process (UIPI) or for the same thread: the plain calls are still tried.
        var attached = holder != 0 && holder != current && NativeMethods.AttachThreadInput(current, holder, true);
        try
        {
            NativeMethods.BringWindowToTop(handle);
            NativeMethods.SetForegroundWindow(handle);
        }
        finally
        {
            if (attached)
            {
                NativeMethods.AttachThreadInput(current, holder, false);
            }
        }
    }

    private static string Describe(IntPtr window)
    {
        if (window == IntPtr.Zero)
        {
            return "no window (the foreground is in transition or the desktop is locked)";
        }

        var title = new char[256];
        var length = NativeMethods.GetWindowTextW(window, title, title.Length);
        var className = new char[256];
        var classLength = NativeMethods.GetClassNameW(window, className, className.Length);
        var thread = NativeMethods.GetWindowThreadProcessId(window, out var process);
        return $"window 0x{window:X} '{new string(title, 0, Math.Max(0, length))}' (class {new string(className, 0, Math.Max(0, classLength))}, "
            + $"process {process}, thread {thread})";
    }

    private static class NativeMethods
    {
        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool SetForegroundWindow(IntPtr window);

        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool BringWindowToTop(IntPtr window);

        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool AttachThreadInput(uint attach, uint attachTo, [MarshalAs(UnmanagedType.Bool)] bool doAttach);

        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern uint GetCurrentThreadId();

        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetWindowTextW(IntPtr window, [Out] char[] text, int maxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetClassNameW(IntPtr window, [Out] char[] className, int maxCount);
    }
}
