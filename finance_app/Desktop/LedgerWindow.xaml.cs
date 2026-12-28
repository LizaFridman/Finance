using System.ComponentModel;
using System.Globalization;
using System.Windows;
using Household.Storage;
using Microsoft.Win32;

namespace Household.Desktop;

public partial class LedgerWindow : Window
{
    sealed record Row(LedgerLine Line)
    {
        public string Source => Line.Source.ToString();
        public string Activity => Line.Date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        public string Debit => Line.DebitDate?.ToString("dd MMM yyyy", CultureInfo.InvariantCulture) ?? "—";
        public string Amount => (Line.SignedAgorot / 100m).ToString("+#,##0.00;-#,##0.00;0.00", CultureInfo.InvariantCulture);
        public ReviewChoice Choice => Line.Choice;
        public int EvidenceCount => Line.EvidenceCount;
    }

    readonly DesktopProfile profile;
    readonly string directory;
    readonly string reviewDirectory;
    readonly Func<LedgerStore, PostResult>? save;
    readonly Func<IEnumerable<LedgerLine>, PostingSummary>? summarize;
    LedgerStore? store;
    readonly bool unlockForReview;
    bool reviewReconciled;
    internal Household.Imports.PreviewBatch? Reopened { get; private set; }
    internal bool ReviewReconciled => reviewReconciled;
    bool busy;
    bool exists;
    LedgerLine[] movements = [];
    bool updatingFilters;
    sealed record ActivityMonth(DateOnly Start)
    {
        public override string ToString() => Start.ToString("MMM yyyy", CultureInfo.InvariantCulture);
    }

    internal LedgerWindow(DesktopProfile profile, bool unlockForReview) : this(profile)
    {
        this.unlockForReview = unlockForReview;
        Prompt.Text = "Unlock the ledger to load and protect posted statement identities before opening review.";
    }

    internal LedgerWindow(DesktopProfile profile, Func<LedgerStore, PostResult>? save = null,
        Func<IEnumerable<LedgerLine>, PostingSummary>? summarize = null)
    {
        this.profile = profile;
        directory = profile.Ledger;
        reviewDirectory = profile.Review;
        this.save = save;
        this.summarize = summarize;
        InitializeComponent();
        Title = profile.Title(Title);
        Post.Visibility = save == null ? Visibility.Collapsed : Visibility.Visible;
        RefreshCredentials();
    }

    void RefreshCredentials()
    {
        exists = LedgerStore.Exists(directory);
        Prompt.Text = exists ? "Enter the ledger password to unlock, or the backup password to verify a copy without restoring it."
            : "To verify or restore a backup, enter its password in the first field only. To create a ledger, enter a new password of at least 12 characters twice. Keep it for recovery.";
        Access.Content = exists ? "_Unlock ledger" : "_Create ledger";
        Restore.Visibility = exists ? Visibility.Collapsed : Visibility.Visible;
        ConfirmFields.Visibility = exists ? Visibility.Collapsed : Visibility.Visible;
    }

    async void AccessLedger(object sender, RoutedEventArgs e)
    {
        string password = Password.Password;
        if (password.Length == 0 || (!exists && (password.Length < 12 || password != Confirmation.Password)))
        {
            Notice.Text = exists ? "Enter the ledger password." : "Enter matching passwords of at least 12 characters.";
            return;
        }
        ClearPasswords();
        await Run(async () =>
        {
            (store,reviewReconciled) = await Task.Run(() =>
            {
                var active = exists ? LedgerStore.Open(directory, password) : LedgerStore.Create(directory, password);
                try
                {
                    var review = active.RestorePostedReview(reviewDirectory);
                    return (active, review.ReconciledDifferentCheckpoint);
                }
                catch
                {
                    active.Dispose();
                    throw;
                }
            });
            Credentials.Visibility = Visibility.Collapsed;
            LedgerActions.Visibility = Visibility.Visible;
            await RefreshRows();
            if (reviewReconciled)
            {
                Post.IsEnabled = false;
                Notice.Text = "Posted review recovered. A protected copy of the earlier checkpoint was kept. Reopen review to continue.";
            }
        }, exists ? "Could not unlock the ledger. Check the password and local folder access."
            : "Could not create the ledger. Check local folder access.");
        if (unlockForReview && store != null) Close();
    }

    static string DescribeBackup(BackupSummary summary)
    {
        string activity = summary.FirstActivity == null ? "No posted activity."
            : FormattableString.Invariant($"Activity dates: {summary.FirstActivity:dd MMM yyyy} – {summary.LastActivity:dd MMM yyyy}");
        return $"Statements: {summary.Statements}     Movements: {summary.Movements}\n" +
            $"Evidence rows: {summary.EvidenceRows}     Posted decisions: {summary.Decisions}\n{activity}";
    }

    internal bool CheckBackupControls()
    {
        Measure(new Size(760, 500));
        Arrange(new Rect(0, 0, 760, 500));
        UpdateLayout();
        var start = new DateOnly(2026, 11, 1);
        return Verify is { Focusable: true, IsEnabled: true, Visibility: Visibility.Visible }
            && Restore is { Focusable: true, IsEnabled: true, Visibility: Visibility.Visible }
            && DescribeBackup(new(1, 3, 3, 3, start, start.AddDays(4))).Contains("01 Nov 2026 – 05 Nov 2026")
            && DescribeBackup(new(0, 0, 0, 0, null, null)).Contains("No posted activity");
    }

    async void CheckBackup(object sender, RoutedEventArgs e)
    {
        bool restore = sender == Restore;
        if (busy || store != null || (restore && exists)) return;
        if (Password.Password.Length == 0)
        {
            Notice.Text = "Enter the backup’s ledger password.";
            Password.Focus();
            return;
        }
        var dialog = new OpenFolderDialog { Title = "Select the ledger-backup-* folder" };
        if (dialog.ShowDialog(this) != true) return;
        string folder = dialog.FolderName;
        string password = Password.Password;
        ClearPasswords();
        await Run(async () =>
        {
            Notice.Text = "Checking the encrypted ledger and all linked archives…";
            if (!restore)
            {
                var summary = await Task.Run(() => LedgerStore.VerifyBackup(folder, password));
                MessageBox.Show(this, DescribeBackup(summary) +
                    "\n\nThe ledger and linked archives passed verification. Check that this is the intended backup.",
                    profile.Title("Backup verified"), MessageBoxButton.OK, MessageBoxImage.Information);
                Notice.Text = "Backup verified. No ledger was restored.";
                return;
            }
            bool restored = await Task.Run(() => LedgerStore.RestoreIfConfirmed(folder, directory, password, summary =>
            {
                bool approved = Dispatcher.Invoke(() => MessageBox.Show(this, DescribeBackup(summary) +
                    "\n\nRestore this verified copy into the empty local ledger folder? Unposted reviews are outside this backup.",
                    profile.Title("Restore ledger"), MessageBoxButton.YesNo, MessageBoxImage.Question,
                    MessageBoxResult.No) == MessageBoxResult.Yes);
                if (!approved) return false;
                ReviewJournal.RequireLedgerCheck(reviewDirectory);
                return true;
            }));
            RefreshCredentials();
            Notice.Text = restored ? "Backup verified and restored. Unlock the ledger to open its posted review."
                : "Restore cancelled. No ledger was restored.";
        }, restore ? "Could not restore. Check the backup folder, password, free space and empty ledger destination."
            : "Could not verify. Check the complete backup folder, password and free space. Keep the original backup.");
        Password.Focus();
    }

    async void BackupLedger(object sender, RoutedEventArgs e)
    {
        if (store is not LedgerStore active) return;
        var dialog = new OpenFolderDialog { Title = "Choose where to put the encrypted backup" };
        if (dialog.ShowDialog(this) != true) return;
        await Run(async () =>
        {
            string backup = await Task.Run(() => active.Backup(dialog.FolderName));
            Notice.Text = $"Encrypted backup created in {System.IO.Path.GetFileName(backup)}. Keep this entire folder and store the password separately.";
        }, "Could not create the backup. Check the selected folder and available space.");
    }

    async void PostStatement(object sender, RoutedEventArgs e)
    {
        if (store is not LedgerStore active || save is not { } post || summarize == null) return;
        PostingSummary summary;
        try { summary = summarize(movements); }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Notice.Text = "Review changed. Reopen the statement before posting.";
            return;
        }
        string intro = FormattableString.Invariant($"{summary.Source} · {summary.Start:dd MMM yyyy} – {summary.End:dd MMM yyyy}\n") +
            $"Shared {summary.Shared} · Personal {summary.Personal} · Excluded {summary.Excluded}\n" +
            $"New movements {summary.Added} · Existing {summary.Existing} · Changed decisions {summary.Changed}\n\n";
        if (summary.PossibleSeparate > 0)
            intro += $"{summary.PossibleSeparate} possible matches will be saved separately. Choose No to check links first.\n\n";
        if (MessageBox.Show(this, intro +
            "Confirm that the original contains no access keys or government IDs. Saving retains an encrypted copy. " +
            "The app will try to remove the matching unencrypted copy from the Finance Inbox after the save is verified. " +
            "Review other locations for plaintext copies.",
            "Save reviewed statement", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;
        await Run(async () =>
        {
            var result = await Task.Run(() => post(active));
            Post.IsEnabled = result.BackupFailed || result.InboxRetained;
            await RefreshRows();
            Notice.Text = result.InboxRemoved ? "Statement saved. The matching Inbox copy was removed."
                : result.InboxRetained ? "Statement saved. Check the Inbox for a remaining unencrypted copy."
                : "Statement saved. Check for unencrypted copies in your other folders.";
            if (result.BackupFailed) Notice.Text += " Automatic backup failed. Save the statement again to retry.";
        }, "Could not finish saving the statement. Check the ledger and original statement before trying again.");
    }

    async void OpenArchivedReview(object sender, RoutedEventArgs e)
    {
        if (store is not LedgerStore active || Statements.SelectedItem is not ArchivedStatement statement) return;
        await Run(async () =>
        {
            var preview = await Task.Run(() => LedgerPosting.Preview(active, statement.Digest));
            if (save == null)
            {
                Reopened = preview;
                return;
            }
            new ReviewWindow(profile, new ReviewJournal(reviewDirectory), preview, 0, readOnly: true)
                { Owner = this }.ShowDialog();
            Notice.Text = "Archived statement opened for inspection.";
        }, "Could not open the archived statement or its saved review.");
        if (Reopened != null) Close();
    }

    void SelectMovement(object sender, System.Windows.Controls.SelectionChangedEventArgs e) =>
        Details.IsEnabled = Rows.SelectedItem is Row;

    async void ShowHistory(object sender, RoutedEventArgs e)
    {
        if (store is not LedgerStore active || Rows.SelectedItem is not Row row) return;
        string previousNotice = Notice.Text;
        await Run(async () =>
        {
            var details = await Task.Run(() => active.Details(row.Line.Movement));
            var dialog = new MovementWindow(profile, $"{row.Source} · {row.Activity} · ₪{row.Amount} · {row.Choice}",
                details, Statements.Items.Cast<ArchivedStatement>()) { Owner = this };
            if (dialog.ShowDialog() == true && dialog.Selected is ReviewKey key)
            {
                var preview = await Task.Run(() => LedgerPosting.Preview(active, key.Digest));
                var review = new ReviewWindow(profile, new ReviewJournal(reviewDirectory), preview, 1, readOnly: true)
                    { Owner = this };
                review.SelectEvidence(key);
                review.ShowDialog();
            }
            // Inspecting a row must not dismiss a backup or Inbox warning.
            Notice.Text = previousNotice;
        }, "Could not load this row’s history or archived evidence. Reopen the ledger and check the selected row.");
        Details.Focus();
    }

    async Task RefreshRows()
    {
        if (store is not LedgerStore active) return;
        var (rows, statements) = await Task.Run(() => (
            active.Lines().ToArray(),
            active.Digests().Select((digest, index) => new ArchivedStatement(digest, $"Archive {index + 1}")).ToArray()));
        SetMovements(rows);
        Statements.ItemsSource = statements;
        Statements.SelectedIndex = statements.Length == 0 ? -1 : 0;
        OpenArchive.IsEnabled = statements.Length > 0;
        Notice.Text = rows.Length == 0 ? "No rows saved yet." : $"{rows.Length} saved rows";
    }

    void SetMovements(LedgerLine[] rows)
    {
        movements = rows;
        updatingFilters = true;
        SourceFilter.ItemsSource = new object[] { "All sources" }.Concat(rows.Select(x => x.Source).Distinct().Cast<object>());
        MonthFilter.ItemsSource = new object[] { "All activity months" }.Concat(rows
            .Select(x => new DateOnly(x.Date.Year, x.Date.Month, 1)).Distinct().OrderDescending().Select(d => new ActivityMonth(d)));
        ChoiceFilter.ItemsSource = new object[] { "All decisions", ReviewChoice.Shared, ReviewChoice.Personal, ReviewChoice.Excluded };
        Filters.Visibility = rows.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        ResetFilters();
    }

    void ClearFilters(object sender, RoutedEventArgs e) => ResetFilters();

    void ResetFilters()
    {
        updatingFilters = true;
        SourceFilter.SelectedIndex = MonthFilter.SelectedIndex = ChoiceFilter.SelectedIndex = 0;
        Multiple.IsChecked = false;
        updatingFilters = false;
        UpdateReport();
    }

    void FilterRows(object sender, RoutedEventArgs e)
    {
        if (!updatingFilters) UpdateReport();
    }

    void UpdateReport()
    {
        var report = LedgerReport.Filter(movements, SourceFilter.SelectedItem as ReviewSource?,
            ChoiceFilter.SelectedItem as ReviewChoice?, (MonthFilter.SelectedItem as ActivityMonth)?.Start, Multiple.IsChecked == true);
        Rows.ItemsSource = report.Rows.Select(x => new Row(x)).ToArray();
        Rows.SelectedIndex = report.Rows.Length == 0 ? -1 : 0;
        Totals.Text = report.Rows.Length == 0 ? "No posted movements match these filters."
            : FormattableString.Invariant($"{report.Rows.Length}/{movements.Length} movements · {report.EvidenceRows} evidence rows · Out ₪{report.Outflows:N2} · In ₪{report.Inflows:N2}");
    }

    internal bool CheckFilters()
    {
        DateOnly day = new(2026, 11, 1);
        SetMovements([new(Guid.NewGuid(), new(true, 1), day, null, -1000, ReviewChoice.Shared, 2),
            new(Guid.NewGuid(), new(false, 1), day.AddMonths(1), null, 300, ReviewChoice.Excluded, 1)]);
        ChoiceFilter.SelectedIndex = 1;
        if (Rows.Items.Count != 1 || !Totals.Text.Contains("10.00")) return false;
        MonthFilter.SelectedIndex = 1;
        if (Rows.Items.Count != 0 || Details.IsEnabled) return false;
        ResetFilters();
        return Rows.Items.Count == 2 && Details.IsEnabled && Totals.Text.Contains("3 evidence rows");
    }

    void ClearPasswords()
    {
        Password.Clear();
        Confirmation.Clear();
    }

    async Task Run(Func<Task> operation, string failure)
    {
        busy = true;
        Controls.IsEnabled = false;
        Notice.Text = "Working…";
        try { await operation(); }
        catch (Exception error) when (error is not OutOfMemoryException) { Notice.Text = failure; }
        finally
        {
            Controls.IsEnabled = true;
            busy = false;
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = busy;
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        ClearPasswords();
        store?.Dispose();
        base.OnClosed(e);
    }
}
