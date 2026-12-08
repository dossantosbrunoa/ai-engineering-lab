# Architecture
Proposed: monorepo, React/Vite frontend and ASP.NET Core Minimal API backend. Each lab has a feature folder on both sides. Backend owns algorithms; frontend owns presentation. Docker Compose provides local distribution. Since LAB-003, an optional local Ollama provides an embedding model. Since LAB-004, an optional local PostgreSQL with pgvector stores vectors ([ADR-008](decisions/ADR-008.md)).

```mermaid
flowchart LR
 Browser --> React --> API[ASP.NET Core]
 API --> Chunking[Chunking feature]
 API --> Tokenization[Tokenization feature]
 API --> Vectorization[Vectorization feature]
 API --> TextEmbeddings[TextEmbeddings feature]
 API --> VectorSearch[VectorSearch feature]
 TextEmbeddings -. optional, local .-> Ollama
 VectorSearch -. optional, local .-> Ollama
 VectorSearch -. optional, local .-> PostgreSQL[PostgreSQL + pgvector]
```

Use HTTP JSON contracts. Keep shared components minimal. Since LAB-002, the third lab implemented, the labs share only the repeated HTTP code: the backend's `Http/` folder reads JSON bodies and returns problem details, and the frontend's `src/lib/labApi.ts` sends requests and reads their errors. Each feature keeps its own contracts, validation, error codes, messages and algorithms, and features do not import from each other. Keep local ports on loopback.

LAB-003 (TextEmbeddings) is the first lab that calls an external local service. Its slice owns one typed `HttpClient` (`OllamaEmbeddingClient`) that calls Ollama's `POST /api/embed` directly, with no SDK or AI framework. The API never contacts Ollama at startup, so the health endpoint and the other labs work without it. Its address comes from configuration (`TextEmbeddings:OllamaBaseUrl`), never from the browser. Failures of such a service use `LabProblems.Upstream` (502, 503 or 504 with the lab's own error code), and `src/lib/labApi.ts` shows those codes; a 502/503/504 without a known code is still a network error. In Compose, Ollama is an optional `ai` profile service with a named volume and no published port. No authentication or cloud dependencies initially. Source structure (created during bootstrap): `src/backend/AiEngineeringLab.slnx` with `AiEngineeringLab.Api` (endpoints under `Features/<Feature>/`) and `AiEngineeringLab.Tests`; `src/frontend` with `src/app` (shell), `src/features/<feature>`, `src/components/lab-layout` and `src/i18n`. In Docker Compose, an nginx `web` container serves the built frontend on `127.0.0.1:8080` and forwards `/api` to the `api` container, which is not published to the host. The frontend lists its labs in `src/app/labs.ts`. A lab with `hidden: true` (currently LAB-XXX Tokenization) has no menu entry, home page card or route, but its code, API, translations and tests stay in the repository. LAB-004 Vector Search (slice `VectorSearch`; named Vector Database until 2026-12-08) has its own Ollama client (it does not import LAB-003's), an EF Core `DbContext` whose migrations create the `vector` extension and tables, and raw parameterized SQL for vector search, index builds and plans. Migrations run only when the learner presses "Prepare database"; nothing connects to the database at startup. All its endpoints are POST, so `src/lib/labApi.ts` is reused; `LabProblems` gained `Conflict` (409). Loading its passages takes hours on a CPU, so it runs as an in-process hosted service (`SeedJob`, a queue of one item) that the page starts, follows by polling its progress and can cancel; its state lives only in memory ([ADR-009](decisions/ADR-009.md)). In Compose, `postgres` is in the optional `ai` profile with a named volume, published only on `127.0.0.1:55432`. See README for commands.

## Datasets
`datasets/` is the single source of truth for sample texts. Small static samples are imported into the frontend bundle at build time (Vite `@datasets` alias with `?raw`); the API only exposes processing endpoints. Docker Compose passes `./datasets` to the frontend build as a named additional context. See [ADR-005](decisions/ADR-005.md). Datasets processed by the backend (the LAB-004 corpus) are read at runtime from a configured folder, mounted read-only in Compose ([ADR-007](decisions/ADR-007.md)).

## Internationalization
Frontend uses i18next/react-i18next. Use src/frontend/src/i18n/index.ts and locales/{en-US,pt-BR}/common.json plus a namespace per lab (e.g. chunking.json). The application shell owns the language selector, browser detection, English fallback and persisted preference. Switching language must preserve input and results. Localize API error codes at the UI boundary; preserve raw technical data. No backend locale dependency is needed for deterministic algorithms.
