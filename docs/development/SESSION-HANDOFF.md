# Finance implementation handoff · 2026-12-28

[Start here](START-HERE.md) · [Active intent](../change-registry/entries/FIN-20261010-excel-mvp-b7e2.md) · [Roadmap](IMPLEMENTATION-PLAN.md) · [Usage and build](../../finance_app/README.md)

**New chat prompt**

> Read AGENTS.md and docs/development/SESSION-HANDOFF.md. Resume at the next unchecked step using Sol for implementation. Update this handoff after each step. Test and push only reviewed application and documentation changes. Keep private financial data local.

## Current Windows preview

**Synthetic data only.** Use the 28 December kit below for a new run. Do not mix versions within a run, replace older files, reset profiles or infer manual success. Record results by Kit-ID.

### Latest rehearsal kit · 2026-12-28

- Local working tree after 4d57b81. On PC A open `finance_app/artifacts/Rehearsal/577a2e68aa494c74b2528af1d96046ad/Kit/READ-ME.txt` and use Start rehearsal.cmd. The fictional XLS stays on A. Transfer only Recovery-kit.zip and the full synthetic external backup folder to B. Use fresh test logins. Check the full Kit-ID against both result sheets and window titles. The ZIP hash is in the registry.
- M01–M06. Try a mixed split in Practice (Alt+A then Alt+X), find hidden pending rows (Alt+N), check the entire posting summary and compare filtered ledger totals on both PCs (Alt+F resets filters). Check history, verification and cancelled restore as described in the guide. Practice amounts stay outside the posted ledger.
- Locked restore and clean Release build, 78 regular tests, three compatibility phases, hidden standalone and extracted WPF checks, wrong-ID rejection, guide, manual and packaging checks passed. Synthetic tests used monthly, partial and annual exports in both orders, a failed backup and restoration. Existing kits were preserved. No install, release or live data change.
- Physical rehearsal is the next prerequisite. Keep M07 and real records on hold. After passing, repeat private layout checks with the stricter reader and confirm provider totals and overlap evidence. No stable reference assumption or automatic matching. Monthly maintenance still needs fresh approval at readiness.

### Earlier rehearsal kit · 2026-12-27

- From the working tree after c1b5575, use `finance_app/artifacts/Rehearsal/e48209a62de14fd7a9c17871ae9f8825/` on PC A for a new run. Read Kit/READ-ME.txt, run Kit/Start rehearsal.cmd and open PC-A-only.xls from the parent folder. PC B gets Recovery-kit.zip and the complete synthetic backup directory only. Check the [registry](../change-registry/entries/FIN-20261010-excel-mvp-b7e2.md) for the ZIP hash. These ignored local builds do not travel through Git.
- M01. Desktop startup and New-Kit.ps1 bind the rehearsal to its full ID, check Kit-ID.txt and isolate all kit launches under %LOCALAPPDATA%/HouseholdFinanceKits/<Kit-ID>. Results have the ID prefilled. Older kits are unchanged. Use fresh test logins.
- M05/M06. Ledger Alt+H shows committed evidence, posted periods and decision history. Alt+A from that dialog opens the matching archived row read-only with local review choices. Check A5 and B3. No schema change. The manual, guide and result sheet are current for this kit.
- M05. Before unlocking, use Alt+V on PC A to verify the finished backup. On PC B use Alt+R, check the counts and activity dates, cancel once, then repeat and approve. Verification needs room for a temporary copy. It does not identify the kit or the most recent backup. The earlier c26d25316c8044d28b47a9f95f95af58 kit lacks these checks and is unchanged.
- Clean Release build, 64 regular tests, three separate upgrade/rollback phases, extracted package checks including manual parity, and hidden WPF checks passed. A wrong kit ID was rejected. A subsequent ordinary `dotnet build Desktop -c Release --no-restore -v:q` and standalone `--self-check` also passed. Physical recovery, Hebrew display and human keyboard checks remain open. No installation, release or change to real data.

### Earlier work

- [User manual](../../finance_app/USER-MANUAL.txt) covers supported and missing capabilities and troubleshooting. Keep it current with each user-visible change and check package parity.
- [Build and patch procedure](WINDOWS-DEPENDENCIES.md) covers PowerShell 7, Git for Windows, the pinned SDK and native prerequisites. Run Build-SqlCipher.ps1 before a clean build. Publish into a fresh folder. Use Verify-Publish.ps1 and the package self-check.
- [Two-PC guide](../../finance_app/Rehearsal/GUIDE.md) and [result sheet](../../finance_app/Rehearsal/RESULTS.txt) cover A1–A5, B1–B4 and K. Store only sanitized results.
- Earlier verified work through 345e8ca includes protected schema 3 ledger posting, validated archives, backup before Inbox removal, interrupted-save recovery, pinned sources and links, divergent checkpoint handling and an isolated --rehearsal profile. The registry holds historical evidence. Drafts remain tied to the original Windows user. Local snapshots accumulate. Screening cannot identify all secrets.

## SQLCipher replacement qualification · after 345e8ca

1. Sol built isolated legacy tests, generated a synthetic 4.5.2 backup with archive, live ledger and practice fixture under ignored artifacts and retained the original test binaries for rollback. Selected upstream SQLCipher Community 4.22.0.

2. Reviewed the managed dependency change to SQLitePCLRaw.provider.sqlcipher and core 3.0.5. Online NuGet Desktop checks with transitive packages returned no deprecations or known vulnerability findings. Superseded the initial 3.5.9 trial after confirming OpenSSL 3.5.10 is a security patch. Use pinned assembly-enabled OpenSSL 3.5.10 only.

3. Storage now initializes the app-local sqlcipher.dll via the managed provider. Added Build-SqlCipher.ps1 and Test-SqlCipherUpgrade.ps1, updated the native version checks, manual and component notices, and separated the default publish folder. Do not mix kit IDs.

4. Built win-x64 SQLCipher 4.22.0 with OpenSSL 3.5.10. The original Windows archive command truncated its argument list. Replaced it with an object response file and verified all 1,021 objects. Native imports are Windows system libraries. Locked restore and non-incremental Release build were clean. 60 regular tests passed, three opt-in compatibility phases ran separately.

5. ./Test-SqlCipherUpgrade.ps1 passed all three phases. Initial comparison caught CRLF vs LF from Git archive. Both test processes now get the identical synthetic file and still compare exact bytes. Candidate opened a legacy copy, restored the old backup, changed a decision, reposted and restored a new backup. Practice state persisted. Old build restored the untouched pre-upgrade backup. Original hashes matched.

6. Separate Windows-Community publish and fresh ZIP passed Verify-Publish.ps1 (six dependencies). Extracted --self-check returned 0 with restricted PATH and invalid combined flags returned 64. A disposable copy without sqlcipher.dll failed closed with exit 2 despite a valid copy on PATH. Mixed providers rejected. Original rehearsal kit unchanged.
7. Independent build from pinned inputs in a different directory produced the identical DLL (4D70AA2175EF23B70F3C317BF4355A8E28B31C04D193A3B5174436E74112BC23). Corrupted input was rejected before extraction. Local synthetic qualification passed. See WINDOWS-DEPENDENCIES.md and the registry for evidence. The earlier Community kit under finance_app/artifacts/Rehearsal/9b919f7d0b0b4a0a9c80c1cddd4615c4 remains available for its own historical run.

## Distribution and maintenance · 2026-12-21 after 7115b49

1. Confirmed the self-contained publish contains all six Windows binaries listed in Microsoft's separate licensing guidance. Reviewed the .NET Library and Windows SDK redistribution conditions. No owner consent, external end-user agreement or copyright credit can be inferred from a repository name.

2. Added DISTRIBUTION.txt to the Windows project and updated USER-MANUAL.txt and the rehearsal guide for the private synthetic preview. The existing kits stay unchanged. Locked restore passed. Online NuGet transitive vulnerability and deprecation checks reported no findings.

3. WINDOWS-DEPENDENCIES.md now records the six binary-specific terms, required external approval evidence, current dependency review and next manual checkpoint (12 January 2027). Patch duties include advisories, both PC updates and handover. Patch owner acceptance was outstanding at that checkpoint. The Release build was clean, 60 regular tests passed.

4. Sol hardened Verify-Publish.ps1 and added Test-PublishPolicy.ps1. The fresh synthetic ZIP passed with six dependencies and a restricted-PATH self-check (0). Negative cases rejected missing distribution information, changed OpenSSL license, unlisted nested DLL and changed dependency graph. The separate baseline, candidate and rollback phases each passed. The verifier checks inventory and notice parity, not legal clearance.

## Local maintenance update · 2026-12-22

The owner approved the documentation changes, tests and repository push only. No scheduler, installation or live data changes. Release build clean. All 60 regular tests and three isolated compatibility phases passed. A separate local publish matched the updated manual and notice, rejected four altered fixtures and passed the hidden self-check. The existing rehearsal kits remain unchanged.

## Resume here

- [ ] Record A1–A5, B1–B4 and K on separate PCs for the latest kit above. Keep any earlier results separate. Investigate failures before deployment.
- [x] 2026-12-22. User confirmed local use only. Updated the manual and notice locally. Defer distribution and copyright credit decisions unless scope changes.
- [x] 2026-12-22. The owner accepts maintenance responsibility. Codex assists with technical maintenance. No recurring schedule is enabled and no daily monitoring is planned. Once the first phase is ready for real data, ask the owner again before enabling monthly read-only checks. Obtain owner approval before changes and separately before installation. No automatic changes or installation.
- [ ] Complete synthetic qualification before considering real data. Keep the previous app and verified pre-update backup. Test restoration on copies and preserve originals. The prior 12 January checkpoint is not a recurring schedule.
- [ ] Confirm recovery and human keyboard use on two separate Windows PCs with the Community candidate. Keep the current kit unchanged.
- [ ] M07 historical reconciliation follows the checks above. No live settlement, sync or mobile. Preserve legacy files, local settings, original statements and personal data. Never stage private exports, secrets, databases or build artifacts.
