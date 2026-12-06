using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Todo2026.Tests.Support;

// One dedicated STA thread owns the process' single WPF Application (Theme.xaml merged) and its dispatcher.
// Every in-process view test runs its body on that thread through Run. Application.ResourceAssembly is never assigned.
internal static class WpfTestHost
{
    private static readonly Lazy<Dispatcher> Host = new(Start, LazyThreadSafetyMode.ExecutionAndPublication);

    public static void Run(Action body) => Run<bool>(() =>
    {
        body();
        return true;
    });

    // Exceptions of the body (including failed assertions) are rethrown on the calling test thread.
    public static T Run<T>(Func<T> body)
    {
        var result = default(T);
        ExceptionDispatchInfo? failure = null;
        Host.Value.Invoke(() =>
        {
            try
            {
                result = body();
            }
            catch (Exception ex)
            {
                failure = ExceptionDispatchInfo.Capture(ex);
            }
        });

        failure?.Throw();
        return result!;
    }

    // Shows content in a plain window and lays it out. Call from inside Run.
    public static Window Show(FrameworkElement content, double width = 1000, double height = 700)
    {
        var window = new Window
        {
            Content = content,
            Width = width,
            Height = height,
            ShowInTaskbar = false,
        };
        window.Show();
        DoEvents();

        // Best effort: tests that need real keyboard focus call Foreground.Ensure(window) themselves and fail there, by name.
        Foreground.Ensure(window, required: false);
        return window;
    }

    // Runs everything queued at Background priority or higher (layout, loaded handlers, deferred focus). Call from inside Run.
    public static void DoEvents()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    // Like DoEvents, but ends at ApplicationIdle: also runs what is queued at ContextIdle. Needed by tests that wait for
    // the dialog focus restore, which is deliberately scheduled after every Normal and Background operation. Call from inside Run.
    public static void DoIdle()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    public static T Find<T>(DependencyObject root, string automationId) where T : DependencyObject =>
        TryFind(root, automationId, visibleOnly: false) as T
        ?? throw new InvalidOperationException($"No {typeof(T).Name} with automation id '{automationId}' in the visual tree.");

    // Only elements that are actually visible count: a collapsed overlay does not exist for the USER.
    public static bool Exists(DependencyObject root, string automationId) =>
        TryFind(root, automationId, visibleOnly: true) is not null;

    // Invokes the button the way UI Automation does, then lets the dispatcher settle.
    public static void Click(Button button)
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(button);
        var invoke = peer.GetPattern(PatternInterface.Invoke) as IInvokeProvider
            ?? throw new InvalidOperationException($"{peer.GetType().Name} offers no Invoke pattern (a CalendarDayButton does not: use RaiseClick).");
        invoke.Invoke();
        DoEvents();
    }

    // Raises the button's Click event, which is what a completed mouse click or Enter/Space produces, then lets the dispatcher
    // settle. For controls whose UI Automation peer has no Invoke pattern; a real pointer is never involved.
    public static void RaiseClick(Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
        DoEvents();
    }

    // Raises PreviewKeyDown then KeyDown for an unmodified key on the target, like the keyboard does, then settles.
    // For a modified gesture use PressControlKey: KeyGesture.Matches reads the modifier state, not the event.
    public static void PressKey(IInputElement target, Key key)
    {
        Raise(target, key, isRepeat: false);
        DoEvents();
    }

    // PressKey with Ctrl held. WPF reads the modifiers from the thread's key state, which SetKeyboardState changes for this
    // thread only: nothing is sent to the desktop. isRepeat stands for the events of a key that is held down.
    public static void PressControlKey(IInputElement target, Key key, bool isRepeat = false)
    {
        var before = new byte[256];
        Assert.IsTrue(NativeMethods.GetKeyboardState(before), "the thread's key state could not be read");
        var held = (byte[])before.Clone();
        held[VirtualKeyControl] = held[VirtualKeyLeftControl] = KeyDownBit;
        Assert.IsTrue(NativeMethods.SetKeyboardState(held), "the thread's key state could not be set");
        try
        {
            Assert.AreEqual(ModifierKeys.Control, Keyboard.Modifiers, "WPF sees Ctrl as held");
            Raise(target, key, isRepeat);
        }
        finally
        {
            NativeMethods.SetKeyboardState(before);
        }

        DoEvents();
    }

    // PressKey with Ctrl and/or Shift held (the same thread-local key state as PressControlKey).
    // True when the key was handled (by the preview or the key event).
    public static bool PressModifiedKey(IInputElement target, Key key, ModifierKeys modifiers)
    {
        bool handled;
        var before = new byte[256];
        Assert.IsTrue(NativeMethods.GetKeyboardState(before), "the thread's key state could not be read");
        var held = (byte[])before.Clone();
        if ((modifiers & ModifierKeys.Control) != 0)
        {
            held[VirtualKeyControl] = held[VirtualKeyLeftControl] = KeyDownBit;
        }

        if ((modifiers & ModifierKeys.Shift) != 0)
        {
            held[VirtualKeyShift] = held[VirtualKeyLeftShift] = KeyDownBit;
        }

        Assert.IsTrue(NativeMethods.SetKeyboardState(held), "the thread's key state could not be set");
        try
        {
            Assert.AreEqual(modifiers, Keyboard.Modifiers, "WPF sees the modifiers as held");
            handled = Raise(target, key, isRepeat: false);
        }
        finally
        {
            NativeMethods.SetKeyboardState(before);
        }

        DoEvents();
        return handled;
    }

    private static bool Raise(IInputElement target, Key key, bool isRepeat)
    {
        var source = PresentationSource.FromVisual((Visual)target)
            ?? throw new InvalidOperationException("The target is not connected to a presentation source.");

        var preview = Args(Keyboard.PreviewKeyDownEvent);
        target.RaiseEvent(preview);
        var handled = preview.Handled;
        if (!preview.Handled)
        {
            var down = Args(Keyboard.KeyDownEvent);
            target.RaiseEvent(down);
            handled = down.Handled;
        }

        KeyEventArgs Args(RoutedEvent routedEvent)
        {
            var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key) { RoutedEvent = routedEvent };
            if (isRepeat)
            {
                // KeyEventArgs.IsRepeat has no public setter.
                typeof(KeyEventArgs).GetMethod("SetRepeat", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(args, [true]);
            }

            return args;
        }

        return handled;
    }

    private static DependencyObject? TryFind(DependencyObject root, string automationId, bool visibleOnly)
    {
        if (root is UIElement element)
        {
            element.UpdateLayout();
        }

        return Walk(root, automationId, visibleOnly);
    }

    private static DependencyObject? Walk(DependencyObject node, string automationId, bool visibleOnly)
    {
        if (AutomationProperties.GetAutomationId(node) == automationId && (!visibleOnly || (node is UIElement { IsVisible: true })))
        {
            return node;
        }

        if (node is not Visual and not System.Windows.Media.Media3D.Visual3D)
        {
            return null;
        }

        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
        {
            var found = Walk(VisualTreeHelper.GetChild(node, i), automationId, visibleOnly);
            if (found is not null)
            {
                return found;
            }
        }

        // The content of an open Popup lives in its own window, not under the Popup in the visual tree (research Pitfall 8).
        if (node is Popup { IsOpen: true, Child: { } popupContent })
        {
            return Walk(popupContent, automationId, visibleOnly);
        }

        return null;
    }

    private static Dispatcher Start()
    {
        Dispatcher? dispatcher = null;
        ExceptionDispatchInfo? failure = null;
        using var ready = new ManualResetEventSlim();

        var thread = new Thread(() =>
        {
            try
            {
                var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                application.Resources.MergedDictionaries.Add(WpfResources.Load("Resources/Theme.xaml"));
                dispatcher = Dispatcher.CurrentDispatcher;
            }
            catch (Exception ex)
            {
                failure = ExceptionDispatchInfo.Capture(ex);
            }
            finally
            {
                ready.Set();
            }

            if (failure is null)
            {
                Dispatcher.Run();
            }
        })
        {
            IsBackground = true,
            Name = "WpfTestHost",
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();

        ready.Wait();
        failure?.Throw();
        return dispatcher!;
    }

    private const int VirtualKeyShift = 0x10;

    private const int VirtualKeyLeftShift = 0xA0;

    private const int VirtualKeyControl = 0x11;

    private const int VirtualKeyLeftControl = 0xA2;

    private const byte KeyDownBit = 0x80;

    private static class NativeMethods
    {
        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetKeyboardState([Out] byte[] keyState);

        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool SetKeyboardState([In] byte[] keyState);
    }
}
