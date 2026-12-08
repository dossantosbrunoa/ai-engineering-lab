# EXP-004 — Text Embeddings

## Status

*(Clarification added on 2026-12-07, cross-lab review: the paragraph below is the status at planning time and is kept as written. The protocol was executed on 2026-12-03; see the paragraph after it. No measurement or result of this record was changed.)*

Proposed protocol, 2026-12-02. Target release `v0.4.0`. Not executed. Run only after LAB-003 implementation, manual acceptance and independent review, following `docs/development-workflow.md`. Planning baseline: v0.3.0 archive commit `fc665cb685e6a10c9b7b0a3e042f95f64dbfc854`. EXP-002 remains linked to LAB-XXX and EXP-003 to LAB-002. Confirm the final approved lab contract and freeze this protocol before any semantic runs. Never change hypotheses retrospectively.

**Frozen and executed on 2026-12-03** (`/run-experiment EXP-004`), after LAB-003 was accepted by the maintainer and reviewed three times. Before the runs, the protocol was checked against the accepted lab (case IDs, the shared anchors of H2 and H3, 18 cases per locale, input preparation) and needed no change; the dataset hashes and the model digest were frozen in the runner. The protocol, hypotheses and margin were not changed before or after execution. Both runs completed: 72 of 72 requests returned HTTP 200, with no contract problem. H1, H2 and H3 were supported for these cases; the two runs returned identical scores and vectors. See [Raw results](#raw-results) and [Findings](#findings).

## Related lab

[LAB-003 — Text Embeddings](../labs/LAB-003-text-embeddings.md). Investigates actual model representations and numerical comparison, not UI usability, training, or search quality.

## Research question

Can a single local multilingual embedding model produce representations whose cosine similarity distinguishes selected related and unrelated texts, including translations, without relying solely on identical words? What limitations appear in selected contrasting and ambiguous examples?

## Hypothesis

- H1 — Identity: in both locales, an identical input pair will produce cosine similarity within 0.00001 of 1 in each run. This is a numerical sanity check, not evidence of semantic quality.
- H2 — Relatedness: for each locale, the `related-word` and `animal` pairs will each have a strictly greater score than `unrelated`, using the shared first input in that locale. The `paraphrase` pair is exploratory because it does not have the same anchor as `unrelated`.
- H3 — Multilingual: `multilingual` (Portuguese orientation) will score higher than `unrelated` (Portuguese); `multilingual` (English orientation) will score higher than `unrelated` (English). This tests selected translation pairs only, not general multilingual accuracy.

Use a comparison margin of 0.00001 to avoid treating insignificant floating-point differences as support: a difference larger than the margin supports the corresponding comparison, less than the negative margin contradicts it, and within the margin is inconclusive. H2/H3 supported only when every required comparison supports them in both repeated runs; otherwise report mixed, contradicted or inconclusive as applicable, with individual results. H1 supported only if all required identity runs meet tolerance; failures are recorded. Thresholds are experimental decision rules, not semantic classification thresholds for the app.

Exploratory (no predetermined outcome): antonyms, contrasting terms, ambiguity/context, paraphrases, negation, word order, question/functional associations and cross-language sentences. Report observed values without inventing expected rankings or claiming a general ability to detect negation. If necessary revise this protocol before execution only, with approval and documented rationale.

## Dataset and versions

Canonical files from LAB-003: `datasets/text-embeddings/portuguese.json` and `datasets/text-embeddings/english.json`; use stable IDs and exact strings from the approved spec. Execute all 18 cases in each locale, 36 pairs total, twice (72 requests if unchanged). Read directly from disk, no duplicate literal corpus in runner. Freeze actual SHA-256 and byte sizes before first execution and stop on mismatch. The `ambiguity` pair uses full sentences (English: river bank / money at the bank; Portuguese: park bench / money at the bank), and the `context` pair uses short phrases with the same two meanings; interpret qualitatively, not as directly controlled translations. Related-word English hound is narrower than dog, so do not claim strict synonym equivalence across languages. The mixed-language pairs reverse inputs across locales; repeated orientations are not independent evidence. Samples are intentionally small teaching cases, not a representative benchmark.

Record before execution:

| Item | Value |
|---|---|
| Lab approval/review and spec version | LAB-003 accepted by the maintainer on 2026-12-03 after three `/review-lab` rounds; the fixes of the third review were not reviewed again, by the maintainer's decision. Specification as of commit `437d87c` |
| Commit, branch, working tree status | `437d87cad0cd5cdebfb02b1d73a59bbc6ad421f4`, branch `feature/add-text-embedding-class`; working tree clean except the new, untracked `docs/experiments/EXP-004/` (this runner and its output). That commit was later replaced on the branch by `a52e938`, which adds this record and its files; the `src`, `datasets`, `compose.yaml` and `.github` trees of both commits are identical (checked 2026-12-03 during the v0.4.0 release preparation) |
| Date/time/timezone | 2026-12-03, America/Sao_Paulo (UTC−3). Run 1: 16:30:26–16:30:37 UTC; run 2: 16:30:42–16:31:05 UTC |
| Dataset hashes and byte lengths | `portuguese.json`: 1,734 bytes, SHA-256 `830baf69001fad52e5a317b04bc8b26a071d5b964d90aeba4f167050ebd989cd`; `english.json`: 1,623 bytes, SHA-256 `7d8c730f5c088b72a4ade897b84e2246f26c7d3f5b4e1d5e40d7638daf87fb4b` (checked by the runner before each run) |
| OS, CPU, RAM, accelerator usage | Windows 11 Home 10.0.26300 x64; Intel Core i5-1334U (10 cores, 12 threads); 15.7 GB RAM. Docker Desktop 29.9.3 on WSL2 (kernel 6.18.58.1), 12 CPUs and 7.6 GiB for containers. No GPU configured in Compose; `ollama ps` after each run: `100% CPU` |
| .NET SDK/runtime and Node version if used | API in the Compose image `mcr.microsoft.com/dotnet/aspnet:10.0` (ASP.NET Core runtime 10.0.15); host .NET SDK 10.0.402 (not used by the run); runner on Node v24.22.1 |
| Ollama version, image digest if containerized | Ollama 0.40.19, image `ollama/ollama@sha256:7e8c7ba387b11b09dcce1eff1118b1ab433564ed263434a7730c209f2ee346f4` |
| Exact model tag, full digest, quantization, actual dimensions | `embeddinggemma:300m-qat-q4_0`, digest `101341d65c2ccbf23f16650b79d30b9fca94a45ffa09a9984c600157b81a58df` (same before and after both runs), 238,539,501 bytes, GGUF, family `gemma3`, 307.58M parameters, quantization `Q4_0`, context length 2,048; 768 dimensions in every response |
| Package versions / API client | No AI SDK: the API's own HTTP client (`OllamaEmbeddingClient`), one `POST /api/embed` per comparison |
| Input preparation/prefix, truncation and effective model options | Both texts prefixed once with `task: sentence similarity | query: `; `truncate: false`; no `dimensions` field (model default); no other options |
| Startup command, endpoint, timeout and health checks | `docker compose --profile ai up --build -d`; model already in the `ollama-models` volume (`ollama list`, pulled 2026-12-02); `GET http://127.0.0.1:8080/api/health` → `{"status":"ok"}`; endpoint `http://127.0.0.1:8080/api/labs/text-embeddings/run` through the Compose web proxy; API timeout 45 s |

## Configurations

One fixed model candidate `embeddinggemma:300m-qat-q4_0`, advertised 239 MB; confirm full digest (planning prefix `101341d65c2c`), exact artifact and local settings before freeze. Use approved task preparation consistently for both inputs; no silent truncation. Run against actual local backend `POST /api/labs/text-embeddings/run`, never provider mocks or fabricated outputs. Both locale datasets are sent unchanged; UI locale is not a model parameter. Run twice sequentially with same model, inputs and settings; record run order and whether model was warm. No throughput or cold-start comparison intended. Do not change model or retry with a different artifact after an unexpected result. If service fails, record failure and any explicitly identified rerun; do not discard failed cases.

## Metrics

Primary: signed cosine similarity, unitless, [-1,1]. Formula `dot(A,B)/(norm(A)*norm(B))`. Independently recompute from full returned vectors using double precision (or JS Number in runner) and compare to API result with absolute tolerance 0.00001. Validate finite values, expected dimensions, both nonzero norms, response model identity and correct input order. Record identity deviation from 1, H2/H3 pair differences and absolute score difference between repetitions. Score repeatability within tolerance is an observation, not a guarantee of byte-identical results across hardware. Record vector differences if useful without requiring exact float equality. HTTP status and invalid response counts are protocol checks, not semantic metrics. No score percentages, arbitrary similar/not-similar classifications, performance benchmarks or distance metrics.

## Raw results

Evidence in [`EXP-004/`](EXP-004/) (1.6 MB in total):
- [`run.mjs`](EXP-004/run.mjs): the runner. It reads both datasets from disk, stops on a hash mismatch, sends every case in file order (Portuguese, then English), and saves the exact request and response bytes of each case and a `run.json` record (environment, model digest before and after, HTTP status, SHA-256 of each request and response, timestamps, `ollama ps`).
- [`run-1/`](EXP-004/run-1/) and [`run-2/`](EXP-004/run-2/): 36 requests and 36 responses each, with full vectors.
- [`compare.mjs`](EXP-004/compare.mjs) and [`comparison.json`](EXP-004/comparison.json): the checks and decision rules below, applied to the saved files only.

Commands and exit codes (from the repository root):

```bash
node docs/experiments/EXP-004/run.mjs docs/experiments/EXP-004/run-1    # exit 0, 0 failed cases
node docs/experiments/EXP-004/run.mjs docs/experiments/EXP-004/run-2    # exit 0, 0 failed cases
node docs/experiments/EXP-004/compare.mjs docs/experiments/EXP-004/run-1 docs/experiments/EXP-004/run-2 docs/experiments/EXP-004/comparison.json    # exit 0
```

Run 2 started about 5 seconds after run 1 ended; the model was loaded during the first request of run 1 (1,290 ms; the next requests of run 1 took about 60 ms) and stayed loaded for run 2. The times are recorded only to show which request loaded the model; they are not a benchmark.

**Protocol checks:** 72 of 72 requests returned HTTP 200. Every response named `embeddinggemma:300m-qat-q4_0`, had 768 finite values per vector and nonzero norms. The cosine similarity recomputed from the full vectors in double precision differed from the API value by at most 3.1 × 10⁻⁹ (tolerance 0.00001). Input order: each of the 57 distinct texts got exactly the same vector wherever it was sent, as text A or text B, in both runs (maximum difference 0), so no pair was swapped. The vector lengths were between 0.9999997 and 1.0000004.

**Scores** (signed cosine similarity, unitless, rounded here to six decimal places; the exact values are in the responses and `comparison.json`):

| Case | Text A | Text B | Run 1 | Run 2 |
|---|---|---|---|---|
| `pt-BR-identical` | Cachorro | Cachorro | 1.000000 | 1.000000 |
| `pt-BR-related-word` | Cachorro | Cão | 0.978752 | 0.978752 |
| `pt-BR-animal` | Cachorro | Gato | 0.699766 | 0.699766 |
| `pt-BR-unrelated` | Cachorro | Computador | 0.676726 | 0.676726 |
| `pt-BR-association` | Médico | Hospital | 0.708779 | 0.708779 |
| `pt-BR-functional` | Carro | Combustível | 0.773259 | 0.773259 |
| `pt-BR-antonym` | Feliz | Triste | 0.615605 | 0.615605 |
| `pt-BR-contrast` | Quente | Frio | 0.832787 | 0.832787 |
| `pt-BR-multilingual` | Cachorro | Dog | 0.929850 | 0.929850 |
| `pt-BR-ambiguity` | Sentei no banco da praça | Depositei dinheiro no banco | 0.729835 | 0.729835 |
| `pt-BR-context` | Banco da praça | Assento de madeira | 0.603315 | 0.603315 |
| `pt-BR-paraphrase` | O cachorro está dormindo | O cão está descansando | 0.913169 | 0.913169 |
| `pt-BR-hunger` | Estou com muita fome | Preciso comer alguma coisa | 0.818841 | 0.818841 |
| `pt-BR-question` | Qual é o horário de funcionamento? | A que horas a loja abre? | 0.886791 | 0.886791 |
| `pt-BR-negation` | Eu gosto de café | Eu não gosto de café | 0.849535 | 0.849535 |
| `pt-BR-order` | O cachorro mordeu o homem | O homem mordeu o cachorro | 0.969904 | 0.969904 |
| `pt-BR-support` | O computador está lento | Meu notebook está demorando para responder | 0.829830 | 0.829830 |
| `pt-BR-multilingual-sentence` | O gato está dormindo | The cat is sleeping | 0.938022 | 0.938022 |
| `en-US-identical` | Dog | Dog | 1.000000 | 1.000000 |
| `en-US-related-word` | Dog | Hound | 0.883516 | 0.883516 |
| `en-US-animal` | Dog | Cat | 0.780939 | 0.780939 |
| `en-US-unrelated` | Dog | Computer | 0.700250 | 0.700250 |
| `en-US-association` | Doctor | Hospital | 0.766936 | 0.766936 |
| `en-US-functional` | Car | Fuel | 0.777066 | 0.777066 |
| `en-US-antonym` | Happy | Sad | 0.613750 | 0.613750 |
| `en-US-contrast` | Hot | Cold | 0.743954 | 0.743954 |
| `en-US-multilingual` | Dog | Cachorro | 0.929850 | 0.929850 |
| `en-US-ambiguity` | I sat by the river bank | I deposited money at the bank | 0.576746 | 0.576746 |
| `en-US-context` | River bank | Riverside | 0.850181 | 0.850181 |
| `en-US-paraphrase` | The dog is sleeping | The hound is resting | 0.778166 | 0.778166 |
| `en-US-hunger` | I am very hungry | I need something to eat | 0.846365 | 0.846365 |
| `en-US-question` | What are the opening hours? | When does the shop open? | 0.831560 | 0.831560 |
| `en-US-negation` | I like coffee | I do not like coffee | 0.816019 | 0.816019 |
| `en-US-order` | The dog bit the man | The man bit the dog | 0.976124 | 0.976124 |
| `en-US-support` | The computer is slow | My laptop takes a long time to respond | 0.803486 | 0.803486 |
| `en-US-multilingual-sentence` | The cat is sleeping | O gato está dormindo | 0.938022 | 0.938022 |

Absolute difference between the runs: 0 for every score and every vector value.

## Findings

Results for this model, these 36 cases and this environment only.

**H1 — Identity: supported.** Both identical pairs (`Cachorro`/`Cachorro`, `Dog`/`Dog`) returned 1 in both runs (deviation 0; recomputed deviation below 10⁻⁸). This is a numerical sanity check, not evidence of semantic quality.

**H2 — Relatedness: supported.** Every required comparison exceeded the 0.00001 margin in both runs:

| Locale | Comparison | Difference |
|---|---|---|
| pt-BR | `related-word` (Cachorro/Cão, 0.978752) − `unrelated` (Cachorro/Computador, 0.676726) | 0.302026 |
| pt-BR | `animal` (Cachorro/Gato, 0.699766) − `unrelated` | 0.023040 |
| en-US | `related-word` (Dog/Hound, 0.883516) − `unrelated` (Dog/Computer, 0.700250) | 0.183266 |
| en-US | `animal` (Dog/Cat, 0.780939) − `unrelated` | 0.080689 |

The `animal` comparison in Portuguese is supported, but its difference (0.023) is small compared with the others.

**H3 — Multilingual: supported.** `Cachorro`/`Dog` scored 0.929850 in both orientations, higher than `unrelated` in Portuguese (difference 0.253124) and in English (difference 0.229600), in both runs. The two orientations returned the same value, as cosine similarity is symmetric and each text got the same vector in either position; they are not independent evidence. This concerns one translation pair, not general multilingual quality.

**Mathematical validation versus learned relations.** The protocol checks (dimensions, finite values, recomputed scores, input order, identical repeats) validate the integration and the calculation. Only the H2 and H3 comparisons say something about the relations the model learned, and only for these pairs.

**Exploratory observations** (no predetermined outcome; values from the table above):
- **Unrelated texts are far from 0.** `Cachorro`/`Computador` scored 0.68 and `Dog`/`Computer` 0.70, and no pair scored below 0.57. With this model and prefix, the useful information is in the differences between pairs, not in the distance from 0. This agrees with the LAB-003 advice to compare values with those of other pairs; it is an observation for this model, not a measured property of embeddings in general.
- **Antonyms and contrasting terms.** `Feliz`/`Triste` (0.62) and `Happy`/`Sad` (0.61) scored lower than any unrelated anchor pair here, while `Quente`/`Frio` (0.83) and `Hot`/`Cold` (0.74) scored higher. The anchors differ, so these values are not a ranking.
- **Negation and word order.** `Eu gosto de café`/`Eu não gosto de café` scored 0.85 and `I like coffee`/`I do not like coffee` 0.82. `O cachorro mordeu o homem`/`O homem mordeu o cachorro` scored 0.97 and its English version 0.98, among the highest non-identical values, although the sentences describe different events. High similarity did not mean the same meaning.
- **Ambiguity and context.** The two meanings of "banco"/"bank" scored 0.73 in Portuguese and 0.58 in English; the sentences and their translations differ, so the languages are not directly comparable. In the `context` pair, `Banco da praça`/`Assento de madeira` scored 0.60 and `River bank`/`Riverside` 0.85.
- **Paraphrases and functional associations.** Paraphrases scored 0.91 (Portuguese) and 0.78 (English); questions about opening hours 0.89 and 0.83; hunger 0.82 and 0.85; slow computer 0.83 and 0.80; `Médico`/`Hospital` 0.71 and `Doctor`/`Hospital` 0.77; `Carro`/`Combustível` 0.77 and `Car`/`Fuel` 0.78.
- **Cross-language sentence.** `O gato está dormindo`/`The cat is sleeping` scored 0.94 in both orientations.
- **Repeatability.** On this machine and setup, the two runs returned the same vectors and scores. This is an observation, not a guarantee across hardware, runtimes or Ollama versions.
- **Vector length.** Every returned vector had length 1 within 4 × 10⁻⁷, so for this artifact the dot product would give the same values as cosine similarity. The Ollama documentation consulted does not say whether embeddings are normalized; this is an observation only.

**Open question, not tested.** The LAB-003 specification records an unverified hypothesis: the identical similarity prefix may raise the values of short pairs. This protocol was frozen without it (the lab always sends the prefix), so EXP-004 neither supports nor contradicts it.

## Limitations

One quantized model, curated small corpus, selected language pairs, model-specific preprocessing and environment. High similarity need not imply equivalent meaning; related antonyms or negated sentences may receive high scores. Different model scores are not necessarily calibrated. Identity is not a semantic-quality test. Translation pairs and reversed input orientation are not independent samples. The protocol cannot establish general multilingual quality, retrieval performance, model superiority or universal thresholds. Fixed diagram values are excluded from experimental evidence. Observed in this execution: one CPU-only machine (Docker Desktop on WSL2), one Ollama version and runtime; two consecutive runs with the model already loaded for the second, so repeatability across restarts, other hardware or other Ollama versions was not tested. Every case is a single request, so differences between cases are not tested statistically; the margin only excludes floating-point noise.

## Sources

Checked 2026-12-02:

- Microsoft Learn, [Embeddings in .NET](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/embeddings): numerical representations and comparison motivation.
- Microsoft Learn, [Use the IEmbeddingGenerator interface](https://learn.microsoft.com/en-us/dotnet/ai/iembeddinggenerator): access to generated vectors and integration contract.
- Ollama, [Generate embeddings](https://docs.ollama.com/api/embed): real batch inference and truncation control.
- Google, [EmbeddingGemma model card](https://gemma.ai/models/embeddinggemma/model-card-v1/) (the former `ai.google.dev` model card URL redirects here): 768 dimensions, 2K input context, 100+ training languages, the `task: sentence similarity | query:` format used by LAB-003, and Terms of Use. Checked 2026-12-02 during the LAB-003 `/plan-lab` review.
- Ollama, [EmbeddingGemma tags](https://ollama.com/library/embeddinggemma/tags): candidate quantized artifact and advertised size.

Hypotheses and tolerances are project-defined, not published model guarantees. Recheck original model card and sources during review; record actual checked date and supported claims.

Checked again on 2026-12-03, during execution:
- Google, [EmbeddingGemma model card](https://gemma.ai/models/embeddinggemma/model-card-v1/): 768-dimension output, “trained with data in 100+ spoken languages”, and the `task: sentence similarity | query:` format (“This is not intended for retrieval use cases”). Supports the input preparation and the multilingual framing of H3; it gives no expected scores.
- Ollama, [EmbeddingGemma tags](https://ollama.com/library/embeddinggemma/tags) (checked 2026-12-02 for LAB-003): the `300m-qat-q4_0` tag with digest prefix `101341d65c2c`, which matches the full digest recorded above.

Used for interpretation only, checked 2026-12-03 for the LAB-003 specification (they do not study EmbeddingGemma):
- Nguyen, Schulte im Walde and Vu (2016), [Integrating Distributional Lexical Contrast into Word Embeddings for Antonym–Synonym Distinction](https://aclanthology.org/P16-2074/): “antonyms and synonyms often occur in similar contexts”. Context for the antonym observations; it does not predict these values.
- Ethayarajh (2019), [How Contextual are Contextualized Word Representations?](https://aclanthology.org/D19-1006/): for BERT, ELMo and GPT-2, “the average cosine similarity between uniformly randomly sampled words is non-zero”. Context for the observation that unrelated pairs score far from 0 here; whether the same cause applies to this model was not tested.

## Reproduction

1. Complete approved LAB-003 and record review/acceptance; freeze protocol, dataset hashes, model digest, runtime and input preparation.
2. Follow approved README local setup, explicitly provision the configured model, start backend with existing native dev or approved Compose instructions. Confirm `/api/health` and model availability. Do not download or use a different model silently.
3. Create runner under `docs/experiments/EXP-004/`, using only actual lab API, reading datasets from disk and checking hashes before requests. Capture exact payloads, raw responses, statuses, metadata and errors. Run sequentially in canonical file order, Portuguese then English, repeat entire sequence once.
4. Recompute cosine from responses, validate contract, compare raw scores by the predeclared rules, write summary with actual timestamps and environment. If run is incomplete, preserve evidence and report incomplete; do not label it successful.
5. Optional manual reproduction: load a sample in the UI, compare, inspect vectors and verify displayed rounding corresponds to raw API result. UI checks are not hypothesis evidence.
6. Record exact commands, exit codes and any deviations. Review findings before publication; retain unfavorable observations.

## Publication

Not published. The results above are verified from the saved evidence and may be cited in the v0.4.0 release notes with their scope: one quantized model, run locally on CPU, 36 small teaching cases, two runs on one machine. Do not claim semantic understanding, universal quality, thresholds or benchmark performance. The maintainer decides publication and the release.

