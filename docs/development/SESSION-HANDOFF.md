# Finance implementation handoff · 2026-12-18

[Start here](START-HERE.md) · [Active entry](../change-registry/entries/FIN-20261010-excel-mvp-b7e2.md) · [Roadmap](IMPLEMENTATION-PLAN.md) · [Build](../../finance_app/README.md)

Implementation approved. Windows first. Preserve the legacy project, private files and local settings. Windows preview commit 4a2e9a7 on master follows planning commit b910c7c. No release. APP1 includes the permitted encrypted-originals exception.

**M00 and M02.** Layout inventory and core money tests complete. M01 and M03–M06 partial. See [anonymous evidence](source-formats.md). English UI with Hebrew text, local read-only preview, batch checks and durable synthetic rehearsal. No real records persisted. No running services required.

**Verification.** From finance_app with isolated SDK 10.0.405, locked restore and Release build passed, 19 synthetic tests passed. Self-contained publish and hidden --self-check exited 0. Independent private comparison matched all eight exports. Commands, boundaries and remaining risks in the active entry.

**Next.** Close M01 packaging and encryption review and complete reader coverage and safe persistence gates. Specifically test clean-PC launch, keyboard flow, SQLCipher support and licensing, quota failure, verified recovery, unknown layouts and overlap across persisted batches. Do not enable real writes until archive exclusion checks and recovery are safe. Then integrate M07–M11 on both desktops before M12–M13. No live balances, second-device or mobile checks have been performed.
