@echo off
REM One-click launcher for DevAssist.
REM Opens backend + frontend in separate console windows, waits for both
REM to be reachable on their ports, then opens the default browser.
REM
REM Usage: from repo root, in any shell, run:
REM   start.cmd
REM (or just double-click the file in Windows Explorer)
REM
REM To stop: close the Backend and Frontend windows (or Ctrl+C in each).

setlocal

set "REPO_ROOT=%~dp0"
if "%REPO_ROOT:~-1%"=="\" set "REPO_ROOT=%REPO_ROOT:~0,-1%"

echo.
echo === DevAssist launcher ===
echo Starting backend (stub mode), frontend, and browser...
echo.

REM Backend in its own window
start "DevAssist Backend" cmd /k "cd /d ""%REPO_ROOT%"" && set DEVASSIST_TEST_MODE=true && dotnet run --project src/DevAssist.Api --launch-profile http"

REM Frontend in its own window. Installs deps automatically on first run.
start "DevAssist Frontend" cmd /k "cd /d ""%REPO_ROOT%\frontend"" && if not exist node_modules npm install && npm run dev"

REM ---- Wait for backend ----
echo Waiting for backend on http://localhost:5288 ...
set /a tries=0
:waitback
set /a tries+=1
if %tries% gtr 60 (
  echo.
  echo ERROR: backend did not start within 60 seconds. Check the "DevAssist Backend" window for errors.
  pause
  exit /b 1
)
timeout /t 1 /nobreak >nul
curl -sf -o nul http://localhost:5288/swagger/v1/swagger.json >nul 2>&1
if errorlevel 1 goto waitback
echo   backend ready.

REM ---- Wait for frontend ----
echo Waiting for frontend on http://localhost:5173 (first run installs deps -- may take ~60s)...
set /a tries=0
:waitfront
set /a tries+=1
if %tries% gtr 180 (
  echo.
  echo ERROR: frontend did not start within 180 seconds. Check the "DevAssist Frontend" window.
  pause
  exit /b 1
)
timeout /t 1 /nobreak >nul
curl -sf -o nul http://localhost:5173/ >nul 2>&1
if errorlevel 1 goto waitfront
echo   frontend ready.

REM ---- Open browser ----
echo.
echo Opening default browser at http://localhost:5173/ ...
start http://localhost:5173/

echo.
echo === DevAssist is up ===
echo Backend  window: shows API logs (Ctrl+C in it to stop)
echo Frontend window: shows Vite HMR logs (Ctrl+C in it to stop)
echo This launcher window can be closed now.
echo.
pause
