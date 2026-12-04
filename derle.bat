@echo off
REM Goz Konforu - Windows'un icindeki C# derleyicisiyle 64 bit derler. Ek kurulum gerekmez.
setlocal
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo HATA: csc.exe bulunamadi. .NET Framework 4 gerekiyor.
  pause
  exit /b 1
)
taskkill /im GozKonforu.exe /f >nul 2>&1
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /win32icon:"%~dp0simge.ico" /out:"%~dp0GozKonforu.exe" /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "%~dp0GozKonforu.cs"
if errorlevel 1 (
  echo.
  echo Derleme basarisiz.
  pause
  exit /b 1
)
echo.
echo Tamam: GozKonforu.exe olusturuldu. Simdi baslatiliyor...
start "" "%~dp0GozKonforu.exe"
timeout /t 3 >nul
