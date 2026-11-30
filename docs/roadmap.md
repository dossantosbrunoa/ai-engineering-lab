# Roadmap
v0.1.0 (LAB-001) and v0.2.0 (LAB-002) are released; the later labs are planned and not implemented. Each minor release delivers one lab.

| Release | Lab | Practical question | Status |
|---|---|---|---|
| v0.1 | LAB-001 Introduction to Chunking | How can a text be split into smaller fragments? | Released 2026-11-26 (v0.1.0) |
| v0.2 | LAB-002 Tokenization | How is text split into numbered pieces before an AI model processes it? | Released 2026-11-30 (v0.2.0) |
| v0.3 | LAB-003 Classical Text Vectorization | How can texts be turned into lists of numbers so they can be compared? | Planned |
| v0.4 | LAB-004 Token Embeddings | How can a model represent each token with numbers that reflect how it is used? | Planned |
| v0.5 | LAB-005 Text Embeddings | How can a whole text be represented by one list of numbers that reflects its meaning? | Planned |
| v0.6 | LAB-006 Vector Database | How can many vectors be stored and searched efficiently? | Planned |
| v0.7 | LAB-007 Semantic Search | How can texts be found by meaning instead of exact words? | Planned |
| v0.8 | LAB-008 Language Modeling and Training | How does a model learn to predict the next token? | Planned |
| v0.9 | LAB-009 Language Model Inference | How does a trained model generate text, one token at a time? | Planned |

The practical questions summarize each lab's topic; each lab's final subtitle is defined in its specification. Roadmap updated by the maintainer on 2026-11-29: Token-based Chunking is no longer a lab of its own, and Context Window and LLM Playground are no longer planned as labs.

Each lab builds on the earlier ones for motivation, but the relationships are pedagogical, not mandatory technical dependencies: a lab may use a different tool than the one before it (for example, classical vectorization usually counts words or n-grams, not the subword tokens of LAB-002). The roadmap does not prove that every planned lab is technically feasible with this project's constraints (local-first, no paid APIs or cloud); each one is assessed in its own `/plan-lab`. Notes for that planning:
- LAB-004 Token Embeddings needs an embedding table that matches the vocabulary of the tokenizer it uses. That tokenizer may not be LAB-002's `o200k_base`; `Microsoft.ML.Tokenizers` supports other tokenizers, so LAB-002 does not need to change.
- LAB-008 Language Modeling and Training is feasible locally only at a teaching scale (very small models); its scope must be set accordingly.

Later topics, without lab numbers or releases yet: Model Parameters, Prompt Engineering; Conversation Memory, Context Compression; Retrieval/Reranking, RAG Pipeline; Structured Output, Tool Calling; MCP, Agent/Harness; Resilience, Agent Failures, Prompt Injection, Guardrails; Evals, Observability, Caching, Model Routing.

Pedagogical order may differ from release order. No public deadlines. Each release must teach something independently.

Cross-cutting requirement from v0.1: English and Brazilian Portuguese UI and educational content in every laboratory.

## Possible future evolution (not scheduled)
LAB-001 is an introduction. Its three strategies (fixed size, paragraphs, sentences) are simplified educational implementations, not every chunking strategy. The topics below are **possible** follow-ups, not commitments. Each one would come only after the labs that introduce the knowledge it needs. The suggested prerequisites are this project's own planning, not an external classification.

| Possible topic | What it would add | Needs first |
|---|---|---|
| Token-based Chunking | Chunk size measured in tokens instead of characters, when model input limits give a concrete reason | LAB-001, LAB-002 and a lab that introduces model input limits |
| Recursive Chunking | Splitting by a list of separators (for example paragraphs, then sentences, then characters) until chunks fit a size | LAB-001; ideally LAB-002 Tokenization for token limits |
| Semantic Chunking | Grouping text by meaning, using embeddings | LAB-005 Text Embeddings |
| Advanced Chunking Strategies | For example structure- or layout-aware splitting, and comparing strategies by retrieval quality | LAB-007 Semantic Search |

References:
- Microsoft Learn documents fixed-size chunking with overlap (in characters or tokens), sentence-based and structure-based chunking, and semantic chunking ([Chunk Documents](https://learn.microsoft.com/en-us/azure/search/vector-search-how-to-chunk-documents); [RAG chunking phase](https://learn.microsoft.com/en-us/azure/architecture/ai-ml/guide/rag/rag-chunking-phase), checked 2026-11-25).
- "Recursive chunking" is not presented there as a strategy; it appears only as a third-party tool name. See the [LAB-001 references](labs/LAB-001-chunking.md#references).
- Classical text vectorization in ML.NET counts words or n-grams ([TextCatalog.ProduceWordBags](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.textcatalog.producewordbags?view=ml-dotnet): "a vector of n-gram counts"; [TextCatalog.FeaturizeText](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.textcatalog.featurizetext?view=ml-dotnet): "normalized counts of n-grams and char-grams", checked 2026-11-29).
- Token embeddings depend on the tokenizer's vocabulary ([Understand tokens](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/understanding-tokens): "The model assigns an embedding to each token", checked 2026-11-29).
