@echo off
rem Install the local VS Code extensions in the "vsix" folder.
rem Requires the "code" command (VS Code: Shell Command / added to PATH by the installer).
setlocal
cd /d "%~dp0vsix"
where code >nul 2>nul
if errorlevel 1 (
  echo [ERROR] "code" command not found. Install from VS Code: Extensions view - ... - Install from VSIX...
  pause
  exit /b 1
)
for %%f in (*.vsix) do (
  echo Installing %%f ...
  call code --install-extension "%%f" --force
)
echo.
echo Done. Restart VS Code (or run "Developer: Reload Window").
pause