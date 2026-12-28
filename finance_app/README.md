# Household Finance · Windows preview

**Read the [Windows user manual](USER-MANUAL.txt) first.** Use fictional data only. Every new Windows package includes USER-MANUAL.txt beside Household.exe.

Launch **artifacts/Windows-Community/Household.exe** on Windows x64 after publishing. Keep its neighbouring files together. No SDK is needed to run the self-contained package. The app does not contact banks or sync data.

**Practice.** Review fictional mixed Hebrew/English purchases. Use Alt+S for shared, Alt+P for personal, Alt+C to clear. A private practice checkpoint persists under the current Windows profile in LocalAppData/HouseholdFinance/Practice. Windows user protection wraps its synthetic database key. Anyone using the same Windows login can reopen practice.

**Preview.** Alt+O or drop supported files to inspect a batch. Search Hebrew or English. Matching file contents are skipped within a batch. Preview leaves originals unchanged. Return to practice with Alt+T.

## Save a review

In Practice, Alt+A focuses the personal amount and Alt+X saves a mixed split. This exercise is isolated from imports. In Review, filter possible or linked evidence and press Alt+N to reveal the next pending row. Check the whole statement summary before confirming a post.

Ledger filters combine source, activity month, decision and multiple evidence rows. Alt+F resets them. Inflows and outflows count each visible movement once, including excluded movements when displayed. These figures cannot establish spending or a partner balance.

1. Open a statement or wait for the Inbox scan, then use **Review** (Alt+R). Select a statement and choose a source such as Bank 1. Use a separate slot per account and reuse it for future exports.
2. Confirm the actual export dates or leave both blank if unknown. Dates of individual purchases do not establish coverage. To correct dates later, edit and confirm again. You can change a source only before posting and after unlinking shared evidence.
3. Select one row or Ctrl/Shift-select several and choose Shared, Personal or Exclude. Undo decision returns selected rows to pending. For overlapping exports, explicitly link a matching earlier row to share its decision. Classifying separately keeps both purchases. To undo a link, unlink on the later statement before posting it.
4. Reopen the same file, even under a new name, to resume at the first pending row. A refreshed export with different contents requires a new confirmation. Keep the original files available.
5. Open **Coverage & gaps** even without the files. The initial range is the current 11th–10th cycle. Check other dates as needed. Gaps are inclusive per registered source. Unknown periods do not contribute. Full coverage indicates confirmed dates only, not reconciliation or proof of payment.

**Local protection.** Windows user protection encrypts the review checkpoint and previous save in %LOCALAPPDATA%/HouseholdFinance/Review. It contains anonymous source slots, confirmed dates, file and row fingerprints, locations, links and decision history. Filenames, descriptions and amounts stay out of the checkpoint. Anyone using the same Windows login can access it. Keep your Windows profile private. The previous save can be recovered if the current file is damaged, losing the latest change. This is not a portable backup or a live household ledger.

## Save to the ledger

1. Confirm the source, both dates and every decision. Choose **Save to ledger**. Create or unlock your local ledger with a unique passphrase of at least 12 characters. Keep it separately. There is no password reset.
2. Check the whole original for government IDs and access keys before confirming. Automated checks catch recognized labels and formats and can miss unlabeled content. Skip a file if uncertain. Bank and card identifiers are allowed only inside the encrypted original.
3. Confirm **Save reviewed statement**. The app checks the file again, verifies its encrypted archive, commits the statement and creates a verified encrypted snapshot. Only then can it remove the matching top-level Inbox copy. Files elsewhere stay in place. If backup fails, the ledger may already be saved. Resolve the issue and repeat the save to retry safely. If cleanup was blocked, close other programs using the file and retry with the same original. After an interruption, unlock Ledger to check which statements were committed before editing.
4. Open **Ledger** to see posted decisions. Select a movement and press Alt+H for **Row history**. Inspect its statement links, posted coverage and decision changes. Alt+A from history opens the highlighted evidence row read-only with local review choices.
5. **Open archived review** from the main ledger screen loads the original into memory. Save again to post changed classifications or periods. Posted movement identities and sources are fixed. You can still link a new draft to an earlier posted purchase. Coverage includes local reviews, even when unposted.

## Recover on a fresh Windows profile

Before unlocking Ledger, enter the backup password and press **Alt+V** to verify an individual ledger-backup-* folder without restoring it. Leave space for a temporary encrypted copy. Compare the counts of statements, movements, evidence rows and posted decisions, plus the activity dates. These dates describe posted movements only. Verification cannot establish freshness or kit membership. **Alt+R** rechecks the selected backup and asks for confirmation after displaying the summary. Declining discards the temporary copy. Approval activates the copy that passed verification.

Automatic snapshots accumulate under %LOCALAPPDATA%/HouseholdFinance/LedgerBackups. Each contains the complete ledger and archives. Monitor disk space. Use **Create encrypted backup** to keep a separate copy on a private external drive. Local copies alone cannot protect against drive loss.

On a fresh profile, open **Ledger** before starting any reviews, enter the backup password and select the restore action. Choose a single ledger-backup folder. Restore requires an empty Ledger destination and checks database and archive integrity before activation. Unlock to rebuild a missing Review checkpoint. If prompted, unlock before editing an older or recovered review. If checkpoints disagree, the ledger restores posted sources, links, dates and decisions. Unrelated drafts stay available. Recheck any draft that was linked to a replaced purchase and review pending rows before saving. The app keeps a Windows-user-protected copy of the earlier checkpoint under Review as review.v1.*.displaced. Reopen Review after recovery. Unposted work remains tied to the original Windows profile. Keep damaged data separate for investigation.

## Collect statements

**Inbox.** Alt+I opens %LOCALAPPDATA%/HouseholdFinance/Inbox. Save original exports there. The app checks the top level on launch and every three seconds while open. It waits for two stable scans, skips temporary files and links, and retries busy downloads. Alt+D shows the latest available batch. A new download updates the notice without replacing the current review. Ordinary source files in the Inbox remain unencrypted until verified ledger posting or manual removal. Use a private Windows login.

**File checks.** Select a file in the results list to see its status and filter rows. Activity dates describe observed rows only. They do not prove that an entire budget period is covered. If a file fails, other files remain reviewable. The preview never moves, deletes or archives originals.

## Build from this directory

For the first build on Windows x64, follow the [native build and upgrade procedure](../docs/development/WINDOWS-DEPENDENCIES.md). From a checkout without spaces, run `pwsh -NoProfile -File ./Build-SqlCipher.ps1` in finance_app. This downloads hash-checked build inputs and compiles a local SQLCipher library. End users need only the complete published package.

Use the x64 .NET 10 SDK selected by global.json. If using the isolated SDK on this workstation, first run these lines in PowerShell.

```powershell
$env:DOTNET_ROOT="$PWD/artifacts/dotnet"
$env:PATH="$env:DOTNET_ROOT;$env:PATH"
$env:DOTNET_CLI_HOME="$PWD/artifacts/home"
$env:NUGET_PACKAGES="$PWD/artifacts/packages"
```

```powershell
dotnet restore --locked-mode
dotnet build -c Release --no-restore
dotnet test -c Release --no-build
dotnet publish Desktop -c Release --no-restore -o artifacts/Windows-Community
./Verify-Publish.ps1 -Directory artifacts/Windows-Community
./Test-PublishPolicy.ps1 -Directory artifacts/Windows-Community
$check = Start-Process -FilePath "$PWD/artifacts/Windows-Community/Household.exe" -ArgumentList '--self-check' -WindowStyle Hidden -Wait -PassThru
if ($check.ExitCode -ne 0) { throw 'Window self-check failed' }
```

Tests use fabricated rows. The hidden check creates a WPF layout and searches Hebrew practice data without loading a real profile. For the private sample inventory see [source formats](../docs/development/source-formats.md).

## Prepare a recovery rehearsal

From finance_app with the SDK environment above, run `./Rehearsal/New-Kit.ps1` in PowerShell. Each build gets a new local folder under artifacts/Rehearsal. Use Kit/Start rehearsal.cmd on PC A with PC-A-only.xls from its parent folder. The kit embeds its ID, checks Kit-ID.txt before startup and uses %LOCALAPPDATA%/HouseholdFinanceKits/<Kit-ID> even on direct launch. Standalone builds still open the ordinary profile by default and use HouseholdFinanceRehearsal with `--rehearsal`.

Follow the [keyboard and recovery guide](Rehearsal/GUIDE.md). Transfer Recovery-kit.zip and the encrypted synthetic backup to PC B. Compare the ZIP hash with the build output using Get-FileHash. Extract before running. The kit includes a [blank result sheet](Rehearsal/RESULTS.txt). Keep completed forms local. Share only sanitized outcomes.

## Limits

This is a preview. Only the current Hebrew card and UTF-8 HTML bank formats have been compared to available exports. Statement files stay in memory during preview. The ledger is a local preview. Settlement, budgeting, historical migration, network sync and mobile are pending. Do not use it to agree real payments. This preview uses a project-built SQLCipher Community library. Repeat the two-PC checks for this build before deployment. See the [dependency review and patch procedure](../docs/development/WINDOWS-DEPENDENCIES.md). Keep ThirdPartyNotices, SQLCipher-LICENSE.txt, USER-MANUAL.txt and [DISTRIBUTION.txt](DISTRIBUTION.txt) with the application. Passing the package checks does not authorize distribution. See the [maintenance record](../docs/development/WINDOWS-DEPENDENCIES.md#patch-responsibility-and-review-record) before preparing any update.
