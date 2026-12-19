using Household.Domain;
using Xunit;

public class ReconciliationTests
{
    [Fact]
    public void RefundOnClosedPurchaseDoesNotReopenIt()
    {
        var expense=new Expense(Guid.NewGuid(),Partner.A,new(2026,1,8),10001,1000,Confirmed:true,Closed:true);
        var refund=new Refund(Guid.NewGuid(),expense.Id,0,2000);
        Assert.Equal(0,expense.Contribution(Partner.A));
        Assert.Equal(-1000,Reconciliation.RefundAdjustment(expense,Partner.A,[refund,refund]));
        Assert.Equal(1000,Reconciliation.RefundAdjustment(expense,Partner.B,[refund]));
        Assert.Equal(-4500,Reconciliation.RefundAdjustment(expense,Partner.A,
            [refund,new(Guid.NewGuid(),expense.Id,1000,7001)]));
        Assert.Throws<ArgumentException>(()=>Reconciliation.RefundAdjustment(expense,Partner.A,[refund with {Shared=10000}]));
        Assert.Throws<ArgumentException>(()=>Reconciliation.RefundAdjustment(expense,Partner.A,[refund with {PurchaseId=Guid.NewGuid()}]));
    }

    [Fact]
    public void SameAmountDifferentRevisionRequiresNewApproval()
    {
        var draft=new Settlement(Guid.NewGuid(),500);
        var a=new Approval(draft.Revision,Partner.A);
        var b=new Approval(draft.Revision,Partner.B);
        Assert.False(draft.Agreed([a,a]));
        Assert.False(draft.Agreed([a,b with {Revision=Guid.NewGuid()}]));
        Assert.True(draft.Agreed([a,b]));
    }
}
