@echo off
set CSC="C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set FX="C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
set WPF="C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
set WM="C:\Windows\System32\WinMetadata"
set RES_ARG=
if exist "%~dp0items_cache.json" set RES_ARG=%RES_ARG% /resource:"%~dp0items_cache.json",items_cache.json
if exist "%~dp0dm6l2_icon.png" set RES_ARG=%RES_ARG% /resource:"%~dp0dm6l2_icon.png",dm6l2_icon.png
%CSC% /nologo /target:winexe /optimize+ /out:"%~dp0StalcraftAuctionHelper.exe" /r:%WPF%\PresentationFramework.dll /r:%WPF%\PresentationCore.dll /r:%WPF%\WindowsBase.dll /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Net.Http.dll /r:System.Web.Extensions.dll /r:%FX%\System.Runtime.dll /r:%FX%\System.Runtime.WindowsRuntime.dll /r:%FX%\System.Runtime.InteropServices.WindowsRuntime.dll /r:%WM%\Windows.Foundation.winmd /r:%WM%\Windows.Globalization.winmd /r:%WM%\Windows.Graphics.winmd /r:%WM%\Windows.Media.winmd /r:%WM%\Windows.Storage.winmd %RES_ARG% "%~dp0*.cs"
if errorlevel 1 (
    echo Build FAILED!
    pause
    exit /b 1
)
echo Build OK: StalcraftAuctionHelper.exe
