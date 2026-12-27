@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0" || exit /b 1
set "FX=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FX%\csc.exe" goto :missing
if not exist "bin\tests\" mkdir "bin\tests"
if not exist "bin\tests\" goto :failed
set "COMMON=/nologo /noconfig /codepage:65001 /langversion:5 /platform:x64 /target:exe /optimize+"

set "CORE=src\Contracts.cs src\Rules.cs src\Classifier.cs src\Policy.cs src\I18n.cs src\Updates.cs /resource:data\catalog.tsv,RiverCheck.Catalog"

echo Compiling tests without the user interface...
"%FX%\csc.exe" %COMMON% /main:RulesTests /out:bin\tests\RulesTests.exe ^
    /reference:"%FX%\System.dll" /reference:"%FX%\System.Core.dll" ^
    %CORE% tests\RulesTests.cs
if not "%ERRORLEVEL%"=="0" goto :failed
"%FX%\csc.exe" %COMMON% /main:RiverCheck.EngineTests /out:bin\tests\EngineTests.exe ^
    /reference:"%FX%\System.dll" /reference:"%FX%\System.Core.dll" ^
    %CORE% src\Engine.cs tests\EngineTests.cs
if not "%ERRORLEVEL%"=="0" goto :failed
"%FX%\csc.exe" %COMMON% /main:ClassifierTests /out:bin\tests\ClassifierTests.exe ^
    /reference:"%FX%\System.dll" /reference:"%FX%\System.Core.dll" ^
    src\Contracts.cs src\Classifier.cs src\I18n.cs tests\ClassifierTests.cs
if not "%ERRORLEVEL%"=="0" goto :failed
"bin\tests\ClassifierTests.exe"
if not "%ERRORLEVEL%"=="0" goto :failed

echo Running classification tests...
"bin\tests\RulesTests.exe"
if not "%ERRORLEVEL%"=="0" goto :failed
echo Running read-only process checks...
"bin\tests\EngineTests.exe"
if not "%ERRORLEVEL%"=="0" goto :failed
"%FX%\csc.exe" %COMMON% /out:bin\tests\TabImportTests.exe /main:RiverCheck.TabImportTests ^
    /reference:"%FX%\System.dll" /reference:"%FX%\System.Core.dll" /reference:"%FX%\System.Web.Extensions.dll" ^
    /resource:extension\services.json,RiverCheck.Services src\Contracts.cs src\I18n.cs src\Updates.cs src\TabImport.cs tests\TabImportTests.cs
if not "%ERRORLEVEL%"=="0" goto :failed
"bin\tests\TabImportTests.exe"
if not "%ERRORLEVEL%"=="0" goto :failed
"%FX%\csc.exe" %COMMON% /out:bin\tests\UpdateTests.exe /main:RiverCheck.UpdateTests /resource:data\catalog.tsv,RiverCheck.Catalog ^
    /reference:"%FX%\System.dll" /reference:"%FX%\System.Core.dll" src\Contracts.cs src\I18n.cs src\Updates.cs tests\UpdateTests.cs
if not "%ERRORLEVEL%"=="0" goto :failed
"bin\tests\UpdateTests.exe"
if not "%ERRORLEVEL%"=="0" goto :failed
echo Running close-request safety tests...
"%FX%\csc.exe" %COMMON% /out:bin\tests\CloseTests.exe /main:RiverCheck.CloseTests ^
    /reference:"%FX%\System.dll" /reference:"%FX%\System.Core.dll" ^
    src\Contracts.cs src\Rules.cs src\I18n.cs src\Engine.cs src\AppCloser.cs src\ServiceControl.cs src\ManagementScan.cs tests\CloseTests.cs
if not "%ERRORLEVEL%"=="0" goto :failed
"bin\tests\CloseTests.exe"
if not "%ERRORLEVEL%"=="0" goto :failed
echo Running Service safety tests...
"%FX%\csc.exe" %COMMON% /out:bin\tests\ServicePolicyTests.exe /main:RiverCheck.ServicePolicyTests ^
    /reference:"%FX%\System.dll" /reference:"%FX%\System.Core.dll" /reference:"%FX%\System.Web.Extensions.dll" ^
    src\Contracts.cs src\Rules.cs src\I18n.cs src\Engine.cs src\ServiceControl.cs tests\ServicePolicyTests.cs
if errorlevel 1 exit /b 1
"bin\tests\ServicePolicyTests.exe"
if errorlevel 1 exit /b 1

echo Running Vpn safety tests...
"%FX%\csc.exe" %COMMON% /out:bin\tests\VpnPolicyTests.exe /main:RiverCheck.VpnPolicyTests ^
    /reference:"%FX%\System.dll" /reference:"%FX%\System.Core.dll" /reference:"%FX%\System.Web.Extensions.dll" ^
    src\Contracts.cs src\Rules.cs src\I18n.cs src\Engine.cs /reference:"%FX%\System.Management.dll" src\VpnControl.cs tests\VpnPolicyTests.cs
if errorlevel 1 exit /b 1
"bin\tests\VpnPolicyTests.exe"
if errorlevel 1 exit /b 1

echo Running synthetic integration and layout checks...
"%FX%\csc.exe" %COMMON% /out:bin\tests\IntegrationTests.exe /main:IntegrationTests ^
    /reference:"%FX%\System.dll" /reference:"%FX%\System.Core.dll" /reference:"%FX%\System.Web.Extensions.dll" ^
    /reference:"%FX%\System.Xml.dll" /reference:"%FX%\System.Xaml.dll" /reference:"%FX%\System.Drawing.dll" ^
    /reference:"%FX%\WPF\WindowsBase.dll" /reference:"%FX%\WPF\PresentationCore.dll" ^
    /reference:"%FX%\WPF\UIAutomationClient.dll" /reference:"%FX%\WPF\UIAutomationTypes.dll" ^
    /reference:"%FX%\WPF\PresentationFramework.dll" /resource:extension\services.json,RiverCheck.Services ^
    /resource:assets\RiverCheck.ico,RiverCheck.Icon /resource:data\catalog.tsv,RiverCheck.Catalog ^
    /resource:languages\en.tsv,RiverCheck.Lang.en /resource:languages\de.tsv,RiverCheck.Lang.de /resource:languages\es.tsv,RiverCheck.Lang.es /resource:languages\pt-BR.tsv,RiverCheck.Lang.pt-BR ^
    /reference:"%FX%\System.Management.dll" src\*.cs tests\IntegrationTests.cs
if not "%ERRORLEVEL%"=="0" goto :failed
"bin\tests\IntegrationTests.exe"
if not "%ERRORLEVEL%"=="0" goto :failed
echo All tests passed.
popd
exit /b 0

:missing
echo The 64-bit .NET Framework 4.8 compiler is required. 1>&2
:failed
echo RiverCheck tests failed. 1>&2
popd
exit /b 1
