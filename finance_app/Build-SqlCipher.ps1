# Windows x64 build prerequisites: PowerShell 7, Git for Windows with Perl,
# tar and curl. All downloaded tools and generated files stay under artifacts.
# Run in a fresh pwsh process. No elevation or system installation required.
#Requires -Version 7.0
$ErrorActionPreference='Stop'
$root=Join-Path $PSScriptRoot 'artifacts/native'
$work=Join-Path $root ([guid]::NewGuid().ToString('N'))
$git=Split-Path (Split-Path (Get-Command git.exe).Source)
if (!(Test-Path "$git/usr/bin/perl.exe")) { throw 'Install Git for Windows with Perl.' }
if ($work -match '\s') { throw 'Use a checkout path without spaces for native compilation.' }
New-Item -ItemType Directory -Path $work | Out-Null

function Get-PinnedInput($Name,$Url,$Digest) {
    $file=Join-Path $root $Name
    if (!(Test-Path -LiteralPath $file)) {
        curl.exe --proto '=https' --proto-redir '=https' -fLsS $Url -o "$work/$Name"
        if ($LASTEXITCODE -or (Get-FileHash "$work/$Name").Hash -ne $Digest) { throw "Download failed for $Name" }
        Move-Item -LiteralPath "$work/$Name" -Destination $file
    }
    if ((Get-FileHash -LiteralPath $file).Hash -ne $Digest) { throw "Unexpected hash for $file" }
}
function Assert-BuildStep($Name) {
    if ($LASTEXITCODE) { throw "$Name failed. See $work" }
}

Get-PinnedInput 7zr.exe https://github.com/ip7z/7zip/releases/download/26.04/7zr.exe 256feca8e274e5da655e2a284fabafd9f554365eb164862089dacd4e8276d282
Get-PinnedInput tools.7z.exe https://github.com/skeeto/w64devkit/releases/download/v2.12.1/w64devkit-x64-2.12.1.7z.exe 4b83a2d99084cd47a63d7845cfcf6cb21423a2b941ef59f7b17d152d82e3333a
Get-PinnedInput sql.tar.gz https://codeload.github.com/sqlcipher/sqlcipher/tar.gz/refs/tags/v4.22.0 DA37FA00352B7F95FBEA49EDBE564BCEB6279BA780FE011CAF6C3BF4D9807089
Get-PinnedInput openssl-3.5.10.tar.gz https://github.com/openssl/openssl/releases/download/openssl-3.5.10/openssl-3.5.10.tar.gz 809c73022dfbda5dc7c6c6908cb838d59cbbace61c02f4e6b5cbf0b3c456ca03
Get-PinnedInput perl.tar.gz https://www.cpan.org/src/5.0/perl-5.42.2.tar.gz 9384E8DEB75B7B1695E5637971B752281AAECD025A3D5D4734D33C1D0ADFEE47

Push-Location $work
try {
    & "$root/7zr.exe" x -y "$root/tools.7z.exe" > extract.log
    Assert-BuildStep 'Compiler extraction'
    tar.exe -xzf ../sql.tar.gz
    Assert-BuildStep 'SQLCipher extraction'
    New-Item -ItemType Directory crypto | Out-Null
    tar.exe -xzf ../openssl-3.5.10.tar.gz --strip-components 1 -C crypto
    Assert-BuildStep 'OpenSSL extraction'
    $modules='Locale-Maketext-Simple','ExtUtils-MakeMaker','Pod-Escapes','Pod-Simple','Pod-Usage','podlators'
    $folders=$modules | ForEach-Object { "perl-5.42.2/cpan/$_" }
    tar.exe -xzf ../perl.tar.gz @folders
    Assert-BuildStep 'Perl module extraction'
    $env:PERL5LIB=($folders | ForEach-Object { "../$_/lib" }) -join ':'
    $env:PATH="$git/usr/bin;$work/w64devkit/bin;$git/mingw64/bin;$env:SystemRoot/system32"
    $env:CCACHE_DISABLE='1'
    $env:CCACHE_DIR="$work/cache"
    $env:SOURCE_DATE_EPOCH='1797292800'
    Set-Location crypto
    perl Configure mingw64 no-shared no-tests no-apps no-docs no-autoload-config no-module no-engine no-dso no-makedepend
    Assert-BuildStep 'OpenSSL configuration'
    make -j10 build_generated > ../generate.log 2>&1
    Assert-BuildStep 'OpenSSL generated headers'
    # MinGW make truncates long archive commands on Windows. Keep the original
    # prerequisites and order, but pass the object list through a response file.
    @'
libcrypto.a:
	$(file >crypto-objects.rsp,$^)
	$(AR) rcs $@ @crypto-objects.rsp
'@ | Set-Content ../archive.mk -Encoding ascii
    make -j10 -f Makefile -f ../archive.mk libcrypto.a > ../crypto.log 2>&1
    Assert-BuildStep 'OpenSSL static build'
    Set-Location ../sqlcipher-4.22.0
    sh ./configure --disable-tcl --with-tempstore=yes > ../sql.log 2>&1
    Assert-BuildStep 'SQLCipher configuration'
    make -j4 TOP=. sqlite3.c >> ../sql.log 2>&1
    Assert-BuildStep 'SQLCipher amalgamation'
    gcc -O2 -c '-DSQLITE_API=__declspec(dllexport)' -DSQLITE_HAS_CODEC -DSQLITE_TEMP_STORE=3 -DSQLITE_THREADSAFE=1 -DSQLITE_EXTRA_INIT=sqlcipher_extra_init -DSQLITE_EXTRA_SHUTDOWN=sqlcipher_extra_shutdown -DSQLITE_ENABLE_COLUMN_METADATA -DSQLITE_ENABLE_FTS5 -DSQLITE_ENABLE_RTREE -DSQLITE_ENABLE_MATH_FUNCTIONS -I../crypto/include sqlite3.c -o sqlite3.o
    Assert-BuildStep 'SQLCipher compilation'
    Set-Location ..
    gcc -shared -static -s '-Wl,--no-insert-timestamp,--dynamicbase,--nxcompat,--high-entropy-va' -o sqlcipher.dll sqlcipher-4.22.0/sqlite3.o crypto/libcrypto.a -lws2_32 -lcrypt32 -ladvapi32 -luser32 -lbcrypt -lgdi32
    Assert-BuildStep 'SQLCipher link'
    Get-FileHash sqlcipher.dll
    Copy-Item -LiteralPath sqlcipher.dll -Destination "$root/sqlcipher.dll"
}
finally { Pop-Location }
