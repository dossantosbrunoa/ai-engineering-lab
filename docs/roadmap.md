# Roadmap
Nothing has been released. v0.1 is implemented, its lab is accepted and the release is prepared (not published); all later releases are planned and not implemented.

| Release | Labs / scope |
|---|---|
| v0.1 | Foundation and LAB-001 Introduction to Chunking (implemented, LAB-001 accepted 2026-11-26, release prepared) |
| v0.2 | Tokenization, Context Window |
| v0.3 | LLM Playground, Model Parameters, Prompt Engineering |
| v0.4 | Conversation Memory, Context Compression |
| v0.5 | Embeddings, Vector Database |
| v0.6 | Retrieval/Reranking, RAG Pipeline |
| v0.7 | Structured Output, Tool Calling |
| v0.8 | MCP, Agent/Harness |
| v0.9 | Resilience, Agent Failures, Prompt Injection, Guardrails |
| v1.0 | Evals, Observability, Caching, Model Routing |

Pedagogical order may differ from release order. No public deadlines. Each release must teach something independently.

Cross-cutting requirement from v0.1: English and Brazilian Portuguese UI and educational content in every laboratory.

## Possible future evolution (not scheduled)
LAB-001 is an introduction. Its three strategies (fixed size, paragraphs, sentences) are simplified educational implementations, not every chunking strategy. The topics below are **possible** follow-ups, not commitments. Each one would come only after the labs that introduce the knowledge it needs. The suggested prerequisites are this project's own planning, not an external classification.

| Possible topic | What it would add | Needs first |
|---|---|---|
| Token-based Chunking | Chunk size measured in tokens instead of characters | Tokenization (v0.2) |
| Recursive Chunking | Splitting by a list of separators (for example paragraphs, then sentences, then characters) until chunks fit a size | LAB-001; ideally Tokenization (v0.2) for token limits |
| Semantic Chunking | Grouping text by meaning, using embeddings | Embeddings (v0.5) |
| Advanced Chunking Strategies | For example structure- or layout-aware splitting, and comparing strategies by retrieval quality | Retrieval and RAG Pipeline (v0.6) |

References:
- Microsoft Learn documents fixed-size chunking with overlap (in characters or tokens), sentence-based and structure-based chunking, and semantic chunking ([Chunk Documents](https://learn.microsoft.com/en-us/azure/search/vector-search-how-to-chunk-documents); [RAG chunking phase](https://learn.microsoft.com/en-us/azure/architecture/ai-ml/guide/rag/rag-chunking-phase), checked 2026-11-25).
- "Recursive chunking" is not presented there as a strategy; it appears only as a third-party tool name. See the [LAB-001 references](labs/LAB-001-chunking.md#references).
