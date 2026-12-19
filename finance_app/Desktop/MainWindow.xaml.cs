using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Household.Domain;
using Household.Imports;
using Household.Storage;
using Microsoft.Win32;

namespace Household.Desktop;

public partial class MainWindow : Window, IDisposable
{
    sealed record Line(Entry Source, string Decision, int Batch=0)
    {
        public string Description => Source.Description;
        public string Activity => Source.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        public string Debit => Source.DebitDate?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "—";
        public string Amount => (Source.SignedAgorot/100m).ToString("N2",CultureInfo.InvariantCulture);
        public FlowDirection Direction => Description.FirstOrDefault(char.IsLetter) is >= '\u0590' and <= '\u05ff'
            ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
    }
    readonly Vault? store;
    readonly Entry[] sample = [
        new(1,1,new(2026,1,8),new(2026,1,15),"מכולת השכונה", -35000,"ILS",""),
        new(1,2,new(2026,1,9),new(2026,1,15),"חנות לחיות • Cats", -12000,"ILS",""),
        new(1,3,new(2026,1,10),new(2026,1,15),"Coffee • קפה", -1850,"ILS","")
    ];
    List<Line> lines=[];
    bool preview, busy;
    string summary="";
    public MainWindow(bool checking=false)
    {
        InitializeComponent();
        if (!checking)
        {
            try
            {
                store=Vault.Rehearsal(Path.Combine(Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),"HouseholdFinance","Practice"));
            }
            catch { /* Fail closed and label the unsaved rehearsal. */ }
        }
        LoadPractice();
    }
    void LoadPractice()
    {
        preview=false;
        lines=sample.Select(x=>new Line(x,store?.Load($"v1:{x.Row}")??"Pending")).ToList();
        Refresh();
    }
    void Refresh()
    {
        Mode.Text=preview?"Private preview · unsaved":"Practice · fictional data";
        Practice.Visibility=preview ? Visibility.Visible : Visibility.Collapsed;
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
        var visible=lines.Where(x=>x.Description.Contains(query,StringComparison.OrdinalIgnoreCase)).ToList();
        Rows.ItemsSource=visible;
        Rows.SelectedItem=visible.FirstOrDefault(x=>x.Decision=="Pending")??visible.FirstOrDefault();
        if(Rows.SelectedItem!=null) Rows.ScrollIntoView(Rows.SelectedItem);
        ShowStatus();
    }
    void Selected(object sender,SelectionChangedEventArgs e)=>ShowStatus();
    void ShowStatus()
    {
        if (Status==null) return;
        if(Rows.SelectedItem is not Line line) { Status.Text="No matching rows."; return; }
        if(preview)
        {
            Status.Text=$"File {line.Batch} · {line.Source}. View only. Possible matches need review. No data saved.";
            return;
        }
        long total=lines.Where(x=>x.Decision=="Shared").Sum(x=>Ledger.ReportedShare(-x.Source.SignedAgorot,false));
        Status.Text=$"Practice · You paid. Partner share ₪{total/100m:N2}. "+
            (store==null?"Storage unavailable. Practice changes are disabled.":"Practice decisions save automatically on this PC.");
    }
    void Decide(string decision)
    {
        if (busy || preview || store==null || Rows.SelectedItem is not Line line) return;
        try { store.Save($"v1:{line.Source.Row}",decision); }
        catch { Status.Text="Could not save. Your previous choice is unchanged."; return; }
        lines[lines.IndexOf(line)]=line with { Decision=decision };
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
    async Task PreviewFiles(string[] paths)
    {
        if(busy) return;
        busy=true;
        Open.IsEnabled=Practice.IsEnabled=false;
        Status.Text="Checking statement…";
        int index=0;
        try
        {
            var entries=await Task.Run(()=>
            {
                var batch=new Household.Imports.Preview();
                foreach(string path in paths)
                {
                    index++;
                    if(Path.GetExtension(path).ToLowerInvariant() is not (".xlsx" or ".xls"))
                        throw new InvalidDataException();
                    using var stream=File.OpenRead(path);
                    batch.Add(stream);
                }
                return batch;
            });
            if(!IsVisible) return;
            lines=entries.Rows.Select(x=>new Line(x.Entry,x.PossibleOverlap?"Check match":"Preview",x.Batch)).ToList();
            summary=$"{entries.Files} files · {lines.Count} rows · {entries.DuplicateFiles} duplicates skipped";
            preview=true;
            Refresh();
        }
        catch(Exception ex) when (ex is not OutOfMemoryException)
        {
            Status.Text=$"Could not verify file {index}. Check the export layout and totals. Previous view unchanged.";
        }
        finally { busy=false; Open.IsEnabled=Practice.IsEnabled=true; }
    }
    public bool CheckLayout()
    {
        Measure(new Size(1000,760));
        Arrange(new Rect(0,0,1000,760));
        UpdateLayout();
        Filter.Text="מכולת";
        return Rows.Items.Count==1 && Rows.SelectedItem is Line { Direction:FlowDirection.RightToLeft }
            && Share.IsEnabled && Open.Focusable;
    }
    public void Dispose()=>store?.Dispose();
    protected override void OnClosed(EventArgs e) { Dispose(); base.OnClosed(e); }
}
