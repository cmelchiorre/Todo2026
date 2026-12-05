using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Actions;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// D-30: the focus tests give the same answer on an idle and on an in-use desktop. A window of ANOTHER thread takes the
// foreground (what another application, or another test run, does to the USER's desktop); Foreground.Ensure must still
// bring the test window back and give it the keyboard focus, and a focus-dependent scenario must pass afterwards.
[TestClass]
public sealed class ForegroundIndependenceTests
{
    [TestMethod, TestCategory("Wpf")]
    public void Ensure_TakesTheForegroundBack_FromAWindowOfAnotherThread()
    {
        WpfTestHost.Run(() =>
        {
            var box = new TextBox();
            var window = WpfTestHost.Show(box);
            using var thief = ForegroundThief.Start();
            try
            {
                Assert.AreNotEqual(new WindowInteropHelper(window).Handle, Foreground.Current(), "the other window holds the foreground");

                Foreground.Ensure(window);

                Assert.AreEqual(new WindowInteropHelper(window).Handle, Foreground.Current(), "the test window is the foreground window again");
                Assert.IsTrue(window.IsActive);
                Assert.IsTrue(box.Focus(), "the keyboard focus can be set");
                Assert.IsTrue(box.IsKeyboardFocused, "and it is real keyboard focus, not only logical focus");
            }
            finally
            {
                window.Close();
            }
        });
    }

    // Ctrl+N's command opens the capture dialog, Esc closes it, focus returns to "New item": the scenario of the flaky
    // DialogOverlayTests rows, run while a foreground-stealing window is open.
    [TestMethod, TestCategory("Wpf")]
    public void DialogOpenAndCancel_ReturnsFocusToNewItem_WhileAnotherWindowHoldsTheForeground()
    {
        MainWindowHost.Run(window =>
        {
            using var thief = ForegroundThief.Start();
            Foreground.Ensure(window);

            var newItem = WpfTestHost.Find<Button>(window, "Backlog.NewItem");
            Assert.IsTrue(newItem.Focus());
            WpfTestHost.DoEvents();

            var dashboard = (DashboardViewModel)window.DataContext;
            _ = dashboard.Dialogs.ShowAsync(new ArchiveDeleteDialogViewModel("Stand-in"));
            WpfTestHost.DoEvents();
            Assert.IsTrue(WpfTestHost.Exists(window, "Dialog.Overlay"), "the dialog is open");

            Foreground.Ensure(window);
            WpfTestHost.PressKey(WpfTestHost.Find<Button>(window, "ArchiveDialog.Archive"), Key.Escape);
            WpfTestHost.DoIdle();

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"), "Esc closed the dialog");
            Assert.AreSame(newItem, FocusManager.GetFocusedElement(window), $"focus is back on New item: {FocusManager.GetFocusedElement(window)}");
        });
    }

    // A window on its own STA thread that is shown and brought to the foreground, standing in for another application.
    private sealed class ForegroundThief : IDisposable
    {
        private readonly Thread thread;
        private readonly Dispatcher dispatcher;
        private readonly Window helperWindow;

        private ForegroundThief(Thread thread, Dispatcher dispatcher, Window helperWindow)
        {
            this.thread = thread;
            this.dispatcher = dispatcher;
            this.helperWindow = helperWindow;
        }

        public static ForegroundThief Start()
        {
            Dispatcher? dispatcher = null;
            Window? shown = null;
            ExceptionDispatchInfo? failure = null;
            using var ready = new ManualResetEventSlim();
            var thread = new Thread(() =>
            {
                try
                {
                    var helper = new Window
                    {
                        Title = "Todo2026 test foreground thief",
                        Width = 300,
                        Height = 200,
                        ShowInTaskbar = false,
                        Content = new TextBox(),
                    };
                    helper.Show();
                    shown = helper;
                    dispatcher = Dispatcher.CurrentDispatcher;
                    WpfTestHost.DoEvents();
                    Foreground.Ensure(helper, required: false);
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
                Name = "ForegroundThief",
            };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();

            ready.Wait();
            failure?.Throw();
            return new ForegroundThief(thread, dispatcher!, shown!);
        }

        public void Dispose()
        {
            dispatcher.Invoke(helperWindow.Close);
            dispatcher.InvokeShutdown();
            thread.Join(TimeSpan.FromSeconds(5));
        }
    }
}
