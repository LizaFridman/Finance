using System.IO;

namespace Household.Desktop;

internal enum LaunchMode { Invalid, Standard, Rehearsal, SelfCheck }

internal sealed record DesktopProfile(string Root, bool IsRehearsal)
{
    public string Inbox => Path.Combine(Root, "Inbox");
    public string Ledger => Path.Combine(Root, "Ledger");
    public string Practice => Path.Combine(Root, "Practice");
    public string Review => Path.Combine(Root, "Review");

    public static LaunchMode Parse(string[] args) => args switch
    {
        [] => LaunchMode.Standard,
        ["--rehearsal"] => LaunchMode.Rehearsal,
        ["--self-check"] => LaunchMode.SelfCheck,
        _ => LaunchMode.Invalid
    };

    public static DesktopProfile Local(string localData, bool rehearsal)
    {
        if (!Path.IsPathFullyQualified(localData))
            throw new InvalidOperationException("Windows local application data is unavailable.");
        return new(Path.Combine(localData, rehearsal ? "HouseholdFinanceRehearsal" : "HouseholdFinance"), rehearsal);
    }

    public string Title(string title) => IsRehearsal ? "REHEARSAL · Synthetic files only · " + title : title;
}
