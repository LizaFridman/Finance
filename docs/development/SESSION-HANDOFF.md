# Finance implementation handoff · 2026-12-19

[Start here](START-HERE.md) · [Active entry](../change-registry/entries/FIN-20261010-excel-mvp-b7e2.md) · [Roadmap](IMPLEMENTATION-PLAN.md) · [Build](../../finance_app/README.md)

Implementation approved. Windows first. Preserve the legacy project, private files and local settings. Windows preview commit 4a2e9a7 on master follows planning commit b910c7c. No release. APP1 includes the permitted encrypted-originals exception.

**Current milestone.** M00 and M02 complete. M01 and M03–M06 partial. Desktop Review saves decisions, per-source confirmed periods and explicit links in a Windows-user-protected checkpoint. Originals are read-only. Reopen the same export to see its transactions. Coverage works without open files. No live ledger writes.

**Verification.** On master based on db15983, locked restore, non-incremental Release build and 35 tests passed. Packaged --self-check with restricted PATH exited 0 after saving and reopening a synthetic Hebrew review. All eight local exports passed per-file read-only checks. See registry for commands.

**Next.** M05/M06 need recoverable production storage and verified archive exclusions. Bind journal decisions to ledger movements only after source and identity confirmation. Resolve SQLCipher support, required notices and clean-PC recovery first. M01 still needs human keyboard and clean-PC checks. M07–M11 and mobile remain open.
