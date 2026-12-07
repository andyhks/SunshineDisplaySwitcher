using System;
using System.Threading;
using System.Windows.Forms;

namespace SunshineDisplaySwitcher
{
    internal static class Program
    {
        private const string MutexName = @"Local\SunshineDisplaySwitcher_SingleInstance";
        private const string ShowEventName = @"Local\SunshineDisplaySwitcher_ShowWindow";

        [STAThread]
        private static void Main(string[] args)
        {
            bool startMinimized = false;
            if (args != null)
            {
                foreach (string arg in args)
                {
                    if (string.Equals(arg, "--minimized", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(arg, "/minimized", StringComparison.OrdinalIgnoreCase))
                    {
                        startMinimized = true;
                    }
                }
            }

            bool createdNew;
            using (var mutex = new Mutex(true, MutexName, out createdNew))
            using (var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName))
            {
                if (!createdNew)
                {
                    // Signal existing instance to bring its window to the foreground
                    showEvent.Set();
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                var mainForm = new MainForm(startMinimized);

                // Background listener to restore window if user launches exe again
                var listenerThread = new Thread(delegate ()
                {
                    while (!mainForm.IsDisposed)
                    {
                        if (showEvent.WaitOne(500))
                        {
                            if (!mainForm.IsDisposed && mainForm.IsHandleCreated)
                            {
                                try
                                {
                                    mainForm.BeginInvoke((MethodInvoker)delegate
                                    {
                                        mainForm.RestoreWindowFromTray();
                                    });
                                }
                                catch
                                {
                                    break;
                                }
                            }
                        }
                    }
                });
                listenerThread.IsBackground = true;
                listenerThread.Start();

                if (startMinimized)
                {
                    // Create handle without flashing window on screen
                    IntPtr unused = mainForm.Handle;
                    mainForm.Hide();
                }

                Application.Run(mainForm);
            }
        }
    }
}
