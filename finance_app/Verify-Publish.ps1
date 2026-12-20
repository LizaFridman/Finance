# Compare a fresh win-x64 publish with the reviewed sources. Never run its code.
param([Parameter(Mandatory)][string]$Directory)
$ErrorActionPreference = 'Stop'
$Directory = (Resolve-Path -LiteralPath $Directory).Path

function Assert-PublishedCopy([string]$Source, [string]$RelativePath) {
    $published = Join-Path $Directory $RelativePath
    if ((Get-Item -LiteralPath $Source).Length -eq 0 -or
        (Get-FileHash -LiteralPath $Source).Hash -ne (Get-FileHash -LiteralPath $published).Hash) {
        throw "Missing, empty or stale package file $RelativePath"
    }
}

Assert-PublishedCopy "$PSScriptRoot/USER-MANUAL.txt" 'USER-MANUAL.txt'
$manual = Get-Content -LiteralPath "$Directory/USER-MANUAL.txt" -Raw -Encoding UTF8
foreach ($heading in 'SUPPORTED CAPABILITIES','MISSING CAPABILITIES','TROUBLESHOOTING') {
    if (!$manual.Contains($heading)) { throw "Missing manual section $heading" }
}
Assert-PublishedCopy "$PSScriptRoot/Desktop/SQLCipher-LICENSE.txt" 'SQLCipher-LICENSE.txt'
foreach ($name in @(
    'COMPONENTS.txt', 'HtmlAgilityPack-LICENSE.txt', 'Microsoft.Data.Sqlite.Core-LICENSE.txt',
    'SQLitePCLRaw-LICENSE.txt', 'OpenSSL-LICENSE.txt', 'MinGW-runtime.txt',
    'Microsoft.NETCore.App-LICENSE.txt', 'Microsoft.NETCore.App-THIRD-PARTY-NOTICES.txt',
    'Microsoft.WindowsDesktop.App-LICENSE.txt', 'Microsoft.WindowsDesktop.App-THIRD-PARTY-NOTICES.txt'
)) {
    Assert-PublishedCopy "$PSScriptRoot/Desktop/ThirdPartyNotices/$name" "ThirdPartyNotices/$name"
}

$inventory = Get-Content -LiteralPath "$Directory/ThirdPartyNotices/COMPONENTS.txt" -Encoding UTF8
$deps = Get-Content -LiteralPath "$Directory/Household.deps.json" -Raw | ConvertFrom-Json
$external = @($deps.libraries.PSObject.Properties | Where-Object { $_.Value.type -ne 'project' })
if (!$external.Count) { throw 'Missing dependency inventory' }
foreach ($entry in $external) {
    if ($inventory -cnotcontains $entry.Name) { throw "Review missing notice for $($entry.Name)" }
}

foreach ($file in 'e_sqlcipher.dll','SQLitePCLRaw.provider.e_sqlcipher.dll','SQLitePCLRaw.batteries_v2.dll','e_sqlite3.dll') {
    if (Test-Path -LiteralPath "$Directory/$file") { throw "Mixed storage providers. Publish into a fresh folder. Found $file" }
}

# Identification only. An exact binary match alone does not clear deployment.
$expected = '4D70AA2175EF23B70F3C317BF4355A8E28B31C04D193A3B5174436E74112BC23'
if ((Get-FileHash -LiteralPath "$Directory/sqlcipher.dll" -Algorithm SHA256).Hash -ne $expected) {
    throw 'Native build changed. Repeat the support, provider, notice and recovery review.'
}
Write-Output "Preview inventory checked ($($external.Count) dependencies). SQLCipher Community. Synthetic use only."
