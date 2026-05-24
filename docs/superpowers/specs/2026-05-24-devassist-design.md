# DevAssist — Design Specification

**Date:** 2026-05-24
**Status:** Draft (awaiting user review)
**Author:** Artem T. (with Claude Code brainstorming)
**Target audience:** the author + future code reviewers + portfolio reviewers

---

## 1. Overview

**DevAssist** is a developer assistant web application built as a portfolio pet-project. Users create development tasks (e.g., "Implement JWT authentication"), and Claude (via Anthropic API) decomposes them into 5–7 actionable subtasks.

The project is intentionally a **hybrid AI-native product**: solid engineering CRUD as the foundation, with one well-integrated AI feature (Task Decomposition). It is explicitly **not** a "ChatGPT wrapper".

**Goals (for the project author):**

- Demonstrate junior+/middle level engineering skills (Clean Architecture, testing, modern stack).
- Showcase AI-assisted development workflow: Claude Code CLI, MCP servers, Playwright automation.
- Build something the author can confidently explain end-to-end at a job interview.

**Non-goals:**

- A general-purpose ChatGPT wrapper.
- Multi-user SaaS — single-user local app.
- Production deployment in the initial scope.

---

## 2. MVP Scope

### IN scope (Day 1–2 of active development)

1. **Task CRUD** — create, list, get one, update, delete.
2. **Subtasks** — child entities of Task, each with its own status (Pending / Done).
3. **Code Context** — `string?` field on Task (no separate Snippet entity).
4. **Task Decomposition AI feature** — POST `/api/tasks/{id}/decompose` triggers a Claude API call that returns structured JSON of subtasks; service persists them and atomically transitions Task to `Decomposed`.
5. **Frontend** — 2 screens: Task List + Task Detail.
6. **Persistence** — SQLite + EF Core + Migrations.
7. **Tests** — ~6 unit tests (xUnit) + 1 Playwright e2e happy-path scenario.
8. **API documentation** — Swagger UI exposed in development.

### OUT of scope (deferred to v2)

| Feature | Reason for deferral |
|---|---|
| Authentication / multi-user | Single-user local MVP; auth eats ~6h of Day 2 |
| Code Analysis AI feature | One AI feature done well > three half-baked |
| Code Explanation AI feature | Same as above |
| Streaming AI responses | Adds ~1 day of SSE + React work |
| CI/CD / Docker / deployment | Out of timebox |
| Tags, search, pagination | <20 tasks; not needed |
| MediatR / CQRS / Event Sourcing | Overengineering for single entity |
| Generic Repository\<T\> | Anti-pattern over EF Core; we use specific repositories only |
| AutoMapper | Manual mapping is clearer for 2 DTOs |
| FluentValidation | DataAnnotations cover MVP needs |
| Frontend unit tests (Vitest/RTL) | One e2e covers core flow for MVP |
| Polly / circuit breakers | Single-user app; user retries manually |
| API versioning prefix (`/v1/`) | No external consumers |

---

## 3. Domain Model

### Entities

```
Task                            Subtask
────────────────                ────────────────
Id (Guid)                       Id (Guid)
Title (string, 1..200)          TaskId (Guid)  ← FK, cascade delete
Description (string?, ≤2000)    Title (string, 1..120)
CodeContext (string?, ≤10000)   Order (int)
Status (TaskStatus)             Status (SubtaskStatus)
CreatedAt (DateTime)            CreatedAt (DateTime)
UpdatedAt (DateTime)
DecomposedAt (DateTime?)
Subtasks (List<Subtask>)
```

### Enums

- `TaskStatus`: `Draft → Decomposed → InProgress → Completed`
- `SubtaskStatus`: `Pending → Done`

### Rich-model method (the one DDD pattern we keep)

`Task.ApplyDecomposition(IEnumerable<SubtaskDraft> drafts)`:
- Atomically sets `Status = Decomposed`, `DecomposedAt = now`, and adds new Subtasks.
- Throws `InvalidOperationException` if Task is already in `Decomposed` state (idempotency guard).
- Encapsulates the invariant that "you cannot bypass `Decomposed` via direct setter".

### Invariants

1. `Task.Title` required, non-empty, ≤ 200 chars (validated in factory + DTO).
2. Status transitions only via domain methods (no public `Status` setter).
3. `Subtask` cannot exist without a parent `Task` (FK + cascade delete).
4. When all `Subtasks` are `Done`, Application service transitions `Task` to `Completed` (cross-entity rule, lives outside the entity for clarity).

### Deliberately excluded

- Value Objects (Title/CodeContext as own types).
- Domain Events.
- Generic Aggregate Root base class.

These would be appropriate in a larger DDD codebase; here they would be cargo cult.

---

## 4. Architecture — 3-project Clean Architecture

### Solution layout

```
DevAssist.sln
├── src/
│   ├── DevAssist.Domain/        (zero external dependencies)
│   ├── DevAssist.Application/   (depends on Domain only)
│   └── DevAssist.Api/           (depends on Application + Domain)
└── tests/
    ├── DevAssist.Domain.Tests/
    └── DevAssist.Application.Tests/
```

### Layer responsibilities

| Layer | Contains | Depends on | Forbidden |
|---|---|---|---|
| **Domain** | `Task`, `Subtask`, enums, `ITaskRepository`, `IAiAssistant`, `DecompositionResult` | .NET BCL only | EF Core, ASP.NET, Anthropic SDK |
| **Application** | `TaskService`, `TaskDecompositionService`, DTOs (`CreateTaskRequest`, `TaskResponse`, …), manual mappers | Domain | EF Core, ASP.NET, Anthropic SDK |
| **Api** | `TasksController`, `DbContext`, `EfTaskRepository`, `ClaudeAiAssistant`, `Program.cs`, DI, middleware | Application + Domain | — |

### Dependency rule

All arrows point inward: Api → Application → Domain. The compiler enforces this via project references. Domain never depends on infrastructure.

### Dependency Inversion in practice

`ITaskRepository` and `IAiAssistant` are declared in **Domain**. Their implementations (`EfTaskRepository`, `ClaudeAiAssistant`) live in **Api** and are wired up in `Program.cs` via standard `IServiceCollection` registration.

This means:
- Application can be unit-tested with fake implementations.
- AI provider can be swapped without touching Domain/Application.
- The "AI infrastructure" stays at the edge of the system.

### Why 3 projects and not 4 (no separate Infrastructure)

Canonical Clean Architecture often separates `Infrastructure` from `Api`. We merge them because:
- A single entry point (HTTP API) means no current need for a shared infrastructure project.
- Four projects for one entity is theatre.
- The boundary still exists via Domain interfaces; the implementations just happen to live in Api.

**Trade-off acknowledged:** if a worker service or CLI tool is added later, EF + AI client get extracted to a new `Infrastructure` project — a 30-minute refactor.

---

## 5. AI Integration Design

### Interface boundary

```
DevAssist.Domain/Ai/
   IAiAssistant.cs
   DecompositionResult.cs
   SubtaskDraft.cs
```

```csharp
public interface IAiAssistant
{
    Task<DecompositionResult> DecomposeAsync(
        string taskTitle,
        string? taskDescription,
        string? codeContext,
        CancellationToken ct);
}
```

The method is named `DecomposeAsync`, **not** `CallClaudeAsync`. Domain has no knowledge of Claude.

### Structured output via tool use

Claude API tool use (function calling) is the chosen mechanism for guaranteed schema-conformant JSON output. Prompt-and-parse approaches are explicitly rejected because they break ~30% of the time on markdown wrapping, prose prefixes, or escape edge cases.

Tool definition (conceptual):

```
name: provide_decomposition
description: Submit a list of subtasks for the given development task.
input_schema:
  type: object
  properties:
    subtasks:
      type: array
      items:
        type: object
        properties:
          title:  { type: string, maxLength: 120 }
          order:  { type: integer, minimum: 1 }
        required: [title, order]
    reasoning: { type: string }
  required: [subtasks, reasoning]
```

The model returns a `tool_use` block whose `input` is deserialized directly into `DecompositionResult`.

### Model selection

- **Claude Haiku 4.5** (`claude-haiku-4-5-20251001`).
- Task decomposition is well-bounded; Sonnet/Opus would not improve quality enough to justify the cost.
- Per-call cost target: < $0.001.

### HTTP client choice

`HttpClient` injected via `IHttpClientFactory`, no community SDK. Rationale:
- Demonstrates HTTP/JSON/DI fundamentals.
- ~50 extra lines vs SDK; worth the transparency for portfolio narrative.
- No risk of community package breakage.

### Configuration & secrets

- API key via **`.NET user-secrets`** in development.
- Configuration shape: `Claude:ApiKey`, `Claude:Model`, `Claude:MaxTokens` in `appsettings.json` (no secret values).
- Production approach (documented in README, not implemented): Azure Key Vault or environment variables.
- **Frontend never sees the API key.** All Claude calls are server-side.

### Error handling (MVP)

| Error | Response |
|---|---|
| `HttpRequestException` / timeout | 503 ProblemDetails — "AI service unavailable" |
| HTTP 429 from Anthropic | 429 ProblemDetails — "Slow down" |
| Tool not used / invalid JSON | 500 ProblemDetails + log the full response |
| Task not found | 404 ProblemDetails |
| Task already decomposed | 409 ProblemDetails |

No Polly retries, no circuit breakers — out of MVP scope.

### Testability

`Application.Tests` registers a `FakeAiAssistant` that returns a canned `DecompositionResult`. Tests are fast, free, deterministic. No real Claude calls in unit or e2e tests.

E2E (Playwright) flips the implementation via env var `DEVASSIST_TEST_MODE=true` → `FakeAiAssistant` is registered in DI.

---

## 6. API Structure

### Endpoints (7 total)

| # | Method | Path | Purpose | Success | Errors |
|---|---|---|---|---|---|
| 1 | POST | `/api/tasks` | Create draft task | 201 + body, `Location` header | 400 |
| 2 | GET | `/api/tasks` | List tasks (newest first) | 200 | — |
| 3 | GET | `/api/tasks/{id}` | Get task with subtasks | 200 | 404 |
| 4 | PATCH | `/api/tasks/{id}` | Partial update (title/desc/code/status) | 200 | 400, 404, 409 |
| 5 | DELETE | `/api/tasks/{id}` | Delete (cascade subtasks) | 204 | 404 |
| 6 | POST | `/api/tasks/{id}/decompose` | Trigger AI decomposition (one-shot; not idempotent) | 200 + updated task | 404, 409 (already decomposed), 429, 503 |
| 7 | PATCH | `/api/tasks/{id}/subtasks/{subtaskId}` | Toggle subtask status | 200 + parent `TaskResponse` (surfaces cascade `Completed`) | 404 |

**Note:** Re-decomposition is intentionally not supported in MVP — once a Task is `Decomposed`, calling `/decompose` again returns 409. Users who want to re-decompose must delete and recreate the Task. This keeps the invariant simple and avoids merging strategies. (v2 may add `?force=true` or a separate "redecompose" endpoint.)

**Note on endpoint #7 response:** Returning the full `TaskResponse` (not just the changed `SubtaskResponse`) lets the frontend observe the cascade effect when toggling the last `Pending` subtask flips `Task.Status` from `InProgress` to `Completed`. One round-trip instead of two.

### Conventions

- **Command-style action endpoint** for `/decompose` (pragmatic over pure REST).
- **PATCH for partial updates** (no PUT in MVP).
- **`ProblemDetails` (RFC 7807)** for all error responses (built-in to ASP.NET Core).
- **DataAnnotations** for DTO validation.
- **No API versioning prefix** (no external consumers).
- **Swagger UI** at `/swagger` in Development environment.
- **CORS**: explicit allow for `http://localhost:5173` (Vite dev origin) in Development; no `AllowAnyOrigin` in any environment.

### Request/response DTOs (shape)

```
CreateTaskRequest       { title, description?, codeContext? }
UpdateTaskRequest       { title?, description?, codeContext?, status? }
TaskResponse            { id, title, description, codeContext, status,
                          createdAt, updatedAt, decomposedAt, subtasks[] }
SubtaskResponse         { id, title, order, status }
UpdateSubtaskRequest    { status }
```

---

## 7. Frontend

### Stack

- React 18+ via Vite (TypeScript).
- Tailwind CSS.
- React Router (2 routes).
- **TanStack Query** for server state.
- **No** Redux/Zustand/Context for state (server state covers 90%).
- **No** shadcn/ui or component library for MVP.
- **No** form library.

### Routes

```
/                → TaskListPage    (list + create form)
/tasks/:id       → TaskDetailPage  (task + decompose button + subtasks)
```

### Source structure

```
src/
  pages/         TaskListPage.tsx, TaskDetailPage.tsx
  components/    TaskCard, SubtaskItem, DecomposeButton, CreateTaskForm
  api/           apiClient.ts (fetch wrapper), queries.ts (TanStack Query hooks)
  types/         TaskResponse, SubtaskResponse (match backend DTOs)
  App.tsx, main.tsx
```

### Key decisions

- **TanStack Query** over `useState + fetch`: caches server state, gives loading/error states for free, plays well with mutations + cache invalidation. ~3 lines vs ~30 per consumer.
- **Manual TypeScript types** matching backend DTOs (no codegen from OpenAPI for MVP — pragmatic given only 7 endpoints).
- **Tailwind utility classes** directly in JSX, no design system extraction.

---

## 8. Testing Strategy

### Test pyramid for MVP

```
         /\        ← 1 Playwright e2e (happy path)
        /  \
       /----\      ← 0 integration tests (deferred)
      /      \
     /--------\    ← ~6 unit tests (xUnit)
```

### Unit tests

**Domain tests (`DevAssist.Domain.Tests`):**
1. `ApplyDecomposition` sets `Status = Decomposed` and persists subtasks.
2. `ApplyDecomposition` throws when Task is already decomposed.
3. Task construction throws on empty Title.

**Application tests (`DevAssist.Application.Tests`):**
1. `TaskDecompositionService.DecomposeAsync` returns expected result with `FakeAiAssistant`.
2. `TaskDecompositionService.DecomposeAsync` throws `NotFoundException` on missing task.
3. `TaskService.CreateAsync` persists via repository (verified with NSubstitute).

**Libraries:** xUnit + FluentAssertions + NSubstitute.

### E2E test (Playwright)

One happy-path scenario:

1. Open `/`.
2. Type "Implement JWT authentication" → click Create.
3. Navigate to task detail.
4. Click Decompose.
5. Wait for subtasks to render.
6. Assert 5–7 subtasks present.
7. Toggle first subtask → assert status flips to Done.

Runs against backend started with `DEVASSIST_TEST_MODE=true` so `IAiAssistant` is faked.

### Excluded from MVP

- Frontend unit tests (Vitest + RTL) — v2.
- Integration tests with WebApplicationFactory + SQLite — v2 if time permits on Day 2.
- Performance/load tests — irrelevant for single-user app.

---

## 9. Roadmap

Honest timing for a junior dev: 8–12 hours per day of focused work is realistic. **Treat Day 2 as a target, not a hard deadline.** A Day 3 for polish is acceptable.

### Day 1 — backend end-to-end through Swagger

| Time | Task | Done when |
|---|---|---|
| 0:00–0:45 | Solution + 3 projects + 2 test projects + NuGet packages + project refs | `dotnet build` passes |
| 0:45–1:30 | Domain (entities, enums, interfaces, `ApplyDecomposition`) | Domain compiles, has tests scaffold |
| 1:30–2:30 | EF Core DbContext + first migration | `dotnet ef database update` creates SQLite file |
| 2:30–3:30 | Application services + DTOs + manual mappers | Services compile, signatures match endpoints |
| 3:30–4:30 | `TasksController` (all 7 endpoints) + DI + Swagger + ProblemDetails | Swagger UI loads, CRUD works |
| 4:30–6:30 | `ClaudeAiAssistant` (HttpClient + tool use + user-secrets) | `POST /tasks/{id}/decompose` returns real subtasks |
| 6:30–7:30 | Manual test via Swagger, fix bugs | All endpoints work manually |
| 7:30–8:00 | First commit on `main`, README skeleton | Branch ready for frontend |

### Day 2 — frontend + tests + polish

| Time | Task | Done when |
|---|---|---|
| 0:00–0:45 | Vite + TS + Tailwind + Router + TanStack Query | App starts |
| 0:45–2:15 | `apiClient`, types, `TaskListPage` | Can create task via UI |
| 2:15–4:00 | `TaskDetailPage` (display + decompose + subtask toggle) | End-to-end via UI works |
| 4:00–5:00 | Backend unit tests + `FakeAiAssistant` | `dotnet test` green |
| 5:00–6:30 | Playwright e2e + `DEVASSIST_TEST_MODE` switch | E2E green |
| 6:30–8:00 | README with screenshots + "AI-assisted workflow" section + polish | Ready to publish |

### Scope-cut priorities if slipping

1. Drop backend tests to 2 (Domain only).
2. Drop React Router; single-page UI.
3. Drop subtask toggle (read-only after decomposition).
4. **Do NOT drop:** Decompose AI flow + its e2e test. That is the heart of the portfolio.

---

## 10. Portfolio Narrative — README structure

The README is the project's interview surface. Structure:

```
# DevAssist
[hero screenshot]
> AI-powered task decomposition for developers.
> ASP.NET Core 9 + React + Claude API.

## Live demo / Screenshots
[2–3 GIFs or PNGs of core flow]

## Architecture
- Clean Architecture (3 projects, dependency rule)
- Diagram: Domain ← Application ← Api
- Why these layers (short paragraph)

## AI Integration
- Claude Haiku 4.5 via Anthropic API
- Structured output via tool use (no prompt-and-pray)
- Provider-agnostic IAiAssistant interface

## How I built this with AI assistance
- Brainstorming with Claude Code (link to docs/superpowers/specs/)
- MCP servers: Microsoft Learn (ASP.NET docs), Playwright (browser tests)
- AI generated boilerplate; I made architecture decisions
- ~80% of code written in pair-programming with Claude Code CLI

## What's NOT in this version (intentional)
- Authentication (single-user MVP)
- Streaming AI responses
- Code analysis / explanation AI features (v2)
→ Shows engineering judgment, not unfinished work.

## Running locally
[setup steps]

## v2 roadmap
[bullet list — see Section 11]
```

The "What's NOT in this version" section is the single most important paragraph for junior+ positioning. It transforms "MVP scope" into "I made intentional choices".

---

## 11. Future Scalability (v2 roadmap — described, not built)

- **Authentication:** ASP.NET Identity + JWT; multi-user; per-user Task isolation.
- **Additional AI features:** Code Analysis, Code Explanation (both attached to Task context).
- **Streaming AI responses:** SSE + `EventSource` in React; token-by-token UI.
- **Background processing:** long decompositions → Hangfire/Quartz job + status polling.
- **Tags, search, full-text:** PostgreSQL + tsvector or Elasticsearch.
- **Deployment:** Docker Compose → Fly.io / Railway / Azure Container Apps; GitHub Actions CI.
- **Observability:** Serilog → Seq (local), OpenTelemetry → Honeycomb / Application Insights (prod).
- **Prompt versioning:** extract prompts to `prompts/` directory with version metadata; A/B test prompts.
- **Vector search / RAG:** personalized decomposition based on past tasks.
- **Refactor to 4 projects:** extract `Infrastructure` when a second entry point (worker/CLI) appears.

---

## 12. Open Questions / Risks

1. **Time estimate risk** — 1–2 days is tight for a junior. Day 3 is acceptable; cutting features below the "do NOT drop" list is not.
2. **Anthropic API access** — author needs an active API key with billing enabled. (Haiku 4.5 cost is negligible for development volumes.)
3. **EF Core migrations on Windows** — first-time setup may hit path/locale issues; budget 15–30 min buffer.
4. **CORS in production** — out of MVP, but if deployed, must not stay as Development policy.
5. **Spec drift** — if implementation deviates from this spec, the spec should be updated, not silently ignored.

---

## 13. Sign-off

This design is the input to `superpowers:writing-plans`, which will produce a step-by-step implementation plan with review checkpoints. Implementation does not begin until both the spec and the implementation plan are approved by the author.
