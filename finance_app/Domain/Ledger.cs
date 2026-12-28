namespace Household.Domain;

public enum Kind { Purchase, InstalmentPurchase, Rent, RentPlan, Deposit, Transfer, CardDebit, InstalmentDebit }
public enum Partner { A, B }
public readonly record struct Cycle(DateOnly Start, DateOnly End)
{
    public static Cycle For(DateOnly date, int day = 11)
    {
        if (day is < 1 or > 31) throw new ArgumentOutOfRangeException(nameof(day));
        DateOnly Boundary(DateOnly month) => new(month.Year, month.Month,
            Math.Min(day, DateTime.DaysInMonth(month.Year, month.Month)));
        var first = new DateOnly(date.Year, date.Month, 1);
        if (date < Boundary(first)) first = first.AddMonths(-1);
        return new(Boundary(first), Boundary(first.AddMonths(1)).AddDays(-1));
    }
    public bool Contains(DateOnly date) => date >= Start && date <= End;
}

// All ILS amounts are integer agorot. Expense inputs use positive costs.
public sealed record Expense(Guid Id, Partner Payer, DateOnly Purchased, long Price,
    long Personal, Kind Kind = Kind.Purchase, bool Confirmed = false, bool Closed = false)
{
    public long OtherShare()
    {
        var split = PurchaseSplit.Calculate(Price, Personal);
        return Confirmed && Kind is Kind.Purchase or Kind.InstalmentPurchase or Kind.Rent
            ? split.PartnerTotal : 0;
    }

    public long Responsibility(Partner who) =>
        !Confirmed || Kind is not (Kind.Purchase or Kind.InstalmentPurchase or Kind.Rent)
        ? 0 : Payer == who ? Price - OtherShare() : OtherShare();

    public long Contribution(Partner who) =>
        Closed ? 0 : Payer == who ? OtherShare() : -OtherShare();
}

public sealed record Repayment(Guid Id, Partner From, long Amount, DateOnly Paid);
public readonly record struct PurchaseSplit(long Personal, long Shared, long PayerTotal, long PartnerTotal)
{
    public static PurchaseSplit Calculate(long price, long personal)
    {
        if (price < 0 || personal < 0 || personal > price) throw new ArgumentException("Invalid split");
        long shared = price - personal;
        long other = shared / 2;
        return new(personal, shared, price - other, other);
    }
}
public sealed record Obligation(Guid Id, DateOnly Due, long Amount, bool Paid);
public sealed record Outlook(long AfterBills, long AfterReserves, long Next30Days);

public static class Ledger
{
    public static long? Foreign(long? billedIls, long separateFee = 0)
    {
        if (billedIls is < 0 || separateFee < 0) throw new ArgumentOutOfRangeException();
        return checked(billedIls + separateFee);
    }

    public static long ReportedShare(long amount, bool alreadyHalf)
        => amount < 0 ? throw new ArgumentOutOfRangeException(nameof(amount)) : alreadyHalf ? amount : amount / 2;

    // Distinct IDs can represent two genuine identical purchases. A repeated ID
    // with conflicting contents requires explicit review.
    static IEnumerable<T> Unique<T>(IEnumerable<T> items, Func<T, Guid> key) =>
        items.GroupBy(key).Select(g => g.Key == Guid.Empty
            ? throw new ArgumentException("Missing record ID") : g.Distinct().Single());

    public static long Net(Partner viewer, long opening, DateOnly start, DateOnly through,
        IEnumerable<Expense> expenses, IEnumerable<Repayment> payments)
    {
        if (through < start) throw new ArgumentException("Invalid dates");
        checked
        {
            foreach (var item in Unique(expenses, x => x.Id))
                if (item.Purchased >= start && item.Purchased <= through)
                    opening += item.Contribution(viewer);
            foreach (var payment in Unique(payments, x => x.Id))
            {
                if (payment.Amount <= 0) throw new ArgumentException("Invalid repayment");
                if (payment.Paid >= start && payment.Paid <= through)
                    opening += payment.From == viewer ? payment.Amount : -payment.Amount;
            }
            return opening;
        }
    }

    public static Outlook? Available(DateOnly today, DateOnly cycleEnd, long? verifiedCash,
        long reservesStillInCash, IEnumerable<Obligation> commitments)
    {
        if (cycleEnd < today || reservesStillInCash < 0) throw new ArgumentOutOfRangeException();
        if (verifiedCash is null) return null;
        var open = Unique(commitments, x => x.Id).Where(x => !x.Paid).ToArray();
        if (open.Any(x => x.Amount < 0)) throw new ArgumentException("Invalid bill");
        checked
        {
            var after = verifiedCash.Value - open.Where(x => x.Due <= cycleEnd).Sum(x => x.Amount);
            return new(after, after - reservesStillInCash,
                open.Where(x => x.Due >= today && x.Due < today.AddDays(30)).Sum(x => x.Amount));
        }
    }
}
