# EXP-006 — Hybrid Search

*(Note, 2026-12-22: the corpus folder `datasets/hybrid-search` was moved unchanged to `datasets/wikipedia`, shared with LAB-004 ([ADR-014](../decisions/ADR-014.md)). `corpus.jsonl` and `evaluation_queries.json` keep their SHA-256, so the results below are unchanged; `run.mjs` and `verify.mjs` read the new folder. The record below keeps the folder names of its time.)*

## Status

**Protocol frozen on 2026-12-11** (`/run-experiment EXP-006`, approved by the maintainer on 2026-12-11), before any run of the experiment, after LAB-005 was accepted by the maintainer on 2026-12-11 and reviewed four times (the fixes of the fourth review were not reviewed again, by the maintainer's decision). The hypotheses, configurations and metrics below were written before the first run and are not changed after it. **Executed on 2026-12-11**; results below.

History: on 2026-12-08 the scope of LAB-005 changed from Semantic Search to Hybrid Search (see the [LAB-005 specification](../labs/LAB-005-hybrid-search.md#scope-revision-of-2026-12-08)). This experiment keeps its identifier and now belongs to the revised lab. The previous draft (file `EXP-006-semantic-search.md`, replaced before it reached the repository history) planned to compare query rewriting and specialized reranking. Its hypotheses, configurations and metrics were removed, because they do not apply to Hybrid Search. No measurements or findings exist.

The feasibility spikes of 2026-12-08 about query rewriting and reranking are **not** records of this experiment. They were run outside the repository, before the scope revision.

## Related lab

[LAB-005 — Hybrid Search](../labs/LAB-005-hybrid-search.md). Run after the lab was implemented, accepted by the maintainer and reviewed. Investigates the relevance of the passages found by the three methods on the judged examples, not the lab's UI.

## Research question

On the 20 judged example searches of LAB-005, how do lexical search (BM25), exact vector search and hybrid search (Reciprocal Rank Fusion of the two) compare in precision at K, recall at K and reciprocal rank, for K = 5 and K = 10, and how does this differ by example category and language?

## Hypothesis

Written on 2026-12-11, before any run:
- **H1 — Exact names and codes:** in the category "exact" (exact name, code, number or rare word; 6 examples), BM25's reciprocal rank at K = 10 is greater than or equal to the vector search's in most examples (at least 4 of 6).
- **H2 — Other words and other language:** in the categories "other-words" and "other-language" (10 examples), the vector search's recall at 10 is greater than or equal to BM25's in most examples (at least 6 of 10).
- **H3 — Fusion:** the mean recall at 10 of the hybrid search over the 18 examples with relevant passages is at least the lower of the two methods' means, and in at least one example the hybrid search's recall at 10 is below the better of the two methods (the lab says that nothing guarantees that it does better than the better of the two).
- **H4 — Repeatability:** two runs of the same search return the same three lists and the same measures; only the times differ.
- The 2 examples with no relevant passage (en-10, pt-10) are reported separately: recall and reciprocal rank do not apply.

Basis: keyword search can work better for "product codes, highly specialized jargon, dates, and people's names", and vector search finds conceptually similar information "even if there are no keyword matches" (Microsoft Learn, Hybrid search overview); RRF merges ranked lists by position only (Microsoft Learn, Hybrid search scoring; Cormack et al., 2009). These are documented tendencies, checked here on one small collection and 20 examples; they are not expected for every example.

## Dataset and versions

The corpus is described in [datasets/hybrid-search](../../datasets/wikipedia/README.md) (now `datasets/wikipedia`): generated locally on 2026-12-09 from Wikipedia revisions pinned by ID, and accepted by the maintainer on 2026-12-09 (the license review is pending).

Decided on 2026-12-09 in the approved [LAB-005 specification](../labs/LAB-005-hybrid-search.md#inputs-and-parameters): the example searches of the lab are also this experiment's query set (20 examples, 10 per language, chosen by category quotas before any run), with judgments proposed by Claude and reviewed and approved by the maintainer, and frozen before any measure is computed. The second judging step (pooling) was waived by the maintainer on 2026-12-11: only passages of each example's subject were judged, so a relevant passage of another subject counts as not relevant. As a result, precision can only be lower than or equal to its value with a complete judgment, recall can be higher or lower, and a method that lists relevant passages of other subjects (for example, lexical search through a shared name) is penalized more than a method that stays within the subject. This experiment must report it as a limitation. The relevance judgments and the example file are used unchanged (`datasets/hybrid-search/evaluation_queries.json`).

Principles confirmed on 2026-12-11: relevance judgments are made and frozen before any run, and never produced by the systems under test; queries with no relevant passage are reported separately; no Wikipedia-derived text is committed.

| Item | Value |
|---|---|
| Lab and specification | LAB-005 accepted on 2026-12-11; code and specification at commit `40dad666ab34ff6770ad1195860716e9f2f53138`, branch `feature/add-hybrid-search`; working tree clean except this record and the new, untracked `docs/experiments/EXP-006/` |
| Corpus | Local corpus of 573 passages (298 en, 275 pt) from 200 Wikipedia articles, revisions pinned at or before 2025-01-01T00:00:00Z; `corpus.jsonl` SHA-256 `350fa3f999b8701db9522c71f33941b124c038f121da8fdf7be1198228b42430`; `article_selection.json` SHA-256 `b9d780336cc0ebd14e82b67d72c0a2cf50ff7007674be412b49fd9a9b6598330`. Generated locally, not redistributed |
| Example searches | `datasets/hybrid-search/evaluation_queries.json`, 20 examples, SHA-256 `d2d44aaf449476a801cde9a7a890987551daa4abff18df9764573f42e93b30ff` (line endings normalized to LF), judged in one step (pooling waived) |
| Stored collection | 573 of 573 passages in schema `hybrid_search`, loaded before this experiment |
| Model | `embeddinggemma:300m-qat-q4_0`, digest `101341d65c2ccbf23f16650b79d30b9fca94a45ffa09a9984c600157b81a58df`, 768 dimensions; document profile `title: none \| text: {content}`, query profile `task: search result \| query: {content}` |
| Software | Ollama 0.40.19; PostgreSQL 18.7 with pgvector 0.8.7; API in the Compose image built from the commit above (.NET 10); runner on Node v24.22.1; Docker 29.9.3 |
| Computer | Windows 11 Home Single Language 10.0.26300; 13th Gen Intel Core i5-1334U (12 logical CPUs); 15.7 GB RAM; no GPU |
| Date | 2026-12-11 (UTC): run 1 19:39:51–19:41:58, run 2 19:41:58–19:43:00, through `http://127.0.0.1:8080`, right after the Compose services started |

## Configurations

The only variable is K (results shown): **5** and **10**, the two values the lab offers. Everything else is fixed by the lab: BM25 k1 = 1.2 and b = 0.75, 20 candidates per method, RRF constant 60, the embedding model and profiles of LAB-004. Each of the 20 example texts is searched through the lab's API (`POST /api/labs/hybrid-search/search`, real Ollama and PostgreSQL, Compose with the `ai` profile) with each K, in **two runs** (run 1 for all searches, then run 2), so 80 searches.

## Metrics

- **Measures, from the API** (as defined in the LAB-005 specification; R = passages judged directly relevant, grade 2; partially relevant passages, grade 1, are not counted): precision at K = |T ∩ R| / K; recall at K = |T ∩ R| / |R|; reciprocal rank = 1 / position of the first passage of R among the K, 0 if none. Recall and reciprocal rank do not apply when R is empty.
- **Independent check:** a script recomputes the three measures for each search from the returned lists and the example file, and compares them with the API's values (exact equality of the fractions, within 1e-12).
- **Aggregation:** per example (the primary record); counts of examples where one method is ≥ another; means per method only as descriptive values for H3, with the number of examples. No average is presented as a general result about the methods.
- **Effect of the waived pooling:** for each method and K, how many of the K passages belong to a subject other than the example's (the passage's `theme` against the subject of the example's judged passages). These passages count as not relevant without having been judged.
- **H4:** equality of the three lists (source IDs in order) and of the measures between run 1 and run 2 for each search.
- **Times** (lexical, embedding, vector, fusion, in milliseconds, from the API): recorded as single observations, not a benchmark.

## Raw results

Under `docs/experiments/EXP-006/`, without any Wikipedia text (only passage IDs, subjects, languages, positions, scores, distances, measures and times):
- `run.mjs` — the runner; `raw/run-1.json` and `raw/run-2.json` — the 40 searches of each run, as returned by the API (lists truncated to K by the API).
- `verify.mjs` — the independent check and the analysis; `summary.json` — its output (per search and per hypothesis).

`verify.mjs` reported **0 problems**: for all 40 searches of run 1 and the three methods, the recomputed precision, recall and reciprocal rank equal the API's values; every judged passage is in the corpus, and each example's judged passages belong to one subject.

Per example (P = precision at K, R = recall at K, RR = reciprocal rank; |R| = passages judged directly relevant; "other" = passages of a subject other than the example's among the K, lexical / vector / hybrid):

**K = 10**

| Example | Category | \|R\| | Lexical P / R / RR | Vector P / R / RR | Hybrid P / R / RR | Other L / V / H |
|---|---|---|---|---|---|---|
| en-01 | exact | 1 | 0.1 / 1 / 1 | 0.1 / 1 / 1 | 0.1 / 1 / 1 | 0 / 6 / 6 |
| en-02 | exact | 1 | 0.1 / 1 / 1 | 0.1 / 1 / 1 | 0.1 / 1 / 1 | 8 / 8 / 8 |
| en-03 | exact | 1 | 0.1 / 1 / 1 | 0.1 / 1 / 1 | 0.1 / 1 / 1 | 0 / 9 / 9 |
| en-04 | other-words | 1 | 0.1 / 1 / 0.25 | 0.1 / 1 / 1 | 0.1 / 1 / 0.5 | 0 / 0 / 0 |
| en-05 | other-words | 10 | 0.3 / 0.3 / 0.25 | 0.7 / 0.7 / 1 | 0.6 / 0.6 / 1 | 2 / 0 / 0 |
| en-06 | other-words | 3 | 0.1 / 0.3333 / 1 | 0.3 / 1 / 1 | 0.3 / 1 / 1 | 7 / 1 / 2 |
| en-07 | other-language | 1 | 0 / 0 / 0 | 0.1 / 1 / 1 | 0.1 / 1 / 0.25 | 6 / 0 / 1 |
| en-08 | other-language | 1 | 0 / 0 / 0 | 0.1 / 1 / 1 | 0.1 / 1 / 0.1429 | 2 / 1 / 3 |
| en-09 | name-and-other-words | 2 | 0.1 / 0.5 / 1 | 0.2 / 1 / 1 | 0.2 / 1 / 1 | 1 / 0 / 0 |
| en-10 | no-relevant | 0 | 0 / n/a / n/a | 0 / n/a / n/a | 0 / n/a / n/a | n/a |
| pt-01 | exact | 1 | 0.1 / 1 / 1 | 0.1 / 1 / 1 | 0.1 / 1 / 1 | 0 / 1 / 1 |
| pt-02 | exact | 1 | 0.1 / 1 / 1 | 0.1 / 1 / 1 | 0.1 / 1 / 1 | 0 / 4 / 4 |
| pt-03 | exact | 2 | 0.2 / 1 / 1 | 0.2 / 1 / 1 | 0.2 / 1 / 1 | 4 / 1 / 1 |
| pt-04 | other-words | 1 | 0.1 / 1 / 1 | 0.1 / 1 / 1 | 0.1 / 1 / 1 | 7 / 8 / 8 |
| pt-05 | other-words | 1 | 0.1 / 1 / 0.3333 | 0.1 / 1 / 0.3333 | 0.1 / 1 / 0.5 | 4 / 3 / 3 |
| pt-06 | other-words | 2 | 0.1 / 0.5 / 1 | 0.2 / 1 / 1 | 0.2 / 1 / 1 | 3 / 0 / 1 |
| pt-07 | other-language | 1 | 0 / 0 / 0 | 0.1 / 1 / 0.5 | 0.1 / 1 / 0.1429 | 7 / 6 / 5 |
| pt-08 | other-language | 1 | 0 / 0 / 0 | 0.1 / 1 / 1 | 0 / 0 / 0 | 2 / 4 / 4 |
| pt-09 | name-and-other-words | 2 | 0.2 / 1 / 1 | 0.2 / 1 / 1 | 0.2 / 1 / 1 | 4 / 4 / 4 |
| pt-10 | no-relevant | 0 | 0 / n/a / n/a | 0 / n/a / n/a | 0 / n/a / n/a | n/a |

**K = 5** (only the rows that differ from K = 10 in recall or reciprocal rank; precision is |T ∩ R| / 5 in every row): en-05 lexical R 0.2, vector R 0.4, hybrid R 0.3; en-06 hybrid R 0.6667; en-08 hybrid R 0, RR 0; en-09 hybrid R 0.5; pt-06 hybrid R 0.5; pt-07 hybrid R 0, RR 0. All K = 5 values are in `summary.json`.

**Passages of other subjects among the K** (18 examples with relevant passages): K = 5 — lexical 23, vector 19, hybrid 21 of 90 positions; K = 10 — lexical 57, vector 56, hybrid 60 of 180 positions.

**Times** (80 searches; single observations on this computer, not a benchmark; the first searches ran right after Ollama started): median lexical 223 ms (39 to 3,694), embedding 1,144 ms (155 to 16,532; the longest was the first search of run 1), vector 27 ms (9 to 830), fusion 0.4 ms (0.08 to 17).

## Findings

Each finding describes these 20 examples, this collection and these judgments; none shows that one method is better in general.

- **H1 — supported only through ties.** In the 6 "exact" examples, BM25's reciprocal rank at 10 was greater than or equal to the vector search's in 6 of 6, but all 6 were ties: both methods placed the relevant passage first. These exact names, codes and numbers did not separate the two methods; in particular, the vector search also found "Caloris Planitia", "Chicago Pile-1", "Heisenbug", "ITER", "TSR" and "224,7 dias" in first position.
- **H2 — supported.** In the 10 "other-words" and "other-language" examples, the vector search's recall at 10 was greater than or equal to BM25's in 10 of 10, and strictly greater in 7 of 10. In the 4 "other-language" examples, BM25 found no relevant passage at K = 5 or K = 10 (recall 0), and the vector search found every one (recall 1); the relevant passages are in the other language, so they share few words with the question.
- **H3 — supported.** Over the 18 examples with relevant passages, the mean recall at 10 was 0.646 for BM25, 0.983 for the vector search and 0.922 for the hybrid search, so the hybrid mean is above the lower mean and below the higher one. The hybrid recall at 10 was below the better method's in 2 examples: en-05 (0.6 against the vector search's 0.7) and pt-08 (0 against 1). In pt-08, the only relevant passage (English) was first in the vector list but absent from BM25's first 20, so it received only 1/61 ≈ 0.0164; the 10 passages found by both methods received more (the 10th, at positions 3 and 18, 1/63 + 1/78 ≈ 0.0287), so it was not among the hybrid's first 10. This is the disadvantage the lab names: "a passage at the top of only one list can be placed below a passage that is in the middle of both".
- **H4 — supported.** In the 40 searches compared (20 examples × 2 K), the three lists and the measures of run 2 were identical to run 1. Only the times differed.
- **Examples with no relevant passage** (en-10, pt-10): precision 0 for every method at both K, as expected; recall and reciprocal rank do not apply.
- **Precision** is limited by the small number of judged passages: 16 of the 18 examples have one or two, so precision at 10 cannot exceed 0.1 or 0.2, and it rarely separated the methods. Reciprocal rank separated them more: the hybrid search's was lower than the vector search's in en-04, en-07, en-08, pt-07 and pt-08, and higher than both methods' in pt-05 (0.5 against 0.3333).
- **Effect of the waived pooling:** about a third of the first 10 positions (56 to 60 of 180 per method) hold passages of another subject, which count as not relevant without having been judged. The share is similar for the three methods, so this record does not show that one method was penalized much more than another; whether any of those passages would have been judged relevant is unknown.

## Limitations

- **Small and specific:** 573 passages on ten subjects and 20 examples chosen by category quotas (6, 6, 4, 2 and 2 per category over both languages). Category counts of 2 to 6 examples cannot support conclusions about the categories in general.
- **Judgments:** the project's own, proposed by Claude and approved by the maintainer, in one step over the passages of each example's subject; the pooling step was waived. Passages of other subjects count as not relevant: precision can only be lower than or equal to its value with a complete judgment, and recall can be higher or lower. They are not ground truth.
- **Few relevant passages per example** make precision coarse and make recall jump between 0 and 1 in most examples.
- **One model, one set of settings:** EmbeddingGemma with LAB-004's profiles; BM25 with k1 = 1.2 and b = 0.75 and the lab's simplified word extraction (no stemming, no common-word removal, accents kept); RRF with constant 60 and 20 candidates. Other models, settings, fusion methods or word extraction can give other results.
- **The exact-name examples were easy for both methods** in this collection; they do not show whether BM25 helps with exact names in collections where many passages are close in meaning.
- **Times** are single observations on one laptop, right after the services started, with the model loaded during the first searches; they are not a benchmark.
- **Determinism (H4)** was checked on one computer, one model digest and one stored collection, in two runs a few minutes apart.

## Open questions

- Would pooling the methods' first 20 passages change the judgments, and therefore recall, for the examples with many passages of other subjects (en-02, en-03, pt-04, pt-07)?
- With a weighted fusion or another RRF constant (not offered by the lab), would pt-08's relevant passage stay among the first 10?
- Would exact names separate the two methods in a larger collection with many similar passages?

## Sources

Recorded, with the date checked and what each supports, in the [LAB-005 specification](../labs/LAB-005-hybrid-search.md#sources). Used here:
- Microsoft Learn, [Hybrid search overview (Azure AI Search)](https://learn.microsoft.com/en-us/azure/search/hybrid-search-overview) (checked 2026-12-08): keyword search can work better for "product codes, highly specialized jargon, dates, and people's names"; vector search finds conceptually similar information "even if there are no keyword matches". Basis of H1 and H2.
- Microsoft Learn, [Hybrid search scoring (RRF)](https://learn.microsoft.com/en-us/azure/search/hybrid-search-ranking) (checked 2026-12-08 and 2026-12-10): RRF uses the position of each item in the original rankings, with 1/(rank + k). Basis of H3 and of the pt-08 explanation.
- G. V. Cormack, C. L. A. Clarke and S. Büttcher, [Reciprocal Rank Fusion outperforms Condorcet and individual Rank Learning Methods](https://plg.uwaterloo.ca/~gvcormac/cormacksigir09-rrf.pdf), SIGIR 2009 (checked 2026-12-08 and 2026-12-11): the RRF formula and k = 60. The paper reports RRF results on other collections and systems; this experiment does not test its claims.

The statement that the hybrid search is not guaranteed to beat the better of its two methods is the project's own (see the specification); H3 checks it on these examples only.

## Reproduction

1. Generate the corpus (`datasets/wikipedia/SETUP.md`; `datasets/hybrid-search` until 2026-12-22) and check that `corpus.jsonl` has the SHA-256 above.
2. Start the lab with `docker compose up -d --build`, which downloads `embeddinggemma:300m-qat-q4_0` into Ollama when it is missing (README), then in LAB-005 press "Prepare database" and "Load sample passages" and wait until the 573 passages are stored.
3. From the repository root: `node docs/experiments/EXP-006/run.mjs` (it refuses to run if the collection is incomplete or the examples are unavailable), then `node docs/experiments/EXP-006/verify.mjs`.
4. Compare the lists and measures with the committed `raw/` and `summary.json`, for example with `git diff docs/experiments/EXP-006`: the scripts overwrite those files. With the same model digest, corpus and example file, the lists and measures are expected to be identical (H4); the times will differ.

## Publication

Pending: the maintainer decides whether and where to publish these results. They are recorded here with their limitations; no summary for publication was written.
