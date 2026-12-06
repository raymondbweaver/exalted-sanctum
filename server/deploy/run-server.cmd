@echo off
title %1
cd /d "%~dp0"
:loop
if /i "%2"=="log" (
    if not exist logs mkdir logs
    if exist "logs\%~n1.out" move /y "logs\%~n1.out" "logs\%~n1.prev.out" >nul
    ".\%1" > "logs\%~n1.out" 2>&1
) else (
    ".\%1"
)
echo %1 exited, restarting in 3 seconds...
timeout /t 3 >nul
goto loop
rem Last modified by raymond at 12:52 AM EST December 6th, 2026
