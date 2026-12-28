namespace Household.Storage;

public sealed record PostingSummary(ReviewSource Source, DateOnly Start, DateOnly End,
    int Added, int Existing, int Changed, int PossibleSeparate, int Shared, int Personal, int Excluded)
{
    public static PostingSummary Compare(ReviewJournal journal, string digest, IEnumerable<LedgerLine> posted)
    {
        if (journal.Find(digest) is not { Start: DateOnly start, End: DateOnly end } file)
            throw new InvalidOperationException("Confirm statement coverage first.");
        var prior = posted.ToDictionary(x => x.Movement);
        int existing = 0, changed = 0, separate = 0, shared = 0, personal = 0, excluded = 0;
        foreach (var item in file.Items)
        {
            var choice = journal.Choice(item.Key);
            switch (choice)
            {
                case ReviewChoice.Shared: shared++; break;
                case ReviewChoice.Personal: personal++; break;
                case ReviewChoice.Excluded: excluded++; break;
                default: throw new InvalidOperationException("Review pending rows first.");
            }
            if (prior.TryGetValue(item.Movement, out var line))
            {
                existing++;
                if (line.Choice != choice) changed++;
            }
            else if (journal.Possible(item.Key)) separate++;
        }
        return new(file.Source, start, end, file.Items.Length-existing, existing, changed, separate, shared, personal, excluded);
    }
}

// Input is LedgerStore.Lines(), one posted movement per identity, never the evidence join.
public sealed record LedgerReport(LedgerLine[] Rows, decimal Inflows, decimal Outflows, long EvidenceRows)
{
    public static LedgerReport Filter(IEnumerable<LedgerLine> movements, ReviewSource? source = null,
        ReviewChoice? decision = null, DateOnly? month = null, bool multipleOnly = false)
    {
        var rows = movements.Where(line =>
            (source == null || source == line.Source) &&
            (decision == null || decision == line.Choice) &&
            (month == null || (month.Value.Year == line.Date.Year && month.Value.Month == line.Date.Month)) &&
            (!multipleOnly || line.EvidenceCount > 1)).ToArray();
        // Accumulate in decimal before negating to include the full Int64 range.
        return new(rows, rows.Sum(x => Math.Max(0m, x.SignedAgorot)) / 100m,
            rows.Sum(x => Math.Max(0m, -(decimal)x.SignedAgorot)) / 100m,
            rows.Sum(x => (long)x.EvidenceCount));
    }
}
