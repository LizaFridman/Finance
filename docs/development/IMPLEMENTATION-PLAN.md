# Household Finance implementation plan

Approved for implementation · 18 December 2026 · FIN-20261010-excel-mvp-b7e2

Success means either partner can stop mid-review, return weeks later and see the next action, confirmed balance and its evidence without reconstructing a handover. Deliver a complete Windows month on two independent PCs first. Phones follow after desktop acceptance.

# The monthly experience

**First run.** Create a private profile, choose recovery protection, pair computers with explicit verification, and choose sharing for each measure. Register each provider once using a local nickname, owner, export instructions and expected coverage. Show where downloads go. Never request bank credentials. Review the starting reconciliation and only uncertain previous instalments.

**Home.** Put the period and last successful sync at the top. Show one primary action, two spending figures, the partner balance in words and the next commitment. Keep completed steps collapsed. Always offer Resume. Distinguish Private, Missing, Pending and Verified using words as well as colour.

```text
Household       11 Jan – 10 Feb        Last sync yesterday
Next step       [ Review 3 purchases ]          2 of 3 files received
After bills     ₪2,500                 After reserves  ₪1,800
Settlement      You owe ₪120           Awaiting approval
Next 30 days    12 Feb · payment after this cycle
[See calculation]    [Personal]    [Continue later]
```

Illustrative only. If an input is missing or private, suppress affected figures. Show exactly which period or permission is missing without exposing private activity.

**Collect.** Show the next missing provider, dates, format and Open provider button. Users sign in themselves. Detect completed downloads on launch and while running. Accept multiple dropped files. Display counts for new, matched, ambiguous and rejected rows. A rejected file stays visible with a recovery action.

**Review.** Group suggestions by category and confidence. Show payer, amount, reason and source. Allow explicit batch approval, quick personal amount entry, detailed splits, skip and undo with history. Display the effect on both partners before saving. Save progress after each decision. Never ask again for unchanged reviewed rows.

**Settle.** Show the opening position, changes by payer, repayments, separate rent schedule, pending corrections and closing amount. Selecting a line reveals its evidence within permissions. Show changes since last approval. Keep agreement and payment status separate.

**Finish.** Confirm both approvals, outstanding payments, any deferred corrections, backup status and next missing coverage. Carry these forward automatically. Reopening must work without a new spreadsheet or written summary.

# Architecture and data

**Proposed Windows implementation.** Isolate the replacement under finance_app/ with its own supported .NET SDK selection, solution, locked dependencies and self-contained WPF packaging. Keep the legacy solution, scraper and database untouched. Verify both PCs can run the package. Avoid a browser server for routine desktop use.

**Boundaries.** Domain owns pure calculations. Application coordinates import, review, approval and recovery. Importers read workbook cells without network access. Infrastructure owns encrypted local storage, keys and archives. Sync exchanges permission-filtered records. Desktop owns screen state and accessibility. Tests use synthetic fixtures. Mobile later consumes the same versioned contracts.

**Private store.** One encrypted SQLite database per profile. Use internal random IDs. Sources and coverage link to import batches, evidence rows and archive references. Separate immutable source facts from reviewed transactions, splits, commitments, categories, budget targets and review checkpoints. Do not retain prohibited identifiers in extracted data, filenames, logs or errors.

**Household records.** Store shared expense revisions, partner summaries linked to their covered period, payment events, corrections, settlement snapshots, independent approvals and sharing grants. Each change records actor, event ID, prior revision, time, reason and affected totals. Supersede with a linked correction. Preserve the original. Index by source, period, status and event ID.

**Sync contract.** Save local changes and pending outbound events together. Use authenticated encrypted connections between explicitly paired devices. Send only allowed fields, never databases or original statements. Deduplicate by event ID, acknowledge durable writes and retry interrupted transfers. Concurrent edits to one record go to review. Never choose a financial winner by clock time. Recompute affected totals from accepted events.

**Privacy boundaries.** Store keys outside the database using OS protection and a separately recoverable encrypted backup key. Test an encryption-capable SQLite build and licensing before selection. Verify temporary files and backups too. Withhold derived figures that would expose a private input. Apply permission changes at reconnection and warn that offline copies cannot be recalled immediately. Support unpairing and prevent restored devices from replaying stale grants.

# Delivery sequence

Checked tasks have evidence in the registry. Dependencies identify the minimum prior work. Complete a task only with recorded evidence. Work through the phases in order unless an independent check can safely run earlier.

## Phase 1 — Prove the financial foundation

- [x] **M00 · Scope and evidence.** Confirm the proposed technical baseline after approval. Apply the agreed APP1 exception through Finance Reflect before handling originals. Inventory each authorised Excel layout by anonymous alias, actual content type, header, language, dates, currency, totals, instalment fields and overlap evidence. Record gaps in docs/development/source-formats.md. See [source inventory](source-formats.md) for observed layouts and remaining evidence gaps.

- [ ] **M01 · Desktop baseline.** After M00 design choices, create the independent solution, test projects and clean build instructions. Prove a packaged app starts offline without developer tools. Test keyboard navigation, Hebrew within English text and restoration of a synthetic review checkpoint. Check encryption and recovery feasibility before committing to libraries.

- [x] **M02 · Money rules.** After M01, model signed integer agorot, exact allocations, deterministic rounding and payer direction. Propose assigning any indivisible agora to the payer’s own portion, with the rule visible in the breakdown. Test mirrored partners, refunds, partial payments, settled exclusions and dates straddling the 10th. Check official Israeli sources and effective dates for any legally dependent calculation. Never invent a legal rate or due date.

**Exit.** Independently hand-calculate a synthetic month. A ₪350 purchase with ₪60 personal yields ₪145 owed. A ₪45 repayment leaves ₪100. A later card debit adds no expense. Reversing partners reverses the direction.

**M01 in progress.** Packaged WPF check now covers mixed-direction search, focusable controls, practice decision and encrypted restart with SDK paths removed. A separate clean PC, human keyboard walkthrough and production encryption review remain.

- [x] 2026-12-27. Give each new rehearsal kit a separate profile, including on direct launch. Show the embedded ID in window titles and on the result sheet. Keep earlier kits available for same-ID restarts.

## Phase 2 — Import safely and preserve evidence

- [ ] **M03 · Safe reader.** After M01 and layout inventory, detect content before parsing. Support required ZIP workbooks and HTML tables labelled .xls. Limit file expansion, disable active content and external references, handle date systems, direction marks, cached formulas and malformed rows. Return normalised rows, provenance, warnings and coverage. Reject unsupported layouts explicitly.

- [ ] **M04 · First issuer.** After M02 and M03, map one representative layout end to end. Compare every row, sign, excluded subtotal, date and available control total against a manually checked sample locally. Reproduce the layout with fabricated data for automated tests.

- [ ] **M05 · Durable storage.** After M01 and M02, implement encrypted storage, versioned migrations, rollback, audit history and archive verification. Simulate interrupted writes and disk exhaustion. Before any real import, prove a clean restore using synthetic data. Keep externally dropped originals untouched.

- [ ] **M06 · Import and overlap.** After M04 and M05, implement Inbox discovery, drag and drop, staged preview and atomic confirmation. Match permitted stable transaction references within a source. Use resemblance only to suggest matches. Link multiple evidence rows to one purchase. Preserve genuine identical purchases. Move Inbox originals only after verified encrypted archival and committed import. Resume safely after an interrupted move.

**Exit.** Import the same export twice, a renamed copy, a partial overlap and an annual export in both orders. Counts, reviewed decisions and obligations agree. Failed files remain recoverable. Never infer full statement coverage solely from first and last transaction dates.

**M03–M06 in progress.** Reviewed statements now post to an encrypted ledger with linked evidence, audited choices and coverage, checked archival, automatic snapshots and fresh-directory restore. M10C has partial recovery coverage. Synthetic restart, rollback, busy Inbox retry, posted identity and divergent checkpoint tests passed. The [Community build](WINDOWS-DEPENDENCIES.md) passed local 4.5.2 upgrade and rollback tests. Notices and manual are packaged. Distribution checks cover notices, the locked dependency manifest and the DLL inventory. Private local use only. Patch owner confirmed. Verify physical recovery before real use. Once the first phase is ready for real data, seek fresh approval for monthly checks. The [two-PC rehearsal kit](../../finance_app/Rehearsal/GUIDE.md) is prepared and locally verified. Record A1–A5, B1–B4 and keyboard results on separate Windows PCs before real use. See SESSION-HANDOFF.md.

- [x] 2026-12-27. M05/M06. Show linked statement locations, posted coverage and decision history for one movement. Inspect the exact archived row read-only. Check restoration with fictional data. Physical A5 and B3 checks remain open.

- [x] 2026-12-27. M05. Verify an encrypted backup on a temporary copy, inspect its contents before restoration and activate the checked copy only after confirmation. Reject working ledgers, incomplete journals, wrong passwords, damaged archives and occupied destinations. Test cancellation and drive disconnection. Human verification on PC A and restore on PC B remain open.

**Pre-rehearsal checkpoint · 2026-12-28**

- [x] M01/M02. Exercise fictional mixed purchases, odd-agora rounding, saved decisions, pending navigation and recovery in automated checks. Verify split conservation, repeated refunds and cycle-boundary repayments.
- [x] M03/M04. Reject ambiguous cells, unsupported references, active HTML and inconsistent workbook parts in synthetic reader tests. Repeat private layout validation after rehearsal. Provider control totals and supported instalment fields still require confirmation.
- [x] M05/M06. Show evidence filters and hidden pending work, compare the complete proposed post to saved identities and show filtered activity totals. Test both import orders, reimports, repeated purchases and restoration from the last good backup after failure.
- [ ] Run the latest A1–A5, B1–B4 and K on two physical Windows PCs. Resolve failures before M07. No synthetic result certifies actual provider reference uniqueness, hardware recovery or user acceptance.

## Phase 3 — Replace the monthly handover

- [ ] **M07 · History and reconciliation.** After M06, read the two prior workbooks as reviewed history and use the summaries as supporting evidence. Compare overlapping records and show unresolved differences. Confirm the latest agreed position once. Import historical rows for search without replaying them into opening debt. Keep rent repayments, current rent, reimbursements, refundable deposits and rounding credits distinct. Review unclear prior instalments once.

- [ ] **M08 · Remaining sources.** After M06, repeat M04 checks for each required provider on both PCs. Support confirmed partner summaries with a visible My half or Full shared cost switch and calculation preview. Match later detail by scope and period. Keep unverified breakdowns incomplete. Never combine a summary and its underlying purchases as new charges.

- [ ] **M09 · Guided screens.** After M07 and M08, complete Home, Collect, Review, Settle and Finish. Implement editable income and expense categories, subcategories and targets. Default to the 11th–10th independently of export dates. Track personal responsibility separately from cash paid. Suggest recurring schedules once and monitor changes. Always confirm new classifications. Allow unresolved historical corrections to await review.

**Exit.** Close the app during review, restart and complete another period. An instalment purchase of ₪1,200 shared equally creates ₪600 due once. Twelve ₪100 debits reduce the commitment only. An already settled purchase creates no new obligation. Show verified bills and reserves separately from the rolling 30-day outlook.

## Phase 4 — Run the household on two PCs

- [ ] **M10A · Pair and sync.** After M05 and M07, pair two local PCs. Exercise offline edits, repeated delivery, simultaneous corrections, lost acknowledgements and consent withdrawal. Ensure private rows stay off the peer. Combine verified figures only when both consent. Show sync freshness and avoid claiming agreement while revisions conflict.

- [ ] **M10B · Agreement and repayment.** After M09 and M10A, bind each approval to the same immutable calculation and its included records. A changed calculation requires fresh approvals. Either partner can record payment immediately and the other can dispute it. Link matching bank evidence without another deduction. For possible duplicate offline payments, flag for review and show the uncertainty. Keep an audit trail for carry-forward, reopening and waiver.

- [ ] **M10C · Backup and recovery.** After M10B, automate encrypted local backup of data, decisions and archives. Offer a second encrypted destination. Retain the last verified copy when a write fails. Restore to a clean PC, verify integrity before replacing live data, re-pair safely and reconcile newer peer records. Test a missing drive, wrong recovery secret and damaged backup. Explain that local-only copies cannot recover a lost device.

- [ ] **M11 · Desktop acceptance.** After M10C, rehearse two complete cycles on both PCs with synthetic data. Then privately compare authorised real inputs against agreed outcomes. Verify the same balance from opposite perspectives, drill-down evidence, no duplicate obligations, no leaked identifiers and no repeated setup. Rehearse rollback before switching from workbooks. Record any remaining provider or device gap as a blocker to claiming support.

**Exit.** Both partners can complete a month independently, sync, approve the same result, record repayments and recover without a phone. A failed import, missed sync or incomplete statement always has a visible next action.

## Phase 5 — Mobile after desktop acceptance

- [ ] **M12 · Device feasibility.** After M11, verify distribution cost, encrypted persistent storage, local network permission and authenticated pairing on one iPhone and one Android phone. Do not rely on disposable browser cache. Report any conflict with free local operation before adopting tooling.

- [ ] **M13 · Review and capture.** After M12, pair each phone with its owner’s PC. Show last successful sync and pending count. Capture cash expenses, repayments, notes and suggested classifications offline. Sync on opening at home. Keep failed uploads until acknowledged and route drafts to confirmation. Keep final settlement approval on desktop for this scope.

**Exit.** With PCs off, capture entries, restart phones, interrupt sync and reconnect twice. Verify one durable entry per capture, correct permissions, no hidden loss under low storage and no changes to the desktop calculation rules.

# Verification and continuity

Proposed commands after M01 from finance_app/ are dotnet restore --locked-mode, dotnet build --no-restore and dotnet test --no-build. Record the actual solution and package commands once created. Keep integration tests, local statement reconciliation, cross-device checks and recovery drills separate. A build alone cannot establish financial correctness.

For each task update its checkbox, decisions, active registry entry and session handoff together. Record revision, command, outcome, limitations and next action. Keep names, amounts from real records, source paths, credentials, databases and private screenshots out of Git and shared Pages. Never use real data for versioned fixtures.

The Windows preview is a partial implementation. See [current handoff](SESSION-HANDOFF.md) for tested scope. Any design that cannot preserve privacy, reconcile safely or restore on another PC must be revised before real use.
