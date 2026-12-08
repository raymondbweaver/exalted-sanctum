@echo off
set slot=
set slotargs=
if not "%~3"=="" (
    set "slot=-%~3"
    set "slotargs=--slot %~3"
)
title %1 %3
cd /d "%~dp0"
:loop
if /i "%2"=="log" (
    if not exist logs mkdir logs
    if exist "logs\%~n1%slot%.out" move /y "logs\%~n1%slot%.out" "logs\%~n1%slot%.prev.out" >nul
    ".\%1" %slotargs% > "logs\%~n1%slot%.out" 2>&1
) else (
    ".\%1" %slotargs%
)
set code=%errorlevel%
if exist "%~n1%slot%.stop" (
    del "%~n1%slot%.stop"
    echo %1 %3 exited with code %code% after stop.ps1 -Drain; not restarted
    exit
)
echo %1 %3 exited with code %code%, restarting in 3 seconds...
timeout /t 3 >nul
goto loop
rem Last modified by raymond at 11:41 AM EST December 8th, 2026
