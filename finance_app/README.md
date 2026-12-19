# Household Finance · Windows preview

Launch **artifacts/Windows/Household.exe** on Windows x64 after publishing. Keep its neighbouring files together. No SDK is needed to run the self-contained package. The app does not contact banks or sync data.

**Practice.** Review fictional mixed Hebrew/English purchases. Use Alt+S for shared, Alt+P for personal, Alt+C to clear. A private practice checkpoint persists under the current Windows profile in LocalAppData/HouseholdFinance/Practice. Windows user protection wraps its synthetic database key. Anyone using the same Windows login can reopen practice.

**Preview.** Alt+O or drop supported files to inspect an entire batch. Search Hebrew or English. Control totals are required for the supported card layout. Bank amounts use signed account movements. Matching file contents are skipped within a batch. Check match indicates possible overlapping exports. The preview does not move, log, classify or archive user files. No live balance can be inferred from preview totals. Return to practice with Alt+R.

## Collect statements

**Inbox.** Alt+I opens %LOCALAPPDATA%/HouseholdFinance/Inbox. Save original exports there. The app checks the top level on launch and every three seconds while open. It waits for two stable scans, skips temporary files and links, and retries busy downloads. Alt+D shows the latest available batch. A new download updates the notice without replacing the current review. Ordinary source files in the Inbox remain unencrypted until you remove them. Use a private Windows login.

**File checks.** Select a file in the results list to see its status and filter rows. Activity dates describe observed rows only. They do not prove that an entire budget period is covered. If a file fails, other files remain reviewable. The preview never moves, deletes or archives originals.

## Build from this directory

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
dotnet publish Desktop -c Release --no-restore -o artifacts/Windows
$check = Start-Process -FilePath "$PWD/artifacts/Windows/Household.exe" -ArgumentList '--self-check' -WindowStyle Hidden -Wait -PassThru
if ($check.ExitCode -ne 0) { throw 'Window self-check failed' }
```

Tests use fabricated rows. The hidden check creates a WPF layout and searches Hebrew practice data without loading a real profile. For the private sample inventory see [source formats](../docs/development/source-formats.md).

## Limits

This is a preview. Only the current Hebrew card and UTF-8 HTML bank formats have been compared to available exports. Statement files stay in memory during preview. The app has no production profile, automatic archive, live budget, handover migration, network sync or phone client yet. Do not use it to agree real payments. The bundled unofficial SQLCipher native build is under evaluation. Review its upstream support, licence notices and patch policy before any production deployment.
