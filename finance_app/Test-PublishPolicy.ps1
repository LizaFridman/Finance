# Exercise the package verifier on a disposable copy of a known-good publish.
param([Parameter(Mandatory)][string]$Directory)
$ErrorActionPreference = 'Stop'
$verifier = Join-Path $PSScriptRoot 'Verify-Publish.ps1'
$source = (Resolve-Path -LiteralPath $Directory).Path
& $verifier -Directory $source

function Assert-Rejected([string]$ExpectedMessage) {
    try {
        & $verifier -Directory $fixture | Out-Null
    } catch {
        if ($_.Exception.Message -like "$ExpectedMessage*") {
            Write-Output "Rejected: $ExpectedMessage"
            return
        }
        throw
    }
    throw "Verifier accepted a fixture that should have failed with '$ExpectedMessage'"
}

$tempRoot = (Resolve-Path -LiteralPath ([IO.Path]::GetTempPath())).Path
$fixture = Join-Path $tempRoot "finance-publish-policy-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $fixture | Out-Null
try {
    # Copy only the synthetic test inputs used by the verifier.
    foreach ($name in 'USER-MANUAL.txt', 'DISTRIBUTION.txt', 'SQLCipher-LICENSE.txt', 'Household.deps.json', 'ThirdPartyNotices') {
        Copy-Item -LiteralPath (Join-Path $source $name) -Destination $fixture -Recurse
    }
    $sourcePrefix = $source.TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar
    foreach ($dll in Get-ChildItem -LiteralPath $source -Recurse -File -Filter '*.dll') {
        $destination = Join-Path $fixture $dll.FullName.Substring($sourcePrefix.Length)
        [IO.Directory]::CreateDirectory((Split-Path $destination -Parent)) | Out-Null
        Copy-Item -LiteralPath $dll.FullName -Destination $destination
    }
    & $verifier -Directory $fixture | Out-Null

    $distribution = Join-Path $fixture 'DISTRIBUTION.txt'
    Remove-Item -LiteralPath $distribution
    Assert-Rejected 'Missing, empty or stale package file DISTRIBUTION.txt'
    Copy-Item -LiteralPath (Join-Path $source 'DISTRIBUTION.txt') -Destination $distribution

    $noticePath = 'ThirdPartyNotices/OpenSSL-LICENSE.txt'
    Add-Content -LiteralPath (Join-Path $fixture $noticePath) -Value 'Synthetic change'
    Assert-Rejected "Missing, empty or stale package file $noticePath"
    Copy-Item -LiteralPath (Join-Path $source $noticePath) -Destination (Join-Path $fixture $noticePath)

    $extraDll = Join-Path $fixture 'ThirdPartyNotices/Unexpected.dll'
    Set-Content -LiteralPath $extraDll -Value 'Synthetic extra DLL'
    Assert-Rejected 'Unexpected or missing published DLL'
    Remove-Item -LiteralPath $extraDll

    $depsPath = Join-Path $fixture 'Household.deps.json'
    $deps = Get-Content -LiteralPath $depsPath -Raw | ConvertFrom-Json -AsHashtable
    $deps.targets[$deps.runtimeTarget.name]['Household/1.0.0'].dependencies['Unreviewed.Package'] = '1.0.0'
    $deps | ConvertTo-Json -Depth 100 | Set-Content -LiteralPath $depsPath
    Assert-Rejected 'Missing or changed dependency manifest'
} finally {
    $resolvedFixture = (Resolve-Path -LiteralPath $fixture).Path
    if ($resolvedFixture -eq $fixture -and (Split-Path $resolvedFixture -Parent) -eq $tempRoot.TrimEnd('\', '/')) {
        Remove-Item -LiteralPath $resolvedFixture -Recurse -Force
    }
}
