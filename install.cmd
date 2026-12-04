@echo off
rem Short form of scripts\install.ps1:  install <folder> [data-folder]
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\install.ps1" %*
