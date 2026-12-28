using Household.Domain;
using Xunit;
using static Household.Domain.Partner;

public class LedgerTests
{
    static readonly DateOnly Day = new(2026, 1, 8);
    readonly Expense purchase = new(Guid.NewGuid(), A, Day, 35000, 6000, Confirmed:true);

    [Fact]
    public void SplitConservesEveryAgoraAndPartialRefundsMirrorForEitherPayer()
    {
        foreach (var payer in new[] { A, B })
        foreach (long price in new long[] { 1, 2, 101, 35000, 35001 })
        foreach (long personal in new long[] { 0, price/3, price-1, price })
        {
            var split = PurchaseSplit.Calculate(price, personal);
            Assert.Equal(price, split.PayerTotal + split.PartnerTotal);
            Assert.Equal((price-personal)%2, split.PayerTotal - personal - split.PartnerTotal);
            var item = purchase with { Payer=payer, Price=price, Personal=personal, Kind=Kind.InstalmentPurchase };
            var other = payer == A ? B : A;
            Assert.Equal(split.PayerTotal, item.Responsibility(payer));
            Assert.Equal(split.PartnerTotal, item.Responsibility(other));
            if (split.Shared == 0) continue;
            var first = new Refund(Guid.NewGuid(), item.Id, 0, 1);
            var refunds = new List<Refund> { first, first };
            if (price > 1) refunds.Add(new(Guid.NewGuid(), item.Id, personal, split.Shared - 1));
            Assert.Equal(-split.PartnerTotal, Reconciliation.RefundAdjustment(item, payer, refunds));
            Assert.Equal(split.PartnerTotal, Reconciliation.RefundAdjustment(item, other, refunds));
        }
    }

    [Fact]
    public void RepaymentsAcrossTheCycleBoundaryCarryForwardOnlyOnce()
    {
        var end=Cycle.For(Day).End;
        var payment=new Repayment(Guid.NewGuid(),B,4500,end.AddDays(1));
        var debit=purchase with { Id=Guid.NewGuid(), Kind=Kind.CardDebit, Purchased=payment.Paid };
        var opening=Ledger.Net(A,0,Day,end,[purchase,debit],[payment]);
        Assert.Equal(14500,opening);
        Assert.Equal(10000,Ledger.Net(A,opening,payment.Paid,payment.Paid,[purchase,debit],[payment,payment]));
        Assert.Equal(-10000,Ledger.Net(B,-opening,payment.Paid,payment.Paid,[debit],[payment]));
        Assert.Throws<InvalidOperationException>(()=>Ledger.Net(A,opening,Day,payment.Paid,[],[payment,payment with {Amount=1}]));
    }

    [Fact]
    public void MixedPurchaseAndPartialRepaymentMirror()
    {
        var pay = new Repayment(Guid.NewGuid(), B, 4500, Day);
        Assert.Equal(14500, purchase.OtherShare());
        Assert.Equal(20500, purchase.Responsibility(A));
        Assert.Equal(10000, Ledger.Net(A,0,Day,Day,[purchase,purchase],[pay,pay]));
        Assert.Equal(-10000, Ledger.Net(B,0,Day,Day,[purchase],[pay]));
        Assert.Equal(29000, Ledger.Net(A,0,Day,Day,[purchase,purchase with { Id = Guid.NewGuid() }],[]));
        Assert.Throws<InvalidOperationException>(() => Ledger.Net(A,0,Day,Day,[purchase,purchase with { Personal=0 }],[]));
    }

    [Theory]
    [InlineData(Kind.Deposit)]
    [InlineData(Kind.RentPlan)]
    [InlineData(Kind.Transfer)]
    [InlineData(Kind.InstalmentDebit)]
    [InlineData(Kind.CardDebit)]
    public void NoFreshCharge(Kind kind)
    {
        Assert.Equal(0,(purchase with {Kind=kind}).Contribution(A));
        Assert.Equal(0,(purchase with {Closed=true}).Contribution(A));
        Assert.Equal(0,(purchase with {Confirmed=false}).Contribution(A));
        Assert.Equal(42,Ledger.Net(A,42,Day.AddDays(1),Day.AddDays(2),[purchase],[]));
    }

    [Fact]
    public void FullCommitmentWithoutDoubleBilling()
    {
        var item = purchase with { Kind=Kind.InstalmentPurchase, Price=120000, Personal=0 };
        var debits = Enumerable.Range(1,12).Select(i=>new Expense(Guid.NewGuid(), A,
            Day.AddMonths(i), 10000, 0, Kind.InstalmentDebit,true));
        Assert.Equal(60000,Ledger.Net(A,0,Day,Day.AddYears(1),debits.Append(item),[]));
        Assert.Equal(60000,item.Responsibility(B));
    }

    [Fact]
    public void AmountsAndBoundaries()
    {
        Assert.Equal(37000L,Ledger.Foreign(36500,500));
        Assert.Equal(Ledger.Foreign(37000),Ledger.Foreign(36500,500));
        Assert.Null(Ledger.Foreign(null,500));
        Assert.Equal(500,Ledger.ReportedShare(500,true));
        Assert.Equal(500,Ledger.ReportedShare(1001,false));
        var odd=purchase with { Price=101,Personal=0 };
        Assert.Equal(51,odd.Responsibility(A));
        Assert.Equal(50,odd.Responsibility(B));
        Assert.Throws<ArgumentException>(()=>(purchase with {Personal=40000}).OtherShare());
        var cycle=Cycle.For(Day);
        Assert.Equal(new DateOnly(2025,12,11),cycle.Start);
        Assert.True(cycle.Contains(Day.AddDays(2)));
        Assert.False(cycle.Contains(Day.AddDays(3)));
        Assert.Equal(new DateOnly(2024,2,29),Cycle.For(new(2024,3,1),31).Start);
        var due=new Obligation(Guid.NewGuid(),cycle.End,1000,false);
        Assert.Null(Ledger.Available(Day,cycle.End,null,0,[]));
        Assert.Equal(new Outlook(4000,3500,2000),Ledger.Available(Day,cycle.End,5000,500,
            [due,due,due with {Id=Guid.NewGuid(),Due=Day.AddDays(4)}]));
    }
}
