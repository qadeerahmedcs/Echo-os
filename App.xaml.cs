using System.Windows;

namespace ECHO_OS
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            DispatcherUnhandledException += (s, args) =>
            {
                args.Handled = true;
            };
        }
    }
}