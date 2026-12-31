@echo off
setlocal
set "API_DIR=%~dp0AutoNex\AutoNex.Api"
for %%I in ("%API_DIR%") do set "API_DIR=%%~fI"

if not exist "%API_DIR%\AutoNex.Api.csproj" (
    echo AutoNex API project was not found at:
    echo "%API_DIR%"
    pause
    exit /b 1
)

where dotnet >nul 2>&1
if errorlevel 1 (
    echo A .NET SDK is required to start AutoNex.
    pause
    exit /b 1
)

curl.exe --silent --fail --output NUL http://127.0.0.1:5137/customer/login.html >nul 2>&1
if not errorlevel 1 goto open_browser

set "ASPNETCORE_ENVIRONMENT=Development"
set "ASPNETCORE_URLS=http://127.0.0.1:5137"
set "DOTNET_ROLL_FORWARD=Major"
start "AutoNex API" /D "%API_DIR%" dotnet run --no-launch-profile --project "%API_DIR%\AutoNex.Api.csproj"

set /a attempts=0
:wait_for_api
curl.exe --silent --fail --output NUL http://127.0.0.1:5137/customer/login.html >nul 2>&1
if not errorlevel 1 goto open_browser
set /a attempts+=1
if %attempts% GEQ 60 goto start_failed
ping -n 2 127.0.0.1 >nul
goto wait_for_api

:open_browser
start "" "http://127.0.0.1:5137/"
exit /b 0

:start_failed
echo AutoNex API did not start. Check the AutoNex API window for errors.
pause
exit /b 1
