# Finance implementation handoff · 2026-12-19

[Start here](START-HERE.md) · [Active entry](../change-registry/entries/FIN-20261010-excel-mvp-b7e2.md) · [Roadmap](IMPLEMENTATION-PLAN.md) · [Build](../../finance_app/README.md)

Implementation approved. Windows first. Preserve the legacy project, private files and local settings. Windows preview commit 4a2e9a7 on master follows planning commit b910c7c. No release. APP1 includes the permitted encrypted-originals exception.

**M00 and M02.** Layout inventory and core money tests complete. M01 and M03–M06 partial. See [anonymous evidence](source-formats.md). English UI with Hebrew text, local read-only preview, batch checks and durable synthetic rehearsal. No real records persisted. No running services required.

**Verification.** From finance_app with isolated SDK 10.0.405, locked restore and non-incremental Release build passed, 28 tests passed. Packaged --self-check with restricted PATH exited 0. All eight local exports passed the per-file checks. The Inbox is read-only. Schema v2 evidence links and confirmation are tested with synthetic inputs only.

**Next.** M03/M06 need explicit provider and period evidence before claiming coverage. Add a source-selection and overlap review screen against synthetic data. Resolve SQLCipher support, required notices and recovery, then verify archive eligibility before enabling live writes. M01 still requires a clean PC and human keyboard walkthrough. No live balances, second-device or mobile checks performed. Continue M07–M11 before mobile.
