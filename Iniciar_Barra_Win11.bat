@echo off
chcp 65001 >nul
title Iniciar Escritorio Win11 + Menu Inicio Nativo + Capsula Flotante

echo ========================================================
echo   Activando Barra Transparente + Menu Win11 + Capsula
echo ========================================================
echo.

echo [1/3] Limpiando esquina izquierda (ocultando Lupa y Vista de tareas)...
powershell -NoProfile -Command "Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Search' -Name 'SearchboxTaskbarMode' -Value 0 -Type DWord; Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' -Name 'ShowTaskViewButton' -Value 0 -Type DWord"

echo [2/3] Iniciando TaskbarX (Barra 100%% Transparente + Iconos centrados)...
start "" "%~dp02-Barra_Tareas_Win11\TaskbarX\TaskbarX.exe" -tbs=1 -hps=1 -hss=1 -as=cubiceaseinout -asp=300 -lr=250 -dtbsowm=0

echo [3/3] Iniciando Menu Inicio Nativo + Capsula de Musica Arrastrable...
start "" "%~dp03-Menu_Win11_Nativo\RayquazaStartMenu.exe"

echo.
echo ========================================================
echo   TODO LISTO Y ACTIVO (sin depender de YASB)!
echo   - Presiona la tecla WINDOWS para abrir tu Menu Inicio.
echo   - Cuando suene musica, arrastra la capsula donde quieras!
echo ========================================================
timeout /t 3 >nul
