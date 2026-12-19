namespace Household.Domain;

// A refund needs explicit attribution to the original portions, not a new split.
public sealed record Refund(Guid Id, Guid PurchaseId, long Personal, long Shared);

public static class Reconciliation
{
    public static long RefundAdjustment(Expense original, Partner viewer, IEnumerable<Refund> refunds)
    {
        if(!original.Confirmed || original.Kind is not (Kind.Purchase or Kind.InstalmentPurchase or Kind.Rent))
            throw new InvalidOperationException("Review the purchase before allocating a refund.");
        long personal = 0, shared = 0;
        checked
        {
            foreach (var group in refunds.GroupBy(x => x.Id))
            {
                var refund = group.Distinct().Single();
                if (refund.Id == Guid.Empty || refund.PurchaseId != original.Id || refund.Shared < 0 ||
                    refund.Personal < 0 || (refund.Shared == 0 && refund.Personal == 0))
                    throw new ArgumentException("Invalid refund.");
                personal += refund.Personal;
                shared += refund.Shared;
            }
            if(personal > original.Personal || shared > original.Price - original.Personal)
                throw new ArgumentException("Refund exceeds the original allocation.");
            var revised = original with { Price=original.Price-personal-shared, Personal=original.Personal-personal };
            var difference = revised.OtherShare() - original.OtherShare();
            return viewer == original.Payer ? difference : -difference;
        }
    }
}

public sealed record Approval(Guid Revision, Partner By);
public sealed record Settlement(Guid Revision, long AmountDueToA)
{
    public bool Agreed(IEnumerable<Approval> approvals)
    {
        var signers = approvals.Where(x=>x.Revision==Revision).Select(x=>x.By).ToHashSet();
        return Revision!=Guid.Empty && signers.Contains(Partner.A) && signers.Contains(Partner.B);
    }
}
