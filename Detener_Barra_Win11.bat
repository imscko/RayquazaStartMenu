@echo off
chcp 65001 >nul
title Detener y Restaurar Barra Original de Windows 10

echo ========================================================
echo   Restaurando Barra de Tareas Original de Windows 10...
echo ========================================================
echo.

"%~dp02-Barra_Tareas_Win11\TaskbarX\TaskbarX.exe" -stop >nul 2>&1
taskkill /F /IM RayquazaStartMenu.exe >nul 2>&1
taskkill /F /IM WinKeyToFlow.exe >nul 2>&1
taskkill /F /IM yasb.exe >nul 2>&1
taskkill /F /IM Flow.Launcher.exe >nul 2>&1
taskkill /F /IM TaskbarX.exe >nul 2>&1

echo Restaurando icono de busqueda, quitando autoinicio y refrescando explorer.exe...
powershell -NoProfile -Command "Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'PersonalizacionBarraWin11' -ErrorAction SilentlyContinue; Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Search' -Name 'SearchboxTaskbarMode' -Value 1 -Type DWord; Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' -Name 'ShowTaskViewButton' -Value 1 -Type DWord"
taskkill /F /IM explorer.exe >nul 2>&1
timeout /t 1 /nobreak >nul
start explorer.exe

echo.
echo ========================================================
echo   Windows 10 restaurado al 100%% a la normalidad!
echo ========================================================
pause
