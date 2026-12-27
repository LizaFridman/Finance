using System.IO;

namespace Household.Desktop;

internal enum LaunchMode { Invalid, Standard, Rehearsal, SelfCheck }

internal sealed record DesktopProfile(string Root, bool IsRehearsal, string? KitId)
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

    public static bool ValidKit(string id) =>
        Guid.TryParseExact(id, "N", out var value) && value != Guid.Empty && value.ToString("N") == id;

    public static DesktopProfile Local(string localData, bool rehearsal, string? kitId = null)
    {
        if (!Path.IsPathFullyQualified(localData))
            throw new InvalidOperationException("Windows local application data is unavailable.");
        if (kitId != null)
        {
            if (!ValidKit(kitId)) throw new InvalidOperationException("Invalid rehearsal kit.");
            // A packaged kit always uses its own profile, even on a direct EXE launch.
            return new(Path.Combine(localData, "HouseholdFinanceKits", kitId), true, kitId);
        }
        return new(Path.Combine(localData, rehearsal ? "HouseholdFinanceRehearsal" : "HouseholdFinance"), rehearsal, null);
    }

    public string Title(string title) => IsRehearsal
        ? "REHEARSAL · Synthetic files only · " + (KitId == null ? "" : KitId + " · ") + title
        : title;
}
