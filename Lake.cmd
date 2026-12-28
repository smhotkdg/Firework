@echo off
setlocal
chcp 65001 >nul
set "game=%~dp0FireworksGame\Builds\Win64\FIREWORKS.exe"
if not exist "%game%" goto build
findstr /C:"-fwlake" "%~dp0FireworksGame\Builds\Win64\FIREWORKS.playtest" >nul 2>&1
if errorlevel 1 goto build
start "" "%game%" -fwplaytest -fwlake
exit /b
:build
echo Unity에서 FIREWORKS - Build Windows로 최신 빌드를 만들어 주세요.
pause
exit /b 1
