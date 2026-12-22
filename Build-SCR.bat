@echo off
setlocal
rem Creates SaatClock.scr from the Release build. (A Release build in Visual Studio already does this
rem automatically; this script is for creating it again by hand.)
set "SOURCE=%~dp0bin\Release\SaatClock.exe"
set "TARGET=%~dp0bin\Release\SaatClock.scr"
if not exist "%SOURCE%" (
  echo Release EXE was not found. Build the project in Release mode first.
  pause
  exit /b 1
)
copy /Y "%SOURCE%" "%TARGET%" >nul
if errorlevel 1 (
  echo Could not create the SCR file.
  pause
  exit /b 1
)
echo Created: %TARGET%
echo.
echo To install: right-click SaatClock.scr and choose "Install",
echo then pick SaatClock in the Screen Saver Settings window.
echo Keep the file in a permanent folder.
pause
endlocal
