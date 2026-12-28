using Household.Domain;
using Household.Imports;
using Household.Storage;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace Household.Desktop;

public partial class ReviewWindow : Window
{
    sealed record Statement(int Number, string Digest, string Label, PreviewRow[] Rows)
    {
        public IEnumerable<(int Sheet,int Row,string Fingerprint)> Mapping() =>
            Rows.Select(row => (row.Entry.Sheet, row.Entry.Row, row.Fingerprint()));
    }

    sealed record Line(PreviewRow Row, ReviewKey Key, ReviewChoice Choice, bool Linked, bool Possible)
    {
        public string Date => Row.Entry.Date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        public string Text => Row.Entry.Description;
        public FlowDirection Direction => Text.Any(c => c is >= '\u0590' and <= '\u05ff')
            ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        public string Amount => (Row.Entry.SignedAgorot / 100m).ToString("N2", CultureInfo.InvariantCulture);
        public string Location => $"Sheet {Key.Sheet}, row {Key.Row}";
        public string Label => Linked ? $"{Choice} · linked" : Possible ? $"{Choice} · check match" : Choice.ToString();
    }

    sealed record Candidate(Match Match)
    {
        public string Label => $"Saved statement {Match.FileNumber} · sheet {Match.Key.Sheet}, row {Match.Key.Row} · {Match.Choice}";
    }

    readonly ReviewJournal journal;
    readonly DesktopProfile profile;
    readonly PreviewBatch? preview;
    readonly bool readOnly;
    Statement? current;
    bool mapped;
    bool updating;

    internal ReviewWindow(DesktopProfile profile, ReviewJournal journal, PreviewBatch? batch, int selected,
        bool readOnly = false)
    {
        this.journal = journal;
        preview = batch;
        this.profile = profile;
        this.readOnly = readOnly;
        InitializeComponent();
        Title = profile.Title(Title);
        if (readOnly)
        {
            ReviewHelp.Text = "Archived original with local review choices. See the ledger for posted decisions.";
            SourceEditor.IsEnabled = false;
            Post.Visibility = PostStatus.Visibility = Visibility.Collapsed;
        }
        From.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent,
            new TextChangedEventHandler(EditPeriod));
        Until.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent,
            new TextChangedEventHandler(EditPeriod));

        var cycle = Cycle.For(DateOnly.FromDateTime(DateTime.Today));
        RangeStart.SelectedDate = AtMidnight(cycle.Start);
        RangeEnd.SelectedDate = AtMidnight(cycle.End);
        RefreshCoverage();

        var statements = batch?.Preview.Rows.GroupBy(row => row.Batch)
            .ToDictionary(group => group.Key, group =>
            {
                var rows = group.ToArray();
                var digest = batch.Preview.Digest(group.Key);
                var kind = rows[0].Entry.IsBank ? "Bank" : "Card";
                var name = batch.Results.FirstOrDefault(result => result.Batch == group.Key)?.Name;
                return new Statement(group.Key, digest, $"Preview {group.Key} · {kind} · {rows.Length} rows · {name}", rows);
            }) ?? [];
        if (statements.Count == 0)
        {
            FilePanel.Visibility = Visibility.Collapsed;
            Decisions.IsEnabled = false;
            Tabs.SelectedIndex = 1;
            Notice.Text = "Open an Excel statement to review its purchases.";
            return;
        }

        Files.ItemsSource = statements.Values;
        var next = statements.Values.FirstOrDefault(HasSavedPending);
        Files.SelectedItem = statements.GetValueOrDefault(selected) ?? next ?? statements.Values.First();
    }

    bool HasSavedPending(Statement statement)
    {
        var saved = journal.Find(statement.Digest);
        return saved != null && MappingValid(statement) &&
            saved.Items.Any(item => journal.Choice(item.Key) == ReviewChoice.Pending);
    }

    bool MappingValid(Statement statement)
    {
        try
        {
            journal.ValidateMapping(statement.Digest, statement.Mapping());
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.IO.InvalidDataException)
        {
            return false;
        }
    }

    static DateTime? AtMidnight(DateOnly? date) => date?.ToDateTime(TimeOnly.MinValue);

    void SelectFile(object sender, SelectionChangedEventArgs e)
    {
        if (Files.SelectedItem is Statement statement) DisplayStatement(statement);
    }

    void DisplayStatement(Statement statement)
    {
        updating = true;
        current = statement;
        var saved = journal.Find(statement.Digest);
        mapped = saved != null && MappingValid(statement);
        bool bank = statement.Rows[0].Entry.IsBank;
        var assigned = journal.Files.Select(file => file.Source).Where(source => source.Bank == bank).Distinct().ToList();
        int next = 1;
        while (assigned.Contains(new ReviewSource(bank,next))) next++;
        assigned.Add(new ReviewSource(bank,next));
        Slot.ItemsSource = assigned.OrderBy(source => source.Number).ToArray();
        Slot.SelectedItem = saved?.Source;
        Slot.IsEnabled = saved == null || (mapped && journal.CanChangeSource(statement.Digest));
        From.SelectedDate = AtMidnight(saved?.Start);
        Until.SelectedDate = AtMidnight(saved?.End);
        Register.IsEnabled = saved == null || mapped;
        var dates = statement.Rows.Select(row => row.Entry.Date);
        var activity = new Period(dates.Min(),dates.Max());
        string reference = saved == null ? "" :
            $"Saved statement {journal.Files.TakeWhile(file => file.Digest != statement.Digest).Count() + 1} · ";
        Observed.Text = reference + $"Observed activity {activity} · " + (saved?.Start is DateOnly start
            ? $"Confirmed coverage {new Period(start,saved.End!.Value)}"
            : saved == null ? "Awaiting source confirmation" : "Coverage dates unknown");
        Notice.Text = saved != null && !mapped
            ? "Saved rows no longer match this preview. Review and coverage editing are disabled for this file."
            : "";
        SearchBox.Clear();
        Pending.IsChecked = false;
        Overlap.SelectedIndex = 0;
        updating = false;
        RefreshRows();
    }

    void ClearDates(object sender, RoutedEventArgs e)
    {
        From.SelectedDate = Until.SelectedDate = null;
        From.Text = Until.Text = "";
    }

    static bool ReadDate(DatePicker picker, out DateOnly? value)
    {
        value = null;
        var editor = picker.Template?.FindName("PART_TextBox",picker) as TextBox;
        string text = editor?.Text ?? picker.Text;
        if (string.IsNullOrWhiteSpace(text)) return true;
        if (!DateTime.TryParse(text, CultureInfo.GetCultureInfo("en-GB"), DateTimeStyles.None, out var date))
            return false;
        value = DateOnly.FromDateTime(date);
        return true;
    }

    void SavePeriod(object sender, RoutedEventArgs e)
    {
        if (current is not Statement statement) return;
        if (Slot.SelectedItem is not ReviewSource source)
        {
            Notice.Text = "Select a source slot first.";
            return;
        }
        if (!ReadDate(From, out var start) || !ReadDate(Until, out var end) ||
            (start == null) != (end == null) || start > end)
        {
            Notice.Text = "Enter a valid start and end in order, or leave both dates blank.";
            return;
        }
        if (start is DateOnly first && end is DateOnly last &&
            !statement.Rows.Any(row => InPeriod(row.Entry.Date,first,last) ||
                InPeriod(row.Entry.DebitDate,first,last)))
        {
            Notice.Text = "No activity or value date falls in that range. Check the dates, or clear both for unknown coverage.";
            return;
        }
        if (!Save(() => journal.Register(statement.Digest,source,start,end,statement.Mapping()))) return;
        DisplayStatement(statement);
        RefreshCoverage();
        Notice.Text = start == null ? "Source saved with unknown coverage." : "Statement coverage saved.";
    }

    static bool InPeriod(DateOnly? date, DateOnly start, DateOnly end) => date >= start && date <= end;

    bool Ready()
    {
        if (!mapped || current == null) return false;
        var saved = journal.Find(current.Digest);
        return saved != null && Slot.SelectedItem is ReviewSource source && saved.Source == source &&
            ReadDate(From,out var start) && ReadDate(Until,out var end) && saved.Start == start && saved.End == end;
    }

    bool ReadyToPost() => From.SelectedDate.HasValue && Until.SelectedDate.HasValue
        && Ready() && current is Statement statement
        && journal.Find(statement.Digest) is { Start: not null, End: not null } saved
        && saved.Items.All(item => journal.Choice(item.Key) != ReviewChoice.Pending);

    void SaveToLedger(object sender, RoutedEventArgs e)
    {
        if (readOnly || !ReadyToPost() || current is not Statement statement || preview == null)
            return;
        try
        {
            var ledger = new LedgerWindow(profile, store =>
            {
                journal.RefreshLedgerProtection();
                return LedgerPosting.Save(store, journal, preview, statement.Number, profile.Inbox);
            }, posted =>
            {
                journal.RefreshLedgerProtection();
                return PostingSummary.Compare(journal, statement.Digest, posted);
            }) { Owner = this };
            ledger.ShowDialog();
            if (ledger.ReviewReconciled)
            {
                Close();
                return;
            }
            journal.RefreshLedgerProtection();
            DisplayStatement(statement);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            Notice.Text = "Could not open the local ledger folder. Check folder access.";
        }
    }

    void EditPeriod(object sender, RoutedEventArgs e)
    {
        if (!updating && mapped) UpdateSelection();
    }

    bool Save(Action action)
    {
        try { action(); return true; }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Notice.Text = "The change could not be saved. Reopen review to load the latest saved state.";
            return false;
        }
    }

    void ChangeFilter(object sender, RoutedEventArgs e)
    {
        if (!updating && Table != null && current != null) RefreshRows();
    }

    void NextPending(object sender, RoutedEventArgs e)
    {
        if (!mapped || current == null) return;
        var previous = (Table.SelectedItem as Line)?.Key;
        updating = true;
        SearchBox.Clear();
        Overlap.SelectedIndex = 0;
        updating = false;
        RefreshRows();
        var visible = Table.Items.Cast<Line>().ToArray();
        int start = Array.FindIndex(visible, row => row.Key == previous) + 1;
        var next = visible.Skip(start).Concat(visible.Take(start)).FirstOrDefault(row => row.Choice == ReviewChoice.Pending);
        if (next != null)
        {
            SelectLine(next);
            Table.CurrentItem = next;
            Table.Focus();
        }
    }

    void RefreshRows()
    {
        if (current is not Statement statement) return;
        var rows = statement.Rows.Select(row =>
        {
            ReviewKey key = new(statement.Digest,row.Entry.Sheet,row.Entry.Row);
            return new Line(row,key,mapped ? journal.Choice(key) : ReviewChoice.Pending,
                mapped && journal.Linked(key),mapped && journal.Possible(key));
        }).ToArray();
        string query = Household.Imports.Statements.Clean(SearchBox.Text);
        var visible = rows.Where(line => (!mapped || Pending.IsChecked != true || line.Choice == ReviewChoice.Pending)
            && (Overlap.SelectedIndex != 1 || line.Possible)
            && (Overlap.SelectedIndex != 2 || line.Linked)
            && line.Text.Contains(query,StringComparison.OrdinalIgnoreCase)).ToArray();
        Table.ItemsSource = visible;
        int pending = rows.Count(line => line.Choice == ReviewChoice.Pending);
        Next.IsEnabled = mapped && pending > 0;
        Overlap.IsEnabled = Pending.IsEnabled = mapped;
        Count.Text = mapped ? $"{visible.Length}/{rows.Length} shown · {pending} pending"
            : $"{visible.Length} shown";
        SelectLine(visible.FirstOrDefault(line => line.Choice == ReviewChoice.Pending) ?? visible.FirstOrDefault());
    }

    internal void SelectEvidence(ReviewKey key)
    {
        if (!readOnly || !mapped) throw new InvalidOperationException("Cannot inspect archived evidence.");
        var line = Table.Items.Cast<Line>().Single(item => item.Key == key);
        SelectLine(line);
        Loaded += (_, _) => Table.ScrollIntoView(line);
    }

    void SelectLine(Line? line)
    {
        Table.SelectedItem = line;
        if (line != null && IsVisible) Table.ScrollIntoView(line);
        UpdateSelection();
    }

    void ChooseRows(object sender, SelectionChangedEventArgs e) => UpdateSelection();

    void UpdateSelection()
    {
        if (Matches == null || Table == null) return;
        var rows = Table.SelectedItems.OfType<Line>().ToArray();
        bool ready = Ready();
        Post.IsEnabled = ReadyToPost() && !readOnly;
        PostStatus.Text = Post.IsEnabled ? "" : "Confirm the statement dates and review every row to save to the ledger.";
        Actions.IsEnabled = !readOnly && ready && rows.Length > 0;
        Selection.Text = readOnly ? ""
            : !mapped ? "Confirm the statement source to review its rows."
            : !ready ? "Source or dates have unsaved edits. Confirm them before reviewing."
            : rows.Any(row => row.Linked) ? $"{rows.Length} selected · Edits also update the decision on linked rows."
            : rows.Length == 0 ? "Select purchases to review."
            : $"{rows.Length} selected";
        Matches.ItemsSource = null;
        MatchPanel.Visibility = Visibility.Collapsed;
        Unlink.IsEnabled = !readOnly && ready && rows.Length == 1 && journal.CanUnlink(rows[0].Key);
        Unlink.Visibility = Unlink.IsEnabled ? Visibility.Visible : Visibility.Collapsed;
        if (readOnly || !ready || rows.Length != 1 || rows[0].Linked || !rows[0].Possible) return;
        var row = rows[0];
        if (row.Choice != ReviewChoice.Pending)
        {
            Selection.Text = "This row is separate. Undo its decision before linking it to an earlier purchase.";
            return;
        }

        var candidates = journal.Matches(row.Key).Select(match => new Candidate(match)).ToArray();
        if (candidates.Length == 0)
        {
            Selection.Text = "A similar earlier purchase is already used by another row of this statement.";
            return;
        }
        MatchPanel.Visibility = Visibility.Visible;
        Matches.ItemsSource = candidates;
        Matches.SelectedIndex = -1;
        Selection.Text = "Possible overlap. Link to share the earlier decision, or choose Shared or Personal to keep the rows separate.";
    }

    void Decide(object sender, RoutedEventArgs e)
    {
        if (readOnly || !Ready() || sender is not Button { Tag:string tag } || !Enum.TryParse(tag,out ReviewChoice choice)) return;
        var keys = Table.SelectedItems.OfType<Line>().Select(line => line.Key).ToArray();
        if (keys.Length == 0 || !Save(() => journal.Decide(keys,choice))) return;
        RefreshRows();
        Notice.Text = choice == ReviewChoice.Pending ? "Selection returned to pending." : "Review saved.";
    }

    void LinkMatch(object sender, RoutedEventArgs e)
    {
        if (readOnly || !Ready() || Table.SelectedItems.Count != 1 || Table.SelectedItem is not Line row) return;
        if (Matches.SelectedItem is not Candidate candidate)
        {
            Notice.Text = "Select an earlier source row to link.";
            return;
        }
        if (!Save(() => journal.Link(row.Key,candidate.Match.Movement))) return;
        RefreshRows();
        Notice.Text = "Purchase linked to the earlier row. Both rows share one decision.";
    }

    void UnlinkMatch(object sender, RoutedEventArgs e)
    {
        if (readOnly || !Ready() || Table.SelectedItems.Count != 1 || Table.SelectedItem is not Line row ||
            !journal.CanUnlink(row.Key) || !Save(() => journal.Link(row.Key,null))) return;
        RefreshRows();
        Notice.Text = "Link removed. The unlinked row is pending.";
    }

    void CheckPeriod(object sender, RoutedEventArgs e) => RefreshCoverage();

    void RefreshCoverage()
    {
        if (!ReadDate(RangeStart, out var start) || !ReadDate(RangeEnd, out var end) ||
            start == null || end == null || start > end)
        {
            Coverage.Text = "Enter a valid start and end in order.";
            return;
        }
        var period = new Period(start.Value,end.Value);
        var sources = journal.Files.GroupBy(file => file.Source)
            .OrderByDescending(group => group.Key.Bank).ThenBy(group => group.Key.Number).ToArray();
        Coverage.Text = sources.Length == 0 ? "No sources confirmed." : string.Join("\n\n", sources.Select(group =>
        {
            int unknown = group.Count(file => file.Start == null);
            var gaps = journal.Gaps(group.Key,period);
            var status = gaps.Count == 0 ? "Fully covered" : $"Missing {string.Join(", ",gaps)}";
            return $"{group.Key} · {status}" + (unknown == 0 ? "" : $" · {unknown} with unknown dates");
        }));
    }

    public bool CheckReview(bool resume)
    {
        Measure(new Size(1030,810));
        Arrange(new Rect(0,0,1030,810));
        UpdateLayout();
        if (current is not Statement) return false;
        if (resume)
        {
            if (Table.SelectedItem is not Line { Text:"קפה", Choice:ReviewChoice.Pending }) return false;
            if (From.SelectedDate != new DateTime(2026,11,1) || Until.SelectedDate != new DateTime(2026,11,30)) return false;
        }
        else
        {
            Slot.SelectedIndex = 0;
            From.SelectedDate = new DateTime(2026,11,1);
            Until.SelectedDate = new DateTime(2026,11,30);
            Register.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (!Ready()) return false;
            Until.SelectedDate = new DateTime(2026,11,29);
            if (Ready() || Actions.IsEnabled) return false;
            Until.SelectedDate = new DateTime(2026,11,30);
            if (!Ready()) return false;
        }

        RangeStart.SelectedDate = new DateTime(2026,11,1);
        RangeEnd.SelectedDate = new DateTime(2026,11,30);
        CheckPeriod(this,new RoutedEventArgs());
        if (!Coverage.Text.Contains("Fully covered",StringComparison.Ordinal)) return false;
        SearchBox.Text = "מכולת";
        if (Table.Items.Count != 1 || Table.SelectedItem is not Line { Direction:FlowDirection.RightToLeft } line)
            return false;
        if (resume) return line.Choice == ReviewChoice.Shared;

        var share = Actions.Children.OfType<Button>().First(button => Equals(button.Tag,"Shared"));
        share.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        SearchBox.Clear();
        return Table.SelectedItem is Line { Text:"קפה", Choice:ReviewChoice.Pending } &&
            journal.Choice(line.Key) == ReviewChoice.Shared;
    }

    internal bool CheckInspection() =>
        Table.SelectedItems.Count == 1 && Table.SelectedItem is Line { Text: "מכולת", Choice: ReviewChoice.Shared }
        && !Actions.IsEnabled && !SourceEditor.IsEnabled && !Post.IsEnabled;

    internal int CheckLedgerReadiness()
    {
        if (!Ready() || ReadyToPost() || Post.IsEnabled) return 4;
        Overlap.SelectedIndex = 1;
        if (Table.Items.Count != 0 || !Next.IsEnabled) return 9;
        Next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (SearchBox.Text.Length != 0 || Overlap.SelectedIndex != 0) return 10;
        if (Table.SelectedItem is not Line { Choice: ReviewChoice.Pending }) return 5;
        var personal = Actions.Children.OfType<Button>().First(button => Equals(button.Tag,"Personal"));
        personal.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (!ReadyToPost() || !Post.IsEnabled) return 6;
        Until.SelectedDate = null;
        return ReadyToPost() ? 7 : Post.IsEnabled ? 8 : 0;
    }
}
