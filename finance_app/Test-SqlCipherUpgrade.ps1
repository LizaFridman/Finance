#Requires -Version 7.0
# Separate test processes keep the two native providers isolated.
$ErrorActionPreference='Stop'
$old='345e8ca8ae76c1fb340e2299c1d9a67db2a54a6f'
$work=Join-Path $PSScriptRoot "artifacts/compat-$([Guid]::NewGuid().ToString('N'))"
$priorPhase=$env:FINANCE_SQLCIPHER_PHASE
$priorFixture=$env:FINANCE_SQLCIPHER_FIXTURE
$env:FINANCE_SQLCIPHER_FIXTURE=Join-Path $work 'Fixture'
function Invoke-CompatibilityPhase($Phase,$Project,$Case) {
    $env:FINANCE_SQLCIPHER_PHASE=$Phase
    $results=Join-Path $work $Phase
    dotnet test $Project -c Release --no-restore --filter "FullyQualifiedName~CompatibilityTests.$Case" --results-directory $results --logger 'trx;LogFileName=check.trx'
    if ($LASTEXITCODE) { throw "Failed $Phase" }
    $report=[xml](Get-Content "$results/check.trx" -Raw)
    if ($report.TestRun.ResultSummary.Counters.passed -ne '1') { throw "No passing test for $Phase" }
}

Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Path $work | Out-Null
    git -C .. archive --format=zip --output="$work/base.zip" $old finance_app
    if ($LASTEXITCODE) { throw "Fetch Git history containing $old before running this check." }
    $base=Join-Path $work 'finance_app'
    [IO.Compression.ZipFile]::ExtractToDirectory("$work/base.zip",$work)
    Copy-Item Tests/CompatibilityTests.cs "$base/Tests/"
    # Git archive and a Windows checkout may use different newlines. Both
    # processes must see the exact same fixture bytes for archive comparison.
    Copy-Item Rehearsal/statement.html "$base/Rehearsal/statement.html"
    dotnet restore "$base/Tests" --locked-mode
    if ($LASTEXITCODE) { throw 'Baseline restore failed' }
    dotnet restore Tests --locked-mode
    if ($LASTEXITCODE) { throw 'Candidate restore failed' }
    Invoke-CompatibilityPhase baseline "$base/Tests" LegacyBuildCreates
    Invoke-CompatibilityPhase candidate Tests ReplacementBuild
    Invoke-CompatibilityPhase rollback "$base/Tests" LegacyBuildRestores
}
finally {
    $env:FINANCE_SQLCIPHER_PHASE=$priorPhase
    $env:FINANCE_SQLCIPHER_FIXTURE=$priorFixture
    Pop-Location
}
