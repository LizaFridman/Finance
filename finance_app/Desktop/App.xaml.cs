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
            var scratch=System.IO.Directory.CreateTempSubdirectory("household-smoke-");
            bool passed=false;
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                using(var first=new MainWindow(true,scratch.FullName))
                    passed=first.CheckLayout(false);
                using(var reopened=new MainWindow(true,scratch.FullName))
                    passed=passed && reopened.CheckLayout(true);
            }
            catch { passed=false; }
            finally
            {
                foreach(var name in new[]{"practice.db","practice.key","practice.db-journal"})
                    System.IO.File.Delete(System.IO.Path.Combine(scratch.FullName,name));
                scratch.Delete();
            }
            Shutdown(passed ? 0 : 2);
            return;
        }
        new MainWindow().Show();
    }
}
