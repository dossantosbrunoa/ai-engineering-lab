# Roadmap
v0.1.0 (LAB-001), v0.2.0 (Tokenization, released as LAB-002, later called LAB-XXX and now LAB-006) v0.2.1 (roadmap reorder and Tokenization corrections), v0.3.0 (LAB-002 Text Vectorization, 2026-12-02), v0.4.0 (LAB-003 Text Embeddings, 2026-12-03) v0.5.0 (LAB-004 Vector Database, 2026-12-07) v0.5.1 (educational refinement of LAB-001 to LAB-004, 2026-12-07) v0.5.2 (LAB-004 renamed to Vector Search, 2026-12-08) v0.6.0 (LAB-005 Hybrid Search, 2026-12-11), v0.7.0 (LAB-006 Tokenization, 2026-12-12) v0.8.0 (LAB-007 Token Embeddings and Contextualization, 2026-12-15), v0.9.0 (LAB-008 Language Model Inference, 2026-12-22) v0.9.1 (one Docker Compose command starts every service and downloads the models, 2026-12-22) v0.10.0 (one Wikipedia corpus shared by LAB-004 and LAB-005, 2026-12-22) v0.10.1 (backend `Infrastructure/` folders, no change in behaviour, 2026-12-22), v0.10.2 (four folders inside each backend feature, no change in behaviour, 2026-12-23), v0.10.3 (subfolders by external resource inside the backend `Infrastructure/` folders, no change in behaviour, 2026-12-23), v0.10.4 (orchestrating classes in the backend's `Application/` folders, no change in behaviour, 2026-12-23), v0.10.5 (domain concepts in the backend `Domain/` folders and an error fix in LAB-008, 2026-12-23), v0.10.6 (backend unit and integration tests in separate folders, no change in behaviour, 2026-12-24), v0.10.7 (interfaces for external access and architecture tests, no change in behaviour, 2026-12-24) and v0.10.8 (Clean Architecture in the backend, no change in behaviour, 2026-12-25) are released. LAB-002 was accepted by the maintainer on 2026-12-02 and LAB-003 on 2026-12-03, each after three independent reviews, and LAB-004 on 2026-12-07 after two. LAB-005 was accepted by the maintainer on 2026-12-11, after four independent reviews. Tokenization returns as LAB-006, the first lab of Module 02; it was accepted by the maintainer on 2026-12-12, after three independent reviews, and released in v0.7.0 (2026-12-12). LAB-007 Token Embeddings and Contextualization was accepted by the maintainer on 2026-12-15, after an independent review and a re-review, and released in v0.8.0 (2026-12-15). LAB-008 Language Model Inference was accepted by the maintainer on 2026-12-21, after an independent review whose findings were all fixed, and released in v0.9.0 (2026-12-22); it closes Module 02. The later labs are planned and not implemented. Each minor release delivers one lab. Lab numbers no longer match release numbers: see [Renumbering of 2026-12-01](#renumbering-of-2026-12-01) and [Renumbering of 2026-12-12](#renumbering-of-2026-12-12). Module 02 was restructured on 2026-12-14: see [Restructuring of Module 02 on 2026-12-14](#restructuring-of-module-02-on-2026-12-14). LAB-004 was renamed from Vector Database to Vector Search on 2026-12-08, after v0.5.1: see [Renaming of LAB-004 on 2026-12-08](#renaming-of-lab-004-on-2026-12-08). The labs are grouped in thematic modules since 2026-12-08: see [Modules](#modules). The scope of LAB-005 changed from Semantic Search to Hybrid Search on 2026-12-08: see [Scope revision of LAB-005 on 2026-12-08](#scope-revision-of-lab-005-on-2026-12-08).

| Release | Lab | Module | Practical question | Status |
|---|---|---|---|---|
| v0.1 | LAB-001 Introduction to Chunking | 01 | How can a text be split into smaller fragments? | Released 2026-11-26 (v0.1.0); updated in v0.3.0 (2026-12-02) and v0.5.1 (2026-12-07) |
| v0.2 | Tokenization (LAB-002 then; LAB-XXX from 2026-12-01; LAB-006 since 2026-12-12) | None then | How is text split into numbered pieces before an AI model processes it? | Released in v0.2.0 (2026-11-30) as LAB-002; updated in v0.2.1 (2026-11-30). Hidden in the app from v0.3 to v0.6; reintroduced as LAB-006 (row v0.7) |
| v0.3 | LAB-002 Text Vectorization | 01 | How can texts be represented as lists of numbers based on the words they contain? | Released in v0.3.0 (2026-12-02); updated in v0.5.1 (2026-12-07) |
| v0.4 | LAB-003 Text Embeddings | 01 | How can a text be represented by a list of numbers that reflects its meaning? | Released in v0.4.0 (2026-12-03); updated in v0.5.1 (2026-12-07) |
| v0.5 | LAB-004 Vector Search | 01 | How can the vectors closest to a given vector be found efficiently among many stored ones? | Released in v0.5.0 (2026-12-07) as LAB-004 Vector Database; updated in v0.5.1 (2026-12-07); renamed to Vector Search in v0.5.2 (2026-12-08); updated in v0.10.0 (2026-12-22) |
| v0.6 | LAB-005 Hybrid Search | 01 | How can searching by words and searching by meaning be combined to find relevant passages? | Released in v0.6.0 (2026-12-11); scope revised on 2026-12-08; updated in v0.10.0 (2026-12-22) |
| v0.7 | LAB-006 Tokenization (reintroduction) | 02 | How is text turned into the sequence of numbers that a language model receives? | Released in v0.7.0 (2026-12-12); accepted 2026-12-12 |
| v0.8 | LAB-007 Token Embeddings and Contextualization | 02 | Does a language model represent the same token with the same numbers in every sentence? | Released in v0.8.0 (2026-12-15); accepted 2026-12-15 |
| v0.9 | LAB-008 Language Model Inference | 02 (provisional) | How does a trained model generate text, one token at a time? | Released in v0.9.0 (2026-12-22); accepted 2026-12-21; error handling fixed in v0.10.5 (2026-12-23) |

Language Modeling and Training (LAB-008 until 2026-12-14) is deferred, with no number or release: see [Restructuring of Module 02 on 2026-12-14](#restructuring-of-module-02-on-2026-12-14).

The practical questions summarize each lab's topic; each lab's final subtitle is defined in its specification. The dated changes below use the lab numbers of their time. Roadmap updated by the maintainer on 2026-11-29: Token-based Chunking is no longer a lab of its own, and Context Window and LLM Playground are no longer planned as labs. Reordered by the maintainer on 2026-11-30: Token Embeddings moved from LAB-004 to LAB-007, after Semantic Search, and Text Embeddings, Vector Database and Semantic Search each moved one position earlier. The path now goes from representing whole texts to storing and searching them before it looks inside language models. The LAB-003 question no longer mentions comparing texts.

## Restructuring of Module 02 on 2026-12-14

On 2026-12-14, after an isolated feasibility spike and before the planning of LAB-007 was approved, the maintainer restructured the planned labs of Module 02.

| Until 2026-12-14 | Since 2026-12-14 | Planned release |
|---|---|---|
| LAB-007 Token Embeddings | **LAB-007 Token Embeddings and Contextualization** | v0.8.0 |
| LAB-008 Language Modeling and Training | Deferred: no number or release | — |
| LAB-009 Language Model Inference | **LAB-008 Language Model Inference** | v0.9.0 |

- **Why:** the spike found that a lab can show both a token's row in the model's table and the vectors after the first layers of a real model (Qwen3-0.6B-Base), with code written for the project. It also found that the training of a model small enough to train locally cannot explain the table of the real model that LAB-007 inspects. Merging token embeddings and contextualization keeps LAB-006's question ("how a model turns IDs into internal numerical representations") in one lab. Training is explained in LAB-007 as a concept only: where the numbers come from, not how training works.
- **LAB-007's question** is now its approved subtitle. The earlier question ("numbers that reflect how it is used") suggested that the vectors group tokens by meaning, which the spike did not show consistently.
- **LAB-008 Language Model Inference** keeps the question of the former LAB-009 and is expected to use Ollama. Its scope is decided by its own `/plan-lab`.
- **Training** may come back later as its own topic. A return would need its own planning.
- **LAB-006** keeps its scope. Its About text changes in two sentences when LAB-007 is implemented (the name of the next lab, and no promise of a lab about how a model learns), as recorded in the [LAB-007 specification](labs/LAB-007-token-embeddings-contextualization.md#changes-to-earlier-labs-and-documents). Architecture: [ADR-010](decisions/ADR-010.md).
- **History stays valid:** release notes and dated records keep the numbers and names of their time. "LAB-008" meant Language Modeling and Training from 2026-12-12 to 2026-12-14 and means Language Model Inference since then; "LAB-009" is not used now.

## Renumbering of 2026-12-12

On 2026-12-12, after Module 01 was completed with LAB-005 in v0.6.0, the maintainer brought Tokenization back as **LAB-006**, the first lab of Module 02 — Language Model Foundations, planned for v0.7.0, and moved the planned labs of Module 02 one position later.

| Before (2026-12-01 to 2026-12-12) | Now | Lab | Planned release |
|---|---|---|---|
| LAB-XXX (hidden) | **LAB-006** | Tokenization | v0.7.0 |
| LAB-006 | **LAB-007** | Token Embeddings | v0.8.0 |
| LAB-007 | **LAB-008** | Language Modeling and Training | v0.9.0 |
| LAB-008 | **LAB-009** | Language Model Inference | v0.10.0 |

- **Why:** Module 01 explored how text can be prepared, represented and retrieved, using AI models without looking inside them. Module 02 looks at how language models process text internally, and tokenization, turning text into the sequence of token IDs a model receives, is its first step. The lab's code, API, samples and tests did not change; its educational text was rewritten for this position (see the [LAB-006 specification](labs/LAB-006-tokenization.md#reintroduced-as-lab-006-2026-12-12)).
- **History stays valid:** Tokenization was released in v0.2.0 as LAB-002, updated in v0.2.1, and called LAB-XXX while hidden from 2026-12-01. Its reintroduction does not invalidate those releases or the results of EXP-002. Release notes, changelog sections, dated decisions and dated records keep the numbers of their time; only their links follow the renamed specification file (`docs/labs/LAB-006-tokenization.md`, before `LAB-XXX-tokenization.md`).
- **Same number, different labs over time:** "LAB-006" meant Vector Database in the roadmap of 2026-11-29, Semantic Search from 2026-11-30 to 2026-12-01, Token Embeddings from 2026-12-01 to 2026-12-12 and Tokenization since 2026-12-12. LAB-007 to LAB-009 now have the numbers they had before 2026-12-01. Read a lab number with the date of the record that uses it.
- **Not a plan of the later labs:** LAB-007 to LAB-009 keep their topics and order, but their scope, feasibility and releases are still decided by their own `/plan-lab`. They are not shown in the app.
- **Experiments** keep their numbers: EXP-002 investigates LAB-006 (then LAB-002).

## Renumbering of 2026-12-01

*(Record of 2026-12-01. Since 2026-12-12, Tokenization is LAB-006 and the labs after it have new numbers: see [Renumbering of 2026-12-12](#renumbering-of-2026-12-12).)*

The maintainer hid the Tokenization lab, because its topic will be covered much later, and renumbered the labs after it. The release numbers did not change, because v0.2 is already released.

| Before | Now | Lab |
|---|---|---|
| LAB-001 | LAB-001 | Introduction to Chunking |
| LAB-002 | **LAB-XXX** | Tokenization |
| LAB-003 | **LAB-002** | Text Vectorization (before: Classical Text Vectorization) |
| LAB-004 | **LAB-003** | Text Embeddings |
| LAB-005 | **LAB-004** | Vector Database (Vector Search since 2026-12-08) |
| LAB-006 | **LAB-005** | Semantic Search (Hybrid Search since 2026-12-08) |
| LAB-007 | **LAB-006** | Token Embeddings |
| LAB-008 | **LAB-007** | Language Modeling and Training |
| LAB-009 | **LAB-008** | Language Model Inference |

- **LAB-XXX** is the name of the Tokenization lab until it has a new position. Its code, API, translations and tests stay in the repository, and its tests still run. The app does not show it in the menu or on the home page, and `/labs/tokenization` shows "Page not found". Its API still works. To show the lab again, remove `hidden: true` from its entry in `src/frontend/src/app/labs.ts`, after the checks listed in its [specification](labs/LAB-006-tokenization.md#hidden-since-2026-12-01) (done on 2026-12-12).
- **Old numbers:** published release notes, the changelog sections of v0.2.0 and v0.2.1, the EXP-002 script and data, and dated records of the old roadmap keep the numbers of their time, because they describe published versions and past decisions.
- **Experiments** keep their numbers. EXP-002 investigates LAB-XXX, and EXP-003 investigates LAB-002.

## Renaming of LAB-004 on 2026-12-08

The maintainer renamed LAB-004 from Vector Database to Vector Search on 2026-12-08, after v0.5.1 and before the planning of LAB-005, and released the change in v0.5.2 (2026-12-08). Vector search, finding the stored vectors closest to the vector of a search, is the lab's subject; the vector database, which stores the vectors and runs that search, and vector indexes remain concepts it covers. The lab's scope, algorithms, corpus, tables and experiment results did not change. On the same day, by the maintainer's decision, the technical names were renamed too (the route `/labs/vector-search`, the API path `/api/labs/vector-search`, the `VectorSearch` slice and configuration, the migration, the Compose volume, the dataset folder `datasets/vector-search` and the files of the specification and of EXP-005); a lab database prepared before must be reset. See the [LAB-004 specification](labs/LAB-004-vector-search.md#renaming-of-2026-12-08-vector-database-to-vector-search). Release notes, changelog sections and the dated records in this file keep the names of their time.

## Scope revision of LAB-005 on 2026-12-08

The maintainer replaced the planned scope of LAB-005, Semantic Search, with **Hybrid Search** on 2026-12-08 (the pt-BR title also stays in English, like LAB-002 to LAB-004), before its planning. The identifier, the planned release (v0.6.0), the module and the role of closing Module 01 did not change.

- **Previous direction** (approved on 2026-12-08, now replaced): query rewriting with a Qwen3 model; vector retrieval with EmbeddingGemma and PostgreSQL/pgvector; semantic reranking with Qwen3-Reranker; evaluation of retrieval relevance.
- **Why:** isolated feasibility spikes found that these approaches add technical complexity and computational cost out of proportion to this stage of the project. The pinned Ollama could not return valid scores for the specialized reranker. Running it through `llama-server` matched the manufacturer's reference, but needed a GGUF conversion and a second inference process, and was slow on CPU. Small generative models either changed the meaning of queries (`qwen3:0.6b`) or rarely changed them (`qwen3:1.7b`), and listwise reranking with `qwen3:1.7b` mostly kept the order it received. The spikes were run outside the repository and their reports are not versioned. The [LAB-005 specification](labs/LAB-005-hybrid-search.md#scope-revision-of-2026-12-08) summarizes them.
- **New direction** (approved conceptual direction, not a specification): lexical search, vector search, hybrid search, rank fusion and retrieval relevance evaluation. Algorithms initially considered: BM25 for lexical retrieval, exact vector search with EmbeddingGemma and PostgreSQL/pgvector, and Reciprocal Rank Fusion (RRF) to combine the rankings. The existing infrastructure is reused, with no new AI models, inference runtimes or Docker services. Implementation, parameters, interface, metrics and experimental criteria are decided by `/plan-lab LAB-005`.
- **Postponed, not discarded:** query rewriting and semantic reranking move to a later stage about advanced retrieval and Retrieval-Augmented Generation (see the later topics below), with no number, release or order yet.
- **Files:** the specification, EXP-006 and the corpus plan were renamed to `docs/labs/LAB-005-hybrid-search.md`, `docs/experiments/EXP-006-hybrid-search.md` and `datasets/hybrid-search/`. EXP-006 keeps its number. Release notes, changelog sections and the dated records in this file keep the names of their time.

## Shared Wikipedia corpus of 2026-12-22

The maintainer decided on 2026-12-22 that every lab that uses Wikipedia articles uses one corpus, kept in `datasets/wikipedia` for later labs and other solutions of the project ([ADR-014](decisions/ADR-014.md)). It is LAB-005's corpus (573 passages from 200 pinned revisions), the faster one to generate and to load, moved unchanged from `datasets/hybrid-search`. LAB-004 stopped using its own 10,000-passage corpus and now loads all 573 passages, with no size choice; with so few passages, the collection cannot show the benefit of indexes at scale, a limitation the maintainer accepted (its text first predicted no speed advantage, which the measurements of the v0.10.0 smoke test did not confirm, and was corrected the same day). The database structure did not change. A later lab that needs Wikipedia passages reads the same folder and follows the rules of [datasets/wikipedia/README.md](../datasets/wikipedia/README.md#consumers-and-contract).

## Modules

On 2026-12-08, the maintainer grouped the labs in thematic modules. A module groups labs about one theme in the learning path. It is not a course: there are no module routes, progress tracking, locked content or certificates, and modules do not affect release versions (each new lab is still one minor release). The app shows the modules on the home page and in the side menu; the grouping comes from `src/frontend/src/app/labs.ts`.

| Module | Labs | Status |
|---|---|---|
| **Module 01 — Information Retrieval** (pt-BR: Recuperação de Informações) | LAB-001 Introduction to Chunking, LAB-002 Text Vectorization, LAB-003 Text Embeddings, LAB-004 Vector Search, LAB-005 Hybrid Search | Complete: LAB-001 to LAB-005 are released, the last one in v0.6.0 (2026-12-11), after the maintainer accepted LAB-005 on 2026-12-11. |
| **Module 02 — Language Model Foundations** (pt-BR: Fundamentos dos Modelos de Linguagem) | LAB-006 Tokenization; LAB-007 Token Embeddings and Contextualization; LAB-008 Language Model Inference (implemented on 2026-12-16, awaiting manual evaluation) | In progress since 2026-12-12: LAB-006 is shown in the app (home page and side menu); it was accepted on 2026-12-12 and released in v0.7.0 (2026-12-12). LAB-007 is shown in the app since 2026-12-14; it was accepted on 2026-12-15 and released in v0.8.0 (2026-12-15). LAB-008 was specified and approved on 2026-12-16 and implemented the same day; it is shown in the app and awaits the maintainer's manual evaluation. *(Until 2026-12-14 the module listed LAB-007 Token Embeddings, LAB-008 Language Modeling and Training and LAB-009 Language Model Inference.)* *(From 2026-12-08 to 2026-12-12 the module was marked "Upcoming" in the app, with no lab cards or links, and Tokenization stayed hidden as LAB-XXX.)* |
| Module 03 — Retrieval-Augmented Generation | None | The next module, announced at the end of LAB-008 (2026-12-16): the search of Module 01 finds the relevant passages, and the model generates the answer from them. It has no labs, numbers or releases yet, and the app does not show it. *(Until 2026-12-16: a provisional direction only, not a plan.)* |

Module descriptions shown in the app:
- Module 01: "Explore how to prepare, represent and retrieve text, from chunking to hybrid search." (pt-BR: "Explore como preparar, representar e recuperar textos, da divisão em fragmentos à busca híbrida.")
- Module 02: "Explore how language models process text, represent information internally and produce outputs." (pt-BR: "Explore como modelos de linguagem processam textos, representam informações internamente e produzem suas saídas.")

Progression of Module 01 (since 2026-12-08): chunking introduces preparing information; text vectorization introduces lexical representations; text embeddings introduce semantic representations; vector search introduces retrieval by vector similarity; hybrid search introduces combining complementary retrieval strategies, and brings back the lexical representations of text vectorization to show that they stay relevant alongside semantic embeddings.

Start of Module 02 (since 2026-12-12): the perspective changes from using models to retrieve information to understanding how language models process text internally. Tokenization introduces how text becomes the ordered sequence of token IDs a model receives, and ends with the question of LAB-007: how a model turns those IDs into internal numerical representations. LAB-007 Token Embeddings and Contextualization shows the table row each ID selects and how the vectors change across the first layers with the tokens that come before; LAB-008 Language Model Inference shows how a trained model chooses and generates the next tokens (planned since 2026-12-14, implemented on 2026-12-16).

The modules are a project decision for organizing this learning path, not a standard or complete classification of AI Engineering topics.

## Learning path

*(Record of 2026-11-30, replaced by the [Modules](#modules) on 2026-12-08.)* The labs formed three thematic groups, which organized the learning path only, were not modules or a technical classification, and did not affect release versions: **Text Processing Foundations** (LAB-001 and LAB-002), **Information Retrieval** (LAB-003 to LAB-005) and **Language Model Foundations** (LAB-006 to LAB-008). LAB-XXX was not in a group. Since 2026-12-08, LAB-001 and LAB-002 belong to Module 01 — Information Retrieval, with LAB-003 to LAB-005.

Labs often build on earlier ones for motivation, but the relationships are pedagogical, not mandatory technical dependencies: a lab may use a different tool than the one before it (for example, classical vectorization usually counts words or n-grams, not the subword tokens of LAB-006 Tokenization). Generating text embeddings does not require classical vectorization first. LAB-006 changes the theme: it moves on to how language models process text and does not depend on LAB-005. This order is a project decision, not a universal learning path. *(Until 2026-12-12 this paragraph said that LAB-006, then Token Embeddings, changed the theme, and that no visible lab before it explained tokens while LAB-XXX was hidden.)*

The roadmap does not prove that every planned lab is technically feasible with this project's constraints (local-first, no paid APIs or cloud); each one is assessed in its own `/plan-lab`. Notes for that planning:
- Vector similarity (comparing vectors mathematically) is not part of LAB-002. The first lab that needs it must introduce it. This is expected to be LAB-003; its `/plan-lab` decides.
- LAB-003 Text Embeddings comes before LAB-007 Token Embeddings, so it must explain text embeddings without requiring knowledge of token embeddings.
- LAB-004 Vector Search searches with text embeddings, which already finds passages related in meaning (a form of semantic search). A small collection can be searched by comparing the query with every vector. LAB-004 turns a typed text into a vector and searches the stored passages, to compare how exact search, HNSW and IVFFlat find the closest vectors (recall against exact search, often called ANN recall, time, plans); it also covers vector databases and vector indexes. LAB-005 Hybrid Search keeps the question of relevance: whether the passages found answer what a person needs and how to measure it (for example a recall against passages judged relevant, which is not the recall of LAB-004). It combines lexical retrieval with vector retrieval instead of replacing one with the other. Hybrid search is not a synonym of semantic search, and semantic reranking (reassessing candidates with a model) is a different, later topic. Approved conceptual direction for LAB-005 since 2026-12-08: see [Scope revision of LAB-005 on 2026-12-08](#scope-revision-of-lab-005-on-2026-12-08); the feasibility, the algorithms and the scope are decided by `/plan-lab LAB-005`. *(Until 2026-12-08 this note described LAB-005 Semantic Search, with query rewriting and semantic reranking.)*
- **Tokens are introduced by LAB-006 Tokenization** (since 2026-12-12), before LAB-007 Token Embeddings, which needs the concept of a token. *(Until 2026-12-12 this note said that the `/plan-lab` of Token Embeddings, then LAB-006, would decide how to introduce tokens, including whether LAB-XXX returned first.)*
- LAB-007 Token Embeddings needs an embedding table that matches the vocabulary of the tokenizer it uses. That tokenizer may not be LAB-006's `o200k_base`; `Microsoft.ML.Tokenizers` supports other tokenizers, so LAB-006 does not need to change. Token embeddings and text embeddings are related but not interchangeable. The `/plan-lab` for LAB-007 also evaluates whether the topic deserves its own lab or fits better in LAB-008 or LAB-009. *(Resolved on 2026-12-14: LAB-007 uses Qwen's own tokenizer and is its own lab, merged with contextualization; see [Restructuring of Module 02 on 2026-12-14](#restructuring-of-module-02-on-2026-12-14).)*
- *(Until 2026-12-14:)* LAB-008 Language Modeling and Training is feasible locally only at a teaching scale (very small models); its scope must be set accordingly. *(Training is deferred since 2026-12-14; this note applies if it returns.)*

Later topics, without lab numbers or releases yet: Language Modeling and Training (deferred from Module 02 on 2026-12-14); Model Parameters, Prompt Engineering; Conversation Memory, Context Compression; Query Rewriting and Semantic Reranking (postponed from LAB-005 on 2026-12-08, to a stage about advanced retrieval and RAG), RAG Pipeline; Structured Output, Tool Calling; MCP, Agent/Harness; Resilience, Agent Failures, Prompt Injection, Guardrails; Evals, Observability, Caching, Model Routing.

Pedagogical order may differ from release order. No public deadlines. Each release must teach something independently.

Cross-cutting requirement from v0.1: English and Brazilian Portuguese UI and educational content in every laboratory.

## Possible future evolution (not scheduled)
LAB-001 is an introduction. Its three strategies (fixed size, paragraphs, sentences) are simplified educational implementations, not every chunking strategy. The topics below are **possible** follow-ups, not commitments. Each one would come only after the labs that introduce the knowledge it needs. The suggested prerequisites are this project's own planning, not an external classification.

| Possible topic | What it would add | Needs first |
|---|---|---|
| Token-based Chunking | Chunk size measured in tokens instead of characters, when model input limits give a concrete reason | LAB-001, LAB-006 Tokenization and a lab that introduces model input limits |
| Recursive Chunking | Splitting by a list of separators (for example paragraphs, then sentences, then characters) until chunks fit a size | LAB-001; ideally LAB-006 Tokenization for token limits |
| Semantic Chunking | Grouping text by meaning, using embeddings | LAB-003 Text Embeddings and the lab that introduces vector similarity (expected to be LAB-003) |
| Advanced Chunking Strategies | For example structure- or layout-aware splitting, and comparing strategies by retrieval quality | LAB-005 Hybrid Search |

References:
- Microsoft Learn documents fixed-size chunking with overlap (in characters or tokens), sentence-based and structure-based chunking, and semantic chunking ([Chunk Documents](https://learn.microsoft.com/en-us/azure/search/vector-search-how-to-chunk-documents); [RAG chunking phase](https://learn.microsoft.com/en-us/azure/architecture/ai-ml/guide/rag/rag-chunking-phase), checked 2026-11-25).
- "Recursive chunking" is not presented there as a strategy; it appears only as a third-party tool name. See the [LAB-001 references](labs/LAB-001-chunking.md#references).
- Classical text vectorization in ML.NET counts words or n-grams ([TextCatalog.ProduceWordBags](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.textcatalog.producewordbags?view=ml-dotnet): "a vector of n-gram counts"; [TextCatalog.FeaturizeText](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.textcatalog.featurizetext?view=ml-dotnet): "normalized counts of n-grams and char-grams", checked 2026-11-29).
- Token embeddings depend on the tokenizer's vocabulary ([Understand tokens](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/understanding-tokens): "The model assigns an embedding to each token", checked 2026-11-29).
- Text embeddings are generated by an embedding model ([How Embeddings Extend Your AI Model's Reach](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/embeddings): "You generate embeddings for your raw data by using an AI embedding model", checked 2026-11-30). The page does not mention classical vectorization; that it is not a required step is this project's reading.
- Token and text embeddings are related ([Understand tokens](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/understanding-tokens): "The model tokenizes the text, then calculates an overall embeddings value based on the learned embeddings of the individual tokens", checked 2026-11-30). The page does not say how they are combined. That they are not interchangeable is this project's reading: one represents a token, the other a text.
- Vectors can be searched by comparing the query with every vector ([Vector search ranking](https://learn.microsoft.com/en-us/azure/search/vector-search-ranking): exhaustive KNN (k-nearest neighbors) "performs a brute-force scan of the entire vector space"; "use it for small to medium datasets", checked 2026-11-30).
