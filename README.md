# AI Engineering Lab
A personal learning journey into AI Engineering, shared publicly as local-first interactive experiments with reproducible results. It is written for software engineers who are also new to AI.

**Status:** v0.10.8 released (2026-12-25): the backend follows Clean Architecture, with one project per layer, and labs can share code; nothing changes in the labs ([release notes](docs/releases/v0.10.8.md)). v0.10.7 (2026-12-24): the backend uses external resources through interfaces, and tests check the architecture of every feature; nothing changes in the labs ([release notes](docs/releases/v0.10.7.md)). v0.10.6 (2026-12-24): the backend tests are separated into unit and integration tests, with one test file per class; nothing changes in the labs ([release notes](docs/releases/v0.10.6.md)). v0.10.5 (2026-12-23): the `Domain/` folder of each backend feature is organized around the concepts of the lab, and LAB-008 returns its own error when Ollama reports an impossible log probability ([release notes](docs/releases/v0.10.5.md)). v0.10.4 (2026-12-23): the `Application/` folder of each backend feature holds only classes that orchestrate, validators and background jobs, with no change in behaviour ([release notes](docs/releases/v0.10.4.md)). v0.10.3 (2026-12-23): the `Infrastructure/` folder of each backend feature is organized by external resource (`Database/`, `Ollama/` and `Files/`), with no change in behaviour ([release notes](docs/releases/v0.10.3.md)). v0.10.2 (2026-12-23): the backend code of every feature is organized into `Endpoints/`, `Application/`, `Domain/` and `Infrastructure/` folders, with no change in behaviour ([release notes](docs/releases/v0.10.2.md)). v0.10.1 (2026-12-22): the backend code of each lab that uses PostgreSQL, Ollama or files read at runtime keeps that access in its own `Infrastructure/` folder, with no change in behaviour ([release notes](docs/releases/v0.10.1.md)). v0.10.0 (2026-12-22): LAB-004 and LAB-005 share one Wikipedia corpus, `datasets/wikipedia`, and LAB-004 loads all of its 573 passages; a LAB-004 collection loaded before must be reset ([release notes](docs/releases/v0.10.0.md)). v0.9.1 (2026-12-22): one `docker compose up --build` starts every service and downloads the models ([release notes](docs/releases/v0.9.1.md)). The app shows [LAB-001 Introduction to Chunking](docs/labs/LAB-001-chunking.md) (released in v0.1.0, 2026-11-26; updated in v0.3.0), which was accepted by the maintainer after review and refinement, and [LAB-002 Text Vectorization](docs/labs/LAB-002-text-vectorization.md) (released in v0.3.0, 2026-12-02), which was accepted by the maintainer after three independent reviews. [LAB-006 Tokenization](docs/labs/LAB-006-tokenization.md) was accepted and released in v0.2.0 (2026-11-30) as LAB-002, and updated in v0.2.1 (2026-11-30). From v0.3.0 to v0.6.0 it was hidden in the app (as LAB-XXX). Since 2026-12-12 it is shown again as LAB-006, the first lab of Module 02 — Language Model Foundations, with a rewritten educational text; it was accepted by the maintainer on 2026-12-12 after three independent reviews and released in v0.7.0 (2026-12-12) ([release notes](docs/releases/v0.7.0.md); [renumbering](docs/roadmap.md#renumbering-of-2026-12-12)). [LAB-003 Text Embeddings](docs/labs/LAB-003-text-embeddings.md) (released in v0.4.0, 2026-12-03) was accepted by the maintainer after three independent reviews; it needs a local Ollama (see below). [LAB-004 Vector Search](docs/labs/LAB-004-vector-search.md) (released in v0.5.0, 2026-12-07, as LAB-004 Vector Database; renamed to Vector Search in v0.5.2, 2026-12-08, see the [roadmap](docs/roadmap.md#renaming-of-lab-004-on-2026-12-08)) was accepted by the maintainer after two independent reviews; it needs PostgreSQL, Ollama and a locally generated corpus (see below). v0.5.1 (2026-12-07) refined the educational text of LAB-001 to LAB-004 after a cross-lab review; no application code changed ([release notes](docs/releases/v0.5.1.md)). v0.5.2 (2026-12-08) renamed LAB-004 to Vector Search, with its route, API path, configuration section and database migration; a lab database prepared before must be reset ([release notes](docs/releases/v0.5.2.md)). [LAB-005 Hybrid Search](docs/labs/LAB-005-hybrid-search.md) (released in v0.6.0, 2026-12-11) was accepted by the maintainer after four independent reviews and closes Module 01 — Information Retrieval; it needs PostgreSQL, Ollama and a locally generated corpus (see below) ([release notes](docs/releases/v0.6.0.md)). [LAB-007 Token Embeddings and Contextualization](docs/labs/LAB-007-token-embeddings-contextualization.md), the second lab of Module 02, was accepted by the maintainer on 2026-12-15 after an independent review and a re-review, and released in v0.8.0 (2026-12-15) ([release notes](docs/releases/v0.8.0.md)); it needs the model files described below. [LAB-008 Language Model Inference](docs/labs/LAB-008-language-model-inference.md), the last lab of Module 02, was implemented on 2026-12-16, refined and reviewed, and accepted by the maintainer on 2026-12-21, and released in v0.9.0 (2026-12-22) ([release notes](docs/releases/v0.9.0.md)); [EXP-008](docs/experiments/EXP-008-language-model-inference.md) was executed on 2026-12-22 and approved by the maintainer; it needs Ollama and the `qwen3:4b` model (see below). Module 02 was restructured on 2026-12-14 ([roadmap](docs/roadmap.md#restructuring-of-module-02-on-2026-12-14)). See the renumberings of [2026-12-01](docs/roadmap.md#renumbering-of-2026-12-01) and [2026-12-12](docs/roadmap.md#renumbering-of-2026-12-12), the [changelog](CHANGELOG.md) and the [roadmap](docs/roadmap.md).

## Labs
| Lab | Question | Status | URL (local / Docker) |
|---|---|---|---|
| [LAB-001 Introduction to Chunking](docs/labs/LAB-001-chunking.md) | Where should a long document be cut into pieces, and what changes when it is cut differently? Introductory: three simplified strategies (fixed size, paragraphs, sentences), not every chunking strategy. | Released in v0.1.0; updated in v0.3.0 (2026-12-02) and v0.5.1 (2026-12-07) | `http://127.0.0.1:5173/labs/chunking` / `http://127.0.0.1:8080/labs/chunking` |
| [LAB-002 Text Vectorization](docs/labs/LAB-002-text-vectorization.md) | How can texts be represented as lists of numbers based on the words they contain? Simplified implementations of Bag of Words, word N-grams and TF-IDF; no AI model runs. | Released in v0.3.0 (2026-12-02); updated in v0.5.1 (2026-12-07) | `http://127.0.0.1:5173/labs/vectorization` / `http://127.0.0.1:8080/labs/vectorization` |
| [LAB-003 Text Embeddings](docs/labs/LAB-003-text-embeddings.md) | How can a text be represented by a list of numbers that reflects its meaning? A real local embedding model (EmbeddingGemma through Ollama) and cosine similarity between two texts. Needs Ollama (see below). | Released in v0.4.0 (2026-12-03); updated in v0.5.1 (2026-12-07) | `http://127.0.0.1:5173/labs/text-embeddings` / `http://127.0.0.1:8080/labs/text-embeddings` |
| [LAB-004 Vector Search](docs/labs/LAB-004-vector-search.md) | How can the vectors closest to a given vector be found efficiently among many stored ones? 573 Wikipedia passages (the corpus shared with LAB-005) embedded locally, stored in PostgreSQL with pgvector, and searched for a text you type with exact search, HNSW and IVFFlat. Needs PostgreSQL, Ollama and a locally generated corpus (see below). | Released in v0.5.0 (2026-12-07) as Vector Database; updated in v0.5.1 (2026-12-07); renamed to Vector Search in v0.5.2 (2026-12-08); shared corpus of 573 passages in v0.10.0 (2026-12-22) | `http://127.0.0.1:5173/labs/vector-search` / `http://127.0.0.1:8080/labs/vector-search` |
| [LAB-005 Hybrid Search](docs/labs/LAB-005-hybrid-search.md) | How can searching by words and searching by meaning be combined to find relevant passages? Lexical search (BM25), exact vector search and hybrid search (RRF) over 573 bilingual Wikipedia passages, with judged example searches. Needs PostgreSQL, Ollama and a locally generated corpus (see below). | Released in v0.6.0 (2026-12-11); corpus shared with LAB-004 in v0.10.0 (2026-12-22) | `http://127.0.0.1:5173/labs/hybrid-search` / `http://127.0.0.1:8080/labs/hybrid-search` |
| [LAB-006 Tokenization](docs/labs/LAB-006-tokenization.md) | How is text turned into the sequence of numbers that a language model receives? One fixed local tokenizer (`Microsoft.ML.Tokenizers` 3.0.0, `o200k_base`); no language model runs. First lab of Module 02. | Released in v0.2.0 (2026-11-30) as LAB-002; updated in v0.2.1 (2026-11-30); hidden from v0.3.0 to v0.6.0; reintroduced as LAB-006 on 2026-12-12; released in v0.7.0 (2026-12-12) | `http://127.0.0.1:5173/labs/tokenization` / `http://127.0.0.1:8080/labs/tokenization` |
| [LAB-007 Token Embeddings and Contextualization](docs/labs/LAB-007-token-embeddings-contextualization.md) | Does a language model represent the same token with the same numbers in every sentence? The table rows of two tokens and the vectors of the same token after the first 8 of 28 layers of Qwen3-0.6B-Base, calculated by the lab's own C# code. Needs the model files (see below). | Released in v0.8.0 (2026-12-15) | `http://127.0.0.1:5173/labs/token-embeddings` / `http://127.0.0.1:8080/labs/token-embeddings` |
| [LAB-008 Language Model Inference](docs/labs/LAB-008-language-model-inference.md) | How does a language model choose what to write next? One real generation by a local Qwen3 4B model through Ollama: the most likely next-token candidates at each step, the token chosen by greedy selection or sampling, and why the generation stopped. Last lab of Module 02. Needs Ollama and the `qwen3:4b` model (see below). | Released in v0.9.0 (2026-12-22); error handling fixed in v0.10.5 (2026-12-23) | `http://127.0.0.1:5173/labs/language-model-inference` / `http://127.0.0.1:8080/labs/language-model-inference` |

## Requirements
| Tool | Version | Used for |
|---|---|---|
| .NET SDK | 10.0.402 or a later 10.0 feature band (pinned in `global.json`) | API and backend tests |
| Node.js | 24 (see `.nvmrc`) with npm 11 | Frontend |
| Docker Desktop (recommended) | Docker Compose 2.17 or later (needed for `additional_contexts`). About 13 GB of free disk space for the images and models | Running everything with one command: API, frontend, Ollama with its models, PostgreSQL and the LAB-007 model files |
| Ollama 0.11.10 or later | Started by Compose (`ollama/ollama:0.40.19`), or a native install | LAB-003, LAB-004 and LAB-005 |
| Ollama 0.40.19 for LAB-008 | Same as above; the version LAB-008 was evaluated with. Earlier versions may not report token probabilities (`logprobs`), and no older minimum was verified | LAB-008 |
| PostgreSQL with pgvector | Started by Compose (`pgvector/pgvector:0.8.7-pg18`) | LAB-004 and LAB-005 |
| Node.js 24 for the corpus script | Same as the frontend | Preparing the Wikipedia corpus of LAB-004 and LAB-005 once (not done by Compose) |
| Qwen3-0.6B-Base model files | Revision `da87bfb608c14b7cf20ba1ce41287e8de496c0cd`, 1.2 GB, downloaded by Compose or once with Node.js 24 (see below) | LAB-007 |
| `qwen3:4b` Ollama model | Digest `359d7dd4bcda…`, 2.5 GB download, about 3.2 GB of memory when loaded, downloaded by Compose or with `ollama pull` (see below) | LAB-008 |

The other labs (LAB-001, LAB-002 and LAB-006) need none of the services or models; without Docker, they only need .NET and Node.js.

Claude Code is **not** required to build, run or test the project.

## Run with Docker Compose
One command builds and starts everything ([ADR-013](docs/decisions/ADR-013.md)):
```bash
docker compose up --build
```
Open `http://127.0.0.1:8080`. Stop with `docker compose down`. The web container is published only on `127.0.0.1:8080`, and PostgreSQL only on `127.0.0.1:55432` (so an API run on the host can use it too); the API is reachable through the web container at `/api`, and Ollama is not published.

**What the first start downloads.** Besides the images (on the development computer, `ollama/ollama:0.40.19` took 8.55 GB of disk and `pgvector/pgvector:0.8.7-pg18` 657 MB), two services that run at every start and then exit download the models that are missing:
- `ollama-init`: `embeddinggemma:300m-qat-q4_0` (239 MB, used under the Terms of Use linked from its [model card](https://gemma.ai/models/embeddinggemma/model-card-v1/)) and `qwen3:4b` (2.5 GB, Apache-2.0), into the `ollama-models` volume.
- `model-files-init`: the Qwen3-0.6B-Base files for LAB-007 (1.2 GB, Apache-2.0), into `models/qwen3-0.6b-base/`, with `prepare_model.mjs` (see [Model files for LAB-007](#model-files-for-lab-007)).

By starting the app with Compose, you download these models and accept their terms. None of them is part of this repository, and the API, the image builds and CI never download a model.

The app is usable while the downloads run; a lab whose model is not ready yet says that the model is missing. Follow them with:
```bash
docker compose logs -f ollama-init model-files-init
```
Later starts download nothing. `ollama-init` needs no internet access once both models are in the volume. `model-files-init` checks the size and SHA-256 of every LAB-007 file at every start, which reads the whole 1.2 GB again (78 s once on the development computer, Docker Desktop on Windows; the app is usable meanwhile). If a download fails, for example without internet access, the service stops with an error and the rest of the app keeps running; the next `docker compose up` tries again. With Docker Engine on Linux, the files written by `model-files-init` belong to `root`.

**What Compose does not do.** The database starts empty: LAB-004 and LAB-005 need the Wikipedia corpus they share, which you generate once (see [Wikipedia corpus for LAB-004 and LAB-005](#wikipedia-corpus-for-lab-004-and-lab-005)), and each lab prepares and loads its database only when you press its buttons.

Sample texts in `datasets/` are bundled into the frontend at build time ([ADR-005](docs/decisions/ADR-005.md)). Compose passes the folder to the frontend build as a named additional context, so `datasets/` stays the only copy.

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

This way, LAB-001, LAB-002 and LAB-006 work at once. The other labs need the services and models described in the next sections, installed natively or started with `docker compose up -d postgres` for the database.

## Ollama for LAB-003
LAB-003 asks a local [Ollama](https://ollama.com) for text embeddings with the model `embeddinggemma:300m-qat-q4_0` (239 MB). Docker Compose downloads it at startup (see [Run with Docker Compose](#run-with-docker-compose)); the API, the image builds and CI never pull a model. The model is used under the Terms of Use linked from its [model card](https://gemma.ai/models/embeddinggemma/model-card-v1/); it is not part of this repository. It runs on a CPU; no GPU is needed. Speed was not measured. The first comparison after Ollama starts is slower, because Ollama loads the model.

Without Docker: install Ollama 0.11.10 or later, then download the model once:
```bash
ollama pull embeddinggemma:300m-qat-q4_0
```
Ollama listens on `http://127.0.0.1:11434`, which is the API's default (`TextEmbeddings:OllamaBaseUrl` in `src/backend/AiEngineeringLab.Api/appsettings.json`).

With Docker Compose, Ollama and the model need no extra step. Only these two setups are supported: both native, or both in Compose. An API in Compose cannot reach an Ollama installed on the host at `127.0.0.1`.

If Ollama or the model is missing, LAB-003 shows an error with these instructions; the other labs keep working.

## PostgreSQL for LAB-004
LAB-004 stores Wikipedia passages and their embeddings in a local PostgreSQL with the [pgvector](https://github.com/pgvector/pgvector) extension (image `pgvector/pgvector:0.8.7-pg18`). Docker Compose starts it with the other services, and publishes it only on `127.0.0.1:55432`, so an API run on the host can reach it too. The API does not connect to it at startup; the other labs work without it.

Start only the database (for example to use it with the API run on the host):
```bash
docker compose up -d postgres
```

**Credentials.** The database name, user and password (`ai_lab` / `ai_lab` / `ai_lab_local`) are fixed local development values in `compose.yaml` and `appsettings.json`, by the maintainer's decision ([ADR-008](docs/decisions/ADR-008.md)). They are not secrets: the database is reachable only from this computer and holds only lab data. Do not reuse them anywhere else.

**Prepare the database.** In the lab, press "Prepare database": the API applies the EF Core migrations (it creates the `vector` extension and the tables). This happens only on that explicit action, never at startup. To create a new migration (maintainers only): `dotnet tool restore` and `dotnet ef migrations add <Name> --project src/backend/AiEngineeringLab.Infrastructure --startup-project src/backend/AiEngineeringLab.Api --context VectorSearchDbContext --output-dir PostgreSql/VectorSearch/Migrations`.

**Reset (deletes all LAB-004 records).** Stop the services and remove the database volume:
```bash
docker compose down
docker volume rm ai-engineering-lab_vector-search-data
```
Reset is needed when the stored passages come from another corpus version or another embedding model (the lab says so with `CORPUS_MISMATCH` or `EMBEDDING_MODEL_CHANGED`). Texts added with the first LAB-004 version (before the refinement of 2026-12-03, which removed "Add text") also stay in the volume and can appear in results without a title until you reset it. A database prepared before 2026-12-08, when LAB-004 was renamed from Vector Database to Vector Search, must also be reset: its migration was renamed, and its volume was called `vector-db-data` (remove it with `docker volume rm ai-engineering-lab_vector-db-data`). Local settings in the old `VectorDatabase` section must move to `VectorSearch`, and a corpus generated in `datasets/vector-database` could be moved unchanged to `datasets/vector-search`. Since 2026-12-22, LAB-004 uses the Wikipedia corpus shared with LAB-005 (see below): a collection loaded from the earlier LAB-004 corpus (10,000 passages, SHA-256 `14461009…`) must be reset. When the corpus files are present, the lab says so as soon as it opens (and "Load sample passages" is not offered); without them it cannot compare, and such a collection stays searchable.

## Wikipedia corpus for LAB-004 and LAB-005
LAB-004 and LAB-005 use the same corpus, kept in [datasets/wikipedia](datasets/wikipedia/README.md) so that later labs can reuse it ([ADR-014](docs/decisions/ADR-014.md)): 573 short passages from 200 Wikipedia articles (100 English, 100 Portuguese, ten subjects), each article pinned to one revision. LAB-004 loads all 573; LAB-005 loads all 573 and also uses the example searches in the same folder. The generated files are **not** in the repository and are not redistributed: they are ignored by Git, and each learner generates them locally once. The app never downloads them.

From the repository root:
```bash
npm --prefix datasets/wikipedia ci
node datasets/wikipedia/prepare_corpus.mjs
```
The script needs internet access the first time: it downloads the HTML of the pinned revisions into `datasets/wikipedia/raw/` (about 90 MB, ignored by Git), then writes `corpus.jsonl` and `manifest.json`. It refuses to overwrite them. With the same `raw/` folder, `node datasets/wikipedia/prepare_corpus.mjs --offline` regenerates the same `corpus.jsonl` without network access. The corpus generated on 2026-12-09 has the SHA-256 `350fa3f999b8701db9522c71f33941b124c038f121da8fdf7be1198228b42430`; both labs check the file against its `manifest.json`. The API reads the folder configured as `VectorSearch:CorpusDirectory` and `HybridSearch:CorpusDirectory` (host default of both: `datasets/wikipedia`); Compose mounts `datasets/wikipedia` read-only into the API container ([ADR-007](docs/decisions/ADR-007.md)). Details and the self-test: [datasets/wikipedia/SETUP.md](datasets/wikipedia/SETUP.md).

A corpus generated in `datasets/hybrid-search` before 2026-12-22 can be moved unchanged to `datasets/wikipedia` (`corpus.jsonl`, `manifest.json` and `raw/`): its SHA-256 is the same, so a LAB-005 database loaded from it keeps working. The earlier LAB-004 corpus in `datasets/vector-search` is no longer used and can be deleted; its script is in the repository history up to v0.9.1.

**Loading the passages in LAB-004.** In the lab, press "Load sample passages"; every passage of the corpus is loaded. The API loads them in the background ([ADR-009](docs/decisions/ADR-009.md)): it embeds 32 passages per Ollama call (`embeddinggemma:300m-qat-q4_0`, document instruction `title: none | text:`), stores each batch as soon as it is ready and, after the last passages, builds the HNSW and IVFFlat indexes. The page shows the progress; you can close it and come back, or cancel and continue later from the stored passages. Search is unavailable while the loading runs. The progress is kept only in the API's memory: stopping the API stops the loading, and the stored passages stay. LAB-004's loading of the 573 passages has not been timed yet; LAB-005 embeds the same passages with the same model in about 7 minutes on the development computer. Speed depends on your computer. The batch size and time limits are the `VectorSearch` options `SeedBatchSize`, `SeedTimeout` and `IndexBuildTimeout`.

## LAB-005: database, corpus and example searches
LAB-005 uses the same PostgreSQL and Ollama as LAB-004 (see above), with its own settings section `HybridSearch` in `appsettings.json` (Compose: `HybridSearch__*` variables). Everything it stores lives in its own PostgreSQL schema, `hybrid_search`, including its migration history; LAB-004's tables are never read or changed.

**Prepare the database.** In the lab, press "Prepare database": the API applies only LAB-005's migrations, in the schema `hybrid_search`. Preparing LAB-004 and LAB-005 in either order keeps both migration histories. To create a new migration (maintainers only): `dotnet tool restore` and `dotnet ef migrations add <Name> --project src/backend/AiEngineeringLab.Infrastructure --startup-project src/backend/AiEngineeringLab.Api --context HybridSearchDbContext --output-dir PostgreSql/HybridSearch/Migrations`. Preparing both labs at the same moment can fail once (both create the `vector` extension); press "Prepare database" again.

**Reset LAB-005 only.** Drop its schema; LAB-004's data stays:
```bash
docker compose exec postgres psql -U ai_lab -d ai_lab -c "DROP SCHEMA hybrid_search CASCADE;"
```
With PostgreSQL started on the host instead, run the same `DROP SCHEMA hybrid_search CASCADE;` with `psql` against `127.0.0.1:55432`. Removing the `vector-search-data` volume (see above) resets **both** labs. Reset is needed when the lab reports `CORPUS_MISMATCH` or `EMBEDDING_MODEL_CHANGED`.

### Corpus for LAB-005
LAB-005 uses the [Wikipedia corpus shared with LAB-004](#wikipedia-corpus-for-lab-004-and-lab-005); generate it once with the steps above.

**Example searches.** `datasets/wikipedia/evaluation_queries.json` (committed; no Wikipedia text) holds 20 example searches and the project's relevance judgments, frozen for the corpus above. They were judged in one step, over the passages of each example's subject; the second step of the specification (pooling the methods' results) was waived by the maintainer on 2026-12-11. The API reads it from the same folder on every status and search request. If it is missing, invalid, judged for another corpus, or names a passage that is not stored, the lab says why, and the search still works without measures.

**Loading.** After "Prepare database", press "Load sample passages": the API embeds every passage in the background, in batches of 32 (about 7 minutes on the development computer). It can be cancelled and continued; the search appears when every passage is stored. A loading in LAB-004 and a search in LAB-005 use the same Ollama, and there is no lock shared between labs: while LAB-004 loads, a LAB-005 search can fail with `EMBEDDING_TIMEOUT`; while LAB-005 loads, LAB-004's timed searches run on a busy computer. Wait for one loading to finish before using the other lab.

## Model files for LAB-007
LAB-007 reads the files of [Qwen/Qwen3-0.6B-Base](https://huggingface.co/Qwen/Qwen3-0.6B-Base) (Apache-2.0) at one pinned revision and runs the first 8 of its 28 layers with the lab's own C# code ([ADR-010](docs/decisions/ADR-010.md)). It needs neither Ollama nor PostgreSQL. Docker Compose runs the script below at every start (service `model-files-init`, see [Run with Docker Compose](#run-with-docker-compose)). Without Docker, download the files once (1.2 GB; internet access only for this step):
```bash
node models/qwen3-0.6b-base/prepare_model.mjs
```
The script needs no npm packages. It downloads each file listed in `models/qwen3-0.6b-base/manifest.json` from Hugging Face, checks its size and SHA-256, and only then moves it into place; files that already match are kept. `node models/qwen3-0.6b-base/prepare_model.mjs --check` checks the files without network access. The files stay in `models/qwen3-0.6b-base/` and are ignored by Git; `LICENSE` is downloaded with them. The API reads the folder configured as `TokenEmbeddings:ModelDirectory` (host default: `models/qwen3-0.6b-base`); Compose mounts it read-only into the API, and writable only into `model-files-init`. The API never downloads anything and starts without the files; LAB-007 then shows how to get them.

**Memory and CPU.** The first "Run" that reaches the layers (the `run-layers` request) loads layers 0 to 7 (about 240 MiB of weights) into the API process, where they stay until the API stops (`docker compose restart api` frees them); the embedding table is read row by row and never loaded whole. One calculation runs at a time, with 2 threads (`TokenEmbeddings:MaxDegreeOfParallelism`), and a request stops after 50 s (`TokenEmbeddings:Timeout`). While it runs it competes for the CPU with Ollama, so LAB-003 to LAB-005 can be slower at the same moment. Tested on win-x64 and linux-x64; arm64 is not validated. **Slow disks:** the first load reads the layers from the model files. In the v0.8.0 release check (2026-12-15, Docker Desktop on Windows, a laptop at 1.3 GHz), Docker read the mounted files at about 3–18 MB/s, and while reading was slow the first `run-layers` request stopped at the 50 s limit (`COMPUTATION_TIMEOUT`) three times in a row: a stopped load keeps nothing, so each retry starts again. Once reads were faster, the load took 23 s. If the first run keeps stopping, raise the limit, for example `TokenEmbeddings__Timeout=00:03:00` in the `api` environment of `compose.yaml` (or `TokenEmbeddings:Timeout` in `appsettings.json` outside Docker).

**Run the API in Release for LAB-007 outside Docker.** The command above (`dotnet run ... --launch-profile http`) builds in Debug, where this calculation is several times slower: on the development computer (throttled to 1.3 GHz), a 29-token sentence took 37–50 s in Debug, reaching the 50 s limit, against 5–7 s in Release. Docker Compose always builds in Release. Outside Docker, use:
```bash
dotnet run -c Release --project src/backend/AiEngineeringLab.Api --launch-profile http
```

## Ollama model for LAB-008
LAB-008 asks the same local Ollama to continue a short text with the model `qwen3:4b` ([ADR-012](docs/decisions/ADR-012.md)). The lab was evaluated with the artifact whose digest is `359d7dd4bcdab3d86b87d73ac27966f4dbb9f5efdfcc75d34a8764a09474fae7` on Ollama 0.40.19: Qwen3-4B-Thinking-2507, Q4_K_M, Apache-2.0 ([model card](https://huggingface.co/Qwen/Qwen3-4B-Thinking-2507)). It is a 2.5 GB download and uses about 3.2 GB of memory when loaded, on a CPU (no GPU needed). Docker Compose downloads it at startup (service `ollama-init`, see [Run with Docker Compose](#run-with-docker-compose)). With a native Ollama, download it once:
```bash
ollama pull qwen3:4b
```
Tags can move to other files. Each run reads the installed digest; if it is not the evaluated one, the page shows a notice and still runs. Check with `docker compose exec ollama ollama list` (ID `359d7dd4bcda`).

**Time.** One run is one request with a 300-second budget (`LanguageModelInference:Timeout`), which includes loading the model; nginx waits up to 330 s for this route only. The first run after Ollama starts loads the model and can take minutes: on the development computer (CPU only, Compose, 2026-12-16) one cold run of 4 new tokens took 100.8 s (91.4 s of loading), and a warm run of 8 tokens took 4.5 s. In the feasibility spike (2026-12-15), under host memory pressure, a cold load took 217.6 s and generation ran at 0.2–1.9 tokens per second. These are single observations, not benchmarks. If the budget runs out, the page says so; the next run is usually faster because the model stays loaded for a few minutes. Cancel (or leaving the page) stops the generation in Ollama. A LAB-008 run and the embedding labs slow each other down.

## Test and check
Backend (xUnit):
```bash
dotnet test src/backend/AiEngineeringLab.slnx
```

To run one kind of test, use `--filter FullyQualifiedName~Tests.Unit.` or `--filter FullyQualifiedName~Tests.Integration.`. The second one includes the opt-in tests below, which are skipped without their variables ([ADR-020](docs/decisions/ADR-020.md)).

Frontend (Vitest, oxlint, TypeScript, production build):
```bash
cd src/frontend
npm test
npm run lint
npm run typecheck
npm run build
```

The backend tests never need Ollama: they replace it with a test double. Three opt-in tests check the real integration (model name, 768 dimensions, finite values, identical texts, the longest allowed input) and are skipped unless `AI_LAB_OLLAMA_URL` is set. The longest-input test uses a 2-minute time limit, so it shows that the model accepts that input, not that the app's 45-second limit is enough for it:
```bash
AI_LAB_OLLAMA_URL=http://127.0.0.1:11434 dotnet test src/backend/AiEngineeringLab.slnx --filter Category=Ollama
```
(PowerShell: `$env:AI_LAB_OLLAMA_URL='http://127.0.0.1:11434'; dotnet test src/backend/AiEngineeringLab.slnx --filter Category=Ollama`.)

The same filter also runs two LAB-008 opt-in tests, which need `qwen3:4b` and can take minutes on the first run. They check the structure of a real trace (bounded steps, valid probabilities, pieces that rebuild the generated text), never its wording or numbers. In Compose, Ollama publishes no port, so these tests need a native Ollama. The default LAB-008 tests replace Ollama with a test double and synthetic traces.

The LAB-004 and LAB-005 backend tests never need PostgreSQL or Ollama: the database address points to a closed port and Ollama is a test double. Opt-in tests (three for LAB-004, seven for LAB-005) run each lab against a real PostgreSQL with pgvector (it creates and drops its own temporary database, so lab data is not touched; Ollama is still a test double with invented vectors). It is skipped unless `AI_LAB_POSTGRES_URL` is set, and never runs in CI:
```bash
AI_LAB_POSTGRES_URL='Host=127.0.0.1;Port=55432;Database=ai_lab;Username=ai_lab;Password=ai_lab_local' dotnet test src/backend/AiEngineeringLab.slnx --filter Category=Postgres
```

The LAB-007 backend tests never need the 1.2 GB weights or Python: they use the committed Qwen tokenizer files, token IDs from the reference tokenizer and a tiny random checkpoint with the Qwen3 architecture, with hidden states produced by PyTorch ([fixtures](src/backend/AiEngineeringLab.Tests/Fixtures/TokenEmbeddings/README.md)). Four opt-in tests compare the lab's calculation with the real model's reference states and check the causal rule on the real model. They are skipped unless `AI_LAB_QWEN3_MODEL_DIR` points to the downloaded folder, and never run in CI:
```bash
AI_LAB_QWEN3_MODEL_DIR="$PWD/models/qwen3-0.6b-base" dotnet test src/backend/AiEngineeringLab.slnx --filter Category=Qwen3Model
```
(PowerShell: `$env:AI_LAB_QWEN3_MODEL_DIR="$PWD\models\qwen3-0.6b-base"; dotnet test src/backend/AiEngineeringLab.slnx --filter Category=Qwen3Model`.)

Compose file validation: `docker compose config --quiet`.

The same checks run in GitHub Actions (`.github/workflows/ci.yml`).

Releases are published by `.github/workflows/release.yml` after a release pull request is merged into `main`: it waits for the maintainer's approval, runs the checks again and creates the tag and the GitHub release from `docs/releases/vX.Y.Z.md`. It needs a one-time repository setting, an environment named `release` with a required reviewer; see [ADR-006](docs/decisions/ADR-006.md).

## Project structure
```
src/backend/AiEngineeringLab.Domain          Algorithms, concepts and rules, in folders by lab or concept (ADR-022)
src/backend/AiEngineeringLab.Application     Use cases and validators of each lab, reusable capabilities and the interfaces of external access
src/backend/AiEngineeringLab.Infrastructure  PostgreSQL, Ollama and the files read at runtime
src/backend/AiEngineeringLab.Api             ASP.NET Core Minimal API: endpoints and contracts in Features/<Lab>/, shared HTTP code in Http/
src/backend/AiEngineeringLab.Tests           xUnit tests: Unit/ and Integration/, with the folders of the projects, TestSupport/ and Fixtures/ (ADR-020), and Unit/Architecture/ for the rules between layers
src/frontend/src/app                  Application shell: routes, navigation, language selector, API status
src/frontend/src/features             One folder per page or lab (home, chunking, tokenization, vectorization, text-embeddings, vector-search, hybrid-search, token-embeddings)
src/frontend/src/lib                  Small shared helpers, such as sending lab requests and reading API errors
src/frontend/src/components/lab-layout Shared lab layout with the mandatory educational sections
src/frontend/src/i18n                 i18next setup and en-US / pt-BR translation files (common + one namespace per lab)
datasets/                             Sample texts; the single source of truth for lab samples
datasets/wikipedia                  Wikipedia corpus shared by LAB-004 and LAB-005 (ADR-014): scripts, article selection and LAB-005's example searches; generated files stay local (ignored by Git)
models/qwen3-0.6b-base              LAB-007 model download script and manifest; the downloaded files stay local (ignored by Git)
```

## Learning path
See [roadmap](docs/roadmap.md) and [first lab](docs/labs/LAB-001-chunking.md). All results must be reproducible, and simulations explicitly labeled.

## Languages
The application UI supports English (en-US) and Brazilian Portuguese (pt-BR). On the first visit it uses the browser language (any Portuguese variant becomes pt-BR; everything else becomes en-US). A choice made in the language selector is saved in the browser (`localStorage` key `ael.language`) and applied without reloading the page. Translations live in `src/frontend/src/i18n/locales/{en-US,pt-BR}/`; a test fails if the two languages do not have the same keys. Repository documentation is in English.

## Maintainer workflow
See [development workflow](docs/development-workflow.md) for the optional Claude Code commands.

## License and contributions
The license is pending (MIT is proposed; see [LICENSE-NOTE.md](LICENSE-NOTE.md)). An open-source license lets anyone use, study and fork the code; it does not make this a community-developed project. The maintainer researches, designs, implements and validates every lab. Feedback, corrections and reproductions are welcome; see [CONTRIBUTING.md](CONTRIBUTING.md).
