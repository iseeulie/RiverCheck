# Подпись будущих выпусков RiverCheck

Текущий выпуск RiverCheck распространяется **без цифровой подписи**. Этот шаг предназначен для издателя будущего выпуска. Обычная сборка, тесты и само приложение его не запускают.

## Что подготовить

- Windows x64 с PowerShell 5.1 или новее и Microsoft SignTool из Windows SDK.
- Действующий сертификат подписи кода в личном хранилище текущего пользователя `Cert:\CurrentUser\My`. Издателю нужен доступ к закрытому ключу через его поставщика, например аппаратный токен. Храните ключ, PIN и пароли вне репозитория.
- Доступ к службе меток времени DigiCert. Во время подписания скрипт обращается к `http://timestamp.digicert.com`. Проверка доверия Windows также может использовать сеть.

## Подготовка и проверка

В корне проверенной копии исходников выполните `.\build.cmd` и `.\test.cmd`. Продолжайте только после успешного завершения обеих команд. Просмотрите подходящие сертификаты и выберите отпечаток своего издателя.

```powershell
Get-ChildItem -Path Cert:\CurrentUser\My -CodeSigningCert |
    Select-Object Subject, Thumbprint, NotAfter, HasPrivateKey
$thumbprint = Read-Host 'Отпечаток сертификата'
.\scripts\Sign.ps1 -Thumbprint $thumbprint -WhatIf
```

Команда с `-WhatIf` показывает назначение операции. Она не использует ключ и не проверяет наличие сертификата или SDK. Для подписи выбранной сборки выполните отдельную команду.

```powershell
.\scripts\Sign.ps1 -Thumbprint $thumbprint
```

По умолчанию скрипт ищет x64-версию SignTool в стандартной папке Windows SDK. Если SDK находится в другом месте, передайте параметр `-SignToolPath` с полным путём к `signtool.exe`. Скрипт проверяет подпись Microsoft у инструмента. Параметр `/sha1` выбирает сертификат по отпечатку. Для подписи файла и метки времени RFC 3161 используются `/fd SHA256` и `/td SHA256`.

## Результат

Скрипт подписывает временную копию `bin\RiverCheck.exe`. Он проверяет все подписи командой `signtool verify /pa /all /v /tw`, затем сверяет статус `Valid`, отпечаток подписанта и наличие сертификата службы меток времени через `Get-AuthenticodeSignature`. Предупреждение SignTool тоже останавливает выпуск.

После успешных проверок готовый файл появится в `bin\signed\RiverCheck.exe`. Исходная сборка остаётся без изменений. Скрипт выводит SHA-256 подписанного файла, не перезаписывает предыдущий выпуск и ничего не публикует. Вычисляйте контрольную сумму распространяемого архива после упаковки подписанного файла.

```powershell
Get-AuthenticodeSignature -LiteralPath .\bin\signed\RiverCheck.exe |
    Format-List Status, StatusMessage, SignerCertificate, TimeStamperCertificate
Get-FileHash -LiteralPath .\bin\signed\RiverCheck.exe -Algorithm SHA256
```

Описание параметров есть в документации [Microsoft SignTool](https://learn.microsoft.com/en-us/windows/win32/seccrypto/signtool) и [Get-AuthenticodeSignature](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.security/get-authenticodesignature?view=powershell-5.1). [DigiCert](https://docs.digicert.com/en/software-trust-manager/code-signing/sign-with-third-party-signing-tools/windows-applications/sign-authenticode-files-with-signtool-using-ksp-library.html) приводит пример подписи по отпечатку с меткой времени.
