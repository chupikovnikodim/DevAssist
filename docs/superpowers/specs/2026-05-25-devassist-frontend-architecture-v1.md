# DevAssist Frontend — Architecture

**Version:** v1
**Date:** 2026-05-25
**Status:** Approved (Artem T.)
**Companion doc:** `2026-05-25-devassist-frontend-design-v1.md`

**Scope (strict):** project structure, types, API client, queries/mutations,
data flow, state machines. This file describes behavior, not appearance.
All UI state references use abstract tokens (`SHOW_X`, `STATE_Y`). No Tailwind,
no colors, no layout language.

**Stack:** Vite + React 18 + TypeScript + React Router + TanStack Query.

---

## 1. Project folder structure

```
frontend/
├── src/
│   ├── api/
│   │   ├── client.ts          ← fetch wrapper, ApiError
│   │   ├── keys.ts            ← query key factory
│   │   └── queries.ts         ← all query/mutation hooks
│   ├── components/
│   │   ├── TaskCard.tsx
│   │   ├── CreateTaskForm.tsx
│   │   ├── SubtaskItem.tsx
│   │   └── DecomposeButton.tsx
│   ├── pages/
│   │   ├── TaskListPage.tsx
│   │   └── TaskDetailPage.tsx
│   ├── types/
│   │   └── api.ts
│   ├── icons/
│   │   └── index.tsx
│   ├── App.tsx
│   └── main.tsx
├── index.html
├── package.json
├── tailwind.config.ts
├── tsconfig.json
└── vite.config.ts
```

**Dependency direction:** `pages → components → api → types`. No cycles.

---

## 2. Backend prerequisite — enum serialization

Backend must serialize enums as strings before frontend types are written.

`src/DevAssist.Api/Program.cs`:
```csharp
builder.Services
    .AddControllers()
    .AddJsonOptions(opts =>
        opts.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
```

Effect on architecture: TypeScript types become discriminated string unions; no
ordinal mapping layer; refactoring an enum on the server surfaces in TS as a
compile error rather than a silent corruption.

---

## 3. TypeScript types (`src/types/api.ts`)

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

---

## 4. API client (`src/api/client.ts`)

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

Responsibilities: base URL, JSON content-type, ProblemDetails parsing.
No retry, no caching, no logging.

---

## 5. Query keys (`src/api/keys.ts`)

```ts
export const taskKeys = {
  all: ['tasks'] as const,
  lists: () => [...taskKeys.all, 'list'] as const,
  detail: (id: string) => [...taskKeys.all, 'detail', id] as const,
};
```

---

## 6. Queries and mutations (`src/api/queries.ts`)

```ts
export const useTaskList = () =>
  useQuery({ queryKey: taskKeys.lists(), queryFn: () => api<TaskResponse[]>('/api/tasks') });

export const useTask = (id: string) =>
  useQuery({ queryKey: taskKeys.detail(id), queryFn: () => api<TaskResponse>(`/api/tasks/${id}`) });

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
    mutationFn: () => api<TaskResponse>(`/api/tasks/${id}/decompose`, { method: 'POST' }),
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
        { method: 'PATCH', json: { status: vars.status } satisfies UpdateSubtaskRequest }
      ),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: taskKeys.detail(taskId) });
      qc.invalidateQueries({ queryKey: taskKeys.lists() });
    },
  });
};
```

**Invalidation matrix:**

| Mutation | Invalidates |
|---|---|
| `useCreateTask` | `lists()` |
| `useDecomposeTask(id)` | `detail(id)` + `lists()` |
| `useToggleSubtask(taskId)` | `detail(taskId)` + `lists()` |

---

## 7. App composition

```tsx
// main.tsx
const qc = new QueryClient({
  defaultOptions: {
    queries: { retry: 1, refetchOnWindowFocus: false, staleTime: 30_000 },
  },
});

<QueryClientProvider client={qc}>
  <BrowserRouter><App /></BrowserRouter>
</QueryClientProvider>
```

```tsx
// App.tsx
<Routes>
  <Route path="/" element={<TaskListPage />} />
  <Route path="/tasks/:id" element={<TaskDetailPage />} />
</Routes>
```

---

## 8. Caching strategy

| Property | Value |
|---|---|
| `staleTime` | 30 000 ms |
| `gcTime` | TanStack Query default (5 min) |
| `retry` | 1 |
| `refetchOnWindowFocus` | false |
| Optimistic updates | disabled |
| Manual `setQueryData` | not used; mutations rely on invalidation |

---

## 9. State management decisions

| State kind | Owner | Mechanism |
|---|---|---|
| Server data (TaskResponse, list) | TanStack Query cache | `useQuery` |
| Mutation in-flight / error | TanStack Query | `useMutation` return |
| Form input values | Component-local | `useState` / uncontrolled |
| "Create form open?" toggle | `TaskListPage` | `useState<boolean>` |
| Selected task id | URL | `useParams()` |

No Redux, Zustand, Jotai, or Context for app state.

---

## 10. Form handling logic

Form: `CreateTaskForm`.

| Step | Behavior |
|---|---|
| Field validation | HTML5 attrs only — `required`, `maxLength={200/2000/10000}` |
| Submit handler | `event.preventDefault()`, call `useCreateTask().mutate(req)` |
| On success | reset local state; emit `FORM_CLOSED` to parent |
| On error | emit `FORM_VALIDATION_ERROR(error.problem.title)` to parent; keep field values |
| Submit button while pending | `disabled = mutation.isPending` |

---

## 11. HTTP error → application state mapping

`ApiError` thrown by `client.ts` is consumed by mutation/query hooks.
Each state token represents a UI-machine state defined in § 14 (not a visual).

| Status | Cause | Application action |
|---|---|---|
| 400 | Validation failure | `EMIT FORM_VALIDATION_ERROR(problem.title)` to owning form |
| 404 | Task id not found (detail query) | `TaskDetailPage.STATE := NOT_FOUND` |
| 409 | Invalid state transition | `EMIT MUTATION_REJECTED(problem.title)` to owning component |
| 429 | Rate limited upstream | `EMIT MUTATION_RATE_LIMITED(problem.title)`; `RETRY_ENABLED := false`; `SCHEDULE RETRY_ENABLED := true AFTER 5000ms` |
| 503 | Upstream AI unavailable | `EMIT MUTATION_UPSTREAM_FAILURE(problem.title)`; `RETRY_ENABLED := true` |
| Network failure | `fetch` rejects | Treat as 503-equivalent |
| 500 | Unexpected | `EMIT MUTATION_GENERIC_FAILURE("Something went wrong")`; log to console |

Components consume these events via `mutation.error` / `query.error` and transition
their own UI state machine accordingly (§ 14).

---

## 12. Data flow scenarios

State tokens here are component-machine states from § 14.

### Create task
```
CreateTaskForm.STATE: IDLE
  user submits
CreateTaskForm.STATE := SUBMITTING
  useCreateTask().mutate(req) → POST /api/tasks
  on 201 + TaskResponse:
    invalidate(taskKeys.lists())
    EMIT FORM_CLOSED
    CreateTaskForm.STATE := IDLE
  on ApiError:
    CreateTaskForm.STATE := FAULTED(error.problem.title)

TaskListPage.list query refetches
  TaskListPage.STATE: LOADED → LOADED (data updated)
```

### Decompose
```
DecomposeButton.STATE: IDLE
  user activates
DecomposeButton.STATE := PENDING
  useDecomposeTask(id).mutate() → POST /api/tasks/{id}/decompose
  on 200 + TaskResponse (status='Decomposed'):
    invalidate(taskKeys.detail(id) + taskKeys.lists())
    DecomposeButton.STATE := IDLE (unmounts when parent transitions)
  on ApiError:
    DecomposeButton.STATE := FAULTED(error)

TaskDetailPage.task query refetches
  TaskDetailPage.subtasksRegion.STATE: EMPTY → POPULATED
  (driven by next TaskResponse.status and TaskResponse.subtasks)
```

### Toggle subtask
```
SubtaskRow.STATE: IDLE
  user toggles checkbox
SubtaskRow.STATE := UPDATING
  useToggleSubtask(taskId).mutate({ subtaskId, status: 'Done'|'Pending' })
    → PATCH /api/tasks/{taskId}/subtasks/{subtaskId}
  on 200 + TaskResponse:
    invalidate(taskKeys.detail(taskId) + taskKeys.lists())
    SubtaskRow.STATE := IDLE
  on ApiError:
    SubtaskRow.STATE := FAULTED(error)

TaskDetailPage.task query refetches with cascaded task.status
  (no extra round-trip; backend returns full state)
```

---

## 13. Environment configuration

`frontend/.env.development` (committed):
```
VITE_API_BASE_URL=http://localhost:5288
```

`frontend/.env.production`: deployed origin (v2).

Vite exposes only `VITE_*` vars to the bundle.

---

## 14. UI state machine

State machines for each animated entity in the app. Visual representation of each
state is defined separately in the frontend-design doc. Mapping at the end of this section.

### Domain — Task (driven by backend; UI just renders)
```
Draft         →  Decomposed     (on successful decomposition)
Decomposed    →  InProgress     (on first subtask transition Pending → Done)
InProgress    →  Completed      (when all subtasks are Done)
Completed     →  InProgress     (when any subtask transitions Done → Pending)
```

### Domain — Subtask
```
Pending  →  Done     (on toggle to Done)
Done     →  Pending  (on toggle to Pending)
```

### UI — TaskListPage
```
States: LOADING, EMPTY, LOADED, FAULTED

(initial)    →  LOADING
LOADING      →  LOADED      (query.isSuccess && data.length > 0)
LOADING      →  EMPTY       (query.isSuccess && data.length === 0)
LOADING      →  FAULTED     (query.isError)
FAULTED      →  LOADING     (on user retry → query.refetch())
LOADED/EMPTY →  LOADING     (on background refetch — UI may keep current data)
```

### UI — TaskDetailPage
```
States: LOADING, NOT_FOUND, LOADED, FAULTED

(initial)  →  LOADING
LOADING    →  LOADED       (query.isSuccess)
LOADING    →  NOT_FOUND    (query.isError && error.status === 404)
LOADING    →  FAULTED      (query.isError && error.status !== 404)
FAULTED    →  LOADING      (on user retry)
LOADED     →  LOADED       (refetch updates data; sub-region states recomputed)
```

### UI — TaskDetailPage.subtasksRegion (derived from loaded task)
```
States: EMPTY, DECOMPOSING, POPULATED, FAULTED

derivation:
  task.status === 'Draft'  &&  decomposeMutation.STATE === IDLE      →  EMPTY
  task.status === 'Draft'  &&  decomposeMutation.STATE === PENDING   →  DECOMPOSING
  task.status === 'Draft'  &&  decomposeMutation.STATE === FAULTED   →  EMPTY (banner shown alongside)
  task.status !== 'Draft'                                            →  POPULATED
```

### UI — DecomposeButton (bound to useDecomposeTask)
```
States: IDLE, PENDING, FAULTED

IDLE     →  PENDING    (on mutate())
PENDING  →  IDLE       (on mutation success)
PENDING  →  FAULTED    (on mutation error)
FAULTED  →  PENDING    (on next mutate())
```

### UI — CreateTaskForm (bound to useCreateTask)
```
States: IDLE, SUBMITTING, FAULTED, CLOSED

CLOSED      →  IDLE        (parent opens form)
IDLE        →  SUBMITTING  (on submit)
SUBMITTING  →  CLOSED      (on mutation success)
SUBMITTING  →  FAULTED     (on mutation error)
FAULTED     →  SUBMITTING  (on resubmit)
FAULTED     →  CLOSED      (on cancel)
IDLE        →  CLOSED      (on cancel)
```

### UI — SubtaskRow (bound to useToggleSubtask)
```
States: IDLE, UPDATING, FAULTED

IDLE      →  UPDATING   (on toggle)
UPDATING  →  IDLE       (on mutation success)
UPDATING  →  FAULTED    (on mutation error)
FAULTED   →  UPDATING   (on next toggle)
```

### State-to-visual mapping (cross-reference to design)

| Component | Architecture state | Design variant |
|---|---|---|
| DecomposeButton | IDLE | "Default" |
| DecomposeButton | PENDING | "Loading" |
| DecomposeButton | FAULTED | "Default" (error banner rendered as sibling) |
| TaskListPage | LOADING | "Loading" list variant |
| TaskListPage | EMPTY | "Empty" list variant |
| TaskListPage | LOADED | "Loaded" list variant |
| TaskListPage | FAULTED | "Faulted" list variant |
| TaskDetailPage.subtasksRegion | EMPTY | "Empty subtasks" variant |
| TaskDetailPage.subtasksRegion | DECOMPOSING | "Empty subtasks" + Decompose button Loading variant |
| TaskDetailPage.subtasksRegion | POPULATED | "Populated subtasks" variant |
| TaskDetailPage.subtasksRegion | FAULTED | "Faulted subtasks" variant |
| SubtaskRow | done subtask | strikethrough title style |
| SubtaskRow | pending subtask | default title style |

---

## 15. Architectural non-goals

- Redux / Zustand / Jotai / Context as global store
- OpenAPI codegen for TypeScript types
- Service worker, offline mode, IndexedDB
- WebSockets, SSE, streaming
- Optimistic updates
- Frontend unit tests (Vitest / RTL) — Playwright e2e covers core flow
- React Hook Form / Formik / Zod / Yup
- i18n / l10n
- Authentication / multi-user
- Route-level code splitting
- API mocking layer (test mode flag on backend is the seam)
