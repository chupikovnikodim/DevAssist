@echo off
REM Starts the DevAssist frontend dev server on http://localhost:5173.
REM Runs npm install on first launch if node_modules is missing.
REM
REM Usage (from repo root, in any shell):
REM   start-frontend.cmd

cd /d "%~dp0frontend"
if not exist node_modules npm install
npm run dev
