# EXP-003 — Classical Text Vectorization

*(Note, 2026-12-01: the lab was LAB-003 Classical Text Vectorization and is now LAB-002 Text Vectorization. The experiment number did not change. See [Renumbering of 2026-12-01](../roadmap.md#renumbering-of-2026-12-01).)*

## Status

Protocol updated on 2026-11-30 to match the approved LAB-002 specification, after its `/plan-lab` critical review. At that time it was not executed; it depended on the implementation, manual acceptance and review of LAB-002. Target release `v0.3.0`. All numeric examples below are expectations under the approved algorithm, calculated with a throwaway program during planning, not results from the backend. Update this protocol to match the approved lab before execution; do not retrospectively change hypotheses or discard contrary observations.

Updated on 2026-12-01, before execution: the lab numbers, and the optional interface steps, because the page no longer shows metrics or a comparison between runs. On the same day, after the first independent review of LAB-002, the text of D3 in the dataset table was corrected: it had lost its first word (`o`). The file, the expected values and the hypotheses did not change; they already used the correct text. After the second review, the optional interface steps were made to match the page (its column headers and how to find the words of D3), N, DF and ordinal order were defined, and one rounded value received “approximately”; nothing else changed.

**Executed on 2026-12-02**, twice, after LAB-002 was accepted by the maintainer and reviewed three times. The protocol, hypotheses and expected values were not changed before or after execution. All five cases returned HTTP 200, the two runs returned byte-identical responses, and H1, H2 and H3 were supported for this corpus. The actual values matched the analytical expectations. See [Raw results](#raw-results) and [Findings](#findings).

## Related lab

[LAB-002 — Text Vectorization](../labs/LAB-002-text-vectorization.md). The experiment investigates numerical text representations using the actual local API after the normal review workflow. It is not a UI evaluation or a comparison of search quality. The repository baseline for planning is `v0.2.1`, archive commit `e929b25d9fee9da11f61935fe0498731802f0a1a`. The execution used commit `3dd512dc350ec6da90ef4388d6aacd01d6aaa449` on branch `feature/add-text-vectorization`.

## Terms used in this protocol

- **Unigram:** one word used as a term, as in Bag of Words and TF-IDF in LAB-002.
- **Bigram:** two consecutive words used as one term: an n-gram of size 2.
- **Smoothed IDF:** the IDF formula with 1 added to the top and bottom of the fraction, `ln((1 + N) / (1 + DF)) + 1`, as in LAB-002. N is the number of documents in the corpus (the page calls it “total”), and DF (document frequency) is the number of documents that contain the term.
- **Ordinal order:** terms sorted by the codes of their characters, not alphabetically for a language; for example, accented letters can come after z.
- **Coordinate:** one position of a vector. In a run, each coordinate corresponds to one vocabulary term.
- **Vector magnitude normalization:** scaling every vector to the same length, for example dividing it by the square root of the sum of its squared values (L2 normalization). LAB-002 does not do this.

## Research question

How do word order, term frequency and the composition of a corpus affect the numerical representation of its documents under Bag of Words, word N-grams and TF-IDF?

More specifically, can documents with the same word counts be distinguished by counting consecutive word sequences, and can the weights of unchanged documents change when another document is added to their corpus?

## Hypothesis

- **H1 — Word order:** Two documents containing the same words with the same counts but in a different order produce identical unigram count vectors. Exact-length word bigrams can distinguish the selected pair. Unigram TF-IDF does not restore order: the two documents still have equal vectors within the same corpus.
- **H2 — Term weighting:** For the selected corpus and smoothed TF-IDF variant, terms occurring once in their respective documents can receive different nonzero weights depending on their document frequency. The IDF of a term that appears in all documents is 1 under the chosen formula. TF-IDF and Bag of Words can have identical summary metrics while their numerical values differ.
- **H3 — Corpus influence:** Adding a document composed entirely of existing vocabulary terms can change the TF-IDF weights of unchanged documents without changing their unigram counts or vocabulary. The chosen additional document will change the IDF of at least one term in the original documents.

H1 is an existence demonstration, not a claim that bigrams distinguish every possible reordering. H2 concerns per-occurrence weighting, not the claim that a rare word always has the highest final weight. H3 concerns this specific corpus change and formula, not a universal direction of change. Equal results and departures from expectations are recorded, not hidden.

## Dataset and versions

Use the exact canonical Portuguese sample from the approved LAB-002 specification, which gives the full file content, size (85 bytes) and expected SHA-256 (`c0758f837bdefcb9c2993a09c0cb12919ffe55fe9d1aa84136299ea23e089855`). Read it from disk at execution; do not repeat its documents as literals in the runner. Stop without sending requests if the hash is different.

| Document | Exact string |
|---|---|
| D1 | `o gato persegue o cachorro` |
| D2 | `o cachorro persegue o gato` |
| D3 | `o gato dorme` |
| D4 (only in extended corpus) | `dorme` |

- Baseline corpus C: `[D1,D2,D3]` in that order, from `datasets/vectorization/portuguese.json`.
- Extended corpus C+: append D4 to the baseline array, leaving all previous document strings and order unchanged. D4 contains only an existing word, controlling for vocabulary growth. Keep the derived input in the exact request artifact; do not duplicate the baseline file.
- `datasets/vectorization/english.json` is a structurally equivalent educational sample but not part of the fixed experiment. Do not switch languages between cases. Testing bilingual behavior belongs to the lab test suite.
- Samples were chosen to expose known properties; this is a controlled teaching demonstration rather than a representative sampling study.

Record at execution:

| Item | Value |
|---|---|
| Lab specification version, approval and review | Specification approved on 2026-11-30; lab accepted by the maintainer on 2026-12-02 after three independent reviews (the third on commit `2bfb750`, with its findings fixed in commit `3dd512d`) |
| Actual Git commit, branch, working tree status | `3dd512dc350ec6da90ef4388d6aacd01d6aaa449`, `feature/add-text-vectorization`; the only change was the new, untracked `docs/experiments/EXP-003/` folder with the two scripts |
| Actual execution date/time and timezone | Run 1 started at 2026-12-02T13:47:41Z (10:47 in America/Sao_Paulo, UTC−3); run 2 followed it in the same session, against the same API process (see each `run.json`) |
| SHA-256 of canonical sample file | `c0758f837bdefcb9c2993a09c0cb12919ffe55fe9d1aa84136299ea23e089855` (85 bytes), as expected |
| .NET SDK/runtime, OS, Node version | .NET SDK 10.0.402; Windows_NT 10.0.26300 x64; Node.js v24.22.1. `run.json` lists the installed runtimes (Microsoft.NETCore.App up to 10.0.13), not the one that the API process used |
| API route and startup command | `POST http://127.0.0.1:5080/api/labs/vectorization/run`, started from the repository root with `dotnet run --project src/backend/AiEngineeringLab.Api --launch-profile http`; `GET /api/health` returned 200 `{"status":"ok"}` before the runs |
| Extraction policy and formula | As approved: NFC, invariant lowercase, NFC again, word extraction, exact-length bigrams, raw TF, smoothed IDF, no vector magnitude normalization. The three LAB-002 reviews checked the implementation against this policy, and the backend tests (267 passed on 2026-12-02) check it |

## Configurations

Execute all five configurations in the order listed. Do not edit inputs except the predefined addition of D4. Use one variable at a time for the relevant comparisons. Run the complete sequence twice, and save each run in its own folder (see [Raw results](#raw-results)). Compare the vocabulary order, counts and weights, and record any difference.

| Case | Corpus | Strategy | `ngramSize` | Purpose |
|---|---|---|---|---|
| A1 | C | `bagOfWords` | null | Baseline for H1/H2/H3 |
| A2 | C | `ngrams` | 2 | Word order, compared with A1 |
| A3 | C | `tfidf` | null | Weighting compared with A1; word order limitation |
| B1 | C+ | `bagOfWords` | null | Control for corpus change, compared with A1 |
| B2 | C+ | `tfidf` | null | Corpus influence, compared with A3 and B1 |

A1 versus A2 changes only term extraction. A1 versus A3 and B1 versus B2 change only weighting. A1 versus B1 and A3 versus B2 change only the corpus. Size-3 n-grams and other inputs are available for learners to explore, but are not part of the fixed protocol. Character n-grams and similarity metrics are outside the LAB-002 scope.

## Metrics

From the API (not shown in the lab since 2026-12-01):

- **Documents** (`metrics.documentCount`): length of the submitted corpus.
- **Vocabulary size** (`metrics.vocabularySize`): number of distinct extracted terms; equals the length of every document vector for that run.
- **Extracted terms** (`metrics.termCount`): sum of term occurrences in all documents, including repetitions. In TF-IDF this is still the count before weighting, not the sum of weights.

Primary evidence (actual intermediate artifacts, not metrics): ordered vocabulary, per-document vectors, TF counts, DF and IDF in weighted runs. Use coordinate comparisons only within the same vocabulary or match by term name. Do not compare a count with a weight as if they measured the same quantity. No cosine similarity, distance, retrieval relevance, timing, cost or quality score.

### Analytical expectations (pre-execution)

Under the approved LAB-002 algorithm, the baseline unigram vocabulary in ordinal order is `[cachorro, dorme, gato, o, persegue]`.

| Case | Documents | Vocabulary size | Extracted terms |
|---|---:|---:|---:|
| A1 | 3 | 5 | 13 |
| A2 | 3 | 6 | 10 |
| A3 | 3 | 5 | 13 |
| B1 | 4 | 5 | 14 |
| B2 | 4 | 5 | 14 |

Expected A1 count vectors:

| Document | cachorro | dorme | gato | o | persegue |
|---|---:|---:|---:|---:|---:|
| D1 | 1 | 0 | 1 | 2 | 1 |
| D2 | 1 | 0 | 1 | 2 | 1 |
| D3 | 0 | 1 | 1 | 1 | 0 |

Expected A2 counts (vocabulary rows, document vectors in columns):

| Term | D1 | D2 | D3 |
|---|---:|---:|---:|
| cachorro persegue | 0 | 1 | 0 |
| gato dorme | 0 | 0 | 1 |
| gato persegue | 1 | 0 | 0 |
| o cachorro | 1 | 1 | 0 |
| o gato | 1 | 1 | 1 |
| persegue o | 1 | 1 | 0 |

Expected A3 and B2 IDF, using `IDF(t) = 1 + ln((1 + N)/(1 + DF(t)))`. Each actual weight should equal the document's raw count times the IDF. Values here are rounded for readability only.

| Term | DF in C | IDF in C | DF in C+ | IDF in C+ |
|---|---:|---:|---:|---:|
| cachorro | 2 | 1.287682 | 2 | 1.510826 |
| dorme | 1 | 1.693147 | 2 | 1.510826 |
| gato | 3 | 1.000000 | 3 | 1.223144 |
| o | 3 | 1.000000 | 3 | 1.223144 |
| persegue | 2 | 1.287682 | 2 | 1.510826 |

In A3, D3 contains `o`, `gato` and `dorme` once each. The expected weights are 1 for `o` and `gato`, and approximately 1.693147 for `dorme`. D1 and D2 remain equal because all their unigram counts match. In C, `o` appears twice in D1 and D2 and has weight 2 there, the largest weight in those vectors, although its IDF is among the lowest. These expected values illustrate that the final weight depends on both TF and IDF.

In B1, the count vectors for D1–D3 are the same as in A1, and D4 is `[0,1,0,0,0]`. In B2, the raw counts for D1–D3 are unchanged. In D3, the weight of `dorme` decreases from approximately 1.693147 to approximately 1.510826, while the weights of `o` and `gato` increase from 1 to approximately 1.223144. No vocabulary term is added. These expected values illustrate that IDF can change in different directions.

## Raw results

Executed on 2026-12-02. The runner is [`EXP-003/run.mjs`](EXP-003/run.mjs), and [`EXP-003/compare.mjs`](EXP-003/compare.mjs) checks the hypotheses in each run and compares the two runs. Both were written for this execution, as specified below; unlike the EXP-001 and EXP-002 scripts, they save the exact bytes sent and received and never overwrite a folder. The raw files are in [`EXP-003/run-1`](EXP-003/run-1/run.json), [`EXP-003/run-2`](EXP-003/run-2/run.json) and [`EXP-003/comparison.json`](EXP-003/comparison.json).

- **Output folder:** the first argument is required, and the script creates that folder. If it already exists, the script stops without sending requests or changing files. The maintainer's runs use `docs/experiments/EXP-003/run-1` and `docs/experiments/EXP-003/run-2`. Anyone reproducing the experiment chooses another folder, so the recorded evidence is not changed.
- **Requests and responses:** for each case from `a1` to `b2`, serialize the request once, then save and send the same bytes as `request-<case>.json`. Save the exact response body as `response-<case>.json`, without parsing or formatting it. Parse only a copy for the checks.
- **Run record:** `run.json` records the execution date and time; API URL; Git commit and working tree status; .NET, Node.js and operating system versions; and dataset SHA-256. For every case, it records the HTTP status, content type, and SHA-256 of the request and response bytes. After each response, save its files and update `run.json` before checking the result or continuing.
- **Failures:** for a non-200 response, save the body and run record before stopping with a nonzero exit code. If there is no response, save the request and the error. Keep failed runs; use a new folder to try again.
- **Comparison:** compare the saved responses from both runs using the repeatability rules below. Also compare the request and response hashes. Save the comparison without changing either run folder, and record the commands, exit codes and any differences. Link the actual files here only after they exist.

| Case | HTTP status | Actual document count | Actual vocabulary size | Actual extracted terms | Artifact |
|---|---|---|---|---|---|
| A1 | 200 | 3 | 5 | 13 | [request](EXP-003/run-1/request-a1.json), [response](EXP-003/run-1/response-a1.json) |
| A2 | 200 | 3 | 6 | 10 | [request](EXP-003/run-1/request-a2.json), [response](EXP-003/run-1/response-a2.json) |
| A3 | 200 | 3 | 5 | 13 | [request](EXP-003/run-1/request-a3.json), [response](EXP-003/run-1/response-a3.json) |
| B1 | 200 | 4 | 5 | 14 | [request](EXP-003/run-1/request-b1.json), [response](EXP-003/run-1/response-b1.json) |
| B2 | 200 | 4 | 5 | 14 | [request](EXP-003/run-1/request-b2.json), [response](EXP-003/run-1/response-b2.json) |

The table shows run 1; run 2 returned the same values. Commands, run from the repository root in PowerShell:

```text
node docs/experiments/EXP-003/run.mjs docs/experiments/EXP-003/run-1          # exit 0
node docs/experiments/EXP-003/run.mjs docs/experiments/EXP-003/run-2          # exit 0
node docs/experiments/EXP-003/compare.mjs docs/experiments/EXP-003/run-1 docs/experiments/EXP-003/run-2 docs/experiments/EXP-003/comparison.json   # exit 0
```

Running `run.mjs` again with the existing `run-1` folder stopped with exit code 2, without sending requests or changing files, as specified.

Actual values from run 1 (weights rounded to six decimals here; the files have full precision):

- **A1 vocabulary** (ordinal order): `[cachorro, dorme, gato, o, persegue]`. Count vectors: D1 `[1,0,1,2,1]`, D2 `[1,0,1,2,1]`, D3 `[0,1,1,1,0]`.
- **A2 vocabulary:** `[cachorro persegue, gato dorme, gato persegue, o cachorro, o gato, persegue o]`. Count vectors: D1 `[0,0,1,1,1,1]`, D2 `[1,0,0,1,1,1]`, D3 `[0,1,0,0,1,0]`.
- **A3:** DF `[2,1,3,3,2]`; IDF 1.287682072452, 1.693147180560, 1 (exactly), 1 (exactly) and 1.287682072452. Weights: D1 and D2 `[1.287682, 0, 1, 2, 1.287682]`, D3 `[0, 1.693147, 1, 1, 0]`.
- **B1:** the count vectors of D1–D3 are the same as in A1, and D4 is `[0,1,0,0,0]`.
- **B2:** DF `[2,2,3,3,2]`; IDF 1.510825623766 for `cachorro`, `dorme` and `persegue`, and 1.223143551314 for `gato` and `o`. Weights: D1 and D2 `[1.510826, 0, 1.223144, 2.446287, 1.510826]`, D3 `[0, 1.510826, 1.223144, 1.223144, 0]`, D4 `[0, 1.510826, 0, 0, 0]`.
- **Repeatability:** for every case, the request bytes and the response bytes of the two runs are identical (for example, response SHA-256 of A1 `a116734597d0…`, A2 `ccf85df0d54c…`, A3 `58516fd4092f…`, B1 `0ebc6bc59f70…`, B2 `a9579f4c06cb…`; the full hashes are in each `run.json`). So the vocabulary order, counts, DF, metrics, IDF and weights are equal too, not only within the tolerance.

## Findings

All 13 checks of `compare.mjs` passed in each run (see `comparison.json`), and no observation differed from the analytical expectations. The checks were made against the unrounded API data, with the conditions below, defined before execution:

- H1: A1 D1 and D2 count vectors equal; A2 D1 and D2 differ; A3 D1 and D2 equal within their shared unigram vocabulary.
- H2: A1/A3 vocabulary and all three summary metrics match; in A3, `o`, `gato` and `dorme` have equal raw TF in D3, but the IDF and weight of `dorme` are different from those of `o` and `gato`; `o` and `gato`, which appear in every document, have IDF 1. Check TF times IDF for every weighted coordinate, using a small numeric tolerance (absolute `1e-10` unless the approved contract uses another precision).
- H3: A1/B1 and A3/B2 share the unigram vocabulary; raw counts of D1–D3 match; IDF and at least one unchanged document's weight differ in A3/B2. Report both increases and decreases, without ranking the strategies.
- Repeatability: compare vocabulary ordering and all raw counts/metrics exactly; compare weights with stated tolerance (also record byte equality if raw response files match). Record the actual comparison rather than assuming deterministic output.

Results:

- **H1 — supported for the selected pair.** D1 and D2 have equal unigram count vectors (A1) and equal TF-IDF vectors (A3). With exact-length bigrams (A2), their vectors differ in two coordinates: `cachorro persegue` (0 and 1) and `gato persegue` (1 and 0). This shows that counting single words loses the order that distinguishes these two documents, and that bigrams keep enough local order to distinguish them. It does not show that bigrams distinguish every reordering.
- **H2 — supported.** A1 and A3 have the same vocabulary and the same three metrics (3, 5 and 13), although their values differ: counts in A1 and weights in A3. In D3 of A3, `o`, `gato` and `dorme` each have TF 1, but `dorme` (DF 1) has IDF and weight 1.693147, while `o` and `gato` (DF 3, in every document) have IDF exactly 1 and weight 1. Every weight in A3 and B2 equals TF × IDF within 1e-10. As expected, the highest weight in D1 and D2 is that of `o` (2), whose IDF is among the lowest, because it appears twice: the final weight depends on both TF and IDF.
- **H3 — supported for this corpus change.** Adding D4 (`dorme`) did not change the vocabulary or the counts of D1–D3 (A1/B1 and A3/B2). It changed the DF of `dorme` from 1 to 2 and N from 3 to 4, and so every IDF: `dorme` decreased from 1.693147 to 1.510826, while the others increased (`cachorro` and `persegue` from 1.287682 to 1.510826; `gato` and `o` from 1 to 1.223144). As a result, every nonzero weight of the unchanged documents changed: 10 increased and one decreased (`dorme` in D3). The direction depends on this corpus and formula; it is not a general rule.
- **Repeatability:** the two runs, against the same API process, returned byte-identical responses for every case.

These results are empirical observations of the LAB-002 implementation with one constructed corpus. They agree with the properties of the selected algorithm, which the analytical expectations predicted; they do not add evidence beyond this corpus and formula. This experiment cannot establish semantic understanding or predict which method retrieves better documents, and it does not rank the strategies.

## Limitations

- One small, intentionally constructed Portuguese corpus; no generalization to all corpora, languages or document formats. The English sample is not an independent research replication.
- The word extraction policy, exact-length windows and smoothed TF-IDF formula are fixed educational choices. Alternative preprocessing, vocabulary construction, IDF formulas or normalization can change numerical results.
- Equality of vectors within a shared vocabulary is not equality of meaning. Different vectors do not prove semantic difference. Bigram counts preserve local order only.
- No trained model, vector comparison function, retrieval task, benchmark, statistical inference or assessment of production suitability. The experiment tests deterministic properties, not a population-level hypothesis.
- No UI/usability findings here; these belong to `/refine-lab` and manual evaluation.
- Both runs used the same API process on one Windows computer. They show repeatability within that process, not across restarts, operating systems or .NET versions. The Linux container was checked for LAB-002, but not with this protocol.
- `run.json` lists the installed .NET runtimes, not the one that the API process used, and each listed line ends with a carriage return (`\r`), because the script splits the command output only at line feeds. The recorded files were kept as they were produced.
- The optional interface steps of [Reproduction](#reproduction) were not part of this execution; the raw API files are the evidence.

## Sources

Checked on 2026-11-30, and again on 2026-12-02 during the third review of LAB-002: every page was accessible. The TfidfTransformer page was truncated by the reading tool, so its formula and defaults were read only in the tool's summary on that date; on 2026-11-30 they were read on the page. Microsoft documentation is the primary source for classical text representations and weighting. scikit-learn adds the exact formula and limitations. These sources support the expected concepts; they are not evidence that LAB-002 was executed. See the [LAB-002 sources](../labs/LAB-002-text-vectorization.md#sources) for quotes and details.

| Source | URL | Date checked | Supports and limits |
|---|---|---|---|
| Microsoft Learn — Data transformations (ML.NET) | https://learn.microsoft.com/en-us/dotnet/machine-learning/resources/transforms | 2026-12-02 | Vectors of word n-gram counts (H1). |
| Microsoft Learn — TextCatalog.ProduceWordBags | https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.textcatalog.producewordbags?view=ml-dotnet | 2026-12-02 | The option to use only one n-gram length (H1). By default, it also includes shorter lengths, unlike this experiment. |
| Microsoft Learn — NgramExtractingEstimator.WeightingCriteria | https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.transforms.text.ngramextractingestimator.weightingcriteria?view=ml-dotnet | 2026-12-02 | General definitions of TF, IDF and TF-IDF (H2/H3), not this experiment's exact IDF formula. |
| Microsoft Learn — Extract N-Gram Features from Text | https://learn.microsoft.com/en-us/azure/machine-learning/component-reference/extract-n-gram-features-from-text?view=azureml-api-2 | 2026-12-02 | TF and TF-IDF as general concepts (H2/H3). It includes n-grams up to the selected size, while this experiment uses exact-length bigrams. Its IDF is not smoothed and gives 0, not 1, to a term in every document. The experiment does not use Azure. |
| scikit-learn — Feature extraction, text section | https://scikit-learn.org/stable/modules/feature_extraction.html#text-feature-extraction | 2026-12-02 | Loss of order with word counts, and some local order with n-grams (H1). Its larger-vocabulary example combines 1-grams and 2-grams, so it is not evidence for exact-length bigrams. |
| scikit-learn — TfidfTransformer | https://scikit-learn.org/stable/modules/generated/sklearn.feature_extraction.text.TfidfTransformer.html | 2026-12-02 | The smoothed IDF formula, raw TF and `norm=None`, which turns off its default L2 normalization (H2/H3). |

## Reproduction

After approval, implementation, manual acceptance and `/review-lab LAB-002`, run `/run-experiment EXP-003` or follow the equivalent manual workflow.

1. Check that the LAB-002 implementation matches its approved extraction rules and API contract. Record any approved protocol change before running. From the repository root, start the API with `dotnet run --project src/backend/AiEngineeringLab.Api --launch-profile http`. Verify `GET http://127.0.0.1:5080/api/health`.
2. The runner and the comparison script are in `docs/experiments/EXP-003/`. From the repository root, the maintainer ran `node docs/experiments/EXP-003/run.mjs docs/experiments/EXP-003/run-1`, then runs it again with `docs/experiments/EXP-003/run-2`. Anyone reproducing the experiment uses two other new folders. Each run sends A1, A2, A3, B1 and B2 in order. Then `node docs/experiments/EXP-003/compare.mjs <run 1> <run 2> <new output file>` checks the hypotheses and compares the two runs. Use an upper-case drive letter on Windows if Node.js is started from a shell, as recorded for LAB-002. Record any errors or differences.
3. Inspect the returned vocabulary, counts and weights and check the hypotheses. Use unrounded backend data; record actual values separately from analytical expectations. Do not infer successful execution from a code review or screenshots.
4. Optional UI reproduction (this does not replace the raw API evidence): start the frontend using the README and open `/labs/vectorization`. Load the Portuguese sample and follow these steps without reloading the page:
   1. Run Bag of Words (A1) and compare the Doc. 1 and Doc. 2 columns. Then run N-grams with size 2 (A2) and compare them again.
   2. Run TF-IDF (A3). In the Doc. 3 column, open the details of the terms whose value is not 0, and check how their counts become weights. Write down the weights of D1–D3, because each run replaces the result.
   3. Add a document containing only `dorme` and run TF-IDF again (B2). Compare the weights of D1–D3 with the ones you wrote down.

   The page shows only one result and no metrics (changed on 2026-12-01), so it cannot show the counts in two runs at the same time. Use the raw files for the comparisons, including A1 versus B1, and for the metrics. Do not treat interface feedback as research findings.
5. Complete the Raw results and Findings sections, record limitations and actual publication status. Do not change lab acceptance or publish a release without the maintainer.

## Publication

Not published. After measured results are available, the maintainer may share a short explanation and actual lab screenshot, linking the repository and reproducible experiment. Distinguish demonstrated results from theoretical expectations; do not claim one representation is universally superior, or that the experiment measured semantic similarity or retrieval quality. Release notes and publication decisions remain under the existing workflow.
