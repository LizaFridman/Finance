using System.Globalization;
using System.Windows;
using Household.Storage;

namespace Household.Desktop;

internal sealed record ArchivedStatement(string Digest, string Label);

public partial class MovementWindow : Window
{
    sealed record SourceRow(ArchivedStatement Statement, PostedEvidence Evidence)
    {
        public string Label => Statement.Label;
        public int Sheet => Evidence.Key.Sheet;
        public int Row => Evidence.Key.Row;
        public string Coverage => FormattableString.Invariant($"{Evidence.Start:dd MMM yyyy} – {Evidence.End:dd MMM yyyy}");
    }

    internal ReviewKey? Selected => (Sources.SelectedItem as SourceRow)?.Evidence.Key;

    internal MovementWindow(DesktopProfile profile, string summary, MovementDetails details,
        IEnumerable<ArchivedStatement> statements)
    {
        InitializeComponent();
        Title = profile.Title(Title);
        Summary.Text = summary;
        var byDigest = statements.ToDictionary(item => item.Digest);
        Sources.ItemsSource = details.Evidence.Select(item => new SourceRow(byDigest[item.Key.Digest], item)).ToArray();
        Sources.SelectedIndex = 0;
        History.ItemsSource = details.Decisions.Select(item => new
        {
            Time = item.When.UtcDateTime.ToString("dd MMM yyyy HH:mm:ss", CultureInfo.InvariantCulture),
            Previous = item.Prior?.ToString() ?? "First post",
            item.Choice
        }).ToArray();
    }

    void OpenArchive(object sender, RoutedEventArgs e)
    {
        if (Selected != null) DialogResult = true;
    }

    internal bool CheckDetails()
    {
        Measure(new Size(620, 460));
        Arrange(new Rect(0, 0, 620, 460));
        UpdateLayout();
        if (Selected != new ReviewKey("B", 1, 2) || History.Items.Count != 2) return false;
        Sources.SelectedIndex = 1;
        return Selected == new ReviewKey("C", 1, 4);
    }
}
