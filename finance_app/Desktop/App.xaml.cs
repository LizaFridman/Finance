using System.IO;
using System.Reflection;
using System.Windows;
using Household.Imports;
using Household.Storage;
namespace Household.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var mode = DesktopProfile.Parse(e.Args);
        if (mode == LaunchMode.Invalid)
        {
            Shutdown(64);
            return;
        }
        string? kitId = typeof(App).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .SingleOrDefault(attribute => attribute.Key == "RehearsalKit")?.Value;
        if (kitId != null && !CheckKitId(kitId))
        {
            if (mode != LaunchMode.SelfCheck)
                MessageBox.Show("Kit-ID.txt is missing or does not match this app. Extract the complete kit into a fresh folder.",
                    "Rehearsal kit unavailable", MessageBoxButton.OK, MessageBoxImage.Warning);
            Shutdown(64);
            return;
        }
        if (mode == LaunchMode.SelfCheck)
        {
            // No visible window or user data during package validation.
            var scratch=Directory.CreateTempSubdirectory("household-smoke-");
            var profile=DesktopProfile.Local(scratch.FullName, rehearsal:true, kitId);
            bool passed=false;
            int ledgerStatus=3;
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                passed=CheckProfiles(scratch.FullName) && (kitId == null ||
                    DesktopProfile.Local(scratch.FullName, rehearsal:false, kitId) == profile);
                using(var first=new MainWindow(profile,checking:true))
                    passed=passed && IsRehearsal(first) && first.CheckLayout(false);
                using(var reopened=new MainWindow(profile,checking:true))
                    passed=passed && reopened.CheckLayout(true);
                var ledger=new LedgerWindow(profile);
                passed=passed && IsRehearsal(ledger) && ledger.CheckBackupControls() && ledger.CheckFilters();
                ledger.Close();
                DateOnly start = new(2026, 11, 1);
                var history = new MovementWindow(profile, "Bank 1 · 01 Nov 2026 · ₪-10.00 · Shared",
                    new MovementDetails(
                        [new(new("B", 1, 2), start, start.AddDays(29)), new(new("C", 1, 4), start, start.AddDays(29))],
                        [new(null, ReviewChoice.Personal, DateTimeOffset.UnixEpoch),
                         new(ReviewChoice.Personal, ReviewChoice.Shared, DateTimeOffset.UnixEpoch.AddDays(1))]),
                    [new("A", "Statement 1"), new("B", "Statement 2"), new("C", "Statement 3")]);
                passed = passed && IsRehearsal(history) && history.CheckDetails();
                history.Close();
                var file=Path.Combine(scratch.FullName,"sample.xls");
                File.WriteAllText(file,"""
                    <table><tr><th>תאריך</th><th>תאריך ערך</th><th>תיאור</th><th>אסמכתא</th>
                    <th>בחובה</th><th>בזכות</th><th>היתרה בש"ח</th><th></th><th></th></tr>
                    <tr><td>01/11/2026</td><td>01/11/2026</td><td>מכולת</td><td></td>
                    <td>10</td><td></td><td>120</td><td></td><td></td></tr>
                    <tr><td>02/11/2026</td><td>02/11/2026</td><td>קפה</td><td></td>
                    <td>20</td><td></td><td>100</td><td></td><td></td></tr></table>
                    """);
                foreach(bool resume in new[]{false,true})
                {
                    var window=new ReviewWindow(profile,new ReviewJournal(profile.Review),PreviewBatch.Read([file]),1);
                    passed=passed && IsRehearsal(window) && window.CheckReview(resume);
                    if (resume) ledgerStatus=window.CheckLedgerReadiness();
                    window.Close();
                }
                var archived = PreviewBatch.Read([file]);
                var inspection = new ReviewWindow(profile, new ReviewJournal(profile.Review), archived, 1, readOnly: true);
                inspection.SelectEvidence(new ReviewKey(archived.Preview.Digest(1), 1, 2));
                passed = passed && inspection.CheckInspection();
                inspection.Close();
            }
            catch { passed=false; }
            finally
            {
                DeleteCheckFiles(profile.Practice, "practice.db", "practice.key", "practice.db-journal");
                DeleteCheckFiles(profile.Review, "review.v1", "review.v1.lock", "review.v1.previous");
                if (Directory.Exists(profile.Root)) Directory.Delete(profile.Root);
                if (kitId != null && Directory.Exists(Path.GetDirectoryName(profile.Root)))
                    Directory.Delete(Path.GetDirectoryName(profile.Root)!);
                File.Delete(Path.Combine(scratch.FullName,"sample.xls"));
                scratch.Delete();
            }
            Shutdown(!passed ? 2 : ledgerStatus);
            return;
        }
        var localData=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        new MainWindow(DesktopProfile.Local(localData, mode == LaunchMode.Rehearsal, kitId)).Show();
    }

    static bool CheckKitId(string kitId)
    {
        try
        {
            var file = new FileInfo(Path.Combine(AppContext.BaseDirectory, "..", "Kit-ID.txt"));
            return DesktopProfile.ValidKit(kitId) && file.Length <= 64 && File.ReadAllText(file.FullName).Trim() == kitId;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    static bool IsRehearsal(Window window) =>
        window.Title.StartsWith("REHEARSAL · Synthetic files only · ", StringComparison.Ordinal);

    static void DeleteCheckFiles(string directory, params string[] names)
    {
        if (!Directory.Exists(directory)) return;
        foreach (string name in names)
            File.Delete(Path.Combine(directory, name));
        Directory.Delete(directory);
    }

    static bool CheckProfiles(string localData)
    {
        var standard = DesktopProfile.Local(localData, rehearsal:false);
        var rehearsal = DesktopProfile.Local(localData, rehearsal:true);
        return DesktopProfile.Parse([]) == LaunchMode.Standard
            && DesktopProfile.Parse(["--rehearsal"]) == LaunchMode.Rehearsal
            && DesktopProfile.Parse(["--self-check"]) == LaunchMode.SelfCheck
            && DesktopProfile.Parse(["--unknown"]) == LaunchMode.Invalid
            && DesktopProfile.Parse(["--self-check", "--rehearsal"]) == LaunchMode.Invalid
            && Path.GetRelativePath(localData, standard.Root) == "HouseholdFinance"
            && Path.GetRelativePath(localData, rehearsal.Root) == "HouseholdFinanceRehearsal"
            && standard.Title("Test") == "Test"
            && new[] { rehearsal.Inbox, rehearsal.Ledger, rehearsal.Practice, rehearsal.Review }
                .Select(path => Path.GetRelativePath(rehearsal.Root, path))
                .SequenceEqual(new[] { "Inbox", "Ledger", "Practice", "Review" });
    }
}
