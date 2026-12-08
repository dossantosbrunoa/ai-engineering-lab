# Roadmap
v0.1.0 (LAB-001), v0.2.0 (Tokenization, released as LAB-002 and now called LAB-XXX) v0.2.1 (roadmap reorder and Tokenization corrections), v0.3.0 (LAB-002 Text Vectorization, 2026-12-02), v0.4.0 (LAB-003 Text Embeddings, 2026-12-03) v0.5.0 (LAB-004 Vector Database, 2026-12-07) v0.5.1 (educational refinement of LAB-001 to LAB-004, 2026-12-07) and v0.5.2 (LAB-004 renamed to Vector Search, 2026-12-08) are released. LAB-002 was accepted by the maintainer on 2026-12-02 and LAB-003 on 2026-12-03, each after three independent reviews, and LAB-004 on 2026-12-07 after two. The later labs are planned and not implemented. Each minor release delivers one lab. Lab numbers no longer match release numbers: see [Renumbering of 2026-12-01](#renumbering-of-2026-12-01). LAB-004 was renamed from Vector Database to Vector Search on 2026-12-08, after v0.5.1: see [Renaming of LAB-004 on 2026-12-08](#renaming-of-lab-004-on-2026-12-08).

| Release | Lab | Practical question | Status |
|---|---|---|---|
| v0.1 | LAB-001 Introduction to Chunking | How can a text be split into smaller fragments? | Released 2026-11-26 (v0.1.0); updated in v0.3.0 (2026-12-02) and v0.5.1 (2026-12-07) |
| v0.2 | LAB-XXX Tokenization | How is text split into numbered pieces before an AI model processes it? | Released in v0.2.0 (2026-11-30) as LAB-002; updated in v0.2.1 (2026-11-30). Hidden in the app from v0.3 on, with no position in the learning path yet |
| v0.3 | LAB-002 Text Vectorization | How can texts be represented as lists of numbers based on the words they contain? | Released in v0.3.0 (2026-12-02); updated in v0.5.1 (2026-12-07) |
| v0.4 | LAB-003 Text Embeddings | How can a text be represented by a list of numbers that reflects its meaning? | Released in v0.4.0 (2026-12-03); updated in v0.5.1 (2026-12-07) |
| v0.5 | LAB-004 Vector Search | How can the vectors closest to a given vector be found efficiently among many stored ones? | Released in v0.5.0 (2026-12-07) as LAB-004 Vector Database; updated in v0.5.1 (2026-12-07); renamed to Vector Search in v0.5.2 (2026-12-08) |
| v0.6 | LAB-005 Semantic Search | How can a question be better interpreted, and how can we judge whether the passages found are relevant to it? | Planned |
| v0.7 | LAB-006 Token Embeddings | How can a model represent each token with numbers that reflect how it is used? | Planned |
| v0.8 | LAB-007 Language Modeling and Training | How does a model learn to predict the next token? | Planned |
| v0.9 | LAB-008 Language Model Inference | How does a trained model generate text, one token at a time? | Planned |

The practical questions summarize each lab's topic; each lab's final subtitle is defined in its specification. The dated changes below use the lab numbers of their time. Roadmap updated by the maintainer on 2026-11-29: Token-based Chunking is no longer a lab of its own, and Context Window and LLM Playground are no longer planned as labs. Reordered by the maintainer on 2026-11-30: Token Embeddings moved from LAB-004 to LAB-007, after Semantic Search, and Text Embeddings, Vector Database and Semantic Search each moved one position earlier. The path now goes from representing whole texts to storing and searching them before it looks inside language models. The LAB-003 question no longer mentions comparing texts.

## Renumbering of 2026-12-01

The maintainer hid the Tokenization lab, because its topic will be covered much later, and renumbered the labs after it. The release numbers did not change, because v0.2 is already released.

| Before | Now | Lab |
|---|---|---|
| LAB-001 | LAB-001 | Introduction to Chunking |
| LAB-002 | **LAB-XXX** | Tokenization |
| LAB-003 | **LAB-002** | Text Vectorization (before: Classical Text Vectorization) |
| LAB-004 | **LAB-003** | Text Embeddings |
| LAB-005 | **LAB-004** | Vector Database (Vector Search since 2026-12-08) |
| LAB-006 | **LAB-005** | Semantic Search |
| LAB-007 | **LAB-006** | Token Embeddings |
| LAB-008 | **LAB-007** | Language Modeling and Training |
| LAB-009 | **LAB-008** | Language Model Inference |

- **LAB-XXX** is the name of the Tokenization lab until it has a new position. Its code, API, translations and tests stay in the repository, and its tests still run. The app does not show it in the menu or on the home page, and `/labs/tokenization` shows "Page not found". Its API still works. To show the lab again, remove `hidden: true` from its entry in `src/frontend/src/app/labs.ts`, after the checks listed in its [specification](labs/LAB-XXX-tokenization.md#hidden-since-2026-12-01).
- **Old numbers:** published release notes, the changelog sections of v0.2.0 and v0.2.1, the EXP-002 script and data, and dated records of the old roadmap keep the numbers of their time, because they describe published versions and past decisions.
- **Experiments** keep their numbers. EXP-002 investigates LAB-XXX, and EXP-003 investigates LAB-002.

## Renaming of LAB-004 on 2026-12-08

The maintainer renamed LAB-004 from Vector Database to Vector Search on 2026-12-08, after v0.5.1 and before the planning of LAB-005, and released the change in v0.5.2 (2026-12-08). Vector search, finding the stored vectors closest to the vector of a search, is the lab's subject; the vector database, which stores the vectors and runs that search, and vector indexes remain concepts it covers. The lab's scope, algorithms, corpus, tables and experiment results did not change. On the same day, by the maintainer's decision, the technical names were renamed too (the route `/labs/vector-search`, the API path `/api/labs/vector-search`, the `VectorSearch` slice and configuration, the migration, the Compose volume, the dataset folder `datasets/vector-search` and the files of the specification and of EXP-005); a lab database prepared before must be reset. See the [LAB-004 specification](labs/LAB-004-vector-search.md#renaming-of-2026-12-08-vector-database-to-vector-search). Release notes, changelog sections and the dated records in this file keep the names of their time.

## Learning path

The labs form three thematic groups. They organize the learning path only: they are not modules or a technical classification, and they do not affect release versions.
- **Text Processing Foundations:** LAB-001 and LAB-002
- **Information Retrieval:** LAB-003 to LAB-005
- **Language Model Foundations:** LAB-006 to LAB-008

LAB-XXX is not in a group until it has a new position.

Labs often build on earlier ones for motivation, but the relationships are pedagogical, not mandatory technical dependencies: a lab may use a different tool than the one before it (for example, classical vectorization usually counts words or n-grams, not the subword tokens of LAB-XXX). Generating text embeddings does not require classical vectorization first. LAB-006 changes the theme: it moves on to tokens and does not depend on LAB-005. While LAB-XXX is hidden, no visible lab before LAB-006 explains tokens (see the planning notes below). This order is a project decision, not a universal learning path.

The roadmap does not prove that every planned lab is technically feasible with this project's constraints (local-first, no paid APIs or cloud); each one is assessed in its own `/plan-lab`. Notes for that planning:
- Vector similarity (comparing vectors mathematically) is not part of LAB-002. The first lab that needs it must introduce it. This is expected to be LAB-003; its `/plan-lab` decides.
- LAB-003 Text Embeddings comes before LAB-006 Token Embeddings, so it must explain text embeddings without requiring knowledge of token embeddings.
- LAB-004 Vector Search and LAB-005 Semantic Search both search with text embeddings, which already finds passages related in meaning; the boundary between them is pedagogical. A small collection can be searched by comparing the query with every vector. LAB-004 turns a typed text into a vector and searches the stored passages, to compare how exact search, HNSW and IVFFlat find the closest vectors (recall against exact search, often called ANN recall, time, plans); it also covers vector databases and vector indexes. LAB-005 keeps the question of relevance: whether the passages found answer what a person needs, how to measure it (for example a recall against passages judged relevant, which is not the recall of LAB-004) and how to improve it. Approved conceptual direction for LAB-005 (maintainer, 2026-12-08), not a specification: query rewriting with a Qwen3 model; vector retrieval with EmbeddingGemma and the existing PostgreSQL and pgvector infrastructure; semantic reranking with Qwen3-Reranker; evaluation of retrieval relevance. Whether Qwen3-Reranker can run through Ollama has not been validated; the feasibility, the models and the scope are decided by `/plan-lab LAB-005`.
- **Tokens must be introduced before LAB-006 or inside it.** LAB-006 Token Embeddings needs the concept of a token. Its `/plan-lab` decides how to introduce it, including whether LAB-XXX returns first.
- LAB-006 Token Embeddings needs an embedding table that matches the vocabulary of the tokenizer it uses. That tokenizer may not be LAB-XXX's `o200k_base`; `Microsoft.ML.Tokenizers` supports other tokenizers, so LAB-XXX does not need to change. Token embeddings and text embeddings are related but not interchangeable. The `/plan-lab` for LAB-006 also evaluates whether the topic deserves its own lab or fits better in LAB-007 or LAB-008.
- LAB-007 Language Modeling and Training is feasible locally only at a teaching scale (very small models); its scope must be set accordingly.

Later topics, without lab numbers or releases yet: Model Parameters, Prompt Engineering; Conversation Memory, Context Compression; Retrieval/Reranking (LAB-005 is planned to introduce semantic reranking), RAG Pipeline; Structured Output, Tool Calling; MCP, Agent/Harness; Resilience, Agent Failures, Prompt Injection, Guardrails; Evals, Observability, Caching, Model Routing.

Pedagogical order may differ from release order. No public deadlines. Each release must teach something independently.

Cross-cutting requirement from v0.1: English and Brazilian Portuguese UI and educational content in every laboratory.

## Possible future evolution (not scheduled)
LAB-001 is an introduction. Its three strategies (fixed size, paragraphs, sentences) are simplified educational implementations, not every chunking strategy. The topics below are **possible** follow-ups, not commitments. Each one would come only after the labs that introduce the knowledge it needs. The suggested prerequisites are this project's own planning, not an external classification.

| Possible topic | What it would add | Needs first |
|---|---|---|
| Token-based Chunking | Chunk size measured in tokens instead of characters, when model input limits give a concrete reason | LAB-001, LAB-XXX and a lab that introduces model input limits |
| Recursive Chunking | Splitting by a list of separators (for example paragraphs, then sentences, then characters) until chunks fit a size | LAB-001; ideally LAB-XXX Tokenization for token limits |
| Semantic Chunking | Grouping text by meaning, using embeddings | LAB-003 Text Embeddings and the lab that introduces vector similarity (expected to be LAB-003) |
| Advanced Chunking Strategies | For example structure- or layout-aware splitting, and comparing strategies by retrieval quality | LAB-005 Semantic Search |

References:
- Microsoft Learn documents fixed-size chunking with overlap (in characters or tokens), sentence-based and structure-based chunking, and semantic chunking ([Chunk Documents](https://learn.microsoft.com/en-us/azure/search/vector-search-how-to-chunk-documents); [RAG chunking phase](https://learn.microsoft.com/en-us/azure/architecture/ai-ml/guide/rag/rag-chunking-phase), checked 2026-11-25).
- "Recursive chunking" is not presented there as a strategy; it appears only as a third-party tool name. See the [LAB-001 references](labs/LAB-001-chunking.md#references).
- Classical text vectorization in ML.NET counts words or n-grams ([TextCatalog.ProduceWordBags](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.textcatalog.producewordbags?view=ml-dotnet): "a vector of n-gram counts"; [TextCatalog.FeaturizeText](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.textcatalog.featurizetext?view=ml-dotnet): "normalized counts of n-grams and char-grams", checked 2026-11-29).
- Token embeddings depend on the tokenizer's vocabulary ([Understand tokens](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/understanding-tokens): "The model assigns an embedding to each token", checked 2026-11-29).
- Text embeddings are generated by an embedding model ([How Embeddings Extend Your AI Model's Reach](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/embeddings): "You generate embeddings for your raw data by using an AI embedding model", checked 2026-11-30). The page does not mention classical vectorization; that it is not a required step is this project's reading.
- Token and text embeddings are related ([Understand tokens](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/understanding-tokens): "The model tokenizes the text, then calculates an overall embeddings value based on the learned embeddings of the individual tokens", checked 2026-11-30). The page does not say how they are combined. That they are not interchangeable is this project's reading: one represents a token, the other a text.
- Vectors can be searched by comparing the query with every vector ([Vector search ranking](https://learn.microsoft.com/en-us/azure/search/vector-search-ranking): exhaustive KNN (k-nearest neighbors) "performs a brute-force scan of the entire vector space"; "use it for small to medium datasets", checked 2026-11-30).
