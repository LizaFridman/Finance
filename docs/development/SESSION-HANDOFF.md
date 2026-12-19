# Finance implementation handoff · 2026-12-19

[Start here](START-HERE.md) · [Active intent](../change-registry/entries/FIN-20261010-excel-mvp-b7e2.md) · [Roadmap](IMPLEMENTATION-PLAN.md) · [Usage and build](../../finance_app/README.md)

**New chat prompt**

> Read AGENTS.md and docs/development/SESSION-HANDOFF.md. Resume at the next unchecked step using Sol for implementation. Update this handoff after each step. Test and push only reviewed application and documentation changes. Keep private financial data local.

## Completed checkpoints on master after 2d9557b

1. Storage. Storage/LedgerRecords.cs migrates to schema 3. Saved source, coverage, row fingerprints, movement IDs and decisions bind to evidence under a journal revision lock. Choices and periods have audit history.
2. Archive. Desktop/LedgerPosting.cs checks the original against the preview and retention screen, verifies AES-GCM archival before SQLCipher commit, then verifies an automatic snapshot before handle-based Inbox removal. External files stay untouched. An interrupted post can leave an unreferenced encrypted file for retry.
3. Recovery. Storage/LedgerStore.cs and Desktop/LedgerWindow support passphrase unlock, external backup, staged empty-directory restore and rebuilding a missing posted review. Unposted reviews are Windows-user local. Existing reviews are preserved. Open Ledger before reviewing on a fresh profile.
4. Verification. Locked restore and non-incremental Release build clean. 53 tests passed including recovery in fresh directories, tampering and blocked backup retry. Packaged restricted-PATH self-check returned 0 after fixing stale date readiness. Eight local files passed read-only preview and retention screening. No real posting. No production release.

## Resume here

- [ ] M05/M06. Prevent editing posted source/link identities into an unpostable local state. Exercise interrupted post and cleanup retries and recovery when a different review checkpoint exists. Keep agreed settlements unchanged.
- [ ] Rehearse recovery on a separate Windows PC with synthetic files, human keyboard review and loss of the original profile. Verify SQLCipher build support, patch policy and remaining third-party notices before deployment. Screening cannot identify every unlabeled secret. Full local snapshots accumulate without pruning.
- [ ] M07 historical reconciliation follows these checks. No live settlement, sync or mobile yet. Preserve legacy files, local settings and personal data. Never stage private exports, credentials, databases or build artifacts.
