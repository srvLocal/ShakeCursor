using System;
using System.Threading;
using System.Windows.Forms;

namespace ShakeCursor
{
    internal static class Program
    {
        private const string SingleInstanceMutexName = @"Local\ShakeCursor_SingleInstance";
        private static TrayAppContext _context;

        [STAThread]
        private static int Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, SingleInstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    uint showMsg = NativeMethods.RegisterWindowMessage(InputMonitorWindow.ShowSettingsMessageName);
                    if (showMsg != 0)
                    {
                        NativeMethods.PostMessage(NativeMethods.HWND_BROADCAST, showMsg, IntPtr.Zero, IntPtr.Zero);
                    }
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

                Application.ThreadException += OnThreadException;
                AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
                Application.ApplicationExit += OnApplicationExit;

                try
                {
                    _context = new TrayAppContext();
                    Application.Run(_context);
                }
                finally
                {
                    RestoreCursorSafely();
                    if (_context != null)
                    {
                        _context.Dispose();
                        _context = null;
                    }
                }

                return 0;
            }
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            RestoreCursorSafely();
            MessageBox.Show(
                "Произошла непредвиденная ошибка ShakeCursor:\n" + e.Exception.Message,
                "ShakeCursor",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            RestoreCursorSafely();
        }

        private static void OnApplicationExit(object sender, EventArgs e)
        {
            RestoreCursorSafely();
        }

        private static void RestoreCursorSafely()
        {
            try
            {
                if (_context != null && _context.CursorHider != null)
                {
                    _context.CursorHider.ForceRestore();
                }
                else
                {
                    NativeMethods.MagShowSystemCursor(true);
                }
            }
            catch
            {
                // Best effort safety restore
            }
        }
    }
}
