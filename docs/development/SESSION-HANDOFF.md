# Finance implementation handoff · 2026-12-28

[Start here](START-HERE.md) · [Active intent](../change-registry/entries/FIN-20261010-excel-mvp-b7e2.md) · [Roadmap](IMPLEMENTATION-PLAN.md) · [Usage and build](../../finance_app/README.md)

## Start with the two-PC rehearsal

**Pending human verification. Fictional data only.** The implementation is [9247c21](https://github.com/LizaFridman/Finance/commit/9247c21). The local kit was built from these sources before commit. Use one kit throughout. Keep older kits and test profiles intact.

- Kit-ID `577a2e68aa494c74b2528af1d96046ad`
- PC A folder `finance_app/artifacts/Rehearsal/577a2e68aa494c74b2528af1d96046ad/`
- Recovery-kit.zip SHA256 `F266E2E313559D9723007C707E340C33ED3E8A729C56B0B30F035E9ACC2AEE5B`

### What to have ready

Two Windows x64 PCs with fresh test logins, an empty test folder on a removable drive, space for a temporary backup copy and a unique test passphrase of at least 12 characters. Keep the passphrase separate from the drive and the results. No bank login, real statement or existing database is needed.

1. **PC A** — Read Kit/READ-ME.txt and the [manual](../../finance_app/USER-MANUAL.txt). Run Kit/Start rehearsal.cmd. Check REHEARSAL and the matching ID. Open PC-A-only.xls from the parent folder through the app. Follow [A1–A5 and K](../../finance_app/Rehearsal/GUIDE.md). Enter the test decisions yourself. Verify the encrypted backup with Alt+V.
2. **Transfer** — Copy only Recovery-kit.zip and the entire new ledger-backup-* folder created in A5. Leave the fictional XLS, local reviews and profiles on A. Disconnect or shut down A without erasing it. On B check the ZIP with `Get-FileHash .\Recovery-kit.zip -Algorithm SHA256` and extract it fully.
3. **PC B** — Use Start rehearsal.cmd, check the ID, then follow B1–B4 and K. Restore before creating any ledger. Test a wrong password, cancel once after verification, then restore. Recheck the archive after restarting without the drive.
4. **Results** — Keep each kit’s prefilled RESULTS.txt local. Record PASS, FAIL or BLOCKED for each step, including keyboard focus and Hebrew rendering on both PCs. Return only the kit ID, step outcomes and sanitized symptoms. Never include paths, screenshots, device names, credentials or real amounts. A blank step remains untested.

### Expected fictional controls

The separate mixed practice example splits ₪350 with ₪60 personal into ₪205 for the payer and ₪145 for the partner. Practice is outside the backup. The Bank 1 export covers 1–30 November 2026 and contains three movements dated 1–5 November. Expect one Shared, one Personal and one Excluded, three evidence rows and three decisions. All rows show Out ₪17.25 and In ₪3.00. Shared alone shows Out ₪10.00 and In ₪0.00. These are movement totals only.

### From a fresh Git checkout

Git contains the [fictional export](../../finance_app/Rehearsal/statement.html), [guide](../../finance_app/Rehearsal/GUIDE.md), [blank results](../../finance_app/Rehearsal/RESULTS.txt), [kit builder](../../finance_app/Rehearsal/New-Kit.ps1), source, tests and notices. Compiled kits and backups remain private and local. If the verified kit is unavailable, follow the [native build prerequisites](WINDOWS-DEPENDENCIES.md#rebuild-from-source) and [SDK setup](../../finance_app/README.md#build-from-this-directory). From finance_app run `./Rehearsal/New-Kit.ps1` once on the build PC. It copies statement.html to PC-A-only.xls and creates both the runnable Kit and B’s ZIP. A rebuild gets a **new** ID and ZIP hash. Use those values on both PCs. Never rebuild independently on B or combine results across builds.

## Remaining implementation

The [roadmap](IMPLEMENTATION-PLAN.md) owns the detailed checks. Consult [decisions](DECISIONS.md) and the [source inventory](source-formats.md) before restarting work.

| Order | Remaining work |
| --- | --- |
| M01–M06 | Record physical results, reproduce and fix failures, then repeat affected checks. Before real use, confirm readiness and privately revalidate layouts, control totals, labelled overlaps, instalments and any additional partner sources. Never assume reference uniqueness. |
| M07 | Reconcile the two historical workbooks and summaries. Confirm the opening position once. Keep settled history searchable without replaying debt. Separate rent plans, current rent, deposits, reimbursements, credits and uncertain instalments. |
| M08 | Validate remaining providers. Support partner summaries with My half and Full shared cost, then match later itemized evidence once. |
| M09 | Integrate splits into actual reviews, guided monthly screens, household and personal dashboards, editable budgets and categories, recurring commitments, cash versus responsibility, reserves, forecasts and corrections. |
| M10A–C | Pair both PCs, enforce sharing permissions, handle offline conflicts and retries, require both approvals on one revision, track repayments and disputes, finish backup retention and recovery after re-pairing. |
| M11 | Rehearse two complete synthetic monthly cycles on both PCs. Privately compare authorized real records, mirrored balances and rollback before replacing the workbook workflow. |
| M12–M13 | After Windows acceptance, verify mobile feasibility and implement protected offline capture, review and sync on iPhone and Android. |

## Verification and continuation

The 28 December build passed 78 regular tests, three separate upgrade and rollback phases, hidden WPF checks and package checks. All 428 transfer files matched PC A. The sample matched its source and stayed outside the transfer ZIP. Physical acceptance remains open. See the [registry](../change-registry/entries/FIN-20261010-excel-mvp-b7e2.md) for commands and earlier kit evidence.

Keep local use only. The owner handles maintenance with Codex assistance. No schedule or installation is enabled. Ask again about monthly read-only checks at real-data readiness. Obtain separate change and installation approvals, preserve the previous build and verify a pre-update backup.

**Next session prompt**

> Read AGENTS.md and docs/development/START-HERE.md. Resume FIN-20261010-excel-mvp-b7e2 using this handoff. Record sanitized results against the correct Kit-ID, investigate failures and keep M07 and real records on hold until the prerequisite checks pass. Update the roadmap, registry and handoff together.
