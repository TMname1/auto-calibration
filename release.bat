@echo off
setlocal EnableExtensions

rem ------------------------------------------------------------------
rem  Publish a GitHub release for DeathCalibrationMod.
rem
rem  Usage:
rem    release.bat            (prompts for the version number)
rem    release.bat 0.1.0      (version as first argument)
rem
rem  Steps:
rem    1) update "Version" in Info.json
rem    2) build via build.bat  -> out\ (DeathCalibrationMod.dll + Info.json)
rem    3) zip the CONTENTS of out\  -> dist\DeathCalibrationMod-v<version>.zip
rem    4) gh release create v<version> with that zip attached
rem ------------------------------------------------------------------

set "ROOT=%~dp0"
set "OUT=%ROOT%out"
set "DIST=%ROOT%dist"
set "REPO=TMname1/auto-calibration"

echo ==============================================
echo   Release DeathCalibrationMod
echo ==============================================
echo.

set "VERSION=%~1"
if "%VERSION%"=="" set /p "VERSION=Version number (e.g. 0.1.0): "
if "%VERSION%"=="" goto :no_version
if /i "%VERSION:~0,1%"=="v" set "VERSION=%VERSION:~1%"
if "%VERSION%"=="" goto :no_version
set "TAG=v%VERSION%"

where gh >nul 2>nul
if errorlevel 1 goto :no_gh

rem --- 1) update Info.json version -----------------------------------
echo [1/4] Updating Info.json to version %VERSION% ...
powershell -NoProfile -ExecutionPolicy Bypass -Command "$p = Join-Path '%ROOT%' 'Info.json'; $j = Get-Content -Raw -Encoding UTF8 $p | ConvertFrom-Json; $j.Version = '%VERSION%'; $json = $j | ConvertTo-Json -Depth 5; [System.IO.File]::WriteAllText($p, $json, (New-Object System.Text.UTF8Encoding($false)))"
if errorlevel 1 goto :err_json

rem --- 2) build --------------------------------------------------------
echo.
echo [2/4] Building ...
call "%ROOT%build.bat" <nul
if errorlevel 1 goto :err_build

rem --- 3) zip contents of out\ -----------------------------------------
echo.
echo [3/4] Packaging out\ contents ...
if not exist "%DIST%" mkdir "%DIST%"
set "ZIP=%DIST%\DeathCalibrationMod-%TAG%.zip"
if exist "%ZIP%" del /f /q "%ZIP%"
powershell -NoProfile -ExecutionPolicy Bypass -Command "Compress-Archive -Path '%OUT%\*' -DestinationPath '%ZIP%' -Force"
if errorlevel 1 goto :err_zip
if not exist "%ZIP%" goto :err_zip

rem --- 4) create GitHub release ----------------------------------------
echo.
echo [4/4] Creating GitHub release %TAG% ...
gh release view "%TAG%" -R %REPO% >nul 2>nul
if not errorlevel 1 goto :tag_exists

gh release create "%TAG%" "%ZIP%" -R %REPO% --title "DeathCalibrationMod %TAG%" --notes "DeathCalibrationMod %TAG%"
if errorlevel 1 goto :err_gh

echo.
echo ==============================================
echo   Released %TAG%
echo   Zip: %ZIP%
echo   https://github.com/%REPO%/releases/tag/%TAG%
echo ==============================================
pause
exit /b 0

:tag_exists
echo [ERROR] Release %TAG% already exists on GitHub.
echo Delete it first:  gh release delete %TAG% -R %REPO% --yes
pause
exit /b 1

:no_version
echo [ERROR] Version number is required.
pause
exit /b 1

:no_gh
echo [ERROR] gh CLI was not found. Install it from https://cli.github.com/ and run "gh auth login".
pause
exit /b 1

:err_json
echo [ERROR] Failed to update Info.json.
pause
exit /b 1

:err_build
echo [ERROR] Build failed; release aborted.
pause
exit /b 1

:err_zip
echo [ERROR] Failed to create zip: %ZIP%
pause
exit /b 1

:err_gh
echo [ERROR] Failed to create GitHub release.
pause
exit /b 1
