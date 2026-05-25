# DevAssist Frontend

React + TypeScript + Tailwind SPA that consumes the DevAssist ASP.NET Core API.

## Stack

- Vite 7
- React 18
- TypeScript 5
- React Router v6
- TanStack Query v5
- Tailwind CSS v3
- Playwright (e2e only)

## Run locally

### Quickest path — one-click launcher

From the **repo root**, double-click `start.cmd` (or run it from any shell).
It starts backend + frontend in separate windows, waits for both to be
reachable, then opens the browser at <http://localhost:5173/>.

### Manual path (if you prefer two terminals)

The frontend expects the backend on `http://localhost:5288`.

#### Terminal 1 — backend (stub mode, no Gemini key required)

From the **repo root**, run:

```
.\start-backend.cmd
```

(Works from PowerShell, cmd, or by double-clicking the file in Explorer. The
script sets `DEVASSIST_TEST_MODE=true` and starts the API on port 5288.)

To use the REAL Gemini API instead of the stub, set the key once and run
`dotnet` manually:

```powershell
dotnet user-secrets set "Gemini:ApiKey" "<your-key>" --project ../src/DevAssist.Api
dotnet run --project ../src/DevAssist.Api --launch-profile http
```

#### Terminal 2 — frontend

```powershell
npm install
npm run dev
```

Open <http://localhost:5173>.

## Scripts

| Script | What it does |
|---|---|
| `npm run dev` | Vite dev server with HMR |
| `npm run build` | Production build to `dist/` |
| `npm run preview` | Preview the production build |
| `npx playwright test` | Run the happy-path e2e (requires backend running in stub mode) |

## Layout

```
src/
  api/          fetch wrapper, query keys, TanStack Query hooks
  components/   shared visual primitives + feature components
  icons/        inline SVG icons (Sparkle, Spinner, Check, ChevronLeft)
  pages/        TaskListPage, TaskDetailPage
  types/        TypeScript mirrors of backend DTOs
e2e/            Playwright happy-path test
```

## Design references

- `../docs/superpowers/specs/2026-05-25-devassist-frontend-design-v1.md` — visual design (colors, components, layouts)
- `../docs/superpowers/specs/2026-05-25-devassist-frontend-architecture-v1.md` — architecture (project structure, data flow, state machines)
- `../docs/superpowers/plans/2026-05-25-devassist-frontend.md` — step-by-step implementation plan this code was built from
