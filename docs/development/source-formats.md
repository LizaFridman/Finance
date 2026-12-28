# Source inventory · M00

2026-12-28. The stricter reader rejects ambiguous cell values, unsupported cell types, bad string indexes, noncanonical sheet numbers, external relationships and selected active HTML elements. Only fictional exports were used in this pass. Repeat the private A/B checks after the two-PC rehearsal before claiming current compatibility. No additional source or stable transaction reference was approved.

Read-only structural checks, 2026-12-18. Aliases describe layouts, never people. No actual account, row, statement date or amount is recorded.

| Alias | Detection and coverage | Mapping | Controls and gaps |
| --- | --- | --- | --- |
| A | Seven OOXML files, one or two sheets each. Hebrew header row 4, 16 columns. Read all matching sheets. | A purchase date and J debit date (day-month-year text), B merchant, C suggested category, E kind, F/G billed amount and currency, H/I original amount and currency, K notes. Ignore D entirely. | No established unique transaction ID. Verify instalment kind/notes and full price separately. Final single-cell ILS totals matched all ten sheets. Reject missing or mismatched totals. Never infer coverage from row dates. |
| B | One UTF-8 HTML export with .xls suffix, three tables. Locate by Hebrew headers, not table number. | Transaction date, value date, description, reference, debit, credit, ILS running balance, extended text, note. | All consecutive ILS balances reconciled in reverse chronological order. Reference uniqueness unproven. No confirmed instalment field. Exclude identifiers from retained text. |
| H | Two overlapping reviewed workbooks with separate summaries. Nine tabs per workbook including two payer tabs, payments, rent, exclusions and balance. | Historical evidence only. Map reviewed rows, aggregate partner reports and agreements independently of statement ingestion. | Preserve latest agreed position. Verify coverage, credits and previously closed settlements locally before activation. |

Confirm completeness by owner and period at setup. Still need labelled overlap controls for each provider, user confirmation of control amounts and confirmation of any additional partner layouts. Unknown layouts remain pending. Do not request duplicate samples until available ones have been checked.

Independent read-only validation compared every parsed row against openpyxl or a separate UTF-8 HTML extraction. Sheet, physical row, activity date, debit/value date, signed agorot and normalised description matched across all eight files. HTML physical numbering counts outer and nested TR starts. A first comparison used only closed rows, causing a two-row locator offset. Counting all TR starts independently resolved it. No statement values were logged or stored. These checks establish parsing consistency, not settlement correctness.
