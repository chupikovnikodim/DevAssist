@echo off
REM One-click launcher for DevAssist.
REM Opens backend + frontend in separate console windows (skipping any service
REM that's already running on its port), waits for both to be reachable, then
REM opens the default browser.
REM
REM Usage: from repo root, in any shell, run:
REM   start.cmd
REM (or just double-click the file in Windows Explorer)
REM
REM To stop: close the Backend and Frontend windows (or Ctrl+C in each).
REM
REM Common gotcha: if a previous run left an orphan dotnet process holding
REM port 5288 but unresponsive, this launcher cannot rebuild the backend
REM (dll lock). Kill it via:  Stop-Process -Id <pid> -Force
REM ...where <pid> is shown in the "file is locked by: DevAssist.Api (N)" line.

setlocal

set "REPO_ROOT=%~dp0"
if "%REPO_ROOT:~-1%"=="\" set "REPO_ROOT=%REPO_ROOT:~0,-1%"

echo.
echo === DevAssist launcher ===
echo.

REM ---- Backend: skip launch if already responding ----
curl -sf -o nul http://localhost:5288/swagger/v1/swagger.json >nul 2>&1
if errorlevel 1 (
  echo Backend not detected -- starting in stub mode...
  start "DevAssist Backend" cmd /k "cd /d ""%REPO_ROOT%"" && set DEVASSIST_TEST_MODE=true && dotnet run --project src/DevAssist.Api --launch-profile http"
) else (
  echo Backend already running on http://localhost:5288 -- adopting it.
)

REM ---- Frontend: skip launch if already responding ----
curl -sf -o nul http://localhost:5173/ >nul 2>&1
if errorlevel 1 (
  echo Frontend not detected -- starting Vite (will npm install if needed)...
  start "DevAssist Frontend" cmd /k "cd /d ""%REPO_ROOT%\frontend"" && if not exist node_modules npm install && npm run dev"
) else (
  echo Frontend already running on http://localhost:5173 -- adopting it.
)

echo.

REM ---- Wait for backend ----
echo Waiting for backend on http://localhost:5288 ...
set /a tries=0
:waitback
set /a tries+=1
if %tries% gtr 60 (
  echo.
  echo ERROR: backend did not become reachable within 60 seconds.
  echo   Check the "DevAssist Backend" window for errors.
  echo   If the log mentions "file is locked by: DevAssist.Api (N)",
  echo   an orphan process is still alive. Kill it:
  echo     Stop-Process -Id N -Force
  echo   ...then re-run start.cmd.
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
  echo ERROR: frontend did not become reachable within 180 seconds.
  echo   Check the "DevAssist Frontend" window for errors.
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
echo Backend  window: API logs (Ctrl+C in it to stop)
echo Frontend window: Vite HMR logs (Ctrl+C in it to stop)
echo This launcher window can be closed now.
echo.
pause
