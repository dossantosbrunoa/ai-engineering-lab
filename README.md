# AI Engineering Lab
A personal learning journey into AI Engineering, shared publicly as local-first interactive experiments with reproducible results. It is written for software engineers who are also new to AI.

**Status:** v0.3.0 released (2026-12-02). The app shows [LAB-001 Introduction to Chunking](docs/labs/LAB-001-chunking.md) (released in v0.1.0, 2026-11-26; updated in v0.3.0), which was accepted by the maintainer after review and refinement, and [LAB-002 Text Vectorization](docs/labs/LAB-002-text-vectorization.md) (released in v0.3.0, 2026-12-02), which was accepted by the maintainer after three independent reviews. [LAB-XXX Tokenization](docs/labs/LAB-XXX-tokenization.md) was accepted and released in v0.2.0 (2026-11-30) as LAB-002, and updated in v0.2.1 (2026-11-30). Since v0.3.0 it is hidden in the app, because its topic will be covered later; its code and API are unchanged except for names and references, and one test check changed when the "Real measurement" note was removed from all labs. See the [renumbering](docs/roadmap.md#renumbering-of-2026-12-01), the [changelog](CHANGELOG.md) and the [roadmap](docs/roadmap.md).

## Labs
| Lab | Question | Status | URL (local / Docker) |
|---|---|---|---|
| [LAB-001 Introduction to Chunking](docs/labs/LAB-001-chunking.md) | Where should a long document be cut into pieces, and what changes when it is cut differently? Introductory: three simplified strategies (fixed size, paragraphs, sentences), not every chunking strategy. | Released in v0.1.0; updated in v0.3.0 (2026-12-02) | `http://127.0.0.1:5173/labs/chunking` / `http://127.0.0.1:8080/labs/chunking` |
| [LAB-002 Text Vectorization](docs/labs/LAB-002-text-vectorization.md) | How can texts be represented as lists of numbers based on the words they contain? Simplified implementations of Bag of Words, word N-grams and TF-IDF; no AI model runs. | Released in v0.3.0 (2026-12-02) | `http://127.0.0.1:5173/labs/vectorization` / `http://127.0.0.1:8080/labs/vectorization` |
| [LAB-XXX Tokenization](docs/labs/LAB-XXX-tokenization.md) | How is text split into numbered pieces before an AI model processes it? One fixed local tokenizer (`Microsoft.ML.Tokenizers` 3.0.0, `o200k_base`); no AI model runs. | Released in v0.2.0 (2026-11-30) as LAB-002; updated in v0.2.1 (2026-11-30); hidden in the app since v0.3.0 (2026-12-02) | Not in the app; its API (`POST /api/labs/tokenization/run`) still works |

## Requirements
| Tool | Version | Used for |
|---|---|---|
| .NET SDK | 10.0.402 or a later 10.0 feature band (pinned in `global.json`) | API and backend tests |
| Node.js | 24 (see `.nvmrc`) with npm 11 | Frontend |
| Docker Desktop (optional) | Docker Compose 2.17 or later (needed for `additional_contexts`) | Running everything with one command |

Claude Code is **not** required to build, run or test the project.

## Run locally without Docker
Open two terminals at the repository root.

Terminal 1, the API (listens on `http://127.0.0.1:5080`):
```bash
dotnet run --project src/backend/AiEngineeringLab.Api --launch-profile http
```

Terminal 2, the frontend (opens on `http://127.0.0.1:5173`, forwards `/api` to the API):
```bash
cd src/frontend
npm ci
npm run dev
```

Check the API directly: `curl http://127.0.0.1:5080/api/health` returns `{"status":"ok"}`. The footer of the web page shows the API status.

## Run with Docker Compose
```bash
docker compose up --build
```
Open `http://127.0.0.1:8080`. Stop with `docker compose down`. Only the web container is published, and only on `127.0.0.1`; the API is reachable through the web container at `/api`.

Sample texts in `datasets/` are bundled into the frontend at build time ([ADR-005](docs/decisions/ADR-005.md)). Compose passes the folder to the frontend build as a named additional context, so `datasets/` stays the only copy.

## Test and check
Backend (xUnit):
```bash
dotnet test src/backend/AiEngineeringLab.slnx
```

Frontend (Vitest, oxlint, TypeScript, production build):
```bash
cd src/frontend
npm test
npm run lint
npm run typecheck
npm run build
```

Compose file validation: `docker compose config --quiet`.

The same checks run in GitHub Actions (`.github/workflows/ci.yml`).

## Project structure
```
src/backend/AiEngineeringLab.Api      ASP.NET Core Minimal API, one folder per feature under Features/
src/backend/AiEngineeringLab.Api/Http Request reading and error responses shared by the labs
src/backend/AiEngineeringLab.Tests    xUnit tests, mirroring the API feature folders
src/frontend/src/app                  Application shell: routes, navigation, language selector, API status
src/frontend/src/features             One folder per page or lab (home, chunking, tokenization, vectorization)
src/frontend/src/lib                  Small shared helpers, such as sending lab requests and reading API errors
src/frontend/src/components/lab-layout Shared lab layout with the mandatory educational sections
src/frontend/src/i18n                 i18next setup and en-US / pt-BR translation files (common + one namespace per lab)
datasets/                             Sample texts; the single source of truth for lab samples
```

## Learning path
See [roadmap](docs/roadmap.md) and [first lab](docs/labs/LAB-001-chunking.md). All results must be reproducible, and simulations explicitly labeled.

## Languages
The application UI supports English (en-US) and Brazilian Portuguese (pt-BR). On the first visit it uses the browser language (any Portuguese variant becomes pt-BR; everything else becomes en-US). A choice made in the language selector is saved in the browser (`localStorage` key `ael.language`) and applied without reloading the page. Translations live in `src/frontend/src/i18n/locales/{en-US,pt-BR}/`; a test fails if the two languages do not have the same keys. Repository documentation is in English.

## Maintainer workflow
See [development workflow](docs/development-workflow.md) for the optional Claude Code commands.

## License and contributions
The license is pending (MIT is proposed; see [LICENSE-NOTE.md](LICENSE-NOTE.md)). An open-source license lets anyone use, study and fork the code; it does not make this a community-developed project. The maintainer researches, designs, implements and validates every lab. Feedback, corrections and reproductions are welcome; see [CONTRIBUTING.md](CONTRIBUTING.md).
