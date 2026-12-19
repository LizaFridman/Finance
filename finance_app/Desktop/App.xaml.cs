using System.Windows;
namespace Household.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Contains("--self-check"))
        {
            // No visible window or user data during package validation.
            using var window=new MainWindow(true);
            Shutdown(window.CheckLayout() ? 0 : 2);
            return;
        }
        new MainWindow().Show();
    }
}
