# Windows recovery and keyboard rehearsal

Use two Windows x64 computers with separate Windows profiles. Allow about 30 minutes.
This kit uses SQLCipher Community 4.22.0. Read App/USER-MANUAL.txt
and App/DISTRIBUTION.txt before starting. Keep the kit under your control.
If a rehearsal is in progress, finish with the same kit. Use fresh test profiles
for a new run with this build.
Use only the supplied fictional bank export. Leave real profiles and ledgers untouched.
Do not erase PC A. Shut it down or disconnect it during the recovery exercise.

## Before starting

On each PC check %LOCALAPPDATA% in Explorer. If HouseholdFinanceRehearsal already
exists, use a fresh test login. Do not delete anything to make space for a restore.
Use the same Kit-ID.txt on both PCs. Keep a separate local copy of RESULTS.txt on each.
Run Start rehearsal.cmd from the extracted Kit. Opening App\Household.exe directly
starts the ordinary profile. Stop if a main, review or ledger window lacks REHEARSAL
in its title, shows unfamiliar data, or asks to unlock an existing ledger on first use.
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

A2. Select a practice purchase. Try Alt+S, Alt+P and Alt+C and check the decision
changes and clears. Press Alt+O then Esc. Confirm the practice view stays available.

A3. Alt+O opens PC-A-only.xls. Check three rows. Alt+R opens Review. Choose Bank 1
with the source dropdown. Enter 1 November through 30 November 2026 using Windows
short date format. Tab out of each field. Alt+C confirms source and dates. Leave
Pending only unchecked. Select one row at a time by date. Check its identity before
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
and decline the confirmation once. Verify the ledger still has zero rows.

A5. Repeat Save reviewed statement and confirm. Check the table above, Bank 1 and
one evidence row per movement. Check for a successful save without a backup warning.
The external XLS must remain on A. Choose Create encrypted backup (Alt+B) and select
an empty test folder on a removable drive. Wait for success. Close the app.
Transfer Recovery-kit.zip and the complete new ledger-backup-* directory only.
Do not transfer PC-A-only.xls, any profile folders, local reviews or passwords.
Safely eject the drive. Make PC A unavailable for the rest of the test.

## PC B | Recover without the original profile

B1. Copy the ZIP locally, extract it fully and check the Kit-ID. Use the launcher.
No SDK or installation is needed. Confirm REHEARSAL. Alt+L opens Ledger. Verify
Restore backup is available. Do not create a ledger. Stop if the destination is in use.

B2. Enter a deliberately incorrect test password. Choose Restore backup (Alt+R),
select the ledger-backup-* directory itself and confirm. Expect failure with no
active ledger. Retry with the correct passphrase. Expect a verified restore. Enter
the passphrase again and choose Unlock ledger. No original file should be requested.

B3. Match all three rows by activity date against A3 including signs, value dates,
decisions, Bank 1 and one evidence row each. Open archived review (Alt+A). Confirm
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
