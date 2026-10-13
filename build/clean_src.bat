@echo off
setlocal

set "CLEAN_FAILED=0"
set "SRC_DIR=%~dp0..\src"
call :remove_directory "%SRC_DIR%\bin"
if errorlevel 1 set "CLEAN_FAILED=1"
call :remove_directory "%SRC_DIR%\obj"
if errorlevel 1 set "CLEAN_FAILED=1"
call :remove_directory "%SRC_DIR%\src\bin"
if errorlevel 1 set "CLEAN_FAILED=1"
call :remove_directory "%SRC_DIR%\src\obj"
if errorlevel 1 set "CLEAN_FAILED=1"
if "%CLEAN_FAILED%"=="1" exit /b 1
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
