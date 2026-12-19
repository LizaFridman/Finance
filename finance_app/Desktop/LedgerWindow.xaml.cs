using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using Household.Storage;
using Microsoft.Win32;

namespace Household.Desktop;

public partial class LedgerWindow : Window
{
    sealed record ArchivedStatement(string Digest, string Label);

    sealed record Row(LedgerLine Line)
    {
        public string Source => Line.Source.ToString();
        public string Activity => Line.Date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        public string Debit => Line.DebitDate?.ToString("dd MMM yyyy", CultureInfo.InvariantCulture) ?? "—";
        public string Amount => (Line.SignedAgorot / 100m).ToString("+#,##0.00;-#,##0.00;0.00", CultureInfo.InvariantCulture);
        public ReviewChoice Choice => Line.Choice;
        public int EvidenceCount => Line.EvidenceCount;
    }

    static readonly string AppFolder = Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "HouseholdFinance");
    readonly string directory = Path.Combine(AppFolder, "Ledger");
    readonly string reviewDirectory = Path.Combine(AppFolder, "Review");
    readonly Func<LedgerStore, PostResult>? save;
    LedgerStore? store;
    readonly bool unlockForReview;
    bool reviewReconciled;
    internal Household.Imports.PreviewBatch? Reopened { get; private set; }
    internal bool ReviewReconciled => reviewReconciled;
    bool busy;
    bool exists;

    public LedgerWindow() : this(null) { }

    internal LedgerWindow(bool unlockForReview) : this(null)
    {
        this.unlockForReview = unlockForReview;
        Prompt.Text = "Unlock the ledger to load and protect posted statement identities before opening review.";
    }

    internal LedgerWindow(Func<LedgerStore, PostResult>? save)
    {
        this.save = save;
        InitializeComponent();
        Post.Visibility = save == null ? Visibility.Collapsed : Visibility.Visible;
        RefreshCredentials();
    }

    void RefreshCredentials()
    {
        exists = LedgerStore.Exists(directory);
        Prompt.Text = exists ? "Enter the password for this PC’s ledger."
            : "Create a ledger with a password of at least 12 characters. Keep the password for recovery. To restore, enter the backup’s password in the first field.";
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

    async void RestoreLedger(object sender, RoutedEventArgs e)
    {
        if (Password.Password.Length == 0)
        {
            Notice.Text = "Enter the backup’s ledger password.";
            return;
        }
        var dialog = new OpenFolderDialog { Title = "Choose the encrypted backup folder" };
        if (dialog.ShowDialog(this) != true) return;
        if (MessageBox.Show(this, "Restore this backup into the local ledger folder? The destination must be empty.",
            "Restore ledger", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;
        string password = Password.Password;
        ClearPasswords();
        await Run(async () =>
        {
            await Task.Run(() =>
            {
                ReviewJournal.RequireLedgerCheck(reviewDirectory);
                LedgerStore.Restore(dialog.FolderName, directory, password);
            });
            RefreshCredentials();
            Notice.Text = "Backup verified and restored. Unlock the ledger to open its posted review.";
        }, "Could not restore the backup. Check the backup folder, password and that the local ledger folder is empty.");
    }

    async void BackupLedger(object sender, RoutedEventArgs e)
    {
        if (store is not LedgerStore active) return;
        var dialog = new OpenFolderDialog { Title = "Choose where to put the encrypted backup" };
        if (dialog.ShowDialog(this) != true) return;
        await Run(async () =>
        {
            await Task.Run(() => active.Backup(dialog.FolderName));
            Notice.Text = "Encrypted backup created in the selected folder. Keep your ledger password for recovery.";
        }, "Could not create the backup. Check the selected folder and available space.");
    }

    async void PostStatement(object sender, RoutedEventArgs e)
    {
        if (store is not LedgerStore active || save is not { } post) return;
        if (MessageBox.Show(this,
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
            new ReviewWindow(new ReviewJournal(reviewDirectory), preview, 0, readOnly: true)
                { Owner = this }.ShowDialog();
            Notice.Text = "Archived statement opened for inspection.";
        }, "Could not open the archived statement or its saved review.");
        if (Reopened != null) Close();
    }

    async Task RefreshRows()
    {
        if (store is not LedgerStore active) return;
        var (rows, statements) = await Task.Run(() => (
            active.Lines().Select(line => new Row(line)).ToArray(),
            active.Digests().Select((digest, index) => new ArchivedStatement(digest, $"Statement {index + 1}")).ToArray()));
        Rows.ItemsSource = rows;
        Statements.ItemsSource = statements;
        Statements.SelectedIndex = statements.Length == 0 ? -1 : 0;
        Notice.Text = rows.Length == 0 ? "No rows saved yet." : $"{rows.Length} saved rows";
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
