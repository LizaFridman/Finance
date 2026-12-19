namespace Household.Domain;

// Inclusive statement dates. Activity dates and budget boundaries are independent.
public readonly record struct Period
{
    public DateOnly Start {get;}
    public DateOnly End {get;}

    public Period(DateOnly start,DateOnly end)
    {
        if(start>end) throw new ArgumentException("Start must be on or before the end.");
        Start=start;
        End=end;
    }

    public override string ToString() => $"{Start:dd MMM yyyy} – {End:dd MMM yyyy}";

    public IReadOnlyList<Period> Missing(IEnumerable<Period> confirmed)
    {
        int next=Start.DayNumber;
        List<Period> missing=[];
        foreach(var range in confirmed.OrderBy(x=>x.Start))
        {
            if(range.Start>End) break;
            if(range.End.DayNumber<next) continue;
            if(range.Start.DayNumber>next)
                missing.Add(new(DateOnly.FromDayNumber(next),range.Start.AddDays(-1)));
            next=range.End.DayNumber+1;
            if(next>End.DayNumber) return missing;
        }
        if(next<=End.DayNumber) missing.Add(new(DateOnly.FromDayNumber(next),End));
        return missing;
    }
}
