@echo off
setlocal
title Workstation Pro - IT Toolbox 5.0.0 - Tani
echo Windows:
ver
echo .NET Framework 4.8: Release 0x80EA8 veya ustu
reg query "HKLM\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" /v Release
if not exist "%~dp0WCP500.exe" (
 echo WCP500.exe bulunamadi. ZIP dosyasinin tamamini ayiklayin.
 pause
 exit /b 2
)
echo Uygulama aciliyor. Pencereyi kapattiginizda kod gosterilir.
start "" /wait "%~dp0WCP500.exe"
echo Cikis kodu: %errorlevel%
if exist "%TEMP%\WCP500.log" type "%TEMP%\WCP500.log"
pause
