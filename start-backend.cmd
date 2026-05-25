@echo off
REM Starts the DevAssist backend in stub mode (no real Gemini API key required).
REM Sets DEVASSIST_TEST_MODE for this terminal session only, then runs the API
REM on http://localhost:5288 (matches the frontend's expected base URL).
REM
REM Usage (from repo root, in any shell):
REM   start-backend.cmd
REM
REM Or double-click the file in Windows Explorer.
REM
REM To use the REAL Gemini API instead of the stub, first set the key once via:
REM   dotnet user-secrets set "Gemini:ApiKey" "<your-key>" --project src/DevAssist.Api
REM ...then run dotnet manually (without DEVASSIST_TEST_MODE).

set DEVASSIST_TEST_MODE=true
dotnet run --project src/DevAssist.Api --launch-profile http
