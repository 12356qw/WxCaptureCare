@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo 64-bit .NET Framework C# compiler not found.
    exit /b 1
)
if not exist bin mkdir bin
"%CSC%" /nologo /langversion:5 /codepage:65001 /optimize+ /target:winexe /platform:x64 /out:bin\WxCaptureCare.exe /r:System.Drawing.dll /r:System.Windows.Forms.dll src\Store.cs src\Weixin.cs src\App.cs
if errorlevel 1 exit /b 1
echo Built bin\WxCaptureCare.exe
