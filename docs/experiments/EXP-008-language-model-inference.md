# EXP-008 — Language Model Inference

## Status

Executed on 2026-12-22 (UTC; 2026-12-21 local time) with `/run-experiment EXP-008`, after LAB-008 was accepted by the maintainer on 2026-12-21. Protocol of 2026-12-15, unchanged except for one documented correction of the analysis script (see [Findings](#findings), H1). **Approved by the maintainer on 2026-12-21** (America/Sao_Paulo), including the documented correction of the H1 analysis rule. The earlier feasibility spike is not this experiment and its measurements are not EXP-008 findings.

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

Evidence in [`EXP-008/`](EXP-008/), created by Node.js scripts that use built-ins only:

| File | Content |
|---|---|
| `fixture.json` | The 8 prompts, the warm-up request, the request plan and the tolerances (frozen) |
| `requests.json` | The 32 requests in their fixed order, generated from the fixture by `validate.mjs --freeze` |
| `manifest.json` | SHA-256 of `fixture.json` and `requests.json`, frozen at 2026-12-22T00:10:23Z, before any model request |
| `raw/warmup.json` | The warm-up request and its full answer, with the host description (excluded from the findings) |
| `raw/runs.json` | Every measured request with its HTTP status, wall time and the API answer as returned |
| `summary.json` | The metrics computed by `verify.mjs` from `raw/runs.json` |

Actual environment: repository commit `ffbf000` plus the uncommitted LAB-008 refinement changes of 2026-12-21 (same endpoint and backend behaviour as reviewed); Windows 11 (Windows_NT 10.0.26300, x64), 13th Gen Intel Core i5-1334U, 12 logical CPUs, 15.7 GiB RAM, no GPU used; Docker 29.9.3 with Compose and the `ai` profile, no container memory or CPU limits; Ollama 0.40.19 (`ollama --version` in the container); `qwen3:4b`, digest `359d7dd4bcdab3d86b87d73ac27966f4dbb9f5efdfcc75d34a8764a09474fae7` (`ollama list` before the run, and `model.validated: true` in every answer); Node.js 24.22.1; requests through nginx at `http://127.0.0.1:8080`. Cache policy: the model was loaded by the warm-up (load 88.1 s, total 94.6 s, wall 99.4 s); requests ran one after another with no restart, so Ollama's prompt cache was not controlled.

All 32 planned requests answered HTTP 200; no error, timeout or protocol deviation. Every step had no warning (0 of 200 steps), no trace had `countMismatch`, every run stopped by the token limit (`length`), and the reported counts matched the steps. `verify.mjs` recomputed every probability from its log probability (0 mismatches above 1e-12) and every "Other tokens" value (0 mismatches above 1e-9). Total durations reported by Ollama: 1.21–18.82 s per measured run (single observations, not a benchmark).

## Findings

Each result applies only to the tested prompts, settings, model and runtime.

**H1 — Context dependency: supported for both tested pairs.** First-step candidates (greedy, pass 1; percentages rounded here, unrounded in `raw/runs.json`):

| Prompt | Five reported candidates |
|---|---|
| `In the sky, birds can` | " fly" 67.70% · " be" 13.00% · " see" 4.55% · " move" 1.40% · " do" 0.70% |
| `In the water, birds can` | " be" 16.59% · " swim" 14.47% · " fly" 10.73% · " see" 6.89% · " find" 4.46% |
| `No céu, os pássaros podem` | " vo" 90.98% · " ser" 3.65% · " se" 0.93% · " v" 0.52% · " ver" 0.22% |
| `Na água, os pássaros podem` | " se" 17.92% · " ser" 13.98% · " vo" 9.75% · " usar" 3.56% · " v" 2.77% |

In both passes, each pair differs in candidate set and order (en: " move", " do" only after "sky", " swim", " find" only after "water"; pt: " ver" only after "céu", " usar" only after "água"), with a largest shared-candidate difference of 0.570/0.572 (en) and 0.812/0.809 (pt). Repeats of the same prompt kept the same order and set; their largest difference was 0 (`In the sky…`), 0.0073 (`In the water…`), 0.0042 (`No céu…`) and 0.0129 (`Na água…`). So even greedy repeats with identical settings gave slightly different probabilities in three of four prompts, consistent with the numerical and cache effects listed in the limitations.

*Correction of the analysis, made after reading the data:* the first version of `verify.mjs` classified a pair as "differs" only if every repeat changed by no more than 0.001, and therefore reported both pairs as "inconclusive (repeats also vary)". The protocol says to classify as inconclusive when the changes "cannot be distinguished from repeat variation"; the script was changed to that rule (a change in order or set that no repeat shows, or a shared difference larger than the repeat variation). Both classifications are kept in `summary.json` (`classification` and `firstScriptClassification`); the raw data were not changed.

**H2 — Greedy selection: supported.** 72 of 72 usable greedy steps (8 one-token H1 runs and 8 eight-token runs; 0 skipped, 0 ambiguous) chose the candidate with the highest reported probability. The two greedy runs of each H2–H4 prompt gave identical continuations: " there was a man who had a very", " havia um jovem chamado João", " mammal, and the dog is a", " animal que tem um comportamento de ca".

**H3 — Sampling variability: supported for all four prompts.** At temperature 0.7, seeds 42, 1 and 2 gave three distinct continuations for every prompt, for example `Once upon a time, in a small village,` → " there was a girl named Lila." / " lived a man whose name was John." / " there lived a man named John. John". Selections that were not the most likely reported candidate: 5 (en-story), 5 (pt-story), 11 (en-flat) and 9 (pt-concentrated), counting the four sampling runs of each prompt; some were outside the five listed (for example a lone space " " as the first token of `The dog is a`, seed 42). The repeat of seed 42 gave exactly the same continuation and steps for all four prompts. This is not a general diversity rate.

**H4 — Autoregressive dependency: supported, observational.** 9 of the 12 seed pairs were eligible (3 had the same first selection: seeds 42 and 2 for en-story, pt-story and pt-concentrated); in all 9, the second-step candidates differed in order and set, with no candidate in common (for example after " there" and after " lived" for en-story). As reference, the seed-42 run and its repeat chose the same first token for every prompt and had identical second-step candidates (0 difference). As the protocol states, this shows that the reported candidates differ after different generated prefixes; it does not isolate a causal effect from numerical or cache differences.

**Observations not covered by a hypothesis.** All continuations of 8 tokens stayed in the language of the prompt and none drifted into reasoning text, unlike some spike observations; with 8 tokens this says nothing about longer continuations. Some sampled continuations are fluent but odd (" 15-year-old male, and", " _________ of my family. (A"), a reminder that probabilities say how likely a token is, not whether the text is sensible or true.

## Limitations

Few hand-picked examples, one quantized model and runtime version, truncated candidate lists, numerical variation and cache effects, possible ambiguous/missing pieces and stop token suppression. No complete vocabulary distribution or post-sampling distribution. The model is post-trained thinking-only; raw continuation may drift into reasoning. Results do not establish model quality, future RAG/tool reliability or performance on other hardware. H4 is observational; independent cache effects are not controlled. Seed reproducibility is best effort.

## Sources

Checked by the spike author 2026-12-15; rechecked during the LAB-008 review on 2026-12-21 (all pages reachable and supporting the cited statements, see the LAB-008 specification, Sources).

- [Microsoft Learn — How generative AI and LLMs work](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/how-genai-and-llms-work): prediction conditioned on preceding sequence; greedy wording is a simplification.
- [Ollama generate](https://docs.ollama.com/api/generate): observed request/response contract.
- [Ollama v0.40.19](https://github.com/ollama/ollama/tree/v0.40.19) and [llama.cpp b12734 server-common](https://github.com/ggml-org/llama.cpp/blob/b12734/tools/server/server-common.cpp): pre-sampling probability semantics in evaluated engine.
- [Qwen model card](https://huggingface.co/Qwen/Qwen3-4B-Thinking-2507): thinking-only artifact.
- Supplied feasibility spike REPORT.md §A2–A7 and §8: prior observations motivate hypotheses and bounds; not raw EXP-008 data.

## Reproduction

Executed on 2026-12-22 (UTC), from the repository root. *(Later the same day, [ADR-013](../decisions/ADR-013.md) removed the `ai` profile: `docker compose up -d --build` starts the same services, and `--profile ai` below has no effect.)*

```bash
docker compose --profile ai up -d --build
docker compose exec ollama ollama list          # qwen3:4b 359d7dd4bcda
docker compose exec ollama ollama --version     # 0.40.19
node docs/experiments/EXP-008/validate.mjs           # Fixture valid: 8 prompts, 32 planned requests plus 1 warm-up.
node docs/experiments/EXP-008/validate.mjs --freeze  # writes requests.json and manifest.json
node docs/experiments/EXP-008/run.mjs                # warm-up HTTP 200 (99.4 s), then 32 × HTTP 200
node docs/experiments/EXP-008/verify.mjs             # writes summary.json
```

`run.mjs` checks the manifest hashes, stops if the installed model is not the validated artifact, waits up to 360 s per request (above the server's 300 s budget and nginx's 330 s) and refuses to overwrite earlier raw files; to repeat the run, move `raw/` aside first. `validate.mjs --freeze` refuses to run when `manifest.json` exists. `verify.mjs` only reads the raw files. A repeat on other hardware, another Ollama version or with a cold cache can give different probabilities and, for sampling, different continuations. No model download happens in CI.

## Publication

The maintainer approved the experiment on 2026-12-21. It is published with the v0.9.0 [release notes](../releases/v0.9.0.md) (2026-12-22). Any LinkedIn summary must distinguish spike evidence from experiment findings, mention partial pre-sampling probabilities and model/runtime limitations, and avoid claims of universal quality or determinism.
