# Run from a checkout with the SDK selected by global.json.
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $id = [Guid]::NewGuid().ToString('N')
    $root = Join-Path $PWD "artifacts/Rehearsal/$id"
    $kit = Join-Path $root 'Kit'
    $app = Join-Path $kit 'App'
    New-Item -ItemType Directory -Path $app | Out-Null
    dotnet restore --locked-mode
    if ($LASTEXITCODE) { throw 'Locked restore failed' }
    dotnet publish Desktop -c Release --no-restore -p:RehearsalKit=$id -o $app -v:q
    if ($LASTEXITCODE) { throw 'Publish failed' }
    & ./Verify-Publish.ps1 -Directory $app
    foreach ($name in 'Household.exe','SQLCipher-LICENSE.txt') {
        if (!(Test-Path -LiteralPath (Join-Path $app $name) -PathType Leaf)) { throw "Missing $name" }
    }
    Copy-Item -LiteralPath "$PSScriptRoot/statement.html" -Destination "$root/PC-A-only.xls"
    Copy-Item -LiteralPath "$PSScriptRoot/GUIDE.md" -Destination "$kit/READ-ME.txt"
    (Get-Content -LiteralPath "$PSScriptRoot/RESULTS.txt" -Raw).Replace('{Kit-ID}', $id) |
        Set-Content -LiteralPath "$kit/RESULTS.txt" -Encoding utf8 -NoNewline
    Set-Content -LiteralPath "$kit/Start rehearsal.cmd" -Encoding Ascii -Value @(
        '@echo off',
        '"%~dp0App\Household.exe" --rehearsal'
    )
    Set-Content -LiteralPath "$kit/Kit-ID.txt" -Value $id -Encoding Ascii
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = Join-Path $root 'Recovery-kit.zip'
    [IO.Compression.ZipFile]::CreateFromDirectory($kit,$zip)
    Write-Output "PC A files and transfer ZIP in $root"
    Write-Output "ZIP SHA256 $((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash)"
}
finally { Pop-Location }
