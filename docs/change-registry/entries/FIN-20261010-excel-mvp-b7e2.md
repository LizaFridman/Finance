---
id: FIN-20261010-excel-mvp-b7e2
title: Reliable Excel-first replacement
status: in_progress
created: 2026-10-10
updated: 2026-12-28
depends_on: []
related: [FIN-20261010-registry-a4d1]
target_version: null
released_in: []
---

## Intent and reason

The user wants a faster, minimal, reliable local finance application: manually import differently formatted Hebrew/English bank and card Excel exports, identify shared expenses, and calculate an explainable amount owed between partners. They do not trust the untested existing implementation and are considering a fresh replacement. Preserve that implementation as reference while resolving the replacement design.

Maintained context: [START-HERE](../../development/START-HERE.md), [DECISIONS](../../development/DECISIONS.md), [IMPLEMENTATION-PLAN](../../development/IMPLEMENTATION-PLAN.md), and [SESSION-HANDOFF](../../development/SESSION-HANDOFF.md). These consolidate the current conversation and `Gemini Plan/` documents. Do not routinely reread the Gemini files; consult a specific source only to resolve an actual gap. Their contents are proposals, not implementation or approval evidence.

## Scope and decisions

2026-12-28. Advance M01–M06 until the physical rehearsal is required. Restrict mixed amounts to fictional Practice, keep imports explicit and report signed movements separately from budgets and obligations. No change to historical data, settlement policy or provider identity rules.

2026-12-27. M05 continuation. Allow verification without restoring, and ask for restore approval only after checking the backup and showing a summary. Preserve existing completed backups. Verification alone cannot identify a kit or prove freshness.

2026-12-27. Advance the Windows preview before the physical rehearsal. Give each new kit its own local profile and make saved evidence and classifications inspectable. Preserve earlier kits, earlier results and the requirement for human checks. No real imports, installation or settlement changes.

Suggest recurring expenses from history, confirm once and ask again only for changes or ambiguity. Apply APP7 to each legally dependent calculation using official Israeli sources applicable on the relevant date. Record effective dates and distinguish provider terms and household choices.

Use the active budget cycle for both spending figures. Show a separate rolling 30-day outlook highlighting payments beyond the cycle.

Show both amounts remaining after mandatory payments and after additional planned savings and emergency reserves. Use verified balances and distinguish planned reserves from bills.

Automatically encrypt local backups of the database, decisions and archived originals. Offer a second encrypted copy to a user-selected destination.

Automatically archive successfully imported Inbox originals in an organised, encrypted local archive. Leave external originals untouched. The approved APP1 exception permits bank account and card identifiers only within encrypted originals. Keep them out of the database, logs, generated filenames, reports and code. Other APP1 restrictions remain.

Monitor only a dedicated local Finance Inbox outside cloud sync. Accept drag and drop from other locations without monitoring those folders.

The shared dashboard includes combined income, spending, savings and available money alongside shared finances. Keep individual transactions in personal views.

Manual partner reports default to the user's half. Remember the usual format, allow switching to full shared cost and preview the calculation before saving.

For each discrepancy after settlement, let the user carry the difference forward, reopen the original period or waive the difference. Preserve the original settlement and the decision history.

Partner statements and confirmed shared totals both support settlement. Mark incomplete breakdowns and reconcile later details against the same period without double-counting.

Confirmed 2026-12-18. Guide the entire monthly process and remember progress. Open provider sites with date and format guidance. The user signs in and downloads statements. Detect and import supported downloads locally without handling credentials. Keep household data private.

User requirements: local PC use, manually uploaded Excel exports, reliability, partner balance, modularity for future expansion, and maintained change history.

Proposed smallest scope: issuer-specific adapters, import preview/validation, persistent source-linked transactions, duplicate review, confirmed expense allocations, repayments, opening balance, a simple balance breakdown/export, and backup/restore. Later issuer layouts serving this same active outcome extend this entry.

Both partners have private profiles and can explicitly share selected information. Keep unshared personal details off the other phone.

Proposed but not yet accepted: self-contained .NET/WPF with encrypted SQLite, exact replacement directory, and implementation sequence. Preserve original data and legacy code. PDFs, OCR, bank scraping, AI categorization and extensive dashboards are deferred proposals.

## Acceptance checks

- Check saved mixed splits including odd agorot, reject ambiguous workbook cells and active inputs, find pending decisions hidden by filters and compare proposed posts to stored identities. Exercise monthly, partial and annual overlap in both orders with two identical purchases. Restore the previous backup after a failed copy. Confirm identical visible totals on both PCs.

- Verify an encrypted snapshot with and without an existing ledger. Count statements, movements, evidence and posted decisions separately. Show activity dates independently of coverage. Declining restore leaves the destination empty. Wrong passwords, active ledgers, journals and damaged archives must fail before confirmation. Restore the checked copy even if the source disappears after verification.

- Launch a new kit directly and through the launcher. Both must use the same isolated profile. A different kit must use a different folder. Reject a mismatched Kit-ID.txt. Check the ID in window titles and on the result sheet.
- Select a posted movement before and after restore. Show its evidence locations, current posted periods and ordered decisions. Unposted changes and repeat saves must not add history. Follow a specific link into a read-only review with the matching row selected.

- Approve different settlement revisions offline. Sync must not combine those approvals. Finalise once both approve the same revision and preserve the amount due until repayment.

- Make independent offline changes on both PCs and reconnect twice. Verify identical shared balances, no duplicate payments, no private statement transfer and visible conflicts for competing edits.

- Persist each partner's setup choices for income, spending, savings and balances. Require both approvals and verified coverage per combined figure. Check that withheld balances cannot be reconstructed from available-money calculations.

- Retry an interrupted phone upload without duplicating entries. Flag possible matches across phones and statements for review. Keep unconfirmed captures separate from confirmed balances.

- After local sync, review the encrypted phone copy with the PC off. Interrupt the next sync and verify the last complete copy and its last successful sync time remain intact.

- Verify equivalent embedded and separately billed conversion fees yield identical ILS settlements. Pending foreign charges cannot create confirmed obligations.

- Quick and detailed splits yield the same partner share for the same personal portion. Require parts to sum to the original charge and count the payment once.

- A confirmed recurring schedule can suggest but cannot approve new classifications. Confirm selected rows together and verify unselected suggestions remain pending and reimport preserves decisions.

- Import overlapping reconciliation records and statements in either order. Verify searchable history counts each expense once and only outstanding obligations and credits carry forward. Flag conflicts without reopening settled charges.

- During setup, match existing instalments against prior reconciliation and ask only about unclear cases. Reopen and reimport overlapping statements. Verify that decisions persist, remaining payments stay visible and settled charges do not recur.

- For an ordinary card purchase on the 8th paid on the 15th, record spending in the earlier budget cycle and cash flow in the later one. Match the debit without duplicating spending.

- Verify unchanged recurrence requires no repeated approval and uncertain amounts stay outside verified totals. Test legal rule boundaries and flag unsupported cases.

- On the 9th with a cycle ending on the 10th, a bill due on the 12th appears only in the outlook. A bill due on the 10th appears in both views without a second deduction.

- Count each unpaid commitment once. Verify that savings already transferred out of included balances are not deducted again.

- Restore an external backup on a clean machine without the original PC. Verify balances, pending decisions and archived evidence. Test local backup with the external destination offline.

- Simulate an interrupted archive. Preserve the Inbox original until the archive is verified and retry without duplicating transactions. External files remain unchanged.

- Import a statement through the Inbox and drop the same file again. Verify one set of transactions and no added watch locations.

- With partial statement coverage, show only verified household metrics. Mark unsupported totals incomplete without estimates or zero substitution. A confirmed shared total still permits settlement.

- Verify the shared overview shows combined figures without exposing individual transaction details. A shared expense total alone cannot establish combined income.

- Enter a share and its equivalent full cost in separate scenarios. Verify identical obligations, a visible format choice and a correct preview after restart.

- Complete a new settlement with a pending historical correction. Exclude it from the amount due and verify it remains visible for later review after restart.

- Test each correction choice separately. A repeated import cannot apply a correction twice or restore a waived charge.

- Settle using a confirmed partner total, then import matching details. The breakdown gains detail and the balance stays unchanged.

- Interrupt collection and resume with missing coverage visible. Detect a supported download once and preserve earlier review decisions on repeat imports.

- Supported layouts match manually checked source rows and available totals.
- Repeated and overlapping imports do not change obligations or overwrite decisions; two legitimate identical purchases remain distinct.
- Card settlement transfers and invoice/payment evidence do not duplicate expenses.
- Splits, refunds, installments under the agreed policy, opening balance, and partial repayments match hand-calculated examples in both directions.
- Unreviewed or missing data is visible beside confirmed totals.
- Every contribution to the balance is traceable to its source and allocation.
- Restart and backup restoration preserve decisions and balances.

## Code plan

M01–M06. Share the split calculation in Domain/Ledger.cs. Harden Imports/Statements.cs and Inbox feedback. Connect Desktop main, review and ledger controls to Storage/LedgerReport.cs. Test recommendations with fabricated inputs and update the offline manual and rehearsal. No ledger migration. Practice saves the local personal portion alongside its decision. Retain old kits separately.

M05 backup verification. Share staging and validation in Storage/LedgerStore.cs, summarize committed rows in LedgerRecords.cs and update LedgerWindow and the hidden WPF check. Exercise cancellation, integrity and recovery in LedgerStoreTests, PostingTests and RehearsalTests. Update the manual and rehearsal. No schema, keys or backup format change.

M01/M05/M06 extension. Embed the ID during Rehearsal/New-Kit.ps1 publication and route DesktopProfile from App startup. Query existing evidence and decision tables in Storage/LedgerRecords.cs. Connect LedgerWindow, MovementWindow and ReviewWindow. Extend LedgerRecordTests, RehearsalTests, hidden WPF checks and offline instructions. No schema or backup format change. Earlier kits stay independent.

The [implementation roadmap](../../development/IMPLEMENTATION-PLAN.md) covers M00–M13, including M10A–M10C. Windows acceptance precedes mobile. Preserve the existing application and do not migrate its database.

## Implementation and evidence

2026-12-28 · Working tree after 4d57b81 on master. From finance_app using the isolated SDK, `dotnet restore --locked-mode`, `dotnet build -c Release --no-restore --no-incremental -v:q` (zero warnings/errors), `dotnet test -c Release --no-build -v:q` (78 passed, three opt-in skips), `./Test-SqlCipherUpgrade.ps1` (three phases passed). Both StatementCycleTests import orders yielded four movements, nine evidence rows and four decisions after reimport, failed backup and restore. Added malformed input, split, refund, repayment and posting comparison cases. No real data tested. Old layout evidence needs a private rerun.

`./Rehearsal/New-Kit.ps1` produced local kit `577a2e68aa494c74b2528af1d96046ad`, Recovery-kit.zip SHA256 `F266E2E313559D9723007C707E340C33ED3E8A729C56B0B30F035E9ACC2AEE5B`. Extracted guide, results, sample and transfer exclusions checked. `./Test-PublishPolicy.ps1 -Directory <extracted>/App` passed manual parity, six dependencies and four negative cases. Restricted-PATH `Household.exe --self-check` exited 0 before and after restoring the original ID. Mismatched ID and combined flags each returned 64. Ordinary `dotnet build Desktop -c Release --no-restore -v:q` and standalone self-check passed. Physical checks remain outstanding.

2026-12-27 · M05 continuation on master after c1b5575, including earlier uncommitted Windows preview work. From finance_app with isolated SDK 10.0.405, `dotnet restore --locked-mode` and `dotnet build -c Release --no-restore --no-incremental -v:q` passed with zero warnings or errors. `dotnet test -c Release --no-build -v:minimal` passed all 64 regular tests. `./Test-SqlCipherUpgrade.ps1` passed all three separate compatibility phases. Synthetic tests covered cancellation, destination races, mismatched passwords, working ledger rejection, damaged archives, separate decision counts and loss of the transfer folder after verification.

`./Rehearsal/New-Kit.ps1` produced Kit-ID `e48209a62de14fd7a9c17871ae9f8825`, Recovery-kit.zip SHA256 `BC22DA52B370AB4013F3B93004425652DBDA2828903A743D77DDEA68DDA51B71`. Verified the extracted guide, prefilled results, sample parity and transfer exclusions. `./Test-PublishPolicy.ps1 -Directory <extracted>/App` passed six dependencies, manual parity and all four negative checks. Restricted-PATH `Household.exe --self-check` returned 0, wrong ID and combined flags returned 64, restored ID returned 0. Rebuilding ordinary Desktop and running its hidden check returned 0. No physical run, deployment or live data change.

2026-12-27 · Master working tree after c1b5575, M01/M05/M06. From finance_app with the isolated 10.0.405 SDK, `dotnet restore --locked-mode` and `dotnet build -c Release --no-restore --no-incremental -v:q` passed with zero build warnings or errors. Sandboxed VSTest timed out connecting to testhost before assertions. Outside the sandbox the focused RehearsalTests and LedgerRecordTests passed 11/11. `dotnet test -c Release --no-build -v:q` passed 61 regular tests including posted history after restore, overlaps, revisions, period changes and profile separation. All three opt-in phases passed separately via `./Test-SqlCipherUpgrade.ps1`. Rebuilt and reran the regular suite after the final desktop changes.

`./Rehearsal/New-Kit.ps1` built local kit `c26d25316c8044d28b47a9f95f95af58`. Recovery-kit.zip SHA256 `348C8C2BF3D8180013488C58E88C32EC55C665F9DEEF2B45A0BAF44CB8A3FF7A`. Extracted copy passed `./Test-PublishPolicy.ps1 -Directory <extracted>/App` including manual parity, six dependencies and rejection of four altered packages. Checked guide, ID, results, sample parity and transfer exclusions. Restricted-PATH `Household.exe --self-check` passed (0) including history selection and read-only inspection. Combined flags and a substituted kit ID each returned 64. Reinstating the original ID returned 0. Only synthetic local checks. No two-PC or keyboard pass, integration or release claimed.

2026-12-22 · Documentation and APP10 after f4a453b. Local-only use and owner responsibility confirmed. Codex assists under separate change and installation approvals. No scheduling, installation, data or schema change. From finance_app with isolated SDK, dotnet restore --locked-mode, dotnet build -c Release --no-restore --no-incremental -v:q and dotnet test -c Release --no-build -v:q passed with zero build warnings/errors and 60 regular tests. ./Test-SqlCipherUpgrade.ps1 separately passed all three opt-in phases. Fresh dotnet publish Desktop -c Release --no-restore to a separate ignored folder passed Test-PublishPolicy.ps1 including the manual, notice and four negative fixtures. Restricted-PATH --self-check returned 0. Human two-PC results remain open.

2026-12-21 · M01/M05 Windows preview after 7115b49. Added offline DISTRIBUTION.txt and manual and rehearsal guidance. [Patch and distribution record](../../development/WINDOWS-DEPENDENCIES.md) maps six specific Microsoft binaries, records initial checks and identifies pending owner and recipient decisions. Verify-Publish.ps1 now checks exact manifest bytes and the project, dependency and DLL inventories. No change to the ledger or native binary. No acceptance of personal duties or third-party terms inferred.

Isolated SDK from finance_app. dotnet restore --locked-mode passed. dotnet package list --project Desktop --include-transitive --vulnerable --no-restore and the --deprecated equivalent reported no findings. dotnet build -c Release --no-restore --no-incremental -v:q clean. dotnet test -c Release --no-build -v:q passed 60 regular tests with 3 skipped. ./Test-SqlCipherUpgrade.ps1 ran those three phases separately and all passed. ./Rehearsal/New-Kit.ps1 produced a separate kit. ./Test-PublishPolicy.ps1 -Directory on its extracted App accepted six dependencies and rejected a missing notice, modified license, extra DLL and altered manifest. Restricted-PATH --self-check exited 0. No changes to the in-progress kit.

2026-12-20 · M01/M05 after 345e8ca on master. Replaced the two deprecated packages with SQLitePCLRaw.provider.sqlcipher and core 3.0.5 plus an app-local Windows x64 build of SQLCipher Community 4.22.0 and OpenSSL 3.5.10 LTS. No schema or key policy change. The [build procedure](../../development/WINDOWS-DEPENDENCIES.md) records hash-pinned sources and ongoing project patch responsibility. No claim of vendor support or deployment clearance.

Working tree from finance_app with isolated SDK 10.0.405. Desktop transitive vulnerable and deprecated NuGet checks returned no findings. Native build needed an archive response file to avoid command truncation. Locked restore, dotnet build -c Release --no-restore --no-incremental -v:q and dotnet test -c Release --no-build -v:q produced zero build warnings/errors and 60 regular passes. All three optional phases ran separately via ./Test-SqlCipherUpgrade.ps1. Initial difference was Git archive vs local fixture line endings. Both providers now use the same input, checking exact archive bytes. A copied legacy ledger, old backup, reclassification, new backup and restore, practice persistence, source hashes and rollback via the old build all passed.

Fresh dotnet publish Desktop -c Release --no-restore -o artifacts/Windows-Community and ./Rehearsal/New-Kit.ps1 passed Verify-Publish.ps1 including six dependencies, notices and updated manual. Restricted-PATH self-check on the extracted ZIP returned 0, conflicting flags 64 and missing local DLL 2 with a working copy on PATH. Mixed providers failed verification. The current two-PC exercise uses a separate older kit.

2026-12-20 · M01/M05 working tree after 66287e4 on master. [Support evidence and patch procedure](../../development/WINDOWS-DEPENDENCIES.md). Desktop publishes the tagged grant, third-party notices and offline user manual. No dependency or ledger migration. NativeBuildTests confirms SQLCipher 4.5.2 community, SQLite 3.39.2 and LibTomCrypt 1.18.2. NuGet access was blocked inside the sandbox. Online Desktop transitive vulnerable and deprecated checks outside it found no known vulnerable package and two deprecated encryption packages. No assurance of embedded library coverage.

From finance_app with the isolated SDK, dotnet restore --locked-mode, dotnet build -c Release --no-restore --no-incremental -v:q and dotnet test -c Release --no-build -v:q passed with zero warnings/errors and 60/60 tests. ./Rehearsal/New-Kit.ps1 and ./Verify-Publish.ps1 against the extracted App passed for all eight dependencies. Restricted-PATH --self-check returned 0 and invalid combined modes 64. Separate negative fixtures rejected missing inventory, stale manual, changed DLL and unlisted package version. No changes to the ongoing rehearsal kit.

2026-12-20 · M05/M06 and partial M10C, master working tree after 2a38a82. DesktopProfile separates rehearsal windows and local state. Rehearsal/ contains a synthetic bank export, kit builder, manual checklist and blank results. Tests/RehearsalTests.cs restores after removing its temporary source profile. No migration. From finance_app with SDK 10.0.405 ran dotnet restore --locked-mode, dotnet build -c Release --no-restore --no-incremental -v:q, dotnet test -c Release --no-build -v:q (clean build, 59/59 passed), ./Rehearsal/New-Kit.ps1. Extracted ZIP with restricted PATH returned 0 for --self-check and 64 for --rehearsal --self-check. Checked fixture equality and transfer exclusions. Local automation only. Two-PC execution and manual keyboard checks pending.

2026-12-19 · M05/M06 working tree on master after 8f11684. Storage pins posted sources and evidence links under the review lock and reconciles divergent checkpoints on unlock. Desktop blocks stale posting and requests an unlock for legacy or recovered reviews. Unrelated drafts survive, affected links return to review and a protected displaced checkpoint stays local. No schema or settlement change. From finance_app with isolated SDK 10.0.405 ran dotnet restore --locked-mode, dotnet build -c Release --no-restore --no-incremental -v:q, dotnet test -c Release --no-build -v:q. Concurrent builds briefly contended for generated files. Serial repeat clean, 58/58 synthetic tests passed including older-backup recovery. dotnet publish Desktop -c Release --no-restore -o artifacts/Windows -v:q succeeded and restricted-PATH Household.exe --self-check exited 0. Separate PC and human review outstanding.

2026-12-19 · M05/M06 and partial M10C on master after 2d9557b. Sol implemented ledger, retention checks, recovery and WPF workflows. Integrated reviewed posting, verified archive and automatic local backup before Inbox cleanup. Synthetic Hebrew tests cover changed inputs, duplicate retry, backup failure, tampering, restore and reclassification. Locked restore, non-incremental Release build (zero warnings/errors), 53 passing tests, self-contained win-x64 publish and restricted-PATH --self-check exit 0. Eight private exports passed read-only preview and screening. No originals posted or committed. SQLCipher upstream notice packaged. See SESSION-HANDOFF.md for limits and next checks.

2026-12-19 · master db15983 plus review work in finance_app/{Desktop,Domain,Imports,Storage,Tests}. ReviewWindow connects source selection, explicit dates, batch decisions, overlap linking and gap lookup. ReviewJournal protects metadata with Windows user credentials independently of live ledger storage. Originals and transaction text remain outside the checkpoint.

Using the isolated SDK from finance_app, dotnet restore --locked-mode, dotnet build -c Release --no-restore --no-incremental -v:q, dotnet test -c Release --no-build -v:q and dotnet publish Desktop -c Release --no-restore -o artifacts/Windows -v:q passed. Zero build warnings/errors, 35 tests passed. Packaged Household.exe --self-check with restricted PATH exited 0. Synthetic checks include review restart at next pending row, Hebrew search, coverage gaps, links, stale writers and damaged-checkpoint recovery. PowerShell PreviewBatch.Read accepted 8/8 local Excel samples with matching controls without saving actual reviews. Clean-device validation, portable recovery and live ledger integration are still open.

2026-12-19 · master 1a1f51b plus Inbox and storage changes in finance_app/{Desktop,Imports,Storage,Tests}. From finance_app using the isolated SDK, ran dotnet restore --locked-mode, dotnet build -c Release --no-restore --no-incremental -v:q, dotnet test -c Release --no-build -v:q, dotnet publish Desktop -c Release --no-restore -o artifacts/Windows -v:q. Zero warnings and errors, 28/28 passed. Hidden Household.exe --self-check exited 0 with SDK paths removed. Verified Hebrew search, control focusability and restart on synthetic data. PowerShell PreviewBatch.Read over authorised Excel samples reported 8/8 accepted with matching controls after build. Earlier probe during rebuild lacked the output DLL and was rerun after completion.

Tests cover partial batch failure, file locks, scope of Inbox scans, malformed references, cached formulas, quota rollback and repeated overlapping confirmations after restart. No raw financial data persisted. [Native SQLCipher package](https://www.nuget.org/packages/SQLitePCLRaw.lib.e_sqlcipher/2.1.11) notes unsupported binaries. Review [upstream licence obligations](https://www.zetetic.net/sqlcipher/license/) separately before production distribution. No sign-off implied by synthetic tests.

2026-12-18 Windows preview · master b910c7c plus working-tree changes. M00 inventory and M02 domain cases verified. M01 and M03–M06 partial. Changes in finance_app/{Domain,Imports,Storage,Desktop,Tests}, isolated SDK selection and lock files, README and development guides. External inputs stay read-only.

- Verified Microsoft SDK archive against its published SHA-512 and extracted 10.0.405 under ignored artifacts. From finance_app using the [documented environment](../../finance_app/README.md), ran `dotnet restore --locked-mode`, `dotnet build -c Release --no-restore -v:q`, `dotnet test -c Release --no-build -v:q`, `dotnet publish Desktop -c Release --no-restore -o artifacts/Windows -v:q` and `Household.exe --self-check`. Zero build warnings/errors, 19/19 synthetic tests, hidden WPF layout/search check exit 0. Sandbox testhost connection timed out twice before approved local execution succeeded.
- Synthetic cases cover mirrored obligations, instalments, refunds, rounding, approval revision, cash outlook, Hebrew bidirectional controls, bank balance continuity, two-sheet totals, duplicate preview, failed batch rollback, altered archive rejection and encrypted database restore with a separate key. No legal rates computed. No real files archived.
- Read-only comparison via PowerShell reader against independent Python openpyxl and HTML extraction matched source row, sheet, dates, signed amounts and descriptions for all eight supplied Excel exports. See [inventory](../../development/source-formats.md). Initial Hebrew currency footer rejection led to explicit sum verification on every sheet.
- `dotnet list Storage package --vulnerable --include-transitive` reported no known NuGet findings at check time. Package metadata describes unofficial unsupported SQLCipher binaries. No production security sign-off, human statement reconciliation, clean-device test, second computer or phone validation.

2026-12-18 planning verification on master c9f3dd3 plus uncommitted documentation edits. PowerShell checked local Markdown link targets using Test-Path across seven changed documents and asserted the ordered list of 16 unchecked tasks and five phase headings. The saved planning Page contained the same task sequence. git diff --check passed. No application checks were run.

2026-12-18. Planning only on master at c9f3dd3 plus working-tree edits. Revised roadmap, decisions, start guide, README, index and handoff. Reviewed two historical summaries and workbook structures privately. Layout mappings and actual balances remain unverified. Earlier checks apply only to the prior roadmap.

Historical planning documentation delivered on 2026-10-10. Its eight-file structural validation applied only to the initial roadmap and did not validate the legacy application.

## Integration and versions

9247c21 on master contains the 28 December implementation and rehearsal updates. The fictional statement remains versioned as finance_app/Rehearsal/statement.html. No release or physical acceptance claimed.

4d57b81 was pushed directly to origin/master and verified on 27 December. It contains the previous kit isolation, evidence history and backup verification work. The 28 December local preview has no assigned release.

Windows preview implementation commit 4a2e9a7 on master. Pre-push rerun on the same sources passed locked restore, non-incremental Release build (zero warnings or errors), 19 tests and the self-contained Windows --self-check. No application release or version assigned.

Planning-document integration: branch `codex/finance-roadmap-registry`, requested PR base `master` (2026-10-10). This integrates the roadmap only; application implementation remains planned. Commit and PR evidence will be recorded when available.

Git history shows planning [PR #2](https://github.com/LizaFridman/Finance/pull/2) merged at 689d4e2. This is documentation history only.

## Next action and blockers

Run A1–A5, B1–B4 and K on both physical PCs with the 28 December kit, including mixed splits, pending navigation, posting summary, ledger totals and recovery. Keep earlier results separate. Investigate failures before M07 or real use. Confirm actual provider controls separately. Monthly checks still require fresh approval at readiness.

## History

- 2026-12-19 · Integrated reviewed ledger posting, encrypted archives and portable backups. Added per-step handoff checkpoints at user request.

- 2026-12-19. Integrated persistent statement review and per-source period tracking. Retain private local progress without inferring completeness from transaction dates or merging similar purchases automatically.

- 2026-12-19. Added local Inbox detection and isolated file results so one rejected export does not block a batch. Added durable evidence links and tested database-full recovery independently of real financial data.

- 2026-12-18. Implementation approved. Explicit Hebrew support requested. Applied APP1 through Finance Reflect. Started the isolated Windows replacement and kept real statement previews read-only during storage validation.

- 2026-12-18. Consolidated the five phases under this active intent so the two-PC workflow, desktop release criteria and later phone work have one sequence.

- 2026-12-18. Either partner may record repayments immediately. Retain attribution and allow later disputes. Test duplicate offline entries and subsequent bank matches.

- 2026-12-18. Both partners must independently approve the same monthly settlement calculation.

- 2026-12-18. Approved independent offline desktops with automatic local sync and conflict review. Settlement approval remains open.

- 2026-12-18. Partners use separate computers. Plan for separate private Inboxes and a shared balance that converges after repeated sync without copying private statements.

- 2026-12-18. User delegated interface choice based on usability and reliability. Recommend an independent self-contained .NET/WPF desktop app over the earlier Streamlit proposal. No prototype or comparative reliability tests yet.

- 2026-12-18. Excel exports cover all required providers. Read-only signature checks found seven ZIP-based .xlsx files and one .xls with HTML markup. Layouts and financial contents remain unverified.

- 2026-12-18. Deliver the complete Windows monthly workflow first. Both profiles must work without phones. Mobile review, capture and sync follow later.

- 2026-12-18. Each partner chooses which totals to share during setup. Keep preferences until changed.

- 2026-12-18. The user chose separate private profiles with optional sharing for both partners.

- 2026-12-18. Sync on opening either phone app at home. Preserve pending entries and retry on the next open if the desktop is unavailable.

- 2026-12-18. Target one iPhone and one Android phone. Test pending capture recovery after restart and low storage on both.

- 2026-12-18. Both partners can capture cash expenses, repayments, notes and classifications offline for confirmation after local sync.

- 2026-12-18. Chose encrypted offline copies with local synchronisation for both phones.

- 2026-12-18. Both partners need mobile review alongside desktop management. Revisit desktop-only access assumptions without assuming cloud hosting.

- 2026-12-18. Confirmed ILS settlement using actual charges including attributable fees once.

- 2026-12-18. Chose quick personal amount entry with optional category detail for mixed purchases.

- 2026-12-18. Use prior classifications as suggestions only. Require explicit individual or batch approval for new transactions.

- 2026-12-18. Import historical records for search and analysis while preserving agreed settlements as closed.

- 2026-12-18. Chose one-time guided review for existing instalments to avoid reconstructing settled items every month.

- 2026-12-18. D05 now recognises full spending and settlement at purchase. Later instalments affect cash flow only.

- 2026-12-18. Use purchase dates for ordinary card spending and payment dates for cash flow and obligations.

- 2026-12-18. Confirmed recurring detection with one approval and change monitoring. Reaffirmed APP7 for financial calculations.

- 2026-12-18. Chose a separate 30-day outlook to reveal commitments just beyond the budget boundary.

- 2026-12-18. Selected both spending figures so the household can see the effect of savings and reserves.

- 2026-12-18. Selected automatic encrypted local backups with an optional external copy for recovery.

- 2026-12-18. Approved the narrow encrypted-originals exception for audit evidence. The rule file remains unchanged during planning.

- 2026-12-18. Chose automatic private archiving to retain evidence without manual filing. No files moved or privacy rules changed.

- 2026-12-18. Chose a private Inbox plus drag and drop for occasional imports from elsewhere.

- 2026-12-18. The user chose verified household figures only. Missing statements must remain visible without blocking supported settlements.

- 2026-12-18. Extended the overview to combined household financial health while preserving transaction privacy.

- 2026-12-18. Remember the usual partner reporting format to avoid repeated arithmetic and accidental double splitting.

- 2026-12-18. Pending historical corrections must stay visible with reminders while current settlements proceed independently.

- 2026-12-18. The user chose individual review because a single correction policy need not fit every discrepancy.

- 2026-12-18. Accepted flexible partner reporting so a missing detailed export does not delay settlement.

- 2026-12-18. Extended planning to cover guided downloads and automatic local import because remembering sources, selecting periods and organising files create recurring work. No implementation or bank access.

- 2026-10-10: Consolidated the initial finance-app request, Gemini-plan review, Excel-first narrowing, and fresh-start discussion into one planned intent. Recommendations are explicitly separated from user requirements.
- 2026-10-10: Extended this active intent at the user's request with a full M00-M11 task breakdown, decisions ledger, shared session instructions and handoff. Both Codex and Claude Code are routed to the same maintained documents; Gemini plans are now historical references read only for a specific gap. Application status remains planned because the implementation has not begun.
- 2026-10-10: Updated the root README at the user's request to distinguish the unverified legacy application from the planned replacement, link the maintained roadmap/registry, and label legacy commands as unverified reference commands. Removed stale machine-installation and feature-readiness claims. No application code changed.
- 2026-12-19. Extended M05/M06 after direct master commit 8f11684 to protect posted identities and recover across divergent checkpoints. PostingTests adds sealed orphan restart, busy cleanup and changed-file retries. Locked restore and 3/3 focused cases passed outside the VSTest sandbox connection limit before journal changes.
- 2026-12-19. Journal protection is persisted before SQL commit. Forced a deferred constraint failure at commit and verified rollback, editable draft recovery and single retry. Focused posting tests passed 4/4 with the working-tree storage changes.
- 2026-12-19. Completed the requested safeguards and verified recovery against divergent and older related checkpoints. Next check is independent Windows recovery. No production release.
- 2026-12-20. Extended recovery verification at user request with isolated rehearsal mode and a reproducible kit so a second PC can test loss of the source profile without touching real records. No release or manual pass claimed.
- 2026-12-20. Extended Windows acceptance at user request to verify support and notices, document patch handling and maintain a readable manual with current capabilities, gaps and troubleshooting. Deployment remains blocked by unsupported native encryption. Future releases require manual review and package parity.
- 2026-12-20. User requested free maintained encryption qualification while the physical rehearsal runs. Extended APP2/APP8 work with source builds, package checks and isolated upgrade and rollback tests. Treat the Community build as a synthetic preview pending physical testing and project maintenance coverage.
- 2026-12-20. Repeated Build-SqlCipher.ps1 from clean source directories with the cached hash-checked inputs. The same machine produced matching libcrypto.a and sqlcipher.dll hashes. A corrupt cached tool was rejected before extraction. Local synthetic qualification passed. Device tests and production approval remain open.
- 2026-12-21. Extended existing Windows acceptance with distribution checks, manual guidance and patch handover duties. Owner consent, audience and valid application credit are unresolved. Private synthetic testing only. No external release.
- 2026-12-22. User confirmed private local use only. Distribution and related credit decisions are deferred. Updated the manual, notice, roadmap and handoff locally. No change to executable behavior or existing rehearsal kits.
- 2026-12-22. Owner accepted maintenance responsibility and approved APP10, documentation, synthetic verification and push. Monthly monitoring is deferred pending real-data readiness and fresh owner approval. No daily checks. Preserve a verified backup and prior app before approved installation.
- 2026-12-27. User requested further development ahead of rehearsal to exercise the latest preview. Earlier kits shared a rehearsal folder and direct launch selected the ordinary profile. The new kit isolates launches by ID. Added inspection of posted decisions and exact archived rows so both PCs can verify more than counts. Earlier kits remain untouched and their results cannot certify this build.
- 2026-12-27. Continued on request. Previously a user had to approve a restore before verification and had no independent backup check in Ledger. Added a temporary verification copy and a summary before approval so the user can check the transfer on either PC and cancel safely. The latest kit replaces the earlier candidate for new runs only.
- 2026-12-28. User requested independent implementation up to mandatory rehearsal. Added synthetic mixed split practice, reader checks, overlap navigation, a posting comparison and movement totals so the physical run can check classification and amounts before and after recovery. No manual acceptance inferred.
- 2026-12-28. Prepared the requested repository handoff with remaining tasks, synthetic inputs, expected controls and fresh checkout instructions. Verified all 428 ZIP files against the local kit, the sample against its source and the package notices against the checkout. Keep generated backups and binaries local.
