# EXP-007 — Token Embeddings and Contextualization

## Status

**Executed on 2026-12-15** (`/run-experiment LAB-007`), after LAB-007 was implemented, refined, reviewed and accepted by the maintainer on 2026-12-15. The maintainer chose not to fix the remaining medium and low findings of the last re-review, which concern UI wording and accessibility, not the calculation. The research question, hypotheses, configurations and metrics below are the ones planned on 2026-12-14 and were not changed after the run. The fixture was completed and frozen (`EXP-007/manifest.json`, 2026-12-15T14:55:12Z) before any layer was run on it. Four cases were repaired before the freeze, using tokenization only (see [Dataset and versions](#dataset-and-versions)). **Approved by the maintainer on 2026-12-15** and released with v0.8.0 (2026-12-15).

The Module 02 feasibility spike (REPORT revision 3, kept outside the repository) motivated this protocol and some of its cases. Its results are not results of this experiment, and none of its numbers are used here.

## Related lab

[LAB-007 — Token Embeddings and Contextualization](../labs/LAB-007-token-embeddings-contextualization.md), targeting v0.8.0. The experiment investigates which representations of a token stay the same and which change with context. It does not cover the lab's UI.

## Research question

When a causal language model receives the same token in different sentences, which representations remain unchanged, and which can change as a consequence of preceding context?

## Hypothesis

Written on 2026-12-14, before any run:

- H1: the same valid token ID retrieves exactly the same initial embedding in the pinned checkpoint, independent of position and surrounding tokens.
- H2: changing preceding tokens while keeping the target ID and position fixed changes at least one intermediate vector in the registered left-context cases. Each case is evaluated and exceptions are reported. There is no guaranteed minimum cosine change and no monotonic trend.
- H3: changing only tokens after a fixed tokenized prefix, including the target, leaves that target's vector identical at every observed state when computed separately with the same implementation and configuration.
- H4 (control): repeating identical input and position produces identical vectors on the same environment and settings. Different-token lookup illustrates that IDs index different rows. Neither ID proximity nor vector cosine proves semantic equivalence.

H1 and H3 are structural checks of this implementation, not independent proof of a universal model property. No sense-clustering hypothesis.

## Dataset and versions

**Fixture:** [`EXP-007/fixture.json`](EXP-007/fixture.json), 15 cases in two languages. Each side names its target by token value and occurrence. [`validate.mjs`](EXP-007/validate.mjs) resolves the positions with the lab's `/tokenize` endpoint only, without running any layer, and checks each case's design. The resolved tokens are in [`EXP-007/resolved.json`](EXP-007/resolved.json). [`EXP-007/manifest.json`](EXP-007/manifest.json) records the SHA-256 of both files, computed after line endings are normalized to LF:

- `fixture.json`: `898fc766…69644`
- `resolved.json`: `41f8e4de…5045`

| Case | Group | Text A (target, position) | Text B (target, position) | Source |
|---|---|---|---|---|
| EN-L1 | changed prefix | The client walked to the bank today. (` bank`, 5) | The tourist walked to the bank today. (` bank`, 5) | plan, repaired |
| PT-L1 | changed prefix | O cliente chegou ao banco cedo. (` banco`, 5) | O médico chegou ao banco cedo. (` banco`, 5) | plan, repaired |
| EN-W1 | changed prefix (weak) | My laptop got a virus (` virus`, 4) | My son got a virus (` virus`, 4) | spike E2, index 0 of each sense |
| PT-W1 | changed prefix (weak) | O cofre do banco (` banco`, 4) | O encosto do banco (` banco`, 4) | spike P1, index 0 of each sense |
| PT-W2 | changed prefix (weak) | Meu notebook pegou um vírus (`rus`, 7) | Meu filho pegou um vírus (`rus`, 7) | spike P2, index 0 of each sense |
| EN-R1 | changed suffix | The client walked to the bank today. (` bank`, 5) | The client walked to the bank yesterday. (` bank`, 5) | plan |
| PT-R1 | changed suffix | O cliente chegou ao banco cedo. (` banco`, 5) | O cliente chegou ao banco ontem. (` banco`, 5) | plan |
| EN-I1 | identical | The client walked to the bank today. (` bank`, 5) | same (` bank`, 5) | plan |
| PT-I1 | identical | O cliente chegou ao banco cedo. (` banco`, 5) | same (` banco`, 5) | plan |
| EN-D1 | different token (rows only) | bank Bank (`bank`, 0) | bank Bank (` Bank`, 1) | plan |
| PT-D1 | different token (rows only) | O banco e o Banco (` banco`, 1) | O banco e o Banco (` Banco`, 4) | plan, repaired |
| EN-P1 | position mismatch | The bank opened. (` bank`, 1) | Today the bank opened. (` bank`, 2) | plan |
| PT-P1 | position mismatch | O banco abriu. (` banco`, 1) | Hoje o banco abriu. (` banco`, 3) | plan |
| EN-RP1 | repeated token | The bank and the bank (` bank`, 1) | same (` bank`, 4) | authored for EXP-007 |
| PT-RP1 | repeated token | O banco e o banco (` banco`, 1) | same (` banco`, 4) | authored for EXP-007 |

Target IDs: ` bank` 6073, ` banco` 52465, ` virus` 16770, `rus` 20341, `bank` 17033, ` Bank` 8547, ` Banco` 76687.

**Changes to the planned design, all made before the freeze using `/tokenize` only:**

- **Spike cases.** The weak cases copy the exact text and target of the spike's pre-registered file `phase2/fixtures/s03v2-prereg.json` (SHA-256 `33e3e630…9498`, registered 2026-12-13T23:53:43Z, read from the spike archive). They take the first sentence of each sense, a rule chosen before the run.
- **Repeated-token cases.** The archive has no repeated-token case, so EN-RP1 and PT-RP1 were written for EXP-007. The plan had asked to copy them from the archive.
- **EN-L1.** "hiker" is two tokens (` h` + `iker`), which moved the target to position 6. It was replaced with "tourist", the first single-token word in a list fixed before checking: tourist, farmer, teacher, doctor.
- **PT-L1.** "atleta" is two tokens (` at` + `leta`). It was replaced with "médico", the first word in a list fixed before checking (médico, pescador, turista, professor) that keeps the target position.
- **PT-W2.** The lab's value of the target token is `rus` (` ví` + `rus`). The spike wrote the pieces as ` v` + `írus` but registered the same IDs (30544, 20341) and position 7. The text is unchanged.
- **PT-D1.** In "banco Banco", the first "banco" is split into `ban` + `co`, so the sentence has no `banco` token. The case was changed to "O banco e o Banco", which compares two different IDs as planned.

**Versions and environment:**

| Item | Value |
|---|---|
| Lab commit | `ba9d9ad50f415370d1855621651e000332765475` (branch `feature/add-token-embedding-and-contextualization`). The only uncommitted files were the new `docs/experiments/EXP-007/` files, later committed in `74c2599` with no change to any other file. |
| Checkpoint | `Qwen/Qwen3-0.6B-Base`, revision `da87bfb608c14b7cf20ba1ce41287e8de496c0cd`. `node models/qwen3-0.6b-base/prepare_model.mjs --check` confirmed that every file matches its manifest's SHA-256. |
| Tokenizer | Microsoft.ML.Tokenizers 3.0.0 (the API's dependency), built from the model folder |
| Runtime | Docker Compose (Release build). API image `sha256:26cb860c…3a44`, web image `sha256:00d5f5ce…1ee`, .NET runtime 10.0.16, linux/x86_64 in Docker Desktop 29.9.3 (WSL2, 12 CPUs and 7.6 GiB visible to Docker) |
| Host | Windows 11 Home Single Language 10.0.26300, 13th Gen Intel Core i5-1334U, 15.7 GB RAM |
| Runner | Node.js v24.22.1, `docs/experiments/EXP-007/{validate,run,verify}.mjs` |
| Other workloads | Only the `api` and `web` containers were running. Ollama and PostgreSQL were stopped. Desktop applications were not controlled. |

## Configurations

All values are fixed and follow the lab's defaults (`appsettings.json`):

- 8 of 28 layers;
- `TokenEmbeddings:MaxDegreeOfParallelism` = 2 and `TokenEmbeddings:Timeout` = 50 s;
- BF16 weights widened to float32, with no final norm;
- states 0 to 8, where state 0 is the table row and state n is the output of layer n;
- each sentence computed separately, without padding or cache;
- one model instance, loaded by the warm-up request.

For every valid case, the runner calls `/compare-rows`. It also calls `/run-layers`, except for the different-token cases: the API compares the layers only for the same ID. The whole fixture ran twice: run 1, then run 2. No setting changed between runs.

## Metrics

All metrics are returned by the API. The runner calculates nothing from vectors.

- **IDs, token values, positions and token counts:** confirm that each case's design is valid (`resolved.json`).
- **`exactlyIdentical` per state:** the backend compares the full float32 vectors (1,024 numbers) component by component. This is a direct equality test, not a rounded cosine.
- **Largest difference per state:** `maxAbsDifference` = max_i |a_i − b_i|.
- **Cosine similarity per state:** dot(a,b) / (‖a‖ × ‖b‖). It is `null` for a zero vector; none occurred.
- **Reference cosine:** the selected token of sentence A against the lab's reference token in sentence A. The reference is the nearest earlier position with a different ID, excluding position 0. This metric is descriptive only.
- **Repeatability:** every response body of run 2 is compared with the one from run 1 for deep equality. Timings are recorded outside the bodies.

## Raw results

Files: [`EXP-007/raw/warmup.json`](EXP-007/raw/warmup.json), [`EXP-007/raw/run-1.json`](EXP-007/raw/run-1.json), [`EXP-007/raw/run-2.json`](EXP-007/raw/run-2.json) and the summary [`EXP-007/summary.json`](EXP-007/summary.json), produced by `verify.mjs`.

**Execution:**

- **Warm-up:** started 2026-12-15T14:56:25Z with EN-I1 `/run-layers`. It took HTTP 200 in 15,306 ms, which includes loading the model.
- **Run 1:** 14:56:40Z to 14:57:00Z.
- **Run 2:** 14:57:00Z to 14:57:05Z.
- **Requests:** all 56 returned HTTP 200 (15 compare-rows and 13 run-layers per run). There were no failures.

**Cosine similarity of the selected token between A and B, per state (run 1; run 2 is identical).** `*` marks a state the API reported as exactly identical. Values are rounded to 6 decimals for this table; the raw files keep full precision.

| Case | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
|---|---|---|---|---|---|---|---|---|---|
| EN-L1 | 1* | 0.992658 | 0.991911 | 0.991644 | 0.982644 | 0.968610 | 0.957449 | 0.931912 | 0.924195 |
| PT-L1 | 1* | 0.994964 | 0.995587 | 0.993603 | 0.966802 | 0.945615 | 0.929797 | 0.881391 | 0.857751 |
| EN-W1 | 1* | 0.991798 | 0.989046 | 0.984808 | 0.960475 | 0.948240 | 0.936854 | 0.890121 | 0.889037 |
| PT-W1 | 1* | 0.982818 | 0.978665 | 0.974642 | 0.963331 | 0.955400 | 0.944860 | 0.926045 | 0.921027 |
| PT-W2 | 1* | 0.998516 | 0.996629 | 0.992858 | 0.989648 | 0.983700 | 0.982275 | 0.956692 | 0.941631 |
| EN-R1 | 1* | 1* | 1* | 1* | 1* | 1* | 1* | 1* | 1* |
| PT-R1 | 1* | 1* | 1* | 1* | 1* | 1* | 1* | 1* | 1* |
| EN-I1 | 1* | 1* | 1* | 1* | 1* | 1* | 1* | 1* | 1* |
| PT-I1 | 1* | 1* | 1* | 1* | 1* | 1* | 1* | 1* | 1* |
| EN-P1 | 1* | 0.978144 | 0.972418 | 0.969698 | 0.960832 | 0.968146 | 0.969004 | 0.968966 | 0.967219 |
| PT-P1 | 1* | 0.973403 | 0.944753 | 0.918110 | 0.913183 | 0.913375 | 0.918544 | 0.917413 | 0.921427 |
| EN-RP1 | 1* | 0.984894 | 0.968047 | 0.904681 | 0.815827 | 0.811631 | 0.802093 | 0.783600 | 0.767155 |
| PT-RP1 | 1* | 0.978819 | 0.944525 | 0.889143 | 0.791026 | 0.774400 | 0.757310 | 0.752616 | 0.785545 |

**Reference cosine** (selected token vs. the reference token of sentence A, run 1). The reference token and its position are in parentheses.

| Case (reference) | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
|---|---|---|---|---|---|---|---|---|---|
| EN-L1, EN-R1, EN-I1 (` the`, 4) | −0.043858 | 0.230583 | 0.387466 | 0.357447 | 0.415170 | 0.376585 | 0.368362 | 0.350430 | 0.240450 |
| PT-L1, PT-R1, PT-I1 (` ao`, 4) | 0.137785 | 0.317635 | 0.409085 | 0.348250 | 0.363591 | 0.315318 | 0.391354 | 0.401857 | 0.431999 |
| EN-W1 (` a`, 3) | −0.098355 | 0.239827 | 0.439479 | 0.412503 | 0.506755 | 0.489915 | 0.465009 | 0.478932 | 0.517897 |
| PT-W1 (` do`, 3) | −0.046866 | 0.232573 | 0.362282 | 0.319963 | 0.353600 | 0.353711 | 0.445094 | 0.470240 | 0.512389 |
| PT-W2 (` ví`, 6) | −0.015069 | 0.206511 | 0.461642 | 0.477301 | 0.474548 | 0.489184 | 0.476285 | 0.483480 | 0.254630 |
| EN-P1 (` opened`, 2) | −0.010781 | 0.225790 | 0.435515 | 0.442169 | 0.465793 | 0.443388 | 0.407010 | 0.454718 | 0.524586 |
| PT-P1 (` ab`, 2) | −0.009306 | 0.331098 | 0.536488 | 0.478170 | 0.448141 | 0.454528 | 0.484847 | 0.504055 | 0.558796 |
| EN-RP1 (` and`, 2) | −0.034939 | 0.261237 | 0.436408 | 0.438668 | 0.458334 | 0.424547 | 0.492804 | 0.495427 | 0.580051 |
| PT-RP1 (` e`, 2) | −0.071069 | 0.294342 | 0.482583 | 0.446370 | 0.487197 | 0.505341 | 0.567033 | 0.554025 | 0.598826 |

**Different tokens (table rows only).**

| Case | IDs | Exactly identical | Cosine |
|---|---|---|---|
| EN-D1 | 17033 (`bank`) and 8547 (` Bank`) | no | 0.721650 |
| PT-D1 | 52465 (` banco`) and 76687 (` Banco`) | no | 0.657182 |

**Timing.** These are single, descriptive observations, not a benchmark. After the warm-up, `/run-layers` took 255–6,170 ms in run 1 and 228–601 ms in run 2. The slowest requests were the first few cases of run 1. `/compare-rows` took 10–252 ms.

## Findings

Classified for the 15 tested cases only:

| Hypothesis | Classification | Evidence |
|---|---|---|
| H1 — same ID, same table row | **Supported** | In all 13 cases with the same ID, including different positions (P1, RP1) and different sentences, `/compare-rows` and state 0 report `exactlyIdentical: true`. |
| H2 — changed prefix changes a layer's vector | **Supported in all 5 cases** | In EN-L1, PT-L1, EN-W1, PT-W1 and PT-W2, no state from 1 to 8 is exactly identical. The cosine is already below 1 after layer 1 (0.982818–0.998516). After layer 8 it is 0.857751–0.941631. |
| H3 — changed suffix changes nothing | **Supported** | In EN-R1 and PT-R1, every state from 0 to 8 is exactly identical. |
| H4 — identical input is identical; repeatability | **Supported** | In EN-I1 and PT-I1, every state is exactly identical. Every response body of run 2 equals run 1 exactly, for all 15 cases. |
| Different tokens (illustration) | Observed | Both pairs read different rows (not identical; cosine 0.721650 and 0.657182). As the plan states, this says nothing about meaning. |

**Separating mechanism, measurement and interpretation:**

- **Documented mechanism (sources below):** each token gets a learned embedding, and masked (causal) attention ignores the tokens after the current one.
- **Measured here:**
  - The table row of an ID was the same everywhere.
  - Changing only the text after the target changed nothing at any state.
  - Changing the text before it changed every state from layer 1 on.
- **Not concluded:**
  - The cosine values do not show that the model "understood" a different meaning. For example, the weak cases (W1, W2), whose sentences use different senses of the word, changed by amounts similar to the plan's cases (L1), whose sentences use the same sense.
  - The order of the drop over the layers is not a general rule. In PT-L1 the cosine rose from layer 1 to layer 2 (0.994964 → 0.995587), and in PT-RP1 it rose after layer 7 (0.752616 → 0.785545).
- **Position cases (P1, RP1):** the cosine fell, as in the changed-prefix cases. However, position and the tokens before the target change together there, so these cases do not separate the two effects. They are descriptive only, as planned.
- **Reference line:** in every case, the reference cosine (a different token in the same sentence) starts near 0 at the table row (−0.098355 to 0.137785) and stays below the same-token cosine at every state. This gives a sense of scale for these cases only.

## Limitations

- **Model coverage:** only the first 8 of 28 layers of one checkpoint are inspected. No final representation, generation or training is measured.
- **Fixture:** 15 short cases in two languages, with one target word family each (bank/banco and virus/vírus). They are not a representative language benchmark. Four cases were repaired before the freeze, and two were written for this experiment.
- **Tokenization:** it changes between similar strings ("hiker", "atleta", sentence-initial "banco"), which shaped the design.
- **Confounds:** position and the tokens before the target change together in the P1 and RP1 cases.
- **Cosine:** it compares direction, not meaning. The exactly-identical flag relies on the backend's full-vector comparison, which the backend tests cover. The API returns summaries, not whole vectors.
- **Scope of H1 and H3:** they check this implementation. Agreement with the reference implementation comes from the lab's tests, not from this experiment: the tiny-model tests always run, and the real-model tests are opt-in and were not run as part of this experiment.
- **Environment:** repeatability was checked on one machine and one environment. Other hardware may give different last bits.
- **Timings:** they come from one laptop while other desktop applications were running, so they are not a performance measurement.

## Sources

Checked on 2026-12-14 during the `/plan-lab LAB-007` review, unless stated otherwise. They were not rechecked for this run. The full table, with what each source does not support, is in the [LAB-007 specification](../labs/LAB-007-token-embeddings-contextualization.md#sources).

- [Microsoft Learn — Fundamentals of generative AI: Large language models](https://learn.microsoft.com/en-us/training/modules/fundamentals-generative-ai/3-language-models): a vector per token, initially random and then learned; positional encoding; attention within the sequence; "masked attention; in which the tokens after the current token are ignored" (H1, H3).
- [Microsoft Learn — Understand tokens](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/understanding-tokens): "The model assigns an embedding to each token"; learned embeddings (H1).
- [Microsoft Learn — How generative AI and LLMs work](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/how-genai-and-llms-work): prediction from the preceding tokens (quote rechecked on 2026-12-15 during the LAB-007 review). It does not say that a token's representation changes with context, and it is not cited for H2.
- [Qwen3-0.6B-Base model card](https://huggingface.co/Qwen/Qwen3-0.6B-Base) and config: causal language model, pretraining only, 28 layers, hidden size 1024, apache-2.0. Revision `da87bfb…` is the latest commit (2025-07-26). The model card was rechecked on 2026-12-15.
- [Qwen3 Technical Report](https://arxiv.org/abs/2505.09388), §2: GQA, RoPE and QK-Norm (position is a confound in the P1 and RP1 comparisons).
- [Hugging Face — Model outputs](https://huggingface.co/docs/transformers/en/main_classes/output): one hidden state for the embeddings output and one per layer (states 0–8).
- [Attention Is All You Need](https://arxiv.org/abs/1706.03762): masking in the decoder (cited by the spike on 2026-12-13, not rechecked).
- Module 02 spike, REPORT revision 3 and `phase2/fixtures/s03v2-prereg.json` (spike archive, outside the repository): the source of the weak cases' text. These are not EXP-007 results.

The ID-as-row description is an educational simplification of an index lookup in the lab code, not a quoted source statement.

## Reproduction

From the repository root:

1. Download and check the model: `node models/qwen3-0.6b-base/prepare_model.mjs`, then `node models/qwen3-0.6b-base/prepare_model.mjs --check`.
2. Start the lab: `docker compose up -d --build`. The `ai` profile is not needed.
3. Optional: `node docs/experiments/EXP-007/validate.mjs` resolves the positions again and writes `resolved.json`. Its content should match the committed file; `--freeze` refuses to run because `manifest.json` exists.
4. Run the experiment with `node docs/experiments/EXP-007/run.mjs`. It checks the manifest hashes, sends the warm-up, then runs 1 and 2. It refuses to overwrite `raw/`, so move the existing files elsewhere first.
5. Summarize with `node docs/experiments/EXP-007/verify.mjs`, which writes `summary.json`.
6. Compare with the committed `raw/` files and `summary.json`. With the same commit, checkpoint and environment, the response bodies are expected to be identical (H4). The times will differ.

## Publication

The maintainer approved the experiment on 2026-12-15. It is published with the v0.8.0 [release notes](../releases/v0.8.0.md), together with the [LAB-007 specification](../labs/LAB-007-token-embeddings-contextualization.md) and the raw evidence in `EXP-007/`. This record generates no public summary. Any public or LinkedIn summary must:

- distinguish observed changes from semantic interpretation;
- explain the eight-layer restriction;
- say that the cases are few and hand-picked;
- not present the spike's measurements as lab findings.
