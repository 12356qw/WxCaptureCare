@echo off
setlocal
cd /d "%~dp0" || exit /b 1
call Build.cmd
if errorlevel 1 exit /b 1
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /langversion:5 /codepage:65001 /target:exe /platform:x64 /out:bin\PairTests.exe src\Store.cs src\Weixin.cs tests\PairTests.cs
if errorlevel 1 exit /b 1
".\bin\PairTests.exe"
exit /b %errorlevel%
