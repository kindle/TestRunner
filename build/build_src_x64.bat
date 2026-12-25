@echo off
setlocal

set "MSBUILD="
for /f "delims=" %%I in ('where MSBuild.exe 2^>nul') do if not defined MSBUILD set "MSBUILD=%%I"

if defined MSBUILD goto build
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if exist "%VSWHERE%" (
    for /f "usebackq delims=" %%I in (`"%VSWHERE%" -latest -products * -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe`) do if not defined MSBUILD set "MSBUILD=%%I"
)

if not defined MSBUILD (
    echo Error: MSBuild not found. Install Visual Studio Build Tools or run from a Visual Studio Developer Command Prompt.
    exit /b 1
)

:build
"%MSBUILD%" "%~dp0..\src\TestRunner.sln" /m /t:Build /p:Configuration=Release /p:Platform="Any CPU" /p:PlatformTarget=x64 /p:AssemblyName=TestRunner_x64 /p:IntermediateOutputPath=obj\x64\Release\
exit /b %errorlevel%
