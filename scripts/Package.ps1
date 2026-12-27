#requires -Version 5.1
# Run after build.cmd and test.cmd. No directory is archived recursively.
[CmdletBinding()]
param(
    [ValidatePattern('\Av?[0-9]+\.[0-9]+\.[0-9]+(?:-rc\.[0-9]+)?\z')]
    [string] $Version = '1.0.0-rc.4',
    [switch] $Signed
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
$root = Split-Path -Parent $PSScriptRoot
$release = Join-Path $root 'bin\release'
$prefix = 'RiverCheck-' + ($Version -replace '^v', '')
$binary = if ($Signed) { 'bin/signed/RiverCheck.exe' } else { 'bin/RiverCheck.exe' }

# All paths below are fixed by the release manifest. Do not follow junctions
# or symbolic links to other folders, even for a listed input or output.
function Assert-PackagePath {
    param([string] $Relative)
    $itemPath = $root
    foreach ($part in ($Relative -split '/')) {
        $itemPath = Join-Path $itemPath $part
        if (Test-Path -LiteralPath $itemPath) {
            $item = Get-Item -LiteralPath $itemPath -Force
            if (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
                throw "Cannot package a redirected path: $Relative"
            }
        }
    }
    return $itemPath
}

function Read-PackageFile {
    param([string] $Relative)
    $source = Assert-PackagePath $Relative
    if (-not (Test-Path -LiteralPath $source -PathType Leaf)) {
        throw "Missing release input: $Relative"
    }
    return ,([IO.File]::ReadAllBytes($source))
}

function New-PackageArchive {
    param([System.Collections.IDictionary] $Files, [DateTimeOffset] $Stamp)
    $memory = [IO.MemoryStream]::new()
    try {
        $zip = [IO.Compression.ZipArchive]::new($memory, [IO.Compression.ZipArchiveMode]::Create, $true)
        try {
            foreach ($entry in $Files.GetEnumerator()) {
                $file = $zip.CreateEntry($entry.Key, [IO.Compression.CompressionLevel]::Optimal)
                $file.LastWriteTime = $Stamp
                $stream = $file.Open()
                try { $stream.Write($entry.Value, 0, $entry.Value.Length) }
                finally { $stream.Dispose() }
            }
        }
        finally { $zip.Dispose() }
        return ,($memory.ToArray())
    }
    finally { $memory.Dispose() }
}

$desktop = [ordered]@{}
$desktop['RiverCheck.exe'] = Read-PackageFile $binary
$exePath = Assert-PackagePath $binary
if ((Get-Item -LiteralPath $exePath).VersionInfo.ProductVersion -ne ($Version -replace '^v', '')) {
    throw 'Executable and release versions differ.'
}
if ($Signed) {
    $signature = Get-AuthenticodeSignature -LiteralPath $exePath
    if ($signature.Status -ne 'Valid' -or $null -eq $signature.TimeStamperCertificate) {
        throw 'A signed release requires a valid, timestamped executable.'
    }
}
foreach ($name in @(
    'README.md', 'README.de.md', 'README.es.md', 'README.pt-BR.md', 'README.ru.md', 'docs/testing.md', 'docs/signing.md', 'docs/updates.md',
    'docs/preview-dark.png', 'data/catalog.tsv', 'data/repository.txt'
)) {
    $desktop[$name] = Read-PackageFile $name
}
# Include each localized README's six screenshots in the offline guide.
foreach ($suffix in @('', '.de', '.es', '.pt-BR', '.ru')) {
    foreach ($view in @('preview', 'preview-background', 'preview-tabs', 'preview-process', 'preview-services', 'preview-vpn')) {
        $name = "docs/$view$suffix.png"
        $desktop[$name] = Read-PackageFile $name
    }
}
$tabs = [ordered]@{}
foreach ($name in @(
    'manifest.json', 'popup.html', 'popup.css', 'popup.mjs', 'locales.mjs', 'scan.mjs', 'services.json',
    'icons/16.png', 'icons/32.png', 'icons/64.png', 'icons/256.png', 'README.md', 'README.de.md', 'README.es.md', 'README.pt-BR.md', 'README.ru.md'
)) {
    $tabs[$name] = Read-PackageFile "extension/$name"
    $desktop["extension/$name"] = $tabs[$name]
}

# Use the catalog revision as the ZIP date. The package never exposes local
# source-file timestamps and repeated builds use a stable entry order.
$header = ([Text.Encoding]::UTF8.GetString($desktop['data/catalog.tsv']) -split '\r?\n', 2)[0]
$fields = $header -split '\t'
if ($fields.Length -ne 3 -or $fields[1] -notmatch '^[0-9]{10}$') { throw 'Malformed catalog header.' }
$stamp = [DateTimeOffset]::ParseExact($fields[1].Substring(0, 8), 'yyyyMMdd',
    [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::AssumeUniversal)

$artifacts = [ordered]@{}
$artifacts['RiverCheck.exe'] = $desktop['RiverCheck.exe']
$artifacts["$prefix-win-x64.zip"] = New-PackageArchive $desktop $stamp
$artifacts["$prefix-tabs.zip"] = New-PackageArchive $tabs $stamp
foreach ($name in @($artifacts.Keys) + @('SHA256SUMS.txt')) {
    [void](Assert-PackagePath "bin/release/$name")
}
[void][IO.Directory]::CreateDirectory($release)
$sums = foreach ($entry in $artifacts.GetEnumerator()) {
    $file = Join-Path $release $entry.Key
    [IO.File]::WriteAllBytes($file, $entry.Value)
    $hash = Get-FileHash -LiteralPath $file -Algorithm SHA256
    $hash.Hash.ToLowerInvariant() + '  ' + $entry.Key
}
[IO.File]::WriteAllText((Join-Path $release 'SHA256SUMS.txt'), ($sums -join [char]10) + [char]10, [Text.Encoding]::ASCII)
Write-Output "Release files in $release"
Write-Output $sums
