@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0" || exit /b 1
set "FX=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FX%\csc.exe" goto :missing
if not exist "%FX%\WPF\PresentationFramework.dll" goto :missing
if not exist "bin\" mkdir "bin"
if not exist "bin\" goto :failed
set "ICON="
set "MANIFEST="
if exist "assets\RiverCheck.ico" set "ICON=/win32icon:assets\RiverCheck.ico /resource:assets\RiverCheck.ico,RiverCheck.Icon"
if exist "app.manifest" set "MANIFEST=/win32manifest:app.manifest"

set "DATA=/resource:languages\en.tsv,RiverCheck.Lang.en /resource:languages\de.tsv,RiverCheck.Lang.de /resource:languages\es.tsv,RiverCheck.Lang.es /resource:languages\pt-BR.tsv,RiverCheck.Lang.pt-BR /resource:extension\services.json,RiverCheck.Services /resource:data\catalog.tsv,RiverCheck.Catalog"
if exist "data\repository.txt" set "DATA=%DATA% /resource:data\repository.txt,RiverCheck.Repository"

echo Building RiverCheck for Windows x64...
"%FX%\csc.exe" /nologo /noconfig /codepage:65001 /langversion:5 /optimize+ ^
    /target:winexe /platform:x64 /main:RiverCheck.Program %DATA% /reference:"%FX%\System.Web.Extensions.dll" /reference:"%FX%\System.Management.dll" /out:bin\RiverCheck.exe ^
    /reference:"%FX%\System.dll" /reference:"%FX%\System.Core.dll" ^
    /reference:"%FX%\System.Xml.dll" /reference:"%FX%\System.Xaml.dll" /reference:"%FX%\System.Drawing.dll" ^
    /reference:"%FX%\WPF\WindowsBase.dll" /reference:"%FX%\WPF\PresentationCore.dll" ^
    /reference:"%FX%\WPF\UIAutomationClient.dll" /reference:"%FX%\WPF\UIAutomationTypes.dll" ^
    /reference:"%FX%\WPF\PresentationFramework.dll" %ICON% %MANIFEST% src\*.cs
if not "%ERRORLEVEL%"=="0" goto :failed
echo Built bin\RiverCheck.exe
popd
exit /b 0

:missing
echo The 64-bit .NET Framework 4.8 compiler and WPF assemblies are required. 1>&2
:failed
echo RiverCheck build failed. 1>&2
popd
exit /b 1
