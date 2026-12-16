# EXP-008 — Language Model Inference

## Status

Proposed protocol, 2026-12-15. Not executed. Run only after LAB-008 is implemented, manually accepted and reviewed, following `/run-experiment`. The earlier feasibility spike is not this experiment and its measurements are not EXP-008 findings.

## Related lab

[LAB-008 — Language Model Inference](../labs/LAB-008-language-model-inference.md), target v0.9.0.

## Research question

How do the preceding text and token-selection configuration affect the candidates reported by a local autoregressive language model and the continuation it actually generates?

## Hypothesis

- H1 — Context dependency: paired prompts ending in the same incomplete phrase but with different preceding text produce different reported next-token candidate distributions in at least one pair.
- H2 — Greedy selection: with the fixed filter settings and temperature zero, the selected token is consistent with the highest reported original probability for every unambiguous, valid observed step. This is a prediction for these settings, not a universal property when penalties/constraints differ.
- H3 — Sampling variability: for at least one curated prompt, positive-temperature runs across the prescribed seeds produce different continuations and at least one selected token is observably not the highest reported candidate.
- H4 — Autoregressive dependency: after divergent first selections for the same prompt, the next observed candidate distributions differ in at least one matched pair. This is observational evidence consistent with conditioning on the generated prefix, not proof of a causal effect isolated from numerical/cache differences. If divergence occurs later, record it separately; do not substitute it for this predefined criterion.

## Dataset and versions

Freeze a UTF-8 fixture before executing. Proposed prompts (no leading/trailing spaces):

| ID | Text | Purpose |
|---|---|---|
| en-context-a | In the sky, birds can | H1 |
| en-context-b | In the water, birds can | H1 |
| pt-context-a | No céu, os pássaros podem | H1 |
| pt-context-b | Na água, os pássaros podem | H1 |
| en-story | Once upon a time, in a small village, | H2–H4 |
| pt-story | Era uma vez, em uma pequena vila, | H2–H4 |
| en-flat | The dog is a | H2–H4, partial distribution |
| pt-concentrated | O cachorro é um | H2–H4, partial distribution |

Expected artifact: `qwen3:4b`, Qwen3-4B-Thinking-2507 Q4_K_M, manifest `359d7dd4bcdab3d86b87d73ac27966f4dbb9f5efdfcc75d34a8764a09474fae7`; Ollama 0.40.19; fixed context 4096. Record actual commit, lab version, digest, runtime/engine, host OS/CPU/RAM/GPU, container limits, backend, run date and cache/warm-up policy. Verify actual artifact before execution; stop or obtain approval if different. Fixture modifications require rationale and new protocol revision before data collection, not post-hoc selection.

## Configurations

Use reviewed LAB-008 endpoint, not a parallel implementation. Fixed parameters as lab spec (including raw, top five, top-k/p, min-p, repeat penalty, context, seed policy). No direct chat tests. Perform one separate warm-up (record but exclude from findings).

- H1: four context prompts, greedy, seed 42, one new token, two passes with identical settings.
- H2–H4: four remaining prompts, eight new tokens. For each prompt run greedy seed 42 twice; sampling temperature 0.7 with seeds 42, 1 and 2, plus one repeat of seed 42. This yields 24 requests for this group plus 8 for H1 (32 planned measured requests). Execute sequentially in fixed fixture order and record it. If runtime constraints force a reduction, preserve failures and document the approved protocol deviation; never drop results merely because they contradict a hypothesis.
- For H4 compare the three distinct sampling seeds pairwise for each prompt at the first two steps only when the first selections differ and both next-step observations are usable. Do not compare incompatible/ambiguous traces as exact token sequences. Report number of eligible pairs, not only successful pairs.

## Metrics

- Candidate probability and other-candidate mass: exp(logprob) and 1 − sum(displayed probabilities); use unrounded values where available. Validate range and sum; never renormalize.
- H1: compare first-step reported top-five ordered representations and probabilities, using unambiguous representations only. Report candidate set/order changes and absolute probability differences for shared candidates, with a predeclared 0.001 absolute probability tolerance for descriptive changes (not statistical significance). Missing candidates are unknown, not zero. Compare repeat variability as context for changes; classify inconclusive if changes cannot be distinguished from repeat variation.
- H2: count unambiguous valid greedy steps whose selected token is consistent with top candidate (allow ties within numeric tolerance 1e-6 in probability); report mismatches, ambiguous/skipped steps and denominator. Do not use output text alone to infer rank.
- H3: distinct exact continuation strings by prompt/temperature/seeds, lower-rank or outside-list selections when unambiguous, repeat agreement. No claim of a general diversity rate.
- H4: eligible first-selection divergence pairs, differences in reported next-step candidates/probabilities as in H1; report repeat variation and inconclusive cases.
- Secondary descriptive metrics: reported generated count, number of trace entries, stop reason and runtime total duration (seconds); record errors/timeouts separately. No performance pass/fail or general model benchmark.

## Raw results

Pending. Create `EXP-008/` using existing experiment conventions: frozen fixture and manifest, Node scripts using built-ins, raw request/response evidence per run, warm-up, summary and validation outputs. Preserve errors and incomplete traces. Do not overwrite earlier raw evidence. Use relative paths, no secrets, record exact request settings and provenance. Synthetic unit-test data and spike results are not experimental observations.

## Findings

Pending execution. For each hypothesis report supported, not supported or inconclusive for the tested cases only, including denominators, contradictory examples and evidence paths. Separate observations from interpretation. Do not claim determinism or infer factual correctness from probabilities.

## Limitations

Few hand-picked examples, one quantized model and runtime version, truncated candidate lists, numerical variation and cache effects, possible ambiguous/missing pieces and stop token suppression. No complete vocabulary distribution or post-sampling distribution. The model is post-trained thinking-only; raw continuation may drift into reasoning. Results do not establish model quality, future RAG/tool reliability or performance on other hardware. H4 is observational; independent cache effects are not controlled. Seed reproducibility is best effort.

## Sources

Checked by the spike author 2026-12-15; independently recheck during lab review and record actual date before execution.

- [Microsoft Learn — How generative AI and LLMs work](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/how-genai-and-llms-work): prediction conditioned on preceding sequence; greedy wording is a simplification.
- [Ollama generate](https://docs.ollama.com/api/generate): observed request/response contract.
- [Ollama v0.40.19](https://github.com/ollama/ollama/tree/v0.40.19) and [llama.cpp b12734 server-common](https://github.com/ggml-org/llama.cpp/blob/b12734/tools/server/server-common.cpp): pre-sampling probability semantics in evaluated engine.
- [Qwen model card](https://huggingface.co/Qwen/Qwen3-4B-Thinking-2507): thinking-only artifact.
- Supplied feasibility spike REPORT.md §A2–A7 and §8: prior observations motivate hypotheses and bounds; not raw EXP-008 data.

## Reproduction

Planned, not verified commands: from repository root, `docker compose --profile ai up -d --build`; `docker compose exec ollama ollama pull qwen3:4b` if absent; verify digest and runtime. During `/run-experiment` create and document actual `node docs/experiments/EXP-008/validate.mjs`, `run.mjs`, `verify.mjs` (or equivalent existing conventions), with a frozen manifest, endpoint resolution from repository, sequential requests, bounded timeout exceeding the server budget, and overwrite protection. Record exact executed commands and results in this section. Scripts do not exist yet. Do not require model downloads in CI.

## Publication

Pending maintainer approval and release preparation. Publish the reviewed lab, executed experiment report and reproducible evidence only after the required workflow stages. Any LinkedIn summary must distinguish spike evidence from experiment findings, mention partial pre-sampling probabilities and model/runtime limitations, and avoid claims of universal quality or determinism.
