# Windows dependency review and patch policy

Reviewed 20 December 2026 for the win-x64 preview. **Synthetic use only.**
A successful rehearsal does not remove the deployment blocker.

## What runs

The package manifest lists six NuGet dependencies and two self-contained
runtime packs. See the [exact inventory](../../finance_app/Desktop/ThirdPartyNotices/COMPONENTS.txt).
The Windows DLL loaded from the publish directory reported these values on
an in-memory keyed connection.

| Check | Result |
| --- | --- |
| PRAGMA cipher_version | 4.5.2 community |
| SELECT sqlite_version() | 3.39.2 |
| PRAGMA cipher_provider | libtomcrypt |
| PRAGMA cipher_provider_version | 1.18.2 |
| e_sqlcipher.dll SHA-256 | 895C0F5203352446F159D7780021B69B280DEC6347C434C7A643AD6B7D0D883B |

The [native package](https://www.nuget.org/packages/SQLitePCLRaw.lib.e_sqlcipher/2.1.11)
is unofficial and unsupported. The [maintainer](https://github.com/ericsink/SQLitePCL.raw/wiki/SQLite-encryption-options-for-use-with-SQLitePCLRaw)
has stopped maintaining these free encryption builds. NuGet confirmed legacy
deprecation for both bundle_e_sqlcipher and lib.e_sqlcipher 2.1.11. Its
Desktop audit returned no known vulnerable packages. This does not establish
patch coverage of embedded C libraries. Updating the managed wrapper alone
cannot establish a patched engine.

[Zetetic's 15 December maintenance release](https://www.zetetic.net/blog/2026/12/15/sqlcipher-4.22.0-and-5.0.0-rc.1-release/)
recommends 4.22.0 with SQLite 3.55.0. That release does not update this DLL.
[Microsoft's support table](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
lists .NET 10.0.16 as the December LTS patch and support through 14 November
2028 with servicing updates. Both runtime packs are 10.0.16. Republish and
replace the full self-contained package to deploy runtime patches.

## Maintenance procedure

The project maintainer should check monthly after Microsoft's second Tuesday,
before any distribution, and immediately on a relevant advisory. This is a
manual procedure. No background service or vendor patch commitment exists.
Record date, reviewer, versions, sources and disposition in the active registry.
If a source is unavailable, mark the check incomplete and retry before release.

From finance_app with the [pinned SDK environment](../../finance_app/README.md)
run the following commands with NuGet access.

~~~powershell
dotnet restore --locked-mode
dotnet package list --project Desktop --include-transitive --vulnerable --no-restore
dotnet package list --project Desktop --include-transitive --deprecated --no-restore
~~~

Check [SQLCipher releases](https://github.com/sqlcipher/sqlcipher/releases),
[SQLite advisories](https://sqlite.org/cves.html), [LibTomCrypt](https://github.com/libtom/libtomcrypt/security),
the package publishers and Microsoft separately. Investigate applicability
to the actual binary. Suspend deployment for unsupported components, relevant
unresolved security fixes or unknown provenance. Record the reason for any
finding deemed inapplicable.

**Next decision.** Evaluate a reproducible Community Edition Windows build
from reviewed stable sources with a named maintainer, tracked provider,
verified inputs, build recipe and patch ownership. A paid [official build](https://www.zetetic.net/sqlcipher/commercial/)
would require revisiting APP2. No replacement was selected. Preserve encryption
and refuse plaintext fallback. Do not substitute a DLL in a working ledger.

For a candidate, review the SDK, runtime, package lock and native source changes
together. Compare the loaded versions and binary hash with independent build
evidence before revising NativeBuildTests, Verify-Publish.ps1 and the inventory.
Test a synthetic ledger made with the previous build, wrong password, tamper
rejection, migrations, interrupted posting, restore on both PCs and rollback
from an untouched pre-upgrade backup. Recheck the manual and notices. Run the
full Release suite, publish to an empty directory, run Verify-Publish.ps1
against the publish and extracted kit, then run the packaged --self-check.
Keep the last verified backup separate. If checks fail, stop rollout and retain
both copies. Never open upgraded data in an older application to force rollback.

## Distribution review

The package includes the [tagged SQLCipher grant](https://github.com/sqlcipher/sqlcipher/blob/v4.5.2/LICENSE)
in SQLCipher-LICENSE.txt and the component index, license texts and runtime
notices in ThirdPartyNotices. Keep these with the application per
[Zetetic attribution guidance](https://www.zetetic.net/sqlcipher/license/).
The checker compares copies and dependency versions. It cannot verify legal
compliance, discover every embedded component or prove build provenance.

[Microsoft's Windows guide](https://github.com/dotnet/core/blob/main/license-information-windows.md)
identifies exceptions to the general runtime license. Before external distribution
review the [.NET Library License](https://dotnet.microsoft.com/en-us/dotnet_library_license.htm)
and [Windows SDK License](https://learn.microsoft.com/en-us/legal/windows-sdk/license)
for the binaries listed in COMPONENTS.txt. Resolve applicable end-user and
distributor terms, program copyright notice and indemnity obligations before
external release. No external redistribution clearance is recorded.
