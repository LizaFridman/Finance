# Finance implementation handoff · 2026-12-20

[Start here](START-HERE.md) · [Active intent](../change-registry/entries/FIN-20261010-excel-mvp-b7e2.md) · [Roadmap](IMPLEMENTATION-PLAN.md) · [Usage and build](../../finance_app/README.md)

**New chat prompt**

> Read AGENTS.md and docs/development/SESSION-HANDOFF.md. Resume at the next unchecked step using Sol for implementation. Update this handoff after each step. Test and push only reviewed application and documentation changes. Keep private financial data local.

## Completed checkpoints on master after 2d9557b

1. Storage. Storage/LedgerRecords.cs migrates to schema 3. Saved source, coverage, row fingerprints, movement IDs and decisions bind to evidence under a journal revision lock. Choices and periods have audit history.
2. Archive. Desktop/LedgerPosting.cs checks the original against the preview and retention screen, verifies AES-GCM archival before SQLCipher commit, then verifies an automatic snapshot before handle-based Inbox removal. External files stay untouched. An interrupted post can leave an unreferenced encrypted file for retry.
3. Recovery. Storage/LedgerStore.cs and Desktop/LedgerWindow support passphrase unlock, external backup, staged empty-directory restore and rebuilding a missing posted review. Unposted reviews are Windows-user local. Existing reviews are preserved. Open Ledger before reviewing on a fresh profile.
4. Verification. Locked restore and non-incremental Release build clean. 53 tests passed including recovery in fresh directories, tampering and blocked backup retry. Packaged restricted-PATH self-check returned 0 after fixing stale date readiness. Eight local files passed read-only preview and retention screening. No real posting. No production release.

## Safeguards after 8f11684

1. PostingTests.cs recreates a sealed orphan using an empty snapshot and a same-key archive. A busy Inbox file survives commit, a replacement survives retry, and the matching original is removed on restart with one movement and one evidence row. Isolated SDK locked restore passed. VSTest timed out connecting inside the sandbox. Outside it, dotnet test Tests -c Release --no-build --filter FullyQualifiedName~PostingTests passed 3/3 before journal changes.

2. Storage/ReviewJournal.cs and LedgerRecords.cs protect posted sources and links before commit. Desktop review and unlock now reconcile local checkpoints. A deferred SQLite constraint in PostingTests forces failure at commit after protection is persisted. Restart reconciles the draft and retry succeeds. Isolated dotnet test Tests -c Release --no-restore --filter FullyQualifiedName~PostingTests passed 4/4 outside the sandbox.

3. LedgerRecordTests.cs now checks stale windows, changed source/link attempts, divergent checkpoints, displaced copies and draft retention. README covers the unlock and retry flow. Release build passed with zero warnings or errors.

4. Explicit restore also checks an older related backup. Its posted decisions win while unrelated drafts remain. Review keeps a Windows-user-protected review.v1.*.displaced copy of a divergent checkpoint. Inspect pending rows before reposting. The final suite passed 58/58. The self-contained Windows package passed --self-check with SDK paths removed. Overlapping builds caused a transient file lock, then a serial locked restore, non-incremental Release build and 58/58 tests passed with no warnings or errors. See registry for commands. No second PC or human keyboard rehearsal yet.

## Rehearsal preparation · 2026-12-20 after 2a38a82

1. Rehearsal/statement.html and Tests/RehearsalTests.cs supply and exercise three synthetic Hebrew/English bank rows. From finance_app, dotnet test Tests -c Release --no-restore --filter FullyQualifiedName~RehearsalTests passed 1/1. The test removes its temporary source tree before recovery. This is a same-machine simulation. Next prepare isolated launcher, checklist and portable kit.

2. DesktopProfile and WPF startup route --rehearsal to a separate HouseholdFinanceRehearsal tree. All three titles identify rehearsal mode. Invalid launch modes exit 64. Isolated SDK locked restore and non-incremental Release build clean, 59/59 tests passed. Next verify the actual transfer ZIP and its self-check.

3. Rehearsal/New-Kit.ps1 produced a local kit. The extracted transfer ZIP passed restricted-PATH --self-check (0) and rejected --rehearsal --self-check (64). The PC A fixture matched the tested file and the ZIP excluded original, ledger and review data. [Keyboard and recovery guide](../../finance_app/Rehearsal/GUIDE.md) and [results sheet](../../finance_app/Rehearsal/RESULTS.txt) are included. Build again per [README](../../finance_app/README.md) if needed. No physical PC B or human keyboard result yet.

## Dependency review · 2026-12-20 after 66287e4

1. Probed the existing win-x64 publish via a synthetic in-memory connection. SQLCipher 4.5.2 community, SQLite 3.39.2 and LibTomCrypt 1.18.2 loaded. NuGet reports both 2.1.11 encryption packages deprecated, no vulnerable Desktop package reported. This blocks production use. Next document patch policy, verify packaged notices and include the current user manual. The user is running the two-PC rehearsal independently.

2. Added finance_app/USER-MANUAL.txt, linked both READMEs and made manual review part of START-HERE. Checked the Windows preview instructions against the WPF screens, import formats, posting and restore behavior. Use synthetic data only. Next check package parity and notices.

3. Desktop now packages the manual, tagged SQLCipher notice and ThirdPartyNotices inventory. NativeBuildTests pins the observed engine and provider versions for review. Locked restore and Release build clean, 60/60 tests passed. Next verify a separate fresh ZIP, including missing-file rejection. Do not replace the user's ongoing rehearsal kit.

4. [Dependency review and patch policy](WINDOWS-DEPENDENCIES.md) documents the unsupported build and Microsoft distribution terms. A separate fresh ZIP passed Verify-Publish.ps1 and restricted-PATH checks (0 and 64). Negative copies rejected stale manual, absent inventory, altered DLL and dependency drift. Current [manual](../../finance_app/USER-MANUAL.txt) was checked and shipped in that verification kit only. Keep using the same kit on both rehearsal PCs.

## Resume here

- [x] M05/M06 posted identities, different-checkpoint recovery and interrupted posting and cleanup retries. Settlement logic unchanged.
- [ ] Rehearse recovery on a separate Windows PC with synthetic files, human keyboard review and loss of the original profile. Record the user results when available.
- [x] Verify SQLCipher support, document patch policy and package notices and manual.
- [ ] Qualify a maintained encrypted build and resolve external distribution obligations before deployment. Screening cannot identify every unlabeled secret. Full local snapshots accumulate without pruning.
- [ ] M07 historical reconciliation follows these checks. No live settlement, sync or mobile yet. Preserve legacy files, local settings and personal data. Never stage private exports, credentials, databases or build artifacts.
