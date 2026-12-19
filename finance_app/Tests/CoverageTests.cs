using Household.Domain;
using Xunit;

public class CoverageTests
{
    static DateOnly D(int day)=>new(2024,2,day);
    readonly Period month=new(D(1),D(29));

    [Fact]
    public void MergesAdjacentOverlappingAndDuplicateRangesWithoutCountingTwice()
    {
        Period first=new(D(1),D(10));
        Assert.Empty(month.Missing([new(D(17),D(29)),first,new(D(7),D(16)),first]));
        Assert.Empty(month.Missing([new(D(1).AddMonths(-1),D(29).AddDays(15))]));
    }

    [Fact]
    public void ShowsExactGapsIncludingSingleDaysAndLeapDay()
    {
        Assert.Equal(new Period[]{new(D(1),D(1)),new(D(11),D(12)),new(D(29),D(29))},
            month.Missing([new(D(2),D(10)),new(D(13),D(28))]));
        Assert.Equal(month,Assert.Single(month.Missing([])));
        Assert.Throws<ArgumentException>(()=>new Period(D(17),D(12)));
    }
}
