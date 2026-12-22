# EXP-005 — Vector Database

*(Note, 2026-12-22: LAB-004 now uses the Wikipedia corpus shared with LAB-005, in `datasets/wikipedia`, and always loads its 573 passages ([ADR-014](../decisions/ADR-014.md)). The corpus measured here (10,000 passages from the Hugging Face snapshot, SHA-256 `14461009…`) and its script `datasets/vector-search/prepare_corpus.mjs` were removed from the repository; to reproduce this experiment, check out v0.9.1 (`git checkout v0.9.1`), where the lab, the script and the 100/10,000 sizes are as recorded here. The results describe that corpus only.)*

*(Note, 2026-12-08: LAB-004 was renamed from Vector Database to Vector Search, and its technical identifiers with it: the API path is now `/api/labs/vector-search`, the configuration section `VectorSearch` (environment variable `VectorSearch__ConnectionString`), the corpus folder `datasets/vector-search` and this file `EXP-005-vector-search.md`. This experiment keeps its number and title. The records below describe what was run on 2026-12-07 with the old names and were not changed; `run.mjs`, `verify.mjs` and the [Reproduction](#reproduction) steps use the new names. Its recall measures how many of the exact nearest neighbors an approximate method returned (ANN recall); it is not a recall against passages judged relevant to the query, which is planned for LAB-005 Semantic Search. See [the renaming in the LAB-004 specification](../labs/LAB-004-vector-search.md#renaming-of-2026-12-08-vector-database-to-vector-search).)*

## Status

Planned on 2026-12-03 with LAB-004 and adapted to the accepted lab before execution. **Frozen and executed on 2026-12-07** (`/run-experiment LAB-004`), after LAB-004 was accepted by the maintainer and reviewed twice (the fixes of the second review were not reviewed again, by the maintainer's decision). Before the runs, the maintainer approved: measuring 10,000 passages on the lab's own database (searches only read) and 100 passages on a temporary database created and dropped by the experiment; dropping the parts the API cannot run (other numbers of IVFFlat lists, indexes built after a partial loading); restarting the PostgreSQL container for H1; and the 20 query texts of `EXP-005/queries.json`.

## Related lab

[LAB-004 — Vector Search](../labs/LAB-004-vector-search.md) (named Vector Database when this experiment ran). Investigates exact and approximate vector search on real local embeddings, not the relevance of the passages found and not the lab's UI.

## Research question

How do exact search, HNSW and IVFFlat differ in fidelity to the exact nearest neighbors (recall), search time and index size on the same locally generated text embeddings, at 100 and 10,000 passages?

## Hypothesis

- **H1 — Fidelity and persistence:** stored vectors equal a new embedding of the same passage by the same model and profile, within a tolerance of 1e-6 per value, and do not change when the PostgreSQL container restarts with its volume.
- **H2 — Exact baseline:** the API's exact search returns the same 10 nearest neighbors, in the same order, as an independent cosine calculation over all stored vectors (distance, then ID), within 1e-6 in distance.
- **H3 — Speed and recall at size:** at 10,000 passages, the approximate methods can search faster than exact search, possibly with recall below 1. At 100 passages, any difference is expected to be small and inconclusive.
- **H4 — Settings:** a higher HNSW search effort (`ef_search`) or more IVFFlat lists searched (`probes`) tends to raise recall and search time; neither trend is expected for every query.
- **H5 — Index construction (reduced):** HNSW and IVFFlat differ in size and build time. The part on incremental insertion was dropped: the API drops both indexes before a loading stores new passages and builds them again at its end.

Basis: without an index pgvector runs an exact search with perfect recall, and indexes trade recall for speed; IVFFlat builds faster than HNSW; a higher `ef_search` or `probes` "provides better recall at the cost of speed" (sources below). These are the documented trends this experiment checks on one collection, model and computer.

## Dataset and versions

| Item | Value |
|---|---|
| Lab and specification | LAB-004 accepted on 2026-12-07; specification and code at commit `89d130c96bd4fa5670213a1b0879d186f2d1c3d9`, branch `feature/add-vector-database`; working tree clean except the new, untracked `docs/experiments/EXP-005/` |
| Corpus | Local Wikipedia corpus, 10,000 records (5,000 en, 5,000 pt), SHA-256 `14461009155b6f521502084a708c55f0ff766be3ad4db6b87a4653c39215a663`, `wikimedia/wikipedia` snapshot `20231101`, revision `b04c8d1ceb2f5cd4588862100d08de323dccfbaa`. Size 100 is its first 100 records. Not redistributed; not in this repository |
| Query texts | `EXP-005/queries.json`: 10 English and 10 Portuguese texts written for the experiment; SHA-256 `6148d3de662f9be70e6702dbb8da6f39efcd6af7f25820ff3e3a398068084984` (after line endings are normalized to LF), checked by the runner |
| Model | `embeddinggemma:300m-qat-q4_0`, digest `101341d65c2ccbf23f16650b79d30b9fca94a45ffa09a9984c600157b81a58df`, 768 dimensions; document profile `title: none | text: {content}`, query profile `task: search result | query: {content}`, `truncate: false`; `ollama ps`: 100% CPU, context 2048 |
| Software | Ollama 0.40.19; PostgreSQL 18.7 with pgvector 0.8.7 (`pgvector/pgvector:0.8.7-pg18`); API in the Compose image built from the commit above (.NET 10); runner on Node v24.22.1; host .NET SDK 10.0.402 (not used by the runs); Docker 29.9.3 |
| Computer | Windows 11 Home 10.0.26300 x64; 13th Gen Intel Core i5-1334U (12 logical CPUs); 15.7 GB RAM; Docker Desktop on WSL2; no GPU |
| Indexes (fixed by the lab) | HNSW `m` 16, `ef_construction` 64. IVFFlat 10 lists at 10,000 passages, 4 at 100. Built by the lab at the end of each loading. The 10,000-passage indexes are those of the maintainer's own loading, before this experiment |
| Date | 2026-12-07, America/Sao_Paulo (UTC−3). 10,000: run 1 21:53:49–21:55:05 UTC, run 2 21:55:13–21:55:48 UTC, verification with restart at 21:55:59 UTC. 100: loading, then run 1 21:57:35–21:57:59 UTC and run 2 21:57:59–21:58:23 UTC |

## Configurations

For each size, each of the 20 query texts with K = 10 and every configuration: exact search; HNSW with `ef_search` 10, 20, 40 (the default), 100 and 200; IVFFlat with `probes` 1, 2 and 4, plus 10 at 10,000 passages. `probes` equal to the number of lists (4 at 100, 10 at 10,000) visits every list, so it checks every vector; it is reported, but it is not an approximate result. That makes 180 requests per run at 100 passages and 200 at 10,000. One request per configuration and query, through the lab's API (`POST /api/labs/vector-database/search` with `methods` of one method). The API embeds the text once, warms up once and times 5 runs of the search query, and reads the executed plan outside the timing. The order of the configurations is rotated from one query to the next. Two runs per size, with the same inputs.

- **10,000 passages:** the lab's database through the Compose web proxy (`http://127.0.0.1:8080`); nothing is written by a search.
- **100 passages:** a temporary database `ai_lab_exp005` on the same PostgreSQL server, with a second API container of the same image (`docker compose run -d --rm --name exp005-api -p 127.0.0.1:5081:8080 -e VectorDatabase__ConnectionString=…Database=ai_lab_exp005… api`), prepared and loaded through the API ("Prepare database", then a loading of 100). The container was stopped and the database dropped after the verification.
- **Not run (maintainer decision):** other numbers of IVFFlat lists and indexes built after a partial loading, which the API does not offer.

## Metrics

- **Recall** (from the API): the fraction of the exact search's K neighbors that the method returned, per request; null for exact search and when the plan did not use the requested index. Per configuration: mean, minimum and maximum over the 20 queries, and how many queries stayed below 1.
- **Search time** (from the API): each request's median of 5 timed runs, in milliseconds, at the API's own boundary (query execution and reading the rows; no embedding, no EXPLAIN). Per configuration: the median of the 20 medians, and the 95th percentile (nearest rank) over all 100 timed runs.
- **Method used:** read by the API from the executed plan; a request whose plan did not match would be excluded from recall and time comparisons.
- **H1:** per value, the absolute difference between the stored vector and a new embedding; for the whole table, an MD5 of every stored vector (ID order) and the equality of the two vector columns, before and after a restart.
- **H2:** an independent cosine distance in double precision, `1 - dot(a,b) / (norm(a) norm(b))`, from the stored vectors read with SQL and the query vector from Ollama; the 10 nearest (distance, then ID) against the API's exact neighbors; also the gap between the 10th and 11th distances, to detect a tie at the boundary.
- **H5:** index size (`pg_relation_size`) and build time, as recorded by the lab when it built each index (one build each).

## Raw results

Under `docs/experiments/EXP-005/`, without any Wikipedia text (only IDs, corpus source IDs, distances, times, plans and hashes):

- `queries.json` — the 20 query texts.
- `run.mjs`, `verify.mjs`, `compare.mjs` — the runner, the H1/H2 verification and the summary.
- `size-10000/run-1`, `size-10000/run-2`, `size-100/run-1`, `size-100/run-2` — `run.json` (versions, status before and after with corpus identity, model digest and indexes, each request with its body, HTTP status, wall-clock time and the SHA-256 of the full response) and one `result-<query>-<configuration>.json` per request.
- `size-10000/verification.json` (with the restart) and `size-100/verification.json`.
- `comparison.json` — the summary below.

The full responses, which contain passage excerpts and article titles, were kept only on the maintainer's computer, outside the repository (`../ai-engineering-lab-local/EXP-005/`); their SHA-256 values are in each `run.json`. `verify.mjs` gained the `DATABASE` variable and `compare.mjs` the per-query trend check after the runs; neither changes what the runs recorded. Every request answered HTTP 200 (0 failures in 760 requests).

**Summary (`comparison.json`).** Plan: every request used the requested method (exact: sequential scan; HNSW and IVFFlat: their index). No request had a tie at the boundary.

10,000 passages:

| Configuration | Recall mean (min–max), both runs | Queries with recall < 1 | Median of medians, run 1 / run 2 (ms) | p95, run 1 / run 2 (ms) |
|---|---|---|---|---|
| Exact | — | — | 61.235 / 38.940 | 124.469 / 64.525 |
| HNSW ef 10 | 0.970 (0.8–1) | 4 | 2.131 / 1.241 | 12.206 / 2.001 |
| HNSW ef 20 | 0.980 (0.8–1) | 3 | 2.284 / 1.371 | 13.891 / 2.380 |
| HNSW ef 40 | 1 | 0 | 3.392 / 1.601 | 8.655 / 2.557 |
| HNSW ef 100 | 1 | 0 | 4.408 / 2.070 | 11.301 / 3.604 |
| HNSW ef 200 | 1 | 0 | 6.081 / 3.455 | 16.486 / 6.591 |
| IVFFlat probes 1 | 0.560 (0.1–0.9) | 20 | 4.146 / 2.099 | 15.553 / 4.720 |
| IVFFlat probes 2 | 0.755 (0.1–1) | 15 | 5.241 / 3.152 | 16.647 / 5.912 |
| IVFFlat probes 4 | 0.900 (0.4–1) | 9 | 10.570 / 5.931 | 22.608 / 12.005 |
| IVFFlat probes 10 (all lists) | 1 | 0 | 21.614 / 16.720 | 71.461 / 24.206 |

100 passages:

| Configuration | Recall mean (min–max), both runs | Queries with recall < 1 | Median of medians, run 1 / run 2 (ms) | p95, run 1 / run 2 (ms) |
|---|---|---|---|---|
| Exact | — | — | 3.093 / 2.721 | 6.143 / 3.750 |
| HNSW ef 10 to 200 | 1 at every level | 0 | 1.713–2.028 / 1.647–2.285 | 2.917–4.857 / 2.384–3.422 |
| IVFFlat probes 1 | 0.610 (0.2–1) | 19 | 1.740 / 1.784 | 3.140 / 2.667 |
| IVFFlat probes 2 | 0.790 (0.2–1) | 12 | 1.706 / 1.660 | 2.878 / 3.088 |
| IVFFlat probes 4 (all lists) | 1 | 0 | 1.839 / 1.954 | 3.307 / 3.028 |

Run 1 versus run 2: every request returned the same IDs in the same order (200 of 200 at 10,000, 180 of 180 at 100), so recall is identical; times differ (run 1 at 10,000 came first after the containers started and is slower throughout).

Per query (H4): in both runs and sizes, no query's recall went down as `ef_search` or `probes` grew. The median time of a query went down at least once between consecutive levels for 16 to 20 of the 20 queries with HNSW and 5 to 13 with IVFFlat.

Verification: H1 — at 10,000 the MD5 of all stored vectors was `cf416f5ff0332f504df40d80463f081a` before and after the restart (10,000 records, both columns equal); at 100, `c48869f7ba489da2de7d11a850064d12` (no restart). For 5 passages per size (spread over the collection, `text_sha256` checked), the new embedding (one input per call) differed from the stored vector by 0 in every value. H2 — for all 20 queries and both sizes, the independent calculation returned the same 10 IDs in the same order as the API; the largest distance difference was 1.0e-7 (10,000) and 8.4e-8 (100); the smallest gap between the 10th and 11th distances was 9.8e-5 (10,000) and 6.3e-4 (100). Indexes (H5), as built by the lab: 10,000 — HNSW 40,968,192 bytes in 10,367 ms, IVFFlat 41,025,536 bytes in 1,021 ms; 100 — HNSW 417,792 bytes in 22 ms, IVFFlat 442,368 bytes in 13 ms.

## Findings

- **H1 — supported** for the 10 passages checked and for the whole table across one restart: the stored vectors were identical to new embeddings (difference 0, within the 1e-6 tolerance) and their checksum did not change. Only 5 passages per size were embedded again; the rest is covered only by the checksum.
- **H2 — supported:** for 40 query and size combinations, the exact search of the API and an independent calculation agreed on the 10 neighbors and their order, with distances within 1e-7. No boundary tie occurred, so the tie rule was not exercised.
- **H3 — supported at 10,000 on this computer:** in both runs, every HNSW setting and IVFFlat with 1, 2 or 4 lists had a lower median search time than exact search (for example 1.6 ms for HNSW at the default `ef_search` 40 against 38.9 ms for exact search in run 2), and recall was below 1 for some queries at the lowest settings (HNSW `ef_search` 10 and 20; IVFFlat with fewer than all lists). At 100 passages, the indexes were also faster in both runs, by about 1 ms; given the run-to-run variation, this difference is treated as **inconclusive**, as expected.
- **H4 — supported as a trend, not per query:** mean recall rose with `ef_search` and `probes` and no query lost recall at a higher setting; median times grew overall with the setting, but many queries had a lower time at a higher level, so the time trend is not guaranteed for each query.
- **H5 — supported for build time, not for size:** IVFFlat was built about 10 times faster than HNSW at 10,000 passages (one build each, from the maintainer's loading), and about 1.7 times faster at 100. Their sizes were almost equal (IVFFlat 0.1% larger at 10,000 and 6% larger at 100); the source's statement that IVFFlat "uses less memory" refers to memory, which this experiment did not measure.
- **Observation (not a hypothesis):** for "Which is the largest country in Latin America?" and its Portuguese version, the nearest passages included one about Latin America in general before a passage about Brazil, as the lab's conclusion describes; the titles stay in the local responses. Whether a passage answers the question was not measured. *(Added 2026-12-07. See [Clarifications added after the runs](#clarifications-added-after-the-runs): this observation describes the 10,000 passages; the 100 have no passage about Brazil as a country.)*

No configuration is better in general: these results describe this corpus, model, settings and computer.

## Limitations

- One corpus (the first articles of a Wikipedia snapshot, biased towards titles starting with "A"), one model, one computer, 20 query texts written for the experiment; recall is relative to exact vector search, not to relevance.
- Two sizes only, and fixed index settings (HNSW `m` 16, `ef_construction` 64; IVFFlat 4 or 10 lists). Other numbers of lists and indexes built after a partial loading were not run.
- Times are short (milliseconds) and vary between runs; run 1 at 10,000 was the first after the containers started. Caches, the planner and other work on the computer affect them. Times are compared only within one run.
- Index build times are single measurements, taken by the lab when it built each index; the 10,000-passage build happened before this experiment, during the maintainer's loading.
- H1 re-embedded 5 passages per size; the rest is covered by a checksum, which shows that the vectors did not change, not that each one equals a new embedding.
- No boundary tie occurred, so the lab's tie handling was not exercised.
- The temporary 100-passage database and its API container were removed after the runs.

## Clarifications added after the runs

*Added on 2026-12-07 during the cross-lab educational review refinement. No request was sent again and no measurement, parameter, hash or finding above was changed. They come from the recorded result files of this experiment (run 1; run 2 returned the same IDs) and from the local corpus with the SHA-256 above, mapped by source ID. The descriptions of passages are this project's words; no Wikipedia text is added to the repository.*

- **The Latin America observation depends on the size.** At 100 passages, the nearest passage for `en-01` and `pt-01` is the Portuguese passage on Latin America (distance 0.468 and 0.424), and the other nine are at 0.66 or more; no passage of the first 100 is about Brazil itself (six mention it in passing), so the "passage about Brazil" of the observation exists only at 10,000. There, exact search returned for `en-01`: 1. Latin America (`pt:223:…`, 0.468), 2. the English passage on the geography of Brazil (`en:3631:…`, 0.494), 3. the Portuguese passage on the Americas (`pt:341:…`, 0.500), and the Portuguese passage on the geography of Brazil 8th (`pt:406:…`, 0.569); for `pt-01`: 1. the Americas (0.423), 2. Latin America (0.424), 3. and 4. the geography of Brazil (en 0.500, pt 0.529), and the Portuguese passage on Brazil 10th (`pt:404:…`, 0.581).
- **No passage states the answer directly.** The English passage on the geography of Brazil names the four countries larger than Brazil, none of them in Latin America, so it supports the answer only by inference. The Portuguese passage on the Americas (`pt:341:…`, 1st for `pt-01`) names the five largest countries of the Americas, Brazil among them; together with the Latin America passage, it also allows the answer to be inferred. The selected passages of the articles on Brazil are about its history (en) and borders (pt). A word search of the 10,000 passages ("largest"/"maior" near "country"/"país" and Latin or South America, in both languages) found no passage that states that Brazil is the largest country in Latin America. A word search can miss other wordings.
- **What this does not show.** The cause of the order was not isolated: corpus coverage, the selection of one paragraph per article, the instructions (`title: none`, the search instruction for a question) and the model were not varied. The observation remains an observation, as recorded.
- **Bias wording.** The limitation "biased towards titles starting with "A"" describes the first 100 records (95 of them); among the 10,000, 1,719 titles (about 17%) start with "A". The wording comes from the corpus manifest and is kept above as recorded.
- **Residual extraction damage.** A conservative text search found at least 39 of the 10,000 passages (none of the first 100) with gaps left by the source's template removal (a missing number or name), including the selected passages on Brazil and on the geography of Brazil in Portuguese. Their effect on the results was not measured.

## Sources

Checked on 2026-12-07 unless stated otherwise:

- Microsoft Learn, [Optimize performance when using pgvector](https://learn.microsoft.com/en-us/azure/postgresql/extensions/how-to-optimize-performance-pgvector): without indexes the extension "performs an exact search, which provides perfect recall"; indexes trade "recall for execution performance"; IVFFlat "has faster build times and uses less memory than HNSW". Basis of H3 and H5.
- [pgvector README](https://github.com/pgvector/pgvector), "Query Options" of HNSW and IVFFlat: "A higher value provides better recall at the cost of speed". Basis of H4.
- Aumüller, Bernhardsson and Faithfull, [ANN-Benchmarks](https://arxiv.org/html/1807.05614v2), section 2.1: recall as the ratio of returned points that are true nearest neighbors to k; fragile with ties. Basis of the recall metric and the tie check.
- Microsoft Learn, [Vector search ranking (Azure AI Search)](https://learn.microsoft.com/en-us/azure/search/vector-search-ranking): exhaustive KNN builds "the ground truth set of nearest neighbors" to evaluate recall. Basis of exact search as the reference (H2).
- Google, [EmbeddingGemma model card](https://gemma.ai/models/embeddinggemma/model-card-v1/) (checked 2026-12-03, address updated 2026-12-07): document and query prompts, 768 dimensions.
- [Wikimedia Wikipedia dataset](https://huggingface.co/datasets/wikimedia/wikipedia) (checked 2026-12-03): corpus origin.

## Reproduction

From the repository root, with Node.js 24, Docker and the corpus generated as in README (manifest SHA-256 above):

1. `docker compose up -d --build` (it downloads the model when it is missing; see the README); in the lab, prepare the database and load 10,000 passages (hours on a CPU).
2. 10,000 passages: `FULL_OUTPUT=<folder outside the repository> node docs/experiments/EXP-005/run.mjs <new folder>` twice, then `node docs/experiments/EXP-005/verify.mjs <run folder> <output file> --restart` (restarts the postgres container; the volume is kept).
3. 100 passages: `docker compose exec -T postgres psql -U ai_lab -d ai_lab -c "CREATE DATABASE ai_lab_exp005"`; start a second API with the command under Configurations, with `VectorSearch__ConnectionString` in place of `VectorDatabase__ConnectionString` (renamed on 2026-12-08); call `setup` and `seed/start` with `{"targetSize":100}` on `http://127.0.0.1:5081/api/labs/vector-search/` and wait for `seed/progress` to show `running: false`; run `API_URL=http://127.0.0.1:5081 FULL_OUTPUT=… node docs/experiments/EXP-005/run.mjs <new folder>` twice and `DATABASE=ai_lab_exp005 node docs/experiments/EXP-005/verify.mjs <run folder> <output file>`; then `docker stop exp005-api` and `DROP DATABASE ai_lab_exp005 WITH (FORCE)`.
4. `node docs/experiments/EXP-005/compare.mjs <output file> <size-100 folder> <size-10000 folder>`.

Each script refuses an existing output folder or file, so the recorded evidence is not overwritten. Expect the same IDs and recalls with the same corpus, model digest and indexes, and different times.

## Publication

Pending the maintainer's approval; summarize only the verified findings above in the v0.5.0 release notes and any public post, with their limitations.
