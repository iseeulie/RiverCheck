# Signing a RiverCheck release

The current pre-release ships **without a publisher signature**. This optional step is for future releases. The app, standard build and tests never run it.

## Requirements

- Windows x64, PowerShell 5.1 or later and Microsoft SignTool from the Windows SDK.
- A valid code-signing certificate in the current user's personal store, `Cert:\CurrentUser\My`. The publisher needs access to the private key through its provider, for example a hardware token. Keep private keys, PINs and passwords out of the repository.
- Access to the DigiCert timestamp service at `http://timestamp.digicert.com`. Windows trust checks may also use the network.

## Select the certificate

Run `.\build.cmd` and `.\test.cmd` from a reviewed copy of the source tree. Continue only after both succeed. List the available certificates and select the publisher's thumbprint.

```powershell
Get-ChildItem -Path Cert:\CurrentUser\My -CodeSigningCert |
    Select-Object Subject, Thumbprint, NotAfter, HasPrivateKey
$thumbprint = Read-Host 'Certificate thumbprint'
.\scripts\Sign.ps1 -Thumbprint $thumbprint -WhatIf
```

The `-WhatIf` preview shows the target. It leaves the key untouched and skips certificate and SDK checks. To sign the selected build, run the following command.

```powershell
.\scripts\Sign.ps1 -Thumbprint $thumbprint
```

The script looks for the x64 version of SignTool in the default Windows SDK directory and checks its Microsoft signature. For a custom installation, supply the full path to `signtool.exe` with `-SignToolPath`. The `/sha1` option selects a certificate by thumbprint. The file digest and RFC 3161 timestamp use `/fd SHA256` and `/td SHA256`.

## Verify the result

The script signs a temporary copy of `bin\RiverCheck.exe` and runs `signtool verify /pa /all /v /tw`. It then uses `Get-AuthenticodeSignature` to verify the `Valid` status, the signer's thumbprint and the presence of a timestamp certificate. A SignTool warning stops the signing process.

After verification, find the signed executable in `bin\signed\RiverCheck.exe`. The original build remains unchanged. The script prints the signed file's SHA-256 digest, preserves any earlier signed build and publishes nothing.

```powershell
Get-AuthenticodeSignature -LiteralPath .\bin\signed\RiverCheck.exe |
    Format-List Status, StatusMessage, SignerCertificate, TimeStamperCertificate
Get-FileHash -LiteralPath .\bin\signed\RiverCheck.exe -Algorithm SHA256
```

Run `.\scripts\Package.ps1 -Signed` to include the verified executable in the release. Check the final archive against its generated checksum before distribution.

For the command options, see [Microsoft SignTool](https://learn.microsoft.com/en-us/windows/win32/seccrypto/signtool) and [Get-AuthenticodeSignature](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.security/get-authenticodesignature?view=powershell-5.1). [DigiCert](https://docs.digicert.com/en/software-trust-manager/code-signing/sign-with-third-party-signing-tools/windows-applications/sign-authenticode-files-with-signtool-using-ksp-library.html) provides an example using a certificate thumbprint and a timestamp.
