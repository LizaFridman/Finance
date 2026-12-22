# Windows dependency review and patch policy

Reviewed 21 December 2026 for the Windows x64 preview. **Synthetic use only.**
This is a project build of free SQLCipher Community Edition. The upstream
projects maintain the sources. The Finance project must build, test and
deliver each Windows update. There is no paid support, subscription, separate
runtime installation or automatic updater. Keep an assigned maintainer and
record the two-PC results for this exact build before deployment.

## Selection and version checks

The former unofficial [2.1.11 bundle and native package](https://www.nuget.org/packages/SQLitePCLRaw.lib.e_sqlcipher/2.1.11)
are deprecated. The [publisher](https://github.com/ericsink/SQLitePCL.raw/wiki/SQLite-encryption-options-for-use-with-SQLitePCLRaw)
stopped maintaining free encrypted binaries. They remain only in the isolated
historical test checkout. Their SQLCipher 4.5.2 / SQLite 3.39.2 / LibTomCrypt
1.18.2 format is the upgrade baseline. No plaintext conversion is required.

The project uses [SQLCipher 4.22.0](https://www.zetetic.net/blog/2026/12/15/sqlcipher-4.22.0-and-5.0.0-rc.1-release/)
from [upstream commit 9c847bd](https://github.com/sqlcipher/sqlcipher/commit/9c847bda1c2a24f1fdec634399529253163766fc)
and SQLite 3.55.0. It stays on the stable 4.x file format while 5.0 is a
release candidate. [OpenSSL 3.5.10](https://github.com/openssl/openssl/releases/tag/openssl-3.5.10)
is a security update beyond the 3.5.9 referenced by Zetetic. The [3.5 LTS
line](https://openssl-library.org/source/) lists support through 8 April 2030.
The maintained [SQLitePCLRaw provider](https://www.nuget.org/packages/SQLitePCLRaw.provider.sqlcipher/3.0.5)
supplies the managed bindings only. The application explicitly loads its
own library by absolute path. SQLCipher 4 defaults are retained. Missing
native code or a missing cipher version fails startup of encrypted storage.

[Microsoft's support table](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
lists 10.0.16 as the December .NET 10 patch with LTS servicing through
14 November 2028. Both runtime packs are 10.0.16. Republish the complete
application to deliver runtime updates. See the [inventory](../../finance_app/Desktop/ThirdPartyNotices/COMPONENTS.txt).

## Rebuild from source

Use Windows x64, PowerShell 7, Git for Windows (tested with 2.55.0 including
Perl), Windows tar and curl. Use a short path without spaces. Run from
finance_app in a fresh process. The [builder](../../finance_app/Build-SqlCipher.ps1)
pins the URLs and SHA-256 of the SQLCipher tag archive, OpenSSL release,
w64devkit 2.12.1 (GCC 16.2), 7zr 26.04 and Perl 5.42.2 module sources.
Build tools are local to ignored artifacts/native. Allow several GB of space.
The first build needs network access. Verified inputs can be reused offline.

~~~powershell
pwsh -NoProfile -File ./Build-SqlCipher.ps1
~~~

Two separate source builds in different directories on the same machine
produced the same win-x64 sqlcipher.dll SHA-256 on 20 December 2026.

`4D70AA2175EF23B70F3C317BF4355A8E28B31C04D193A3B5174436E74112BC23`

A damaged cached tool failed the digest check before extraction. The DLL
imports only Windows system libraries. The local suite passed 60 regular
tests plus the three upgrade phases. This is application compatibility
evidence. Upstream library test suites, an independent security audit and
a second machine build were outside this verification.

Use the returned hash to compare with [Verify-Publish.ps1](../../finance_app/Verify-Publish.ps1).
Review any difference before packaging. An unexpected hash must never be
accepted simply to pass a check. The source archive, toolchain and system
build environment all matter. A download hash is an integrity check and does
not independently attest the upstream build infrastructure.

The recipe uses static libcrypto with x64 assembly, built-in providers,
no automatic configuration loading and no loadable OpenSSL modules. It
compiles SQLCipher with codec hooks, serialized threading and memory-only
temporary tables. The application requires an app-local sqlcipher.dll.
Publish into an empty directory to avoid mixing obsolete DLLs with this build.

## Upgrade and rollback rehearsal

With the [SDK environment](../../finance_app/README.md) and native build in
place, run the normal Release suite and then the three opt-in phases together.

~~~powershell
pwsh -NoProfile -File ./Test-SqlCipherUpgrade.ps1
~~~

The script requires Git history including 345e8ca. It extracts only that
revision's finance_app under ignored artifacts, adds the compatibility test,
and builds the old and current providers in separate processes. Use the same
Windows login for all phases. The old build creates a fictional ledger with
three posted decisions, a statement archive, backup and practice checkpoint.
The candidate opens a copy, restores, changes a decision, posts, reopens,
backs up and restores again. The old build must recover from the untouched
pre-upgrade backup. The test checks hashes of the original evidence.
This does not establish downgrade compatibility for updated files, nor does
it cover another physical Windows profile. Preserve the old app and verified
pre-upgrade backup. Test on copies only and keep the previous kit isolated.

## Patch responsibility and review record

**Owner accepted on 22 December 2026.** The repository owner retains patch
responsibility and installation decisions. Codex can investigate and report
findings. Ask the owner before changing anything. With approval, prepare and
test a candidate on synthetic copies. Present the results and risks, then
obtain separate approval before installing it on either PC.

**Scheduling deferred.** Once the first phase is ready for real data, report
the readiness evidence and ask the owner again before enabling monthly
read-only checks. No automation is active. No daily monitoring is planned.
Checks must not edit files, install updates or open financial data. Report
unavailable sources and proposed actions to the owner.

Before an approved upgrade, retain the previous application and a verified
pre-update backup. Confirm restore on an isolated copy and compare balances,
decisions and evidence. Stop on any mismatch or failed verification. Keep
both copies, preserve newer entries separately and seek approval before
recovery. Never replace live records as part of an automatic rollback.

The maintainer owns the full path from checking upstream advisories to
getting the tested replacement onto both PCs. The role includes the native
toolchain and embedded libraries, managed dependencies and self-contained
.NET runtime. If the owner becomes unavailable, stop rollout until a successor
records acceptance and reviews any unresolved advisories. Record a handover
here with the consenting identifier, date, outstanding work and next review.
Keep private contact details out of Git.

| Review | Evidence | Outcome |
| --- | --- | --- |
| 2026-12-21 | Codex checked current vendor releases and NuGet for the 7115b49 dependency set | .NET 10.0.16, OpenSSL 3.5.10 LTS, SQLCipher 4.22.0 and SQLite 3.55.0 match the reviewed lines. No NuGet vulnerability or deprecation findings. No production approval. |
| 2027-01-12 | Manual review checkpoint only | Pending. Check sooner on an advisory or before distribution. |

This review date is a manual checkpoint. No scheduled job monitors alerts.
On a relevant advisory, identify affected kits by their IDs and native hashes.
Pause their use, record whether each is affected and notify affected users
through the established private channel. Test a complete replacement with the
procedure below. Record the new build, the outcome on each PC and any rollback
separately. Close the issue only after both installations are accounted for.

## Maintenance procedure

The proposed monthly cadence after approval is just after Microsoft's second Tuesday.
Until then, review manually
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
[SQLite advisories](https://sqlite.org/cves.html), [OpenSSL](https://openssl-library.org/news/vulnerabilities-3.5/),
the package publishers and Microsoft separately. Investigate applicability
to the actual binary. Suspend deployment for unsupported components, relevant
unresolved security fixes or unknown provenance. Record the reason for any
finding deemed inapplicable.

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

## Distribution scope and evidence

**Private local use only, confirmed 22 December 2026.** Distribution is outside the current scope. The recipient and program credit checks below are deferred unless the user changes that scope. The test kit is prepared for
private synthetic evaluation under the operator's control. The two-PC
exercise does not establish permission to supply a copy to someone else.
Before a partner, distributor or other recipient gets a copy, identify the
recipient category and review the terms that apply. Do not infer an exception
from a shared household. No license for the Finance application itself is
granted by the third-party notices.

| Item | Evidence or remaining action |
| --- | --- |
| Object code and functionality | The application supplies statement import, review and recovery. Keep the runtime with the application. Exclude standalone SDK tools, static libraries and the native build workspace. |
| Attribution | Include DISTRIBUTION.txt, USER-MANUAL.txt, SQLCipher-LICENSE.txt and ThirdPartyNotices. Preserve upstream credits and avoid endorsement claims. |
| Windows binary terms | Verified the six named files in [COMPONENTS.txt](../../finance_app/Desktop/ThirdPartyNotices/COMPONENTS.txt) against the win-x64 publish. Check the two Microsoft licenses below for every change of platform, installer or runtime. |
| Program copyright | Obtain the actual rights holder's approved credit. Display it in the application and its Windows metadata before distribution. The attribution of other projects cannot substitute for it. |
| Recipient agreement | Establish the right to distribute the application and document protective terms for external users and distributors, including the Microsoft requirements. Obtain affirmative agreement before delivery. Keep terms revision and acceptance evidence privately. A notice file or app launch alone does not record agreement. |
| Distributor obligations | The distributing party must assess and accept the applicable defense and indemnity provisions, review export restrictions for the destination, end use and end user, and check branding and license compatibility. Escalate uncertain interpretations to qualified counsel. |
| Decision record | Record the authorized scope, approver, terms revision, build and date in the registry without personal recipient details. No such approval is recorded here. |

For a fresh publish run ./Verify-Publish.ps1 followed by
./Test-PublishPolicy.ps1 with -Directory pointing to the application folder.
Repeat verification on the extracted transfer ZIP. Review changes to
Household.deps.json, DLL paths, versions and inventory before revising the
pinned manifest hash. File names and a manifest digest cannot authenticate
all the DLL contents. Keep package approval and legal review separate.

## Source terms

The package includes the [tagged SQLCipher grant](https://github.com/sqlcipher/sqlcipher/blob/v4.22.0/LICENSE.md)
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
