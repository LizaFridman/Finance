# Finance requirements and decisions

Last updated: 2026-12-28. This document is sufficient project context without the original chat. No real financial values are recorded here.

## Confirmed user requirements

| ID | Requirement | Owning tasks |
| --- | --- | --- |
| R01 | App runs privately on two independent Windows PCs; Codex and Claude Code can maintain its repository | M01, M10, M11 |
| R02 | Manual imports may occur monthly, quarterly, half-yearly, or irregularly; periods may overlap | M03-M06 |
| R03 | Needed reports can be provided as Excel exports; issuers use different Hebrew/English layouts | M03, M04, M08 |
| R04 | Prioritize reliable shared-expense identification/review and an explainable amount owed between partners | M02, M07, M09 |
| R05 | Prefer a fast minimal solution with modular components that support later expansion | M01-M11 |
| R06 | Existing implementation is untested; user is considering a fresh replacement rather than debugging it | M00, M01 |
| R07 | Keep versioned reasons, tasks, tests, integration history, and session continuity shared across both coding tools | All tasks |
| R08 | Extend an active entry covering the same intent instead of creating a duplicate | All tasks |
| R09 | Both partners can import statements or confirm a shared total. Include household and personal dashboards in the desktop release. | M08–M11 |

## Proposed design baseline

The roadmap below is concrete under these proposals, but documenting it is not evidence that the user accepted each choice. Record decisions in this table before dependent implementation. Ordinary implementation details can be chosen within authorized scope; do not repeatedly ask about an already accepted decision.

| ID | Proposal | Status | Needed before |
| --- | --- | --- | --- |
| D01 | Build independently in `finance_app/`; preserve legacy code and do not migrate its database | Accepted 2026-12-18 | M01 |
| D02 | Self-contained .NET/WPF, encrypted SQLite, local deterministic readers, no runtime AI calls | Accepted 2026-12-18 | M01 |
| D03 | Excel exports cover all required providers. Detect actual formats including HTML-labelled .xls. Validate issuer layouts before claiming support. | Excel-only desktop scope accepted | M03/M04 |
| D04 | Enter the personal portion, split the remainder equally and allow optional category detail. Confirm classifications individually or in batches. | Accepted 2026-12-18 | M02/M07 |
| D05 | Recognise the full purchase and agreed partner share at purchase. Track instalments as cash commitments and payments without repeating spending or settlement. | Accepted 2026-12-18 | M02/M04 |
| D06 | Settle in ILS using confirmed billed charges plus attributable fees counted once. Retain original currency and amount. Keep unconfirmed charges pending. | Accepted 2026-12-18 | M02/M04 |
| D07 | Import searchable historical records. Use the latest agreed reconciliation for the opening position, carrying only outstanding obligations and credits. Preserve closed settlements. | Accepted 2026-12-18; values private | M07 |
| D08 | Positive balance means partner owes user; negative means user owes partner; show direction in words | Accepted 2026-12-18 | M02 |
| D09 | Deliver the complete Windows monthly workflow first, including dashboards, guided import, review, budgeting, settlement and backup. Add mobile review, capture and sync afterwards. | Delivery order accepted | M09–M11 |
| D10 | Support both partners’ imports and confirmed summaries. Default to My half, remember the format, preview before saving and reconcile later detail without double counting. | Accepted | M07/M08 |
| D11 | Keep data local outside Git. Support one iPhone and one Android phone for encrypted offline review and capture of cash expenses, repayments, notes and classifications. Sync automatically on opening at home when the paired desktop is reachable. | Accepted | M12/M13 |
| D12 | Both desktops work independently offline. Automatically sync approved household changes at home when both are reachable. Preserve conflicts for review. Neither PC is primary. | Accepted | M10A |
| D13 | Finalise a monthly settlement only after both partners approve the same calculation. Track payments separately. | Accepted | M10B |
| D14 | Either partner can record a repayment with immediate local effect. Sync the change, preserve attribution and allow later disputes without changing the agreed settlement. | Accepted | M10B |

For an accepted decision, replace its Status with `Accepted YYYY-MM-DD` and record the actual user instruction or authorized engineering rationale. If the stack or layout differs, revise affected task paths and commands before coding; do not maintain two competing implementation plans.

## Additional confirmed requirements

- **Privacy.** Separate private profiles. Each independently opts in per measure at setup. Share combined income, spending, savings and balances only with both approvals and verified coverage. Explain inference risk. Never substitute estimates or zero.
- **Collection.** Guided provider downloads, private Inbox and drag and drop. Archive imported Inbox originals locally with encryption. Preserve external originals. The approved APP1 exception covers embedded bank and card identifiers in encrypted originals only. APP1 updated via Finance Reflect. Back up locally with an optional encrypted external copy.
- **Review.** Confirm all suggested classifications individually or in batches. Confirm schedules once and monitor changes. Keep one-time decisions on prior instalments. Corrections can be carried forward, reopened or waived individually. Pending historical corrections stay visible without blocking the current settlement.
- **Dashboard.** Use the active budget cycle for verified balances after bills and after additional savings and emergency reserves. Separately highlight the rolling 30-day outlook. Preserve FIN1–FIN9 and APP1–APP9 in [project rules](../rules/RULES.md).

## Proposed financial contract

Accounts identify owner, institution, currency, and an internal account ID. Institution alone is not an account ID. Imported movements use signed integer minor units: outflows negative, inflows positive. Preserve permitted source descriptions, transaction/posting dates, permitted transaction references, billed/original amounts, and source references independently of review decisions.

For each confirmed expense, allocated amounts add up exactly to its expense total. Use Decimal or rational percentages and a documented deterministic rounding rule. Track payer separately from beneficiary. An unknown allocation is not personal and is not zero.

For the configured settlement currency and chosen start/as-of dates:

`net = opening + partner_share_of_user_paid - user_share_of_partner_paid - partner_to_user_repayments + user_to_partner_repayments`

Refunds create signed reversals of allocations linked to the original expense. Correcting settled history produces traceable adjustments; it does not erase original evidence. Unlinked refunds remain unresolved. Date-range activity and lifetime outstanding as of a date are separate report concepts.

Card repayments/internal transfers do not create new shared expense obligations. A utility invoice and its bank payment are two possible references to one expense, not two expenses. A repayment recorded manually and later imported must be matched, not applied twice.

Only confirmed, valid allocations enter the confirmed balance. Show unresolved records, excluded currencies, missing account periods, and whether partner-paid expenses are incomplete alongside the balance. Label a one-sided total accordingly. Missing statement coverage is not a zero-spending period.

## Architecture constraints

- Parsing identifies source values; it does not assign shared-expense ownership by inference.
- Domain calculations are independent of the desktop UI, file formats, and SQL.
- Issuer adapters consume workbook cells and emit one canonical parse result.
- Staging/validation and duplicate review precede atomic import confirmation.
- A source file can provide repeated evidence of one transaction. User decisions survive reimport.
- Native transaction IDs, scoped to accounts, are preferred. Composite similarity is a candidate match, never proof that two legitimate identical purchases are one.
- Raw financial files and extracted personal data stay outside source control. Synthetic fixtures must be fabricated, not merely lightly masked copies of private statements.
- Unknown layouts fail visibly; no silent fallback to the wrong issuer parser. No macro execution, external workbook refresh, or Excel automation required.

## Gemini reconciliation

Historical sources: `Gemini Plan/personal_finance_tracker_master_plan_task_list.md` and `session_2.md` through `session_5.md`.

Retained proposals: local SQLite storage; modular adapters; a common transaction model; history-based suggestions with explicit approval.

Changed: Excel first instead of PDF/XML; account-aware duplicate review instead of unconditional date/amount/merchant deduplication; allocation-aware debt formula instead of subtracting all partner-paid expenses; settlements and provenance added; combined household measures included. No Claude subscription or tool-specific plugin is a runtime dependency of the app.

## Deferred backlog, not scheduled work

PDF/OCR/XML adapters; automatic bank connections; AI suggestions; net-worth dashboard; automatic FX; legacy-data migration; cloud deployment. Add a linked later entry when scheduled after this intent closes, or extend this active entry only when the user deliberately changes its scope.

## Decision history

- 2026-12-28. User requested all independent work up to mandatory rehearsal. Exercise mixed amounts in isolated Practice using the existing payer rounding rule. Keep posted reports limited to actual signed statement movements. Activity month is a filter only. Never treat these figures as complete cash flow, budget consumption or a settlement. No new reference identity assumptions, production approval or change to the M07 prerequisite.

- 2026-12-27. Continued M05 with optional verification before transfer and a required summary before desktop restore. Show posted counts and activity dates without exposing transaction details. Verification checks integrity only. It cannot establish whether a backup is current or belongs to a particular kit. Keep the existing format and empty-destination rule.

- 2026-12-27. The user requested further implementation before rehearsal so the latest preview can be tested. For M01 and M05–M06, isolate new kits by embedded ID and expose posted evidence and decision history from schema 3. Keep old kits and profiles unchanged. Use one ID throughout a run, record results separately and retain the physical rehearsal prerequisite for real data and M07.

- 2026-12-22. The owner accepted patch responsibility with Codex assistance. Require approval before changes and again before installation. Preserve a verified backup and the prior build. Ask again about monthly read-only checks only when the first phase is ready for real data. No schedule is active.

- 2026-12-22. The user wants private local use only for now. Keep the two-PC rehearsal local. Revisit recipient terms and application copyright credit only if the user requests distribution.

- 2026-12-19. Windows preview uses a separate ledger passphrase and full encrypted local snapshot per post. Automatic removal applies only to verified Inbox copies after successful backup. Retention schedule and production dependency support remain open.

- 2026-12-19. The desktop review milestone uses a separate Windows-user-protected checkpoint with anonymous source slots and content fingerprints. This engineering choice preserves review progress and date coverage without copying statement rows into the live database. Use exact file identity to resume, require confirmation for cross-file links, and count confirmed inclusive ranges only. The checkpoint is local to one Windows user and does not replace the planned encrypted backups.

- 2026-12-18. User approved implementation and specifically required Hebrew processing. Isolated SDK 10.0.405, WPF and SQLite selected. The current SQLCipher build is for synthetic evaluation pending production review.

- 2026-12-18. Added D12–D14 and revised the desktop scope, instalment policy and recovery requirements. WPF replaces Streamlit as the proposal pending review.

- 2026-10-10: Consolidated user requirements and proposals for a reusable multi-session plan. No outstanding financial-policy proposal was silently approved.
