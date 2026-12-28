@echo off
setlocal

set "ROOT=%~dp0"
set "OUT=%ROOT%out"
set "CONFIG=Release"
set "GAME_EXE=%~1"

rem ------------------------------------------------------------------
rem Resolve the game exe. Priority:
rem   1) first argument:  build.bat "D:\...\A Dance of Fire and Ice.exe"
rem   2) auto-detect common Steam install locations
rem   3) none -> rely on lib\Managed (offline build)
rem ------------------------------------------------------------------
if not "%GAME_EXE%"=="" goto :havegame

if exist "D:\Steam\steamapps\common\A Dance of Fire and Ice\A Dance of Fire and Ice.exe" set "GAME_EXE=D:\Steam\steamapps\common\A Dance of Fire and Ice\A Dance of Fire and Ice.exe"
if not "%GAME_EXE%"=="" goto :havegame
if exist "C:\Program Files (x86)\Steam\steamapps\common\A Dance of Fire and Ice\A Dance of Fire and Ice.exe" set "GAME_EXE=C:\Program Files (x86)\Steam\steamapps\common\A Dance of Fire and Ice\A Dance of Fire and Ice.exe"
if not "%GAME_EXE%"=="" goto :havegame
if exist "C:\Program Files\Steam\steamapps\common\A Dance of Fire and Ice\A Dance of Fire and Ice.exe" set "GAME_EXE=C:\Program Files\Steam\steamapps\common\A Dance of Fire and Ice\A Dance of Fire and Ice.exe"

:havegame

echo ==============================================
echo   Build DeathCalibrationMod
echo ==============================================

where dotnet >nul 2>nul
if errorlevel 1 goto :no_dotnet

if "%GAME_EXE%"=="" goto :build_offline
echo Game exe: %GAME_EXE%
dotnet build "%ROOT%DeathCalibrationMod.csproj" -c %CONFIG% -p:GameExePath="%GAME_EXE%"
if errorlevel 1 goto :build_failed
goto :check_output

:build_offline
echo Game exe: (not specified; using lib\Managed if present)
dotnet build "%ROOT%DeathCalibrationMod.csproj" -c %CONFIG%
if errorlevel 1 goto :build_failed

:check_output
set "DLL=%ROOT%bin\%CONFIG%\netstandard2.1\DeathCalibrationMod.dll"
if exist "%DLL%" goto :collect
echo [ERROR] Output DLL not found: %DLL%
pause
exit /b 1

:collect
if not exist "%OUT%" mkdir "%OUT%"

copy /Y "%DLL%" "%OUT%\DeathCalibrationMod.dll" >nul
copy /Y "%ROOT%Info.json" "%OUT%\Info.json" >nul

echo.
echo ==============================================
echo   Done. UMM package folder: %OUT%
echo   Zip the CONTENTS of this folder (Info.json + dll)
echo   and install it with UnityModManager.
echo ==============================================

pause
exit /b 0

:no_dotnet
echo [ERROR] dotnet was not found. Install .NET SDK 6.0 or later first.
pause
exit /b 1

:build_failed
echo.
echo [ERROR] Build failed.
echo Fix references by either:
echo   1) build.bat "D:\...\A Dance of Fire and Ice.exe"
echo   2) copying the game DLLs into lib\Managed  (see lib\Managed\README.txt)
pause
exit /b 1
