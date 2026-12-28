using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Household.Domain;
using Household.Imports;
using Household.Storage;
using Microsoft.Win32;

namespace Household.Desktop;

public partial class MainWindow : Window, IDisposable
{
    sealed record Line(Entry Source, string Decision, int Batch=0, long PersonalPart=0)
    {
        public string Description => Source.Description;
        public string Activity => Source.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        public string Debit => Source.DebitDate?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "—";
        public string Amount => (Source.SignedAgorot/100m).ToString("N2",CultureInfo.InvariantCulture);
        public FlowDirection Direction => Description.FirstOrDefault(char.IsLetter) is >= '\u0590' and <= '\u05ff'
            ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
    }
    readonly Vault? store;
    readonly DesktopProfile profile;
    readonly Inbox inbox;
    readonly DispatcherTimer monitor=new() { Interval=TimeSpan.FromSeconds(3) };
    PreviewBatch? downloads;
    PreviewBatch? displayed;
    bool scanning;
    readonly Entry[] sample = [
        new(1,1,new(2026,1,8),new(2026,1,15),"מכולת השכונה", -35000,"ILS",""),
        new(1,2,new(2026,1,9),new(2026,1,15),"חנות לחיות • Cats", -12000,"ILS",""),
        new(1,3,new(2026,1,10),new(2026,1,15),"Coffee • קפה", -1850,"ILS","")
    ];
    List<Line> lines=[];
    bool preview, busy;
    string summary="";
    internal MainWindow(DesktopProfile profile,bool checking=false)
    {
        this.profile=profile;
        inbox=new Inbox(profile.Inbox);
        InitializeComponent();
        Title=profile.Title(Title);
        if(checking)
            store=Vault.Rehearsal(profile.Practice);
        else if (!checking)
        {
            try
            {
                store=Vault.Rehearsal(profile.Practice);
            }
            catch { /* Fail closed and label the unsaved rehearsal. */ }
        }
        LoadPractice();
        if(!checking)
        {
            InboxNotice.Text="Checking the local Inbox…";
            monitor.Tick+=Scan;
            Loaded+=Scan;
            monitor.Start();
        }
    }
    void LoadPractice()
    {
        displayed=null;
        preview=false;
        Report.Visibility=Visibility.Collapsed;
        Sources.ItemsSource=null;
        lines=sample.Select(x=>
        {
            string choice=store?.Load($"v1:{x.Row}")??"Pending";
            if (choice != "Mixed") return new Line(x,choice);
            return long.TryParse(store?.Load($"personal:{x.Row}"),NumberStyles.None,CultureInfo.InvariantCulture,out long part)
                && part>0 && part < -x.SignedAgorot ? new Line(x,choice,PersonalPart:part) : new Line(x,"Pending");
        }).ToList();
        Refresh();
    }
    void Refresh()
    {
        Mode.Text=preview?"Private preview · unsaved":"Practice · fictional data";
        Practice.Visibility=preview ? Visibility.Visible : Visibility.Collapsed;
        SplitPanel.Visibility=preview ? Visibility.Collapsed : Visibility.Visible;
        Share.Visibility=Private.Visibility=Reset.Visibility=preview?Visibility.Collapsed:Visibility.Visible;
        Filter.Text="";
        Search(null,null);
        int left=lines.Count(x=>x.Decision=="Pending");
        Headline.Text=preview?summary:
            left==0?"Practice review complete":$"{left} purchases left to review";
    }
    void Search(object? sender,TextChangedEventArgs? e)
    {
        if (Rows==null) return;
        string query=Statements.Clean(Filter.Text);
        int source=(Sources.SelectedItem as FileResult)?.Batch??-1;
        var visible=lines.Where(x=>(source<0 || x.Batch==source) &&
            x.Description.Contains(query,StringComparison.OrdinalIgnoreCase)).ToList();
        Rows.ItemsSource=visible;
        Rows.SelectedItem=visible.FirstOrDefault(x=>x.Decision=="Pending")??visible.FirstOrDefault();
        if(Rows.SelectedItem!=null) Rows.ScrollIntoView(Rows.SelectedItem);
        ShowStatus();
    }
    void Selected(object sender,SelectionChangedEventArgs e)
    {
        if (PersonalAmount != null)
        {
            PersonalAmount.Text = Rows.SelectedItem is Line { Decision: "Mixed" } selected
                ? (selected.PersonalPart/100m).ToString("F2", CultureInfo.InvariantCulture) : "";
            PreviewSplit();
        }
        ShowStatus();
    }

    PurchaseSplit? CurrentSplit()
    {
        if (preview || Rows.SelectedItem is not Line line) return null;
        string value = PersonalAmount.Text.Trim();
        if (!decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal amount)
            || amount <= 0 || amount*100 >= -line.Source.SignedAgorot || decimal.Round(amount,2) != amount)
            return null;
        return PurchaseSplit.Calculate(-line.Source.SignedAgorot, (long)(amount*100));
    }

    void PreviewSplit(object sender, TextChangedEventArgs e) => PreviewSplit();

    void PreviewSplit()
    {
        if (ApplySplit == null || SplitExplanation == null) return;
        var split = CurrentSplit();
        ApplySplit.IsEnabled = split != null && store != null;
        SplitExplanation.Text = split is PurchaseSplit s
            ? FormattableString.Invariant($"Shared remainder ₪{s.Shared/100m:N2} · You cover ₪{s.PayerTotal/100m:N2} · Partner covers ₪{s.PartnerTotal/100m:N2}")
                + (s.Shared % 2 == 1 ? " · You cover the extra agora." : "")
            : "For a mixed purchase, enter more than zero and less than the cost. Use a decimal point and up to two decimal places.";
    }

    void SaveSplit(object sender, RoutedEventArgs e)
    {
        if (CurrentSplit() is PurchaseSplit split) Decide("Mixed",split.Personal);
    }
    void ShowStatus()
    {
        if (Status==null) return;
        if(Rows.SelectedItem is not Line line) { Status.Text="No matching rows."; return; }
        if(preview)
        {
            Status.Text=$"File {line.Batch} · {line.Source}. Choose Review to save decisions and check coverage.";
            return;
        }
        long total=lines.Where(x=>x.Decision is "Shared" or "Mixed")
            .Sum(x=>PurchaseSplit.Calculate(-x.Source.SignedAgorot,x.PersonalPart).PartnerTotal);
        Status.Text=$"Saved practice decisions · Partner share ₪{total/100m:N2}. "+
            (store==null?"Storage unavailable. Practice changes are disabled.":"Practice decisions save automatically on this PC.");
    }
    void Decide(string decision, long personal=0)
    {
        if (busy || preview || store==null || Rows.SelectedItem is not Line line) return;
        try { store.SaveBatch([new($"v1:{line.Source.Row}",decision),
            new($"personal:{line.Source.Row}",personal.ToString(CultureInfo.InvariantCulture))]); }
        catch { Status.Text="Could not save. Your previous choice is unchanged."; return; }
        lines[lines.IndexOf(line)]=line with { Decision=decision, PersonalPart=personal };
        Refresh();
    }
    void Shared(object sender,RoutedEventArgs e)=>Decide("Shared");
    void Personal(object sender,RoutedEventArgs e)=>Decide("Personal");
    void Undo(object sender,RoutedEventArgs e)=>Decide("Pending");
    void Back(object sender,RoutedEventArgs e)=>LoadPractice();
    async void Pick(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFileDialog { Filter="Excel statements|*.xlsx;*.xls", Multiselect=true };
        if(dialog.ShowDialog(this)==true) await PreviewFiles(dialog.FileNames);
    }
    async void FilesDropped(object sender,DragEventArgs e)
    {
        if(e.Data.GetData(DataFormats.FileDrop) is string[] { Length:>0 } files)
            await PreviewFiles(files);
    }
    void SourceChanged(object sender,SelectionChangedEventArgs e)
    {
        SourceDetail.Text=(Sources.SelectedItem as FileResult)?.Detail??"";
        Search(null,null);
    }
    void OpenInbox(object sender,RoutedEventArgs e)
    {
        try
        {
            inbox.EnsureLocal();
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(inbox.Folder)
                {UseShellExecute=true});
        }
        catch { InboxNotice.Text="Could not open the local folder. Check access or use Open Excel."; }
    }

    async void Scan(object? sender,EventArgs e)
    {
        if(scanning) return;
        scanning=true;
        try
        {
            var snapshot=await Task.Run(inbox.Poll);
            if(snapshot==null) return;
            var result=await Task.Run(()=>PreviewBatch.Read(snapshot.Select(x=>x.Path)));
            if(!result.NeedsRetry) inbox.Acknowledge(snapshot);
            downloads=result;
            ViewInbox.Visibility=snapshot.Length>0?Visibility.Visible:Visibility.Collapsed;
            InboxNotice.Text=snapshot.Length==0?"Inbox empty. Waiting for Excel downloads.":
                $"Inbox · {Summary(result)}"+(result.NeedsRetry?" · Retrying busy files":"");
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        {
            InboxNotice.Text="Inbox unavailable. Check local folder permissions.";
        }
        finally { scanning=false; }
    }
    void ShowInbox(object sender,RoutedEventArgs e)
    {
        if(!busy && downloads!=null) Display(downloads);
    }
    static string Summary(PreviewBatch batch)
    {
        int failed=batch.Results.Count-batch.Preview.Files-batch.Preview.DuplicateFiles;
        return $"{batch.Preview.Files} read · {batch.Preview.DuplicateFiles} duplicates · {failed} need attention";
    }
    void Display(PreviewBatch batch)
    {
        displayed=batch;
        lines=batch.Preview.Rows.Select(x=>new Line(x.Entry,x.PossibleOverlap?"Check match":"Preview",x.Batch)).ToList();
        summary=Summary(batch);
        preview=true;
        Report.Visibility=Visibility.Visible;
        Sources.ItemsSource=new FileResult[]{new("",-1,
            $"{lines.Count} rows · Select a file to see its checks and activity dates. Coverage is unverified.")}
            .Concat(batch.Results).ToArray();
        Sources.SelectedIndex=lines.Count==0?1:0;
        Refresh();
    }
    void Review(object sender,RoutedEventArgs e)
    {
        if(busy) return;
        try
        {
            var folder=profile.Review;
            var selected=(Sources.SelectedItem as FileResult)?.Batch??0;
            ReviewJournal journal;
            try { journal=new ReviewJournal(folder); }
            catch(Exception error) when((error is System.Security.Cryptography.CryptographicException or
                InvalidDataException or System.Text.Json.JsonException)
                && File.Exists(Path.Combine(folder,"review.v1.previous")))
            {
                if(MessageBox.Show(this,"The current checkpoint cannot be read. Recover the previous save? " +
                    "Your last change may be missing. The damaged copy will be retained.",
                    "Recover saved review",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)
                    !=MessageBoxResult.Yes) return;
                ReviewJournal.RecoverPrevious(folder);
                journal=new ReviewJournal(folder);
            }
            if(!journal.HasLedgerProtection && LedgerStore.Exists(profile.Ledger))
            {
                var ledger=new LedgerWindow(profile,unlockForReview:true){Owner=this};
                ledger.ShowDialog();
                journal=new ReviewJournal(folder);
                if(!journal.HasLedgerProtection) return;
                if(ledger.ReviewReconciled)
                    Status.Text="Posted review recovered. A protected copy of the earlier checkpoint was kept.";
            }
            new ReviewWindow(profile,journal,displayed??downloads,selected){Owner=this}.ShowDialog();
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        {
            Status.Text="Could not open saved review. Existing files were left in place. Check this Windows login and folder permissions.";
        }
    }
    void OpenLedger(object sender,RoutedEventArgs e)
    {
        if (busy) return;
        try
        {
            var ledger=new LedgerWindow(profile){Owner=this};
            ledger.ShowDialog();
            if (ledger.Reopened is PreviewBatch archived)
            {
                new ReviewWindow(profile,new ReviewJournal(profile.Review),archived,1){Owner=this}.ShowDialog();
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            Status.Text = "Could not open the local ledger folder. Check folder access.";
        }
    }
    async Task PreviewFiles(string[] paths)
    {
        if(busy) return;
        busy=true;
        Open.IsEnabled=Practice.IsEnabled=false;
        Status.Text="Checking statement…";
        try
        {
            var entries=await Task.Run(()=>PreviewBatch.Read(paths));
            if(!IsVisible) return;
            Display(entries);
        }
        catch(Exception ex) when (ex is not OutOfMemoryException)
        {
            Status.Text="Preview unavailable. Check the selected exports.";
        }
        finally { busy=false; Open.IsEnabled=Practice.IsEnabled=true; }
    }
    public bool CheckLayout(bool resume)
    {
        Measure(new Size(1000,760));
        Arrange(new Rect(0,0,1000,760));
        UpdateLayout();
        if(Rows.SelectedItem is not Line current || current.Source.Row!=(resume?2:1)) return false;
        if(!new[]{Open,InboxButton,Share,Private,Reset}.All(x=>x.Focusable && x.IsTabStop)) return false;
        Filter.Text="מכולת";
        if(Rows.Items.Count!=1 || Rows.SelectedItem is not Line { Direction:FlowDirection.RightToLeft } line)
            return false;
        if(resume) return line.Decision=="Mixed" && line.PersonalPart==6000 && CurrentSplit()?.PartnerTotal==14500;
        PersonalAmount.Text="350.00";
        if(ApplySplit.IsEnabled) return false;
        PersonalAmount.Text="60.01";
        if(!SplitExplanation.Text.Contains("extra agora")) return false;
        PersonalAmount.Text="60.00";
        ApplySplit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(lines[0].Decision!="Mixed") return false;
        var demo=new PreviewBatch();
        demo.Results.Add(new FileResult("בדיקה.xls",0,"Unsupported example"));
        Display(demo);
        if(SourceDetail.Text!="Unsupported example" || Rows.Items.Count!=0) return false;
        Practice.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        return Rows.SelectedItem is Line { Source.Row:2 };
    }
    public void Dispose()
    {
        monitor.Stop();
        store?.Dispose();
    }
    protected override void OnClosed(EventArgs e) { Dispose(); base.OnClosed(e); }
}
