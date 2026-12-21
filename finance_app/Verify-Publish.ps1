# Compare a fresh win-x64 publish with the reviewed sources. Never run its code.
param([Parameter(Mandatory)][string]$Directory)
$ErrorActionPreference = 'Stop'
$Directory = (Resolve-Path -LiteralPath $Directory).Path

function Assert-PublishedCopy([string]$Source, [string]$RelativePath) {
    $published = Join-Path $Directory $RelativePath
    if (!(Test-Path -LiteralPath $published -PathType Leaf) -or
        (Get-Item -LiteralPath $Source).Length -eq 0 -or
        (Get-FileHash -LiteralPath $Source).Hash -ne (Get-FileHash -LiteralPath $published).Hash) {
        throw "Missing, empty or stale package file $RelativePath"
    }
}

Assert-PublishedCopy "$PSScriptRoot/USER-MANUAL.txt" 'USER-MANUAL.txt'
Assert-PublishedCopy "$PSScriptRoot/DISTRIBUTION.txt" 'DISTRIBUTION.txt'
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
$depsPath = Join-Path $Directory 'Household.deps.json'
# Pin the reviewed manifest so adding a DLL to the manifest cannot authorize it.
$expectedDepsHash = '32B7625DFDBCDB629C44C39A1401B08B2AB6596D8A1443AE0F2A127F8D4BBCCA'
if (!(Test-Path -LiteralPath $depsPath -PathType Leaf) -or
    (Get-FileHash -LiteralPath $depsPath -Algorithm SHA256).Hash -ne $expectedDepsHash) {
    throw 'Missing or changed dependency manifest. Review the dependency graph and assets before updating its digest.'
}
$deps = Get-Content -LiteralPath $depsPath -Raw | ConvertFrom-Json
$expectedExternal = @($inventory | Where-Object {
    $_ -cmatch '^(?:HtmlAgilityPack|Microsoft\.Data\.Sqlite\.Core|SQLitePCLRaw\.(?:core|provider\.sqlcipher)|runtimepack\.Microsoft\.(?:NETCore|WindowsDesktop)\.App\.Runtime\.win-x64)/\d+\.\d+\.\d+$'
})
$projects = @('Household/1.0.0', 'Domain/1.0.0', 'Imports/1.0.0', 'Storage/1.0.0')
$targetName = '.NETCoreApp,Version=v10.0/win-x64'
if ($deps.runtimeTarget.name -cne $targetName) { throw 'Expected self-contained win-x64 dependency target' }
$target = $deps.targets.PSObject.Properties[$targetName].Value
$external = @($deps.libraries.PSObject.Properties | Where-Object { $_.Value.type -ne 'project' } | ForEach-Object Name)
$publishedProjects = @($deps.libraries.PSObject.Properties | Where-Object { $_.Value.type -eq 'project' } | ForEach-Object Name)
foreach ($comparison in @(
    @{ Expected = $expectedExternal; Actual = $external; Label = 'external dependency' }
    @{ Expected = $projects; Actual = $publishedProjects; Label = 'project dependency' }
    @{ Expected = @($projects + $expectedExternal); Actual = @($target.PSObject.Properties.Name); Label = 'target dependency' }
)) {
    if (!$comparison.Actual.Count) { throw "Missing $($comparison.Label) inventory" }
    $difference = @(Compare-Object $comparison.Expected $comparison.Actual -CaseSensitive)
    if ($difference.Count) {
        throw "Unexpected or missing $($comparison.Label): $($difference.InputObject -join ', ')"
    }
}

foreach ($file in 'e_sqlcipher.dll','SQLitePCLRaw.provider.e_sqlcipher.dll','SQLitePCLRaw.batteries_v2.dll','e_sqlite3.dll') {
    if (Test-Path -LiteralPath "$Directory/$file") { throw "Mixed storage providers. Publish into a fresh folder. Found $file" }
}

$allowedDlls = @('sqlcipher.dll')
foreach ($entry in $target.PSObject.Properties) {
    foreach ($kind in 'runtime', 'native') {
        $allowedDlls += @($entry.Value.$kind.PSObject.Properties.Name | Where-Object { $_ -like '*.dll' } |
            ForEach-Object { Split-Path $_ -Leaf })
    }
}
# The WPF runtime pack publishes satellite files outside Household.deps.json.
$satellites = @(
    'PresentationCore', 'PresentationFramework', 'PresentationUI', 'ReachFramework',
    'System.Windows.Controls.Ribbon', 'System.Windows.Input.Manipulations', 'System.Xaml',
    'UIAutomationClient', 'UIAutomationClientSideProviders', 'UIAutomationProvider', 'UIAutomationTypes', 'WindowsBase'
)
foreach ($culture in 'cs','de','es','fr','it','ja','ko','pl','pt-BR','ru','tr','zh-Hans','zh-Hant') {
    $allowedDlls += @($satellites | ForEach-Object { "$culture/$_.resources.dll" })
}
$actualDlls = @(Get-ChildItem -LiteralPath $Directory -Recurse -Force -File -Filter '*.dll' | ForEach-Object {
    if (!$_.Length) { throw "Empty published DLL $($_.Name)" }
    $_.FullName.Substring($Directory.TrimEnd('\', '/').Length + 1).Replace('\', '/')
})
if (!$actualDlls.Count) { throw 'Missing published DLL inventory' }
$dllDifference = @(Compare-Object $allowedDlls $actualDlls)
if ($dllDifference.Count) {
    throw "Unexpected or missing published DLL: $($dllDifference.InputObject -join ', ')"
}

# Identification only. An exact binary match alone does not clear deployment.
$expected = '4D70AA2175EF23B70F3C317BF4355A8E28B31C04D193A3B5174436E74112BC23'
if ((Get-FileHash -LiteralPath "$Directory/sqlcipher.dll" -Algorithm SHA256).Hash -ne $expected) {
    throw 'Native build changed. Repeat the support, provider, notice and recovery review.'
}
Write-Output "Preview inventory checked ($($external.Count) dependencies). SQLCipher Community. Synthetic use only."
