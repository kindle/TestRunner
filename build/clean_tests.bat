@echo off
setlocal

set "CLEAN_FAILED=0"
set "SAMPLES_DIR=%~dp0..\samples"
call :clean_project "%SAMPLES_DIR%\ccc.test"
call :clean_project "%SAMPLES_DIR%\syc.test"
call :clean_project "%SAMPLES_DIR%\vah2w.test"
call :clean_project "%SAMPLES_DIR%\sslcom.helper"
if "%CLEAN_FAILED%"=="1" exit /b 1
exit /b 0

:clean_project
call :remove_directory "%~1\bin"
if errorlevel 1 set "CLEAN_FAILED=1"
call :remove_directory "%~1\obj"
if errorlevel 1 set "CLEAN_FAILED=1"
exit /b 0

:remove_directory
if not exist "%~1" exit /b 0
echo Removing "%~1"...
rd /s /q "%~1"
if exist "%~1" (
    echo Error: Could not remove "%~1".
    exit /b 1
)
exit /b 0
