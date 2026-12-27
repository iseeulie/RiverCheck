#requires -Version 5.1
# Optional release step. Never called by build.cmd, test.cmd or the application.
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [Parameter(Mandatory = $true)]
    [string] $Thumbprint,
    [string] $SignToolPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$fingerprint = ($Thumbprint -replace '[\s\u200e\u200f]', '').ToUpperInvariant()
if ($fingerprint -notmatch '\A[0-9A-F]{40}\z') {
    throw 'Provide the 40 hexadecimal digits of the code-signing certificate thumbprint.'
}

$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root 'bin\RiverCheck.exe'
$destination = Join-Path $root 'bin\signed'
$signed = Join-Path $destination 'RiverCheck.exe'
if (-not $PSCmdlet.ShouldProcess($signed, 'Sign a copy of RiverCheck.exe and request a DigiCert timestamp')) {
    return
}
if (-not (Test-Path -LiteralPath $source -PathType Leaf)) {
    throw 'First build RiverCheck using build.cmd.'
}
if (Test-Path -LiteralPath $signed) {
    throw 'The output already exists. Move the previous signed release to a safe location before continuing.'
}

if (-not $SignToolPath) {
    $sdk = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
    $tool = Get-ChildItem -LiteralPath $sdk -Directory |
        Where-Object { $_.Name -match '^\d+\.\d+\.\d+\.\d+$' } |
        Sort-Object -Property { [version]$_.Name } -Descending |
        ForEach-Object { Join-Path $_.FullName 'x64\signtool.exe' } |
        Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } |
        Select-Object -First 1
    if (-not $tool) { throw 'Supply -SignToolPath with the full path to signtool.exe from the Windows SDK.' }
    $SignToolPath = $tool
}
if (-not [IO.Path]::IsPathRooted($SignToolPath) -or
    [IO.Path]::GetFileName($SignToolPath) -ne 'signtool.exe' -or
    -not (Test-Path -LiteralPath $SignToolPath -PathType Leaf)) {
    throw 'Specify the full path to the Windows SDK signtool.exe.'
}
$toolSignature = Get-AuthenticodeSignature -LiteralPath $SignToolPath
if ($toolSignature.Status -ne 'Valid' -or $toolSignature.SignerCertificate.Subject -notmatch '(^|, )O=Microsoft Corporation(,|$)') {
    throw 'Could not verify Microsoft as the publisher of SignTool.'
}

$certificate = Get-Item -LiteralPath "Cert:\CurrentUser\My\$fingerprint"
$now = Get-Date
if (-not $certificate.HasPrivateKey -or $now -lt $certificate.NotBefore -or $now -gt $certificate.NotAfter) {
    throw 'The selected certificate requires an accessible private key and a current validity period.'
}
if ((Get-AuthenticodeSignature -LiteralPath $source).Status -ne 'NotSigned') {
    throw 'Expected an unsigned build. Check the source file before signing.'
}

[void][IO.Directory]::CreateDirectory($destination)
$staged = Join-Path $destination ('RiverCheck-' + [Guid]::NewGuid().ToString('N') + '.exe')
[IO.File]::Copy($source, $staged, $false)
try {
    & $SignToolPath sign /s My /sha1 $fingerprint /fd SHA256 /tr 'http://timestamp.digicert.com' /td SHA256 $staged
    if ($LASTEXITCODE -ne 0) { throw "SignTool sign failed or returned a warning ($LASTEXITCODE)." }
    & $SignToolPath verify /pa /all /v /tw $staged
    if ($LASTEXITCODE -ne 0) { throw "SignTool verify failed or returned a warning ($LASTEXITCODE)." }

    $signature = Get-AuthenticodeSignature -LiteralPath $staged
    if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Thumbprint -ne $fingerprint -or
        $null -eq $signature.TimeStamperCertificate) {
        throw 'The verified signer, trust status or timestamp differs from the expected result.'
    }
    [IO.File]::Move($staged, $signed)
    Get-FileHash -LiteralPath $signed -Algorithm SHA256
}
finally {
    if ([IO.File]::Exists($staged)) { [IO.File]::Delete($staged) }
}
