@echo off
rem Double-click to start the booth. Windows does not run .ps1 files by itself.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0run_booth.ps1" %*
pause
