@echo off
setlocal
set "game=%~dp0FireworksGame\Builds\Win64\FIREWORKS.exe"
if not exist "%game%" (
  echo Build the game in Unity with FIREWORKS - Build Windows first.
  pause
  exit /b 1
)
if not exist "%~dp0FireworksGame\Builds\Win64\FIREWORKS.playtest" (
  echo This build does not support isolated saves. Rebuild it with FIREWORKS - Build Windows.
  pause
  exit /b 1
)
start "" "%game%" -fwplaytest
