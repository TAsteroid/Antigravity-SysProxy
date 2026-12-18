using System;
using System.Windows;
using System.Windows.Threading;

namespace AntigravityProxySetup
{
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            var app = new Application();
            app.DispatcherUnhandledException += delegate(object sender, DispatcherUnhandledExceptionEventArgs e)
            {
                MessageBox.Show(
                    e.Exception.Message,
                    Localization.T("ErrorTitle"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                e.Handled = true;
            };

            var win = new MainWindow();
            app.Run(win);
        }
    }
}
