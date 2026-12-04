# EXP-005 — Vector Database

## Status

Draft; not executed. Updated on 2026-12-03 with the approved LAB-004 plan (initial feasibility version with 100 corpus records), and again on 2026-12-03 after the LAB-004 refinement: searches now start from a typed text embedded with the query instruction, not from a stored record, and the API no longer adds learner texts. Run only after LAB-004 acceptance and independent review. Confirm the protocol against the final implementation before measuring.

## Related lab

LAB-004 — Vector Database (v0.5.0).

## Research question

How do exact search, HNSW and IVFFlat differ in retrieval fidelity, latency and index construction/storage on the same locally generated text embeddings?

## Hypothesis

H1: Stored float32 vectors preserve values within documented tolerance and survive database restart with its volume intact.
H2: Exact neighbors agree with an independent cosine calculation (account for ties).
H3: ANN methods can reduce search latency at larger tested sizes, possibly sacrificing recall. With only 100 records this hypothesis is expected to be inconclusive; it is evaluated again when larger sizes exist.
H4: Increasing ef_search or probes can improve recall and increase latency; neither trend is guaranteed for every query.
H5: Index construction time and size differ across HNSW and IVFFlat; incremental insertion does not require reconstruction for eligibility.

## Dataset and versions

Frozen Wikipedia-derived corpus with manifest, SHA-256, source revision, language counts and stable prefix sizes; initial size 100 (the only size of the first LAB-004 version); 1,000 or 10,000 only after the maintainer approves larger corpora. Real embeddings from Ollama `embeddinggemma:300m-qat-q4_0`, record actual digest, dimensions, the document and query profiles, truncate=false and batch settings. Record the seed batch size, the Ollama timeout (45 s), the database command timeout and the nginx proxy limit in force. Record OS, CPU/GPU, memory, storage, .NET, PostgreSQL, pgvector, Ollama, package versions and commit. Preserve the fixed set of query texts and dataset identity. No synthetic embeddings in benchmark.

## Configurations

For each supported size use identical data, cosine distance, a fixed set of query texts written for the experiment (for example 20, in English and Portuguese, recorded in full), K=10 unless insufficient rows. Record actual HNSW m/ef_construction and IVFFlat lists; test multiple valid ef_search levels (each ≥ K) and, for at least two lists values (for example 4 and 10), several probes levels; mark probes = lists and lists = 1 as checking every vector, not as ANN results. Build after load, ANALYZE; freeze writes, warm each configuration, rotate order and repeat through the LAB-004 API, whose fixed protocol is 1 warm-up and 5 timed runs per method; record actual order and count. Separate cold build timing from warm query measurements. Use matching actual EXPLAIN plans outside timing; reject mismatches, record reason. Compare identical query sets per configuration. Verify persisted vectors and independent cosine on a small subset, restart without deleting volume, and in a separate maintenance scenario build the indexes after a partial seed, finish the seed and verify exact eligibility/ANN behavior of the later passages without rebuild. Do not require ANN to retrieve them. Repeat formal run with same inputs and document variation, not identical timings.

**Note (2026-12-04, LAB-004 refinement):** the LAB-004 API no longer builds indexes on request. It builds them only when the seed completes, with fixed settings (HNSW `m` 16, `ef_construction` 64; IVFFlat 4 lists). The parts of the protocol above that vary the number of lists (for example 4 and 10) or build the indexes after a partial seed cannot be run through the API as it is; before `/run-experiment`, the maintainer decides whether to drop them, run them with documented SQL against a dedicated experiment database, or revise this plan.

## Metrics

Recall@K = |exact IDs intersect approximate IDs| / min(K, eligible count); undefined at zero, handle boundary ties via documented tie-aware or deterministic policy. Independent cosine distance = 1 - dot(a,b)/(norm(a)*norm(b)); document tolerance. Latency: consistent SQL execution/round-trip boundary excluding embedding/DDL/EXPLAIN; report the median per request as returned by the API, plus a p95 computed by the experiment script over all timed runs (nearest-rank), sample count and invalid runs. Latency is measured by the API at its own boundary (query execution and reading all rows), not with psql. Index size bytes via pg_relation_size; build elapsed seconds. Seed duration separately if measured, never included in search latency. Record returned count and actual method; do not claim human relevance.

## Raw results

Pending. Store machine-readable requests, responses, settings, plan JSON, run metadata and comparison summary under `docs/experiments/EXP-005/` following EXP-004 conventions. No fabricated values. Avoid committing entire vectors repeatedly when reproducible IDs/checksums and a representative verification sample suffice; preserve evidence adequate to reproduce conclusions. Until the maintainer approves corpus redistribution (LAB-004, Scope, "Corpus licensing and distribution"), committed evidence must not contain Wikipedia-derived text: record corpus IDs, `text_sha256`, the corpus manifest SHA-256 and dataset revision instead, and keep full responses that include text only locally (outside Git). The query texts written for the experiment may be committed.

## Findings

Pending. Evaluate each hypothesis as supported, not supported or inconclusive, with evidence. No universal ranking or hardware-independent claims.

## Limitations

Single corpus/model/machine; small collections may yield fallback or negligible differences. Caches, planner, index build order and physical layout affect measurements. Recall is relative to exact vector search, not human relevance. Approximate search may return fewer records under filtering. Timing instrumentation and tie handling influence interpretation. Record unavailable sizes and failed runs; no invented benchmark.

## Sources

Checked 2026-12-03: [Microsoft Learn — Optimize performance when using pgvector](https://learn.microsoft.com/en-us/azure/postgresql/extensions/how-to-optimize-performance-pgvector) (index trade-offs); [pgvector](https://github.com/pgvector/pgvector) (exact baseline, recall monitoring, index settings); [EmbeddingGemma model card](https://ai.google.dev/gemma/docs/embeddinggemma/model_card) (document profile); [Wikipedia dataset](https://huggingface.co/datasets/wikimedia/wikipedia) (corpus origin).

## Reproduction

After review, `/run-experiment EXP-005`. Use actual README commands for optional services, migration and model pull; verify manifest checksum, seed target and model identity, build indexes, execute fixed protocol, save raw evidence and comparison. Record exact commands/API payloads and how to rerun without Claude Code. Do not delete existing user data; use a dedicated experiment database/volume or explicitly approved reset. Confirm no publication before results reviewed. If the corpus is not redistributed (option 2), reproduction starts by regenerating it with the pinned script, revision and package lock, and checking the manifest SHA-256.

## Publication

Pending maintainer approval; summarize only verified findings in v0.5.0 release notes and any public post.
