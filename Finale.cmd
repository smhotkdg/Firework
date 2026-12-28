@echo off
setlocal
chcp 65001 >nul
set "game=%~dp0FireworksGame\Builds\Win64\FIREWORKS.exe"
if not exist "%game%" goto build
findstr /C:"-fwfinale" "%~dp0FireworksGame\Builds\Win64\FIREWORKS.playtest" >nul 2>&1
if errorlevel 1 goto build
echo.
echo    강변 피날레  /  체험 전용
echo    일반 저장 파일은 그대로 유지됩니다.
echo.
echo    1   별의 궤도
echo    2   비단 폭포
echo    3   황금 화원
echo    Q   종료
echo.
choice /C 123Q /N /M "공연 선택 [1, 2, 3, Q] "
if errorlevel 4 exit /b
if errorlevel 3 set "style=Gold"
if %errorlevel%==2 set "style=Rain"
if %errorlevel%==1 set "style=Orbit"
if not defined style exit /b
start "" "%game%" -fwplaytest -fwfinale %style%
exit /b
:build
echo Unity에서 FIREWORKS - Build Windows로 최신 빌드를 만들어 주세요.
pause
exit /b 1
