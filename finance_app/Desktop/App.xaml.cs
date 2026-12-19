using System.Windows;
using Household.Imports;
using Household.Storage;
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
            int ledgerStatus=3;
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                using(var first=new MainWindow(true,scratch.FullName))
                    passed=first.CheckLayout(false);
                using(var reopened=new MainWindow(true,scratch.FullName))
                    passed=passed && reopened.CheckLayout(true);
                var file=System.IO.Path.Combine(scratch.FullName,"sample.xls");
                System.IO.File.WriteAllText(file,"""
                    <table><tr><th>תאריך</th><th>תאריך ערך</th><th>תיאור</th><th>אסמכתא</th>
                    <th>בחובה</th><th>בזכות</th><th>היתרה בש"ח</th><th></th><th></th></tr>
                    <tr><td>01/11/2026</td><td>01/11/2026</td><td>מכולת</td><td></td>
                    <td>10</td><td></td><td>120</td><td></td><td></td></tr>
                    <tr><td>02/11/2026</td><td>02/11/2026</td><td>קפה</td><td></td>
                    <td>20</td><td></td><td>100</td><td></td><td></td></tr></table>
                    """);
                foreach(bool resume in new[]{false,true})
                {
                    var window=new ReviewWindow(new ReviewJournal(scratch.FullName),PreviewBatch.Read([file]),1,scratch.FullName);
                    passed=passed && window.CheckReview(resume);
                    if (resume) ledgerStatus=window.CheckLedgerReadiness();
                    window.Close();
                }
            }
            catch { passed=false; }
            finally
            {
                foreach(var name in new[]{"practice.db","practice.key","practice.db-journal",
                    "review.v1","review.v1.lock","review.v1.previous","sample.xls"})
                    System.IO.File.Delete(System.IO.Path.Combine(scratch.FullName,name));
                scratch.Delete();
            }
            Shutdown(!passed ? 2 : ledgerStatus);
            return;
        }
        new MainWindow().Show();
    }
}
