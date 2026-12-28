# Windows recovery and keyboard rehearsal

Use two Windows x64 computers with separate Windows profiles. Allow about 30 minutes.
This kit uses SQLCipher Community 4.22.0. Read App/USER-MANUAL.txt
and App/DISTRIBUTION.txt before starting. Keep the kit under your control.
If a rehearsal is in progress, finish with the same kit. Use fresh test profiles
for a new run with this build.
Use only the supplied fictional bank export. Leave real profiles and ledgers untouched.
Do not erase PC A. Shut it down or disconnect it during the recovery exercise.

## Before starting

Use the same Kit-ID.txt on both PCs. Check the ID printed in each RESULTS.txt
and keep a separate local copy of the form on each computer. Each new kit has
its own folder under %LOCALAPPDATA%\HouseholdFinanceKits named with its full ID.
If that ID already exists before a new run, use a fresh test login. Do not
delete anything to make space for a restore. Relaunch with the same login to resume.
Run Start rehearsal.cmd from the extracted Kit. This kit also opens in rehearsal
mode if you start App\Household.exe directly. Stop if the main, review, row details
or ledger window lacks REHEARSAL and the matching ID, shows unfamiliar data,
or asks to unlock an existing ledger on first use.
The rehearsal has its own Inbox, Practice, Review, Ledger and LedgerBackups folders.
File pickers can still reach other folders. Select only the named test files.

K. Use keyboard only throughout. On both PCs check visible focus going forward with
Tab and backward with Shift+Tab. Use arrows in lists and grids, Space for buttons
or checkboxes, Enter to accept and Esc to cancel. Use English keyboard layout for
Alt shortcuts. Check Hebrew rendering, focus after dialogs and access at your normal
display scaling. Record any clipped control, lost focus or mouse dependency by step.
If a shortcut fails, mark it failed and try Tab and Space to continue. Mark dependent
steps blocked if you cannot proceed safely.

## PC A | Create a known backup

A1. Start the launcher in Kit. Verify the title. PC-A-only.xls is one level above Kit.
It is a UTF-8 HTML bank export. Open it only through the app.

A2. Select the fictional ₪350 purchase. Alt+A focuses the personal amount.
Enter 60.01 and check the extra agora explanation. Replace it with 60.
Expect ₪290 shared, ₪205 for you and ₪145 for your partner. Press Alt+X.
Check that the first row shows Mixed. Return to that row before trying each
of Alt+S, Alt+P and Alt+C, since selection may advance. Check that the decision
changes and clears. Press Alt+O then Esc. Confirm the practice view stays available.

A3. Alt+O opens PC-A-only.xls. Check three rows. Alt+R opens Review. Choose Bank 1
with the source dropdown. Enter 01/11/2026 through 30/11/2026 using day/month/year.
Tab out of each field. Alt+C confirms source and dates. Leave
Pending only unchecked. Choose Linked rows. Expect zero shown and three pending.
Alt+N returns to all evidence and selects a pending row. Select one row at a time by date. Check its identity before
each key because selection may advance. Try Alt+U on a decided row and decide again.
Save to ledger must be disabled with pending rows and enabled after all three.

Activity / value date in November 2026 | Description | Amount in ILS | Decision
01 / 02  | מכולת Demo | -10.00 | Alt+S Shared
03 / 04  | Book ספר   |  -7.25 | Alt+P Personal
05 / 06  | החזר Demo  |  +3.00 | Alt+E Excluded

A4. Close Review with Done. Close the app and relaunch via Start rehearsal.cmd.
Reopen the same file and Review. Confirm the three decisions survived. Tab to Save
to ledger. Create the ledger with a new test-only passphrase of at least 12 characters.
Keep it separately from the transfer media and results. Choose Save reviewed statement
and check the confirmation shows three new movements, none existing and one
each Shared, Personal and Excluded. Choose No once. Verify zero saved rows.

A5. Repeat Save reviewed statement and confirm. Check the table above, Bank 1 and
one evidence row per movement. Check for a successful save without a backup warning.
Check Out ₪17.25 and In ₪3.00. Filter to Shared and expect one movement,
Out ₪10.00 and In ₪0.00. Alt+F should bring back all three movements.
The external XLS must remain on A. Select the 03 November row and press Alt+H.
Check sheet 1, row 3, the full November period and one Personal decision.
Press Alt+A to inspect the evidence. Check that Book ספר is selected and that
you cannot change the decision. Esc returns to Ledger.
Choose Create encrypted backup (Alt+B) and select an empty test folder on
a removable drive. Check the folder name in the success message. Close the app.
Relaunch and open Ledger (Alt+L). Before unlocking, enter the test passphrase
and choose Verify backup (Alt+V). Select the new ledger-backup-* folder itself.
Expect 1 statement, 3 movements, 3 evidence rows and 3 posted decisions.
Activity dates should be 01–05 November 2026. Coverage is still the full month.
Dismiss the summary and check that nothing was restored. Close the app.
Transfer Recovery-kit.zip and the complete new ledger-backup-* directory only.
Do not transfer PC-A-only.xls, any profile folders, local reviews or passwords.
Safely eject the drive. Make PC A unavailable for the rest of the test.

## PC B | Recover without the original profile

B1. Copy the ZIP locally, extract it fully and check the Kit-ID. Use the launcher.
No SDK or installation is needed. Confirm REHEARSAL. Alt+L opens Ledger. Verify
Restore backup is available. Do not create a ledger. Stop if the destination is in use.

B2. Enter a deliberately incorrect test password. Choose Restore backup (Alt+R)
and select the ledger-backup-* directory itself. Expect failure before any
confirmation, with no active ledger. Retry with the correct passphrase.
Match the summary against A5. Choose No once and verify that Restore is still
available and no ledger was created. Enter the password again, repeat Alt+R,
check the summary and choose Yes. After success, enter the passphrase again
and choose Unlock ledger. No original file should be requested.

B3. Match all three rows by activity date against A3 including signs, value dates,
decisions, Bank 1 and one evidence row each. Repeat the A5 totals, filter, row history and
read-only archive check, then return to Ledger. Open archived review (Alt+A). Confirm
the Hebrew and English descriptions, November coverage and disabled source selector.
Check that keyboard navigation cannot change the posted source. Leave decisions
unchanged. Close the app and safely disconnect the transfer drive.

B4. Restart via the launcher. Unlock Ledger and open the archived review again.
Verify the same three rows and decisions without the drive. Record the results.

## Finish

Pass only if A1-A5, B1-B4 and K all pass. Never substitute automated results for
a human run. Keep failures reproducible with step ID, key and sanitized symptom.
Keep test profiles and backup separate from real data. Retain them for investigation
if a step fails. No step requires replacing a real ledger or agreeing a settlement.
