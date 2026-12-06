@echo off
setlocal

if not exist "%~dp0publish\ClinicFlow.dll" (
    echo Published ClinicFlow was not found.
    echo First run: dotnet publish ClinicFlow.csproj --configuration Release --output .\publish
    exit /b 1
)

set "ASPNETCORE_ENVIRONMENT=Development"
set "ASPNETCORE_URLS=http://localhost:5055"
pushd "%~dp0publish"
dotnet ClinicFlow.dll
set "APP_EXIT_CODE=%ERRORLEVEL%"
popd
exit /b %APP_EXIT_CODE%
