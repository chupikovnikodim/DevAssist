# DevAssist Frontend Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use `superpowers:subagent-driven-development` (recommended) or `superpowers:executing-plans` to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a React + TypeScript + Tailwind frontend for DevAssist that consumes the existing ASP.NET Core API, lets the user create development tasks, decompose them with AI, and toggle subtasks — all exercised by a single Playwright e2e against the backend's test-mode stub.

**Architecture:** Vite-bundled React 18 SPA in a new sibling folder `frontend/`. Server state via TanStack Query. Routing via React Router. Styles via Tailwind (light theme only, single accent). No Redux/Zustand/Context for app state. No icon or component library. The frontend and backend communicate via the 7 REST endpoints already shipped on `main`.

**Tech Stack:** Vite 7, React 18, TypeScript 5, React Router v6, TanStack Query v5, Tailwind CSS v3, Playwright (e2e only). `fetch` (no axios). Hand-written TS types mirror backend DTOs.

**Reference specs:**
- `docs/superpowers/specs/2026-05-25-devassist-frontend-design-v1.md`
- `docs/superpowers/specs/2026-05-25-devassist-frontend-architecture-v1.md`

**Operating environment:** Windows 11 + PowerShell. Working directory is the repo root `C:\Users\Admin\OneDrive\Desktop\Програмування\DevAssist`. All `npm`/`git` commands are run from there unless otherwise noted.

**Commit message rule:** Do NOT add `Co-Authored-By:` trailers to commits in this project (the auto-mode classifier blocks them post-Claude→Gemini migration). Use HEREDOC for multi-line messages.

---

## File Structure (created during this plan)

```
DevAssist/
├── src/                                       (existing backend)
│   └── DevAssist.Api/Program.cs               ← MODIFY (Phase 0)
└── frontend/                                  ← NEW root
    ├── e2e/
    │   └── happy-path.spec.ts                 ← Playwright test
    ├── public/
    │   └── vite.svg                           ← from scaffolding (keep or delete)
    ├── src/
    │   ├── api/
    │   │   ├── client.ts                      ← fetch wrapper + ApiError
    │   │   ├── keys.ts                        ← TanStack Query key factory
    │   │   └── queries.ts                     ← all query/mutation hooks
    │   ├── components/
    │   │   ├── Badge.tsx                      ← status pill (4 variants)
    │   │   ├── Button.tsx                     ← primary + ghost variants
    │   │   ├── CreateTaskForm.tsx
    │   │   ├── DecomposeButton.tsx
    │   │   ├── EmptyStateCard.tsx
    │   │   ├── ErrorBanner.tsx
    │   │   ├── Header.tsx                     ← sticky app header
    │   │   ├── SubtaskItem.tsx
    │   │   └── TaskCard.tsx
    │   ├── icons/
    │   │   └── index.tsx                      ← Sparkle, Spinner, Check, ChevronLeft
    │   ├── pages/
    │   │   ├── TaskDetailPage.tsx
    │   │   └── TaskListPage.tsx
    │   ├── types/
    │   │   └── api.ts                         ← TS mirrors of backend DTOs
    │   ├── App.tsx                            ← routes
    │   ├── index.css                          ← Tailwind directives
    │   └── main.tsx                           ← QueryClientProvider + Router
    ├── .env.development                       ← VITE_API_BASE_URL
    ├── .gitignore                             ← from scaffolding (verify node_modules)
    ├── eslint.config.js                       ← from scaffolding
    ├── index.html
    ├── package.json
    ├── playwright.config.ts
    ├── postcss.config.js
    ├── README.md
    ├── tailwind.config.ts
    ├── tsconfig.json
    ├── tsconfig.node.json
    └── vite.config.ts
```

---

## Phase 0 — Backend prerequisite: enum string serialization (target: 15 min)

**Why this exists:** the API currently serializes `TaskStatus`/`SubtaskStatus` as integers (`0`, `1`, …). Frontend types in spec § 3 expect string unions (`'Draft' | 'Decomposed' | …`). Fixing the wire format server-side keeps the TS side simple and avoids ordinal-to-name drift bugs.

### Task 0.1: Add `JsonStringEnumConverter` globally

**Files:**
- Modify: `src/DevAssist.Api/Program.cs`

- [ ] **Step 1: Edit `Program.cs`**

Find the line:
```csharp
builder.Services.AddControllers();
```

Replace with:
```csharp
builder.Services
    .AddControllers()
    .AddJsonOptions(opts =>
        opts.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter()));
```

- [ ] **Step 2: Build the API**

```powershell
dotnet build src/DevAssist.Api
```

Expected: `Build succeeded. 0 Warning(s). 0 Error(s).`

### Task 0.2: Smoke-test the new wire format

**Files:** none

- [ ] **Step 1: Start the API in stub mode (background)**

```powershell
$env:DEVASSIST_TEST_MODE = "true"
dotnet run --project src/DevAssist.Api --launch-profile http
```

(Run in a separate terminal, or use a background process.)

Expected: `Now listening on: http://localhost:5288`.

- [ ] **Step 2: Create + decompose a task and inspect status field**

```powershell
$base = "http://localhost:5288"
$body = @{ title = "Smoke test enum format" } | ConvertTo-Json
$created = Invoke-RestMethod -Uri "$base/api/tasks" -Method Post -Body $body -ContentType "application/json"
"Created status raw type: $($created.status.GetType().Name) — value: $($created.status)"
$decomposed = Invoke-RestMethod -Uri "$base/api/tasks/$($created.id)/decompose" -Method Post
"Decomposed status raw type: $($decomposed.status.GetType().Name) — value: $($decomposed.status)"
"First subtask status: $($decomposed.subtasks[0].status)"
```

Expected:
```
Created status raw type: String — value: Draft
Decomposed status raw type: String — value: Decomposed
First subtask status: Pending
```

If you see `Int32` and `0`/`1` instead, the converter didn't register — re-check Task 0.1.

- [ ] **Step 3: Stop the API**

Use Ctrl+C in the terminal where it's running (or stop the background task).

### Task 0.3: Run the existing backend tests

**Files:** none

- [ ] **Step 1: Verify nothing regressed**

```powershell
dotnet test --nologo
```

Expected: `Passed: 12, Failed: 0`.

### Task 0.4: Commit

- [ ] **Step 1: Commit**

```powershell
git add src/DevAssist.Api/Program.cs
git commit -m "feat(api): serialize enums as strings via JsonStringEnumConverter"
```

Expected: commit succeeds, working tree clean.

---

## Phase 1 — Scaffold the frontend project (target: 30 min)

**Why this layout:** Vite gives the fastest dev server with first-class TS support. Tailwind v3 is the broadly understood version with mature docs. React Router v6 and TanStack Query v5 are stable defaults.

### Task 1.1: Scaffold Vite + React + TS project

**Files:**
- Create: `frontend/` (whole tree from scaffolding)

- [ ] **Step 1: Run the Vite scaffolder from repo root**

```powershell
npm create vite@latest frontend -- --template react-ts
```

When prompted ("Need to install the following packages: create-vite@..."), accept (`y`).

Expected: `frontend/` folder created with `package.json`, `src/`, `vite.config.ts`, etc.

- [ ] **Step 2: Install scaffolded dependencies**

```powershell
cd frontend
npm install
cd ..
```

Expected: `frontend/node_modules/` populated, no error output.

- [ ] **Step 3: Verify scaffolding builds**

```powershell
cd frontend
npm run build
cd ..
```

Expected: `vite v7.x.x building for production…` followed by `built in <ms>`. A `frontend/dist/` folder is created. No errors.

- [ ] **Step 4: Delete `dist/` and confirm `.gitignore` excludes it**

```powershell
Remove-Item -Recurse -Force frontend/dist
Get-Content frontend/.gitignore | Select-String -Pattern "dist"
```

Expected: line `dist` (or `dist/`) appears in `.gitignore`. If not, append it.

### Task 1.2: Install runtime dependencies (Router, TanStack Query)

**Files:**
- Modify: `frontend/package.json` (via npm)

- [ ] **Step 1: Install Router + Query**

```powershell
cd frontend
npm install react-router-dom@^6 @tanstack/react-query@^5
cd ..
```

Expected: no errors. `package.json` lists `react-router-dom` and `@tanstack/react-query` under `dependencies`.

### Task 1.3: Install + configure Tailwind v3

**Files:**
- Create: `frontend/tailwind.config.ts`
- Create: `frontend/postcss.config.js`
- Modify: `frontend/src/index.css`

- [ ] **Step 1: Install Tailwind v3 + PostCSS + autoprefixer as dev deps**

```powershell
cd frontend
npm install -D tailwindcss@^3 postcss autoprefixer
cd ..
```

- [ ] **Step 2: Generate config files**

```powershell
cd frontend
npx tailwindcss init -p --ts
cd ..
```

Expected: `frontend/tailwind.config.ts` and `frontend/postcss.config.js` created.

**Note:** if `--ts` is not supported by your version, drop the flag and rename the generated `tailwind.config.js` to `.ts`.

- [ ] **Step 3: Configure content paths in `tailwind.config.ts`**

Replace the file contents:

```ts
import type { Config } from 'tailwindcss';

const config: Config = {
  content: ['./index.html', './src/**/*.{ts,tsx}'],
  theme: {
    extend: {},
  },
  plugins: [],
};

export default config;
```

- [ ] **Step 4: Replace `frontend/src/index.css` with Tailwind directives**

Overwrite file content with exactly:

```css
@tailwind base;
@tailwind components;
@tailwind utilities;

html, body, #root {
  height: 100%;
}

body {
  background-color: white;
  color: rgb(15 23 42); /* slate-900 */
  -webkit-font-smoothing: antialiased;
}
```

- [ ] **Step 5: Sanity-check Tailwind is wired**

Edit `frontend/src/App.tsx`. Replace its contents temporarily with:

```tsx
export default function App() {
  return (
    <div className="p-10 text-2xl font-semibold text-violet-600">
      Tailwind is working
    </div>
  );
}
```

Delete `frontend/src/App.css` (no longer needed).

Run:

```powershell
cd frontend
npm run dev
```

Open `http://localhost:5173/` in a browser. You should see the text "Tailwind is working" rendered in large violet font. Stop the dev server with Ctrl+C.

If text is plain black, Tailwind is not active — recheck Steps 3–4.

### Task 1.4: Set the API base URL via env file

**Files:**
- Create: `frontend/.env.development`

- [ ] **Step 1: Create the env file**

```
VITE_API_BASE_URL=http://localhost:5288
```

(One line, no quotes. The backend's `http` launch profile listens on this port.)

- [ ] **Step 2: Confirm `.env.development` is committed**

Vite's standard `.gitignore` excludes `.env.local` and `.env.*.local` but NOT `.env.development`. Verify:

```powershell
Get-Content frontend/.gitignore | Select-String -Pattern "env"
```

Expected: only `.env*.local` patterns appear. `.env.development` is intentionally committed (no secrets — only a localhost URL).

### Task 1.5: Commit scaffolding

- [ ] **Step 1: Stage and commit**

```powershell
git add frontend/
git commit -m "$(cat <<'EOF'
chore(frontend): scaffold Vite + React + TS + Tailwind + Router + TanStack Query

Initial project layout. Tailwind v3 wired with content paths covering
index.html and src/**/*.{ts,tsx}. API base URL set via .env.development
to the backend's http launch profile (port 5288).
EOF
)"
```

Expected: commit succeeds. `git status` clean.

---

## Phase 2 — Types, API client, queries (target: 30 min)

**Why before pages:** building the data layer first means later page tasks just call hooks and render — no scrolling between files trying to remember what shape a TaskResponse has.

### Task 2.1: Write TypeScript types mirroring backend DTOs

**Files:**
- Create: `frontend/src/types/api.ts`

- [ ] **Step 1: Create the file**

```ts
export type TaskStatus = 'Draft' | 'Decomposed' | 'InProgress' | 'Completed';
export type SubtaskStatus = 'Pending' | 'Done';

export interface SubtaskResponse {
  id: string;
  title: string;
  order: number;
  status: SubtaskStatus;
}

export interface TaskResponse {
  id: string;
  title: string;
  description: string | null;
  codeContext: string | null;
  status: TaskStatus;
  createdAt: string;
  updatedAt: string;
  decomposedAt: string | null;
  subtasks: SubtaskResponse[];
}

export interface CreateTaskRequest {
  title: string;
  description?: string | null;
  codeContext?: string | null;
}

export interface UpdateSubtaskRequest {
  status: SubtaskStatus;
}

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  traceId?: string;
}
```

- [ ] **Step 2: TypeScript compile check**

```powershell
cd frontend
npx tsc --noEmit
cd ..
```

Expected: no output (success).

### Task 2.2: Write the fetch wrapper + ApiError

**Files:**
- Create: `frontend/src/api/client.ts`

- [ ] **Step 1: Create the file**

```ts
import type { ProblemDetails } from '../types/api';

const BASE = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5288';

export class ApiError extends Error {
  constructor(public readonly status: number, public readonly problem: ProblemDetails) {
    super(problem.title ?? `HTTP ${status}`);
  }
}

export async function api<T>(
  path: string,
  init: RequestInit & { json?: unknown } = {}
): Promise<T> {
  const { json, headers, ...rest } = init;

  const res = await fetch(`${BASE}${path}`, {
    ...rest,
    headers: {
      ...(json !== undefined ? { 'Content-Type': 'application/json' } : {}),
      ...headers,
    },
    body: json !== undefined ? JSON.stringify(json) : init.body,
  });

  if (res.status === 204) return undefined as T;

  const text = await res.text();
  const body = text ? JSON.parse(text) : undefined;

  if (!res.ok) throw new ApiError(res.status, body as ProblemDetails);
  return body as T;
}
```

**Why the `json` option:** lets callers write `api('/path', { method: 'POST', json: req })` instead of plumbing `Content-Type` + `JSON.stringify` manually each time.

- [ ] **Step 2: TypeScript compile check**

```powershell
cd frontend
npx tsc --noEmit
cd ..
```

Expected: no output.

### Task 2.3: Write the query-key factory

**Files:**
- Create: `frontend/src/api/keys.ts`

- [ ] **Step 1: Create the file**

```ts
export const taskKeys = {
  all: ['tasks'] as const,
  lists: () => [...taskKeys.all, 'list'] as const,
  detail: (id: string) => [...taskKeys.all, 'detail', id] as const,
};
```

**Why a factory:** keeps every query-key string in one place. If you ever need `invalidateQueries({ queryKey: taskKeys.all })` to flush everything at once, it just works — no scattered string literals to grep.

### Task 2.4: Write the queries + mutations

**Files:**
- Create: `frontend/src/api/queries.ts`

- [ ] **Step 1: Create the file**

```ts
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from './client';
import { taskKeys } from './keys';
import type {
  TaskResponse,
  CreateTaskRequest,
  UpdateSubtaskRequest,
  SubtaskStatus,
} from '../types/api';

export const useTaskList = () =>
  useQuery({
    queryKey: taskKeys.lists(),
    queryFn: () => api<TaskResponse[]>('/api/tasks'),
  });

export const useTask = (id: string) =>
  useQuery({
    queryKey: taskKeys.detail(id),
    queryFn: () => api<TaskResponse>(`/api/tasks/${id}`),
  });

export const useCreateTask = () => {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (req: CreateTaskRequest) =>
      api<TaskResponse>('/api/tasks', { method: 'POST', json: req }),
    onSuccess: () => qc.invalidateQueries({ queryKey: taskKeys.lists() }),
  });
};

export const useDecomposeTask = (id: string) => {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: () =>
      api<TaskResponse>(`/api/tasks/${id}/decompose`, { method: 'POST' }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: taskKeys.detail(id) });
      qc.invalidateQueries({ queryKey: taskKeys.lists() });
    },
  });
};

export const useToggleSubtask = (taskId: string) => {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (vars: { subtaskId: string; status: SubtaskStatus }) =>
      api<TaskResponse>(
        `/api/tasks/${taskId}/subtasks/${vars.subtaskId}`,
        {
          method: 'PATCH',
          json: { status: vars.status } satisfies UpdateSubtaskRequest,
        }
      ),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: taskKeys.detail(taskId) });
      qc.invalidateQueries({ queryKey: taskKeys.lists() });
    },
  });
};
```

- [ ] **Step 2: TypeScript compile check**

```powershell
cd frontend
npx tsc --noEmit
cd ..
```

Expected: no output.

### Task 2.5: Commit data layer

- [ ] **Step 1: Commit**

```powershell
git add frontend/src/types frontend/src/api
git commit -m "$(cat <<'EOF'
feat(frontend): add types, fetch client, query keys, and TanStack Query hooks

Hand-written TypeScript mirrors of backend DTOs (no codegen). ApiError parses
ProblemDetails so callers get RFC 7807 fields. Query key factory centralises
invalidation targets. Five hooks cover all UI data needs (list, detail, create,
decompose, toggle subtask).
EOF
)"
```

---

## Phase 3 — App composition + routing (target: 20 min)

### Task 3.1: Create stub page components

**Why stubs first:** lets us wire routing without a chicken-and-egg with the data layer.

**Files:**
- Create: `frontend/src/pages/TaskListPage.tsx`
- Create: `frontend/src/pages/TaskDetailPage.tsx`

- [ ] **Step 1: Stub `TaskListPage.tsx`**

```tsx
export default function TaskListPage() {
  return <div className="p-10">TaskListPage stub</div>;
}
```

- [ ] **Step 2: Stub `TaskDetailPage.tsx`**

```tsx
import { useParams } from 'react-router-dom';

export default function TaskDetailPage() {
  const { id } = useParams<{ id: string }>();
  return <div className="p-10">TaskDetailPage stub — id={id}</div>;
}
```

### Task 3.2: Wire `App.tsx` with routes

**Files:**
- Modify: `frontend/src/App.tsx` (full replacement)

- [ ] **Step 1: Replace `App.tsx`**

Overwrite with:

```tsx
import { Routes, Route } from 'react-router-dom';
import TaskListPage from './pages/TaskListPage';
import TaskDetailPage from './pages/TaskDetailPage';

export default function App() {
  return (
    <Routes>
      <Route path="/" element={<TaskListPage />} />
      <Route path="/tasks/:id" element={<TaskDetailPage />} />
    </Routes>
  );
}
```

### Task 3.3: Wire `main.tsx` with QueryClientProvider + BrowserRouter

**Files:**
- Modify: `frontend/src/main.tsx` (full replacement)

- [ ] **Step 1: Replace `main.tsx`**

Overwrite with:

```tsx
import React from 'react';
import ReactDOM from 'react-dom/client';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { BrowserRouter } from 'react-router-dom';
import App from './App';
import './index.css';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: 1,
      refetchOnWindowFocus: false,
      staleTime: 30_000,
    },
  },
});

ReactDOM.createRoot(document.getElementById('root')!).render(
  <React.StrictMode>
    <QueryClientProvider client={queryClient}>
      <BrowserRouter>
        <App />
      </BrowserRouter>
    </QueryClientProvider>
  </React.StrictMode>
);
```

**Why these defaults:**
- `retry: 1` — one retry covers transient blips; more keeps looping the AI 503.
- `refetchOnWindowFocus: false` — single-user local app, no concurrent edits to detect.
- `staleTime: 30_000` — list doesn't refetch on every tab focus, still fresh enough.

### Task 3.4: Verify routes render

**Files:** none

- [ ] **Step 1: Start dev server**

```powershell
cd frontend
npm run dev
cd ..
```

- [ ] **Step 2: Open both routes in a browser**

- `http://localhost:5173/` → should show "TaskListPage stub"
- `http://localhost:5173/tasks/abc-123` → should show "TaskDetailPage stub — id=abc-123"

If you get a blank page or a Router error, re-check Tasks 3.2–3.3.

Stop the dev server with Ctrl+C.

### Task 3.5: Commit routing skeleton

- [ ] **Step 1: Commit**

```powershell
git add frontend/src
git commit -m "$(cat <<'EOF'
feat(frontend): wire routing and QueryClientProvider with stub pages

Two routes: / (list) and /tasks/:id (detail). main.tsx mounts BrowserRouter
inside QueryClientProvider. Defaults: retry=1, no refocus refetch, 30s staleTime.
EOF
)"
```

---

## Phase 4 — Shared visual primitives (target: 45 min)

**Why now:** TaskListPage and TaskDetailPage both consume these. Building them upfront avoids style drift between pages and lets later tasks focus purely on layout.

### Task 4.1: Create icon set

**Why inline SVG:** design spec § 7 forbids icon libraries. Four icons is small enough to hand-write.

**Files:**
- Create: `frontend/src/icons/index.tsx`

- [ ] **Step 1: Create the icons file**

```tsx
import type { SVGProps } from 'react';

export function SparkleIcon(props: SVGProps<SVGSVGElement>) {
  return (
    <svg viewBox="0 0 24 24" fill="currentColor" aria-hidden="true" {...props}>
      <path d="M12 2l1.5 5L18 8.5 13.5 10 12 15l-1.5-5L6 8.5 10.5 7 12 2zm7 11l.9 2.6L22 16l-2.1.4L19 19l-.9-2.6L16 16l2.1-.4L19 13zM5 14l.7 2.1L8 17l-2.3.9L5 20l-.7-2.1L2 17l2.3-.9L5 14z" />
    </svg>
  );
}

export function SpinnerIcon(props: SVGProps<SVGSVGElement>) {
  return (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3"
         strokeLinecap="round" aria-hidden="true" {...props}>
      <path d="M12 2a10 10 0 0 1 10 10" />
    </svg>
  );
}

export function CheckIcon(props: SVGProps<SVGSVGElement>) {
  return (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3"
         strokeLinecap="round" strokeLinejoin="round" aria-hidden="true" {...props}>
      <polyline points="20 6 9 17 4 12" />
    </svg>
  );
}

export function ChevronLeftIcon(props: SVGProps<SVGSVGElement>) {
  return (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2"
         strokeLinecap="round" strokeLinejoin="round" aria-hidden="true" {...props}>
      <polyline points="15 18 9 12 15 6" />
    </svg>
  );
}
```

### Task 4.2: Create Button primitive

**Files:**
- Create: `frontend/src/components/Button.tsx`

- [ ] **Step 1: Create the file**

```tsx
import type { ButtonHTMLAttributes, ReactNode } from 'react';

type Variant = 'primary' | 'ghost';

interface Props extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: Variant;
  children: ReactNode;
}

const base =
  'inline-flex items-center gap-2 px-4 py-2 text-sm font-medium ' +
  'rounded-md shadow-sm transition-colors ' +
  'focus:outline-none focus:ring-2 focus:ring-violet-500 focus:ring-offset-2 ' +
  'disabled:cursor-not-allowed';

const variants: Record<Variant, string> = {
  primary:
    'text-white bg-violet-600 hover:bg-violet-700 active:bg-violet-800 ' +
    'disabled:bg-violet-300',
  ghost:
    'text-slate-700 bg-white hover:bg-slate-50 active:bg-slate-100 ' +
    'border border-slate-300 disabled:text-slate-400',
};

export function Button({ variant = 'primary', className = '', children, ...rest }: Props) {
  return (
    <button className={`${base} ${variants[variant]} ${className}`} {...rest}>
      {children}
    </button>
  );
}
```

### Task 4.3: Create Badge primitive

**Files:**
- Create: `frontend/src/components/Badge.tsx`

- [ ] **Step 1: Create the file**

```tsx
import type { TaskStatus } from '../types/api';

const base = 'inline-flex items-center px-2 py-0.5 text-xs font-medium rounded';

const variants: Record<TaskStatus, string> = {
  Draft: 'text-slate-700 bg-slate-100',
  Decomposed: 'text-violet-700 bg-violet-100',
  InProgress: 'text-amber-700 bg-amber-100',
  Completed: 'text-emerald-700 bg-emerald-100',
};

export function Badge({ status }: { status: TaskStatus }) {
  return <span className={`${base} ${variants[status]}`}>{status}</span>;
}
```

**Why a switch isn't needed:** the union type guarantees `variants[status]` is always defined; TypeScript would error if we missed a case.

### Task 4.4: Create ErrorBanner primitive

**Files:**
- Create: `frontend/src/components/ErrorBanner.tsx`

- [ ] **Step 1: Create the file**

```tsx
interface Props {
  message: string;
  className?: string;
}

export function ErrorBanner({ message, className = '' }: Props) {
  return (
    <div
      role="alert"
      className={`px-3 py-2 text-sm text-rose-700 bg-rose-50 border border-rose-200 rounded ${className}`}
    >
      {message}
    </div>
  );
}
```

### Task 4.5: Create EmptyStateCard primitive

**Files:**
- Create: `frontend/src/components/EmptyStateCard.tsx`

- [ ] **Step 1: Create the file**

```tsx
import type { ReactNode } from 'react';

interface Props {
  primary: ReactNode;
  secondary?: ReactNode;
  action?: ReactNode;
}

export function EmptyStateCard({ primary, secondary, action }: Props) {
  return (
    <div className="p-6 bg-slate-50 border border-slate-200 rounded-lg text-center">
      <p className="text-sm text-slate-700">{primary}</p>
      {secondary && <p className="mt-1 text-xs text-slate-500">{secondary}</p>}
      {action && <div className="mt-4 flex justify-center">{action}</div>}
    </div>
  );
}
```

### Task 4.6: Create Header primitive

**Files:**
- Create: `frontend/src/components/Header.tsx`

- [ ] **Step 1: Create the file**

```tsx
export function Header() {
  return (
    <header className="sticky top-0 z-10 bg-white border-b border-slate-200 px-6 py-3">
      <div className="max-w-3xl mx-auto text-base font-medium text-slate-900">
        DevAssist
      </div>
    </header>
  );
}
```

### Task 4.7: TypeScript check

- [ ] **Step 1: Compile**

```powershell
cd frontend
npx tsc --noEmit
cd ..
```

Expected: no output.

### Task 4.8: Commit primitives

- [ ] **Step 1: Commit**

```powershell
git add frontend/src/icons frontend/src/components
git commit -m "$(cat <<'EOF'
feat(frontend): add visual primitives — Button, Badge, ErrorBanner, EmptyStateCard, Header, icons

Single-source-of-truth style components. Badge maps TaskStatus union to colour
variants via a typed Record so adding a new status is a compile error until
all sites handle it. Icons are inline SVG (no library) per design spec.
EOF
)"
```

---

## Phase 5 — TaskListPage vertical slice (target: 75 min)

### Task 5.1: Build TaskCard component

**Files:**
- Create: `frontend/src/components/TaskCard.tsx`

- [ ] **Step 1: Create the file**

```tsx
import { Link } from 'react-router-dom';
import { Badge } from './Badge';
import type { TaskResponse } from '../types/api';

function relativeTime(iso: string): string {
  const then = new Date(iso).getTime();
  const diffSec = Math.floor((Date.now() - then) / 1000);
  if (diffSec < 60) return 'just now';
  if (diffSec < 3600) return `${Math.floor(diffSec / 60)}m ago`;
  if (diffSec < 86400) return `${Math.floor(diffSec / 3600)}h ago`;
  return `${Math.floor(diffSec / 86400)}d ago`;
}

export function TaskCard({ task }: { task: TaskResponse }) {
  return (
    <Link
      to={`/tasks/${task.id}`}
      className="block p-4 bg-white hover:bg-slate-50 border border-slate-200 rounded-lg transition-colors cursor-pointer"
    >
      <div className="flex items-start justify-between gap-3">
        <h3 className="text-base font-medium text-slate-900 line-clamp-1">
          {task.title}
        </h3>
        <span className="shrink-0">
          <Badge status={task.status} />
        </span>
      </div>
      {task.description && (
        <p className="mt-1 text-sm text-slate-500 line-clamp-1">
          {task.description}
        </p>
      )}
      <div className="mt-2 text-xs text-slate-400">{relativeTime(task.createdAt)}</div>
    </Link>
  );
}
```

**Why `relativeTime` lives here:** it's the only place that needs it. If a second consumer appears later, lift it to `frontend/src/lib/time.ts`.

### Task 5.2: Build CreateTaskForm component

**Files:**
- Create: `frontend/src/components/CreateTaskForm.tsx`

- [ ] **Step 1: Create the file**

```tsx
import { useState, type FormEvent } from 'react';
import { Button } from './Button';
import { ErrorBanner } from './ErrorBanner';
import { useCreateTask } from '../api/queries';
import { ApiError } from '../api/client';

interface Props {
  onClose: () => void;
}

export function CreateTaskForm({ onClose }: Props) {
  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [codeContext, setCodeContext] = useState('');
  const mutation = useCreateTask();

  const onSubmit = (e: FormEvent) => {
    e.preventDefault();
    mutation.mutate(
      {
        title: title.trim(),
        description: description.trim() || null,
        codeContext: codeContext.trim() || null,
      },
      {
        onSuccess: () => {
          setTitle('');
          setDescription('');
          setCodeContext('');
          onClose();
        },
      }
    );
  };

  const errorMessage =
    mutation.error instanceof ApiError ? mutation.error.problem.title : mutation.error?.message;

  return (
    <form
      onSubmit={onSubmit}
      className="p-4 bg-white border border-slate-200 rounded-lg space-y-3"
    >
      {errorMessage && <ErrorBanner message={errorMessage} />}

      <label className="block">
        <span className="text-xs font-medium text-slate-500 uppercase tracking-wide">
          Title
        </span>
        <input
          required
          maxLength={200}
          value={title}
          onChange={(e) => setTitle(e.target.value)}
          placeholder="What needs to be done?"
          className="mt-1 block w-full px-3 py-2 text-sm text-slate-900 placeholder:text-slate-400 bg-white border border-slate-300 rounded-md shadow-sm transition-colors focus:outline-none focus:border-violet-500 focus:ring-2 focus:ring-violet-500/20"
        />
      </label>

      <label className="block">
        <span className="text-xs font-medium text-slate-500 uppercase tracking-wide">
          Description (optional)
        </span>
        <textarea
          maxLength={2000}
          value={description}
          onChange={(e) => setDescription(e.target.value)}
          className="mt-1 block w-full min-h-[80px] px-3 py-2 text-sm text-slate-900 placeholder:text-slate-400 bg-white border border-slate-300 rounded-md shadow-sm transition-colors focus:outline-none focus:border-violet-500 focus:ring-2 focus:ring-violet-500/20"
        />
      </label>

      <label className="block">
        <span className="text-xs font-medium text-slate-500 uppercase tracking-wide">
          Code context (optional)
        </span>
        <textarea
          maxLength={10000}
          value={codeContext}
          onChange={(e) => setCodeContext(e.target.value)}
          className="mt-1 block w-full min-h-[80px] px-3 py-2 font-mono text-xs text-slate-900 placeholder:text-slate-400 bg-white border border-slate-300 rounded-md shadow-sm transition-colors focus:outline-none focus:border-violet-500 focus:ring-2 focus:ring-violet-500/20"
        />
      </label>

      <div className="flex justify-end gap-2">
        <Button type="button" variant="ghost" onClick={onClose} disabled={mutation.isPending}>
          Cancel
        </Button>
        <Button type="submit" disabled={mutation.isPending}>
          {mutation.isPending ? 'Creating…' : 'Create'}
        </Button>
      </div>
    </form>
  );
}
```

### Task 5.3: Assemble TaskListPage

**Files:**
- Modify: `frontend/src/pages/TaskListPage.tsx` (full replacement)

- [ ] **Step 1: Replace stub**

```tsx
import { useState } from 'react';
import { Header } from '../components/Header';
import { Button } from '../components/Button';
import { ErrorBanner } from '../components/ErrorBanner';
import { TaskCard } from '../components/TaskCard';
import { CreateTaskForm } from '../components/CreateTaskForm';
import { useTaskList } from '../api/queries';
import { ApiError } from '../api/client';

export default function TaskListPage() {
  const [creating, setCreating] = useState(false);
  const query = useTaskList();

  const errorMessage =
    query.error instanceof ApiError ? query.error.problem.title : query.error?.message;

  return (
    <>
      <Header />
      <main className="max-w-3xl mx-auto px-6 py-10">
        <div className="flex items-center justify-between">
          <h1 className="text-2xl font-semibold text-slate-900">Tasks</h1>
          {!creating && (
            <Button onClick={() => setCreating(true)}>+ New task</Button>
          )}
        </div>

        {creating && (
          <div className="mt-6">
            <CreateTaskForm onClose={() => setCreating(false)} />
          </div>
        )}

        <div className="mt-6 space-y-2">
          {query.isLoading && (
            <p className="py-10 text-center text-sm text-slate-500">Loading tasks…</p>
          )}

          {query.isError && (
            <>
              <ErrorBanner message={errorMessage ?? 'Failed to load tasks.'} />
              <div className="mt-2 flex justify-center">
                <Button variant="ghost" onClick={() => query.refetch()}>
                  Retry
                </Button>
              </div>
            </>
          )}

          {query.isSuccess && query.data.length === 0 && !creating && (
            <p className="py-10 text-center text-sm text-slate-500">No tasks yet.</p>
          )}

          {query.isSuccess &&
            query.data.map((task) => <TaskCard key={task.id} task={task} />)}
        </div>
      </main>
    </>
  );
}
```

### Task 5.4: Manual smoke test

**Files:** none

- [ ] **Step 1: Start the backend in stub mode (separate terminal)**

```powershell
$env:DEVASSIST_TEST_MODE = "true"
dotnet run --project src/DevAssist.Api --launch-profile http
```

- [ ] **Step 2: Start the frontend dev server (separate terminal)**

```powershell
cd frontend
npm run dev
cd ..
```

- [ ] **Step 3: Walk through the list page**

Open `http://localhost:5173/` and verify:

1. Header shows "DevAssist".
2. "Tasks" heading + "+ New task" button visible.
3. If you have leftover tasks from earlier smoke tests, they render as cards. If not, the empty-state message shows.
4. Click "+ New task" → inline form expands with Title / Description / Code context.
5. Type a title and click "Create" → form closes, new card appears at the top.
6. Click a card → URL changes to `/tasks/<id>`, page shows the detail stub.

Stop both servers with Ctrl+C in their terminals.

### Task 5.5: Commit list page

- [ ] **Step 1: Commit**

```powershell
git add frontend/src/components/TaskCard.tsx frontend/src/components/CreateTaskForm.tsx frontend/src/pages/TaskListPage.tsx
git commit -m "$(cat <<'EOF'
feat(frontend): TaskListPage vertical slice — list, empty/loading/error states, inline create form

TaskListPage renders all four states from the spec's UI state machine (LOADING,
EMPTY, LOADED, FAULTED). CreateTaskForm uses HTML5 validation + uncontrolled
error display. New tasks appear at the top after invalidation.
EOF
)"
```

---

## Phase 6 — TaskDetailPage vertical slice (target: 90 min)

### Task 6.1: Build SubtaskItem component

**Files:**
- Create: `frontend/src/components/SubtaskItem.tsx`

- [ ] **Step 1: Create the file**

```tsx
import { useToggleSubtask } from '../api/queries';
import { ApiError } from '../api/client';
import type { SubtaskResponse } from '../types/api';

interface Props {
  taskId: string;
  subtask: SubtaskResponse;
}

export function SubtaskItem({ taskId, subtask }: Props) {
  const mutation = useToggleSubtask(taskId);

  const onChange = () => {
    mutation.mutate({
      subtaskId: subtask.id,
      status: subtask.status === 'Done' ? 'Pending' : 'Done',
    });
  };

  const errorMessage =
    mutation.error instanceof ApiError ? mutation.error.problem.title : mutation.error?.message;

  const titleClass =
    subtask.status === 'Done'
      ? 'text-sm text-slate-400 line-through'
      : 'text-sm text-slate-900';

  return (
    <div>
      <label className="flex items-start gap-3 py-2.5 px-2 hover:bg-slate-50 rounded cursor-pointer transition-colors">
        <input
          type="checkbox"
          checked={subtask.status === 'Done'}
          disabled={mutation.isPending}
          onChange={onChange}
          className="mt-0.5 h-4 w-4 text-violet-600 border-slate-300 rounded focus:ring-2 focus:ring-violet-500"
        />
        <span className={titleClass}>{subtask.title}</span>
      </label>
      {errorMessage && (
        <p className="px-2 text-xs text-rose-700">{errorMessage}</p>
      )}
    </div>
  );
}
```

### Task 6.2: Build DecomposeButton component

**Files:**
- Create: `frontend/src/components/DecomposeButton.tsx`

**Why this component accepts `mutation` as a prop instead of calling `useDecomposeTask` internally:** the parent (`TaskDetailPage`) needs to read the same mutation's `error` state to render an error banner outside the button. Lifting the hook to the parent gives it one source of truth without prop-drilling callbacks. The button stays focused on its two visual variants from the design spec.

- [ ] **Step 1: Create the file**

```tsx
import { Button } from './Button';
import { SparkleIcon, SpinnerIcon } from '../icons';
import type { UseMutationResult } from '@tanstack/react-query';
import type { TaskResponse } from '../types/api';

interface Props {
  mutation: UseMutationResult<TaskResponse, Error, void>;
}

export function DecomposeButton({ mutation }: Props) {
  if (mutation.isPending) {
    return (
      <Button disabled className="opacity-70">
        <SpinnerIcon className="h-4 w-4 animate-spin" />
        Generating subtasks…
      </Button>
    );
  }

  return (
    <Button onClick={() => mutation.mutate()}>
      <SparkleIcon className="h-4 w-4" />
      Decompose with AI
    </Button>
  );
}
```

### Task 6.3: Assemble TaskDetailPage

**Files:**
- Modify: `frontend/src/pages/TaskDetailPage.tsx` (full replacement)

- [ ] **Step 1: Replace stub**

```tsx
import { Link, useParams } from 'react-router-dom';
import { Header } from '../components/Header';
import { Badge } from '../components/Badge';
import { Button } from '../components/Button';
import { ErrorBanner } from '../components/ErrorBanner';
import { EmptyStateCard } from '../components/EmptyStateCard';
import { SubtaskItem } from '../components/SubtaskItem';
import { DecomposeButton } from '../components/DecomposeButton';
import { ChevronLeftIcon } from '../icons';
import { useTask, useDecomposeTask } from '../api/queries';
import { ApiError } from '../api/client';

function relativeTime(iso: string): string {
  const then = new Date(iso).getTime();
  const diffSec = Math.floor((Date.now() - then) / 1000);
  if (diffSec < 60) return 'just now';
  if (diffSec < 3600) return `${Math.floor(diffSec / 60)}m ago`;
  if (diffSec < 86400) return `${Math.floor(diffSec / 3600)}h ago`;
  return `${Math.floor(diffSec / 86400)}d ago`;
}

export default function TaskDetailPage() {
  const { id } = useParams<{ id: string }>();
  const taskId = id!;
  const query = useTask(taskId);
  const decomposeMutation = useDecomposeTask(taskId);

  const queryErrorMessage =
    query.error instanceof ApiError ? query.error.problem.title : query.error?.message;

  const decomposeErrorMessage =
    decomposeMutation.error instanceof ApiError
      ? decomposeMutation.error.problem.title
      : decomposeMutation.error?.message;

  return (
    <>
      <Header />
      <main className="max-w-3xl mx-auto px-6 py-10">
        <Link to="/" className="inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700">
          <ChevronLeftIcon className="h-4 w-4" />
          Back to tasks
        </Link>

        {query.isLoading && (
          <p className="mt-10 text-center text-sm text-slate-500">Loading task…</p>
        )}

        {query.isError && query.error instanceof ApiError && query.error.status === 404 && (
          <div className="mt-10 text-center">
            <p className="text-base font-medium text-slate-900">Task not found</p>
            <p className="mt-1 text-sm text-slate-500">It may have been deleted.</p>
            <div className="mt-4 flex justify-center">
              <Link to="/">
                <Button variant="ghost">Back to tasks</Button>
              </Link>
            </div>
          </div>
        )}

        {query.isError && !(query.error instanceof ApiError && query.error.status === 404) && (
          <div className="mt-10">
            <ErrorBanner message={queryErrorMessage ?? 'Failed to load task.'} />
            <div className="mt-2 flex justify-center">
              <Button variant="ghost" onClick={() => query.refetch()}>
                Retry
              </Button>
            </div>
          </div>
        )}

        {query.isSuccess && (
          <>
            <div className="mt-6 flex items-start justify-between gap-3">
              <h1 className="text-2xl font-semibold text-slate-900">{query.data.title}</h1>
              <span className="shrink-0 mt-1">
                <Badge status={query.data.status} />
              </span>
            </div>
            <p className="mt-1 text-xs text-slate-400">
              Created {relativeTime(query.data.createdAt)}
              {' · '}
              Updated {relativeTime(query.data.updatedAt)}
            </p>

            {query.data.description && (
              <section className="mt-8">
                <h2 className="text-sm font-medium text-slate-500 uppercase tracking-wide">
                  Description
                </h2>
                <p className="mt-2 text-sm text-slate-700 whitespace-pre-wrap">
                  {query.data.description}
                </p>
              </section>
            )}

            {query.data.codeContext && (
              <section className="mt-8">
                <h2 className="text-sm font-medium text-slate-500 uppercase tracking-wide">
                  Code context
                </h2>
                <pre className="mt-2 p-4 bg-slate-50 border border-slate-200 rounded font-mono text-xs text-slate-800 whitespace-pre-wrap">
                  {query.data.codeContext}
                </pre>
              </section>
            )}

            <section className="mt-8">
              <h2 className="text-sm font-medium text-slate-500 uppercase tracking-wide">
                Subtasks
              </h2>

              <div className="mt-2">
                {query.data.status === 'Draft' ? (
                  <>
                    {decomposeErrorMessage && (
                      <div className="mb-3">
                        <ErrorBanner message={decomposeErrorMessage} />
                      </div>
                    )}
                    <EmptyStateCard
                      primary="No subtasks yet"
                      secondary="AI will break this task into 5-7 actionable subtasks based on the context above."
                      action={<DecomposeButton mutation={decomposeMutation} />}
                    />
                  </>
                ) : (
                  <div>
                    {query.data.subtasks.map((subtask) => (
                      <SubtaskItem key={subtask.id} taskId={taskId} subtask={subtask} />
                    ))}
                  </div>
                )}
              </div>
            </section>
          </>
        )}
      </main>
    </>
  );
}
```

**Why `relativeTime` is duplicated:** two pages need it, but only twice. Lift to `src/lib/time.ts` when (and if) a third consumer appears. Per design constraint (avoid overengineering), an inline duplicate is preferable to a premature helper folder for two call sites.

### Task 6.4: TypeScript check

- [ ] **Step 1: Compile**

```powershell
cd frontend
npx tsc --noEmit
cd ..
```

Expected: no output.

### Task 6.5: Manual smoke test (full end-to-end via stub backend)

**Files:** none

- [ ] **Step 1: Start backend in stub mode (separate terminal)**

```powershell
$env:DEVASSIST_TEST_MODE = "true"
dotnet run --project src/DevAssist.Api --launch-profile http
```

- [ ] **Step 2: Start frontend (separate terminal)**

```powershell
cd frontend
npm run dev
cd ..
```

- [ ] **Step 3: Run the full happy path manually**

1. Open `http://localhost:5173/`.
2. Create a new task: title "Implement JWT auth", description "Token-based auth", code context `// some code`.
3. The card appears with badge **Draft**.
4. Click the card → detail page loads.
5. Title, badge, description, code context all visible. Subtasks section shows the empty-state card with the **Decompose with AI** button.
6. Click **Decompose with AI**. Button switches to spinner "Generating subtasks…".
7. Within a second the empty card is replaced by 5 stub subtasks. Badge changes to **Decomposed**.
8. Toggle the first subtask checkbox → title becomes strikethrough.
9. Toggle all subtasks → badge changes to **InProgress** then to **Completed**.
10. Click "Back to tasks" → list page shows updated badge.

- [ ] **Step 4: Verify error paths**

1. Stop the backend.
2. Click any card on the list page → detail page shows "Failed to load task." with Retry button.
3. Click Retry → still fails (backend is down). Restart the backend; click Retry again → loads.

- [ ] **Step 5: Verify 404 path**

1. Navigate manually to `http://localhost:5173/tasks/00000000-0000-0000-0000-000000000000`.
2. Page shows "Task not found" + "Back to tasks" ghost button.

Stop both servers.

### Task 6.6: Commit detail page

- [ ] **Step 1: Commit**

```powershell
git add frontend/src/components/SubtaskItem.tsx frontend/src/components/DecomposeButton.tsx frontend/src/pages/TaskDetailPage.tsx
git commit -m "$(cat <<'EOF'
feat(frontend): TaskDetailPage vertical slice — decompose, subtasks, 404, retry

DecomposeButton renders Default / Loading variants from a mutation prop, leaving
error placement to the parent. TaskDetailPage maps query.status + decompose
mutation state to four subtask-region variants (EMPTY, DECOMPOSING, POPULATED,
FAULTED) per the architecture spec.
EOF
)"
```

---

## Phase 7 — Playwright e2e (target: 60 min)

**Why one test:** spec § 8 of the design doc (and backend plan) said one Playwright happy-path is sufficient for MVP. This proves the system end-to-end against the stub.

### Task 7.1: Install Playwright

**Files:**
- Modify: `frontend/package.json` (via npm)
- Create: `frontend/playwright.config.ts`
- Create: `frontend/e2e/happy-path.spec.ts`

- [ ] **Step 1: Install Playwright**

```powershell
cd frontend
npm install -D @playwright/test
npx playwright install chromium
cd ..
```

Expected: chromium browser downloads (~150 MB on first install). Subsequent installs skip the download.

### Task 7.2: Configure Playwright

**Files:**
- Create: `frontend/playwright.config.ts`

- [ ] **Step 1: Create the config**

```ts
import { defineConfig } from '@playwright/test';

export default defineConfig({
  testDir: './e2e',
  timeout: 30_000,
  fullyParallel: false,
  retries: 0,
  use: {
    baseURL: 'http://localhost:5173',
    headless: true,
    trace: 'retain-on-failure',
  },
  webServer: {
    command: 'npm run dev',
    url: 'http://localhost:5173',
    reuseExistingServer: true,
    timeout: 30_000,
  },
  projects: [{ name: 'chromium', use: { browserName: 'chromium' } }],
});
```

**Why `webServer`:** Playwright starts the Vite dev server itself for the test run and tears it down after. The backend is the user's responsibility (started separately in stub mode).

**Why `reuseExistingServer: true`:** if you happen to have Vite already running from earlier manual testing, Playwright will use it rather than failing on port conflict.

### Task 7.3: Write the happy-path test

**Files:**
- Create: `frontend/e2e/happy-path.spec.ts`

- [ ] **Step 1: Create the test**

```ts
import { test, expect } from '@playwright/test';

test('create -> decompose -> toggle subtask', async ({ page }) => {
  const title = `Implement feature ${Date.now()}`;

  // 1. Open the list page
  await page.goto('/');
  await expect(page.getByRole('heading', { name: 'Tasks' })).toBeVisible();

  // 2. Open create form
  await page.getByRole('button', { name: '+ New task' }).click();

  // 3. Fill title and submit
  await page.getByPlaceholder('What needs to be done?').fill(title);
  await page.getByRole('button', { name: 'Create' }).click();

  // 4. New card should appear with Draft badge
  const card = page.getByRole('link', { name: new RegExp(title) });
  await expect(card).toBeVisible();
  await expect(card.getByText('Draft')).toBeVisible();

  // 5. Open detail page
  await card.click();
  await expect(page.getByRole('heading', { name: title })).toBeVisible();

  // 6. Click Decompose
  await page.getByRole('button', { name: /Decompose with AI/i }).click();

  // 7. Wait for the stub to return 5 subtasks
  await expect(page.getByText(/Stub: analyze/)).toBeVisible({ timeout: 10_000 });
  const subtaskLabels = page.locator('label').filter({ hasText: /^Stub:/ });
  await expect(subtaskLabels).toHaveCount(5);

  // 8. Badge should now be Decomposed
  await expect(page.getByText('Decomposed').first()).toBeVisible();

  // 9. Toggle the first subtask
  const firstCheckbox = page.getByRole('checkbox').first();
  await firstCheckbox.check();
  await expect(firstCheckbox).toBeChecked();

  // 10. Badge should flip to InProgress
  await expect(page.getByText('InProgress').first()).toBeVisible();
});
```

### Task 7.4: Run the test

**Files:** none

- [ ] **Step 1: Start backend in stub mode (separate terminal — keep it running)**

```powershell
$env:DEVASSIST_TEST_MODE = "true"
dotnet run --project src/DevAssist.Api --launch-profile http
```

Leave this running. Playwright will start the frontend dev server itself.

- [ ] **Step 2: Run Playwright**

```powershell
cd frontend
npx playwright test
cd ..
```

Expected: `1 passed (Xs)`.

If the test fails, run with the UI inspector to debug:

```powershell
cd frontend
npx playwright test --ui
cd ..
```

- [ ] **Step 3: Stop the backend**

Ctrl+C in the backend terminal.

### Task 7.5: Add `.gitignore` entries for Playwright artefacts

**Files:**
- Modify: `frontend/.gitignore`

- [ ] **Step 1: Append to `.gitignore`**

Add at the bottom of `frontend/.gitignore`:

```
# Playwright
/test-results/
/playwright-report/
/playwright/.cache/
```

### Task 7.6: Commit e2e

- [ ] **Step 1: Commit**

```powershell
git add frontend/package.json frontend/package-lock.json frontend/playwright.config.ts frontend/e2e frontend/.gitignore
git commit -m "$(cat <<'EOF'
test(frontend): add Playwright happy-path e2e (create -> decompose -> toggle)

Single browser test against the backend's DEVASSIST_TEST_MODE stub. Validates
the full UI loop: list -> create -> detail -> decompose -> toggle subtask ->
status cascade. Backend is expected to be started separately by the runner.
EOF
)"
```

---

## Phase 8 — Polish (target: 30 min)

### Task 8.1: Write a frontend README

**Files:**
- Create: `frontend/README.md`

- [ ] **Step 1: Create the file**

```markdown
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

The frontend expects the backend on `http://localhost:5288`.

```powershell
# In one terminal — backend
$env:DEVASSIST_TEST_MODE = "true"   # or set Gemini:ApiKey via user-secrets
dotnet run --project ../src/DevAssist.Api --launch-profile http

# In another terminal — frontend
npm install
npm run dev
```

Open <http://localhost:5173>.

## Scripts

- `npm run dev` — Vite dev server
- `npm run build` — production build to `dist/`
- `npm run preview` — preview production build
- `npx playwright test` — run e2e (requires backend running in stub mode)

## Layout

```
src/
  api/          fetch wrapper, query keys, TanStack Query hooks
  components/   shared visual primitives + feature components
  icons/        inline SVG icons
  pages/        TaskListPage, TaskDetailPage
  types/        TypeScript mirrors of backend DTOs
```

See `../docs/superpowers/specs/2026-05-25-devassist-frontend-design-v1.md` for
the visual design spec and `…-frontend-architecture-v1.md` for the data flow
and state machine.
```

### Task 8.2: Add a brief frontend mention to the top-level README (if one exists)

**Files:**
- Check: `README.md` at repo root

- [ ] **Step 1: Check existence**

```powershell
Test-Path README.md
```

If `True`, proceed to Step 2. If `False`, skip Task 8.2 entirely — the top-level README will be written in a later "portfolio polish" session.

- [ ] **Step 2: If exists, append a "Frontend" section near the top**

Append below the project intro section (use Read to verify current structure first; insert with Edit):

```markdown
## Frontend

A React + TypeScript SPA lives in [`frontend/`](frontend/README.md). Run the
backend (`dotnet run --project src/DevAssist.Api`) and the frontend (`npm run
dev` inside `frontend/`) to use the app in a browser at <http://localhost:5173>.
```

### Task 8.3: Verify a clean production build

**Files:** none

- [ ] **Step 1: Build**

```powershell
cd frontend
npm run build
cd ..
```

Expected: `built in <ms>`, no warnings about missing types or unused imports.

- [ ] **Step 2: Preview**

```powershell
cd frontend
npm run preview
cd ..
```

Expected: prints `➜ Local: http://localhost:4173/`. Open in a browser — the app should load and look identical to dev mode. Stop with Ctrl+C.

### Task 8.4: Final regression — backend tests still green

- [ ] **Step 1: Run dotnet tests**

```powershell
dotnet test --nologo
```

Expected: `Passed: 12, Failed: 0`.

### Task 8.5: Commit polish

- [ ] **Step 1: Commit**

```powershell
git add frontend/README.md
# If you also added a Frontend section to the top-level README:
# git add README.md
git commit -m "$(cat <<'EOF'
docs(frontend): add README with stack, run instructions, layout

Mirrors the spec docs and walks a new contributor through running backend
in stub mode + frontend together.
EOF
)"
```

---

## Verification summary (run at end of plan)

After Phase 8 completes:

```powershell
# 1. Backend tests
dotnet test --nologo

# 2. Frontend type check
cd frontend
npx tsc --noEmit
cd ..

# 3. Frontend production build
cd frontend
npm run build
cd ..

# 4. E2E
$env:DEVASSIST_TEST_MODE = "true"
$backend = Start-Process -PassThru -FilePath "dotnet" -ArgumentList "run","--project","src/DevAssist.Api","--launch-profile","http"
Start-Sleep -Seconds 5
cd frontend
npx playwright test
$exitCode = $LASTEXITCODE
cd ..
Stop-Process -Id $backend.Id -Force
exit $exitCode
```

Expected:
1. Backend: `Passed: 12, Failed: 0`
2. TS: no output
3. Build: `built in <ms>`, no errors
4. Playwright: `1 passed`

---

## Out of scope (not part of this plan)

- Dark mode
- Frontend unit tests (Vitest, RTL)
- Optimistic mutation updates
- Skeleton loaders
- Animations beyond the spinner
- Toast notifications
- Authentication
- Real Gemini API smoke (deferred — depends on user having an API key set via user-secrets; can be done manually after Phase 8)
- Production deployment / Docker / CI
- README polish at the repo root (portfolio session)
