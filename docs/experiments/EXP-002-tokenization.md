# EXP-002 — Text Representation and Tokenization

*(Note, 2026-12-12: the lab is now **LAB-006 Tokenization**, the first lab of Module 02, and is shown in the app again; see [Renumbering of 2026-12-12](../roadmap.md#renumbering-of-2026-12-12). In this record, "LAB-XXX" means that lab: only the "Related lab" link and reproduction step 3 were updated. The hypotheses, data, raw results, findings and execution date are unchanged and remain valid: the tokenizer, package, encoding and samples did not change, and `TokenizationRunnerTests` still checks the same IDs. The "Connection to the lab" paragraph describes the learning path of its time, when the next lab was Text Vectorization; LAB-006 no longer leads to it. The new LAB-006 text names further examples (word order, the same word with two meanings); they are deterministic single observations checked by tests, not part of this experiment, which was not run again.)*

*(Note, 2026-12-01: the lab was LAB-002 when this experiment ran and is now LAB-XXX; Text Vectorization, then LAB-003, is now LAB-002. This document uses the new names, except in the commit record and in the statement about the roadmap of 2026-11-29. The script and the saved requests and responses did not change. The lab is hidden in the app, but its API still works. See [Renumbering of 2026-12-01](../roadmap.md#renumbering-of-2026-12-01).)*

## Status

**Executed on 2026-11-30 at 02:29 UTC** (2026-11-29, 23:29 America/Sao_Paulo) against the real LAB-XXX API, following the protocol below without changes. Results are measured; the shared-subword analysis is computed by the experiment script from the raw API responses (see [Metrics](#metrics)). Two runs produced byte-identical requests and responses. Not published.

## Related lab

[LAB-006 — Tokenization](../labs/LAB-006-tokenization.md) (LAB-002 when this experiment ran), then planned for `v0.2.0`. Run at the maintainer's request after the seventh `/review-lab` (2026-11-29: no high- or medium-severity findings; five low-severity findings open, none of which changes the API, the tokenizer or the samples). The maintainer accepted the lab on 2026-11-30, after this experiment was run, and deferred those findings. This investigation uses the lab's actual local backend, not mocked frontend data, and implements no later lab. Under the roadmap of 2026-11-29, LAB-003 is Classical Text Vectorization; the link is pedagogical (counting units of text), not a technical dependency.

## Research question

Can inputs of the same character length require different numbers of tokens under a fixed tokenizer? Can distinct words share the same subword token ID within that tokenizer's vocabulary?

## Hypothesis

- **H1 (primary):** Two texts with the same UTF-16 length can produce different token counts under the same tokenizer. Equal character length does not imply equal token length.
- **H2 (complementary):** Different words can share an identical subword token and its numerical ID. This does not require all words with the same root to share tokens, and it does not establish semantic similarity.

The hypotheses concern existence, not a universal direction of change. A candidate pair that produces equal token counts is a valid observation, not a failure of the implementation. A particular observation is not a general claim; a contrary result is recorded, never discarded.

## Dataset and versions

### Investigation A — Equal character length

| Case | Exact input | Intended control |
|---|---|---|
| A1 | `house` | Five UTF-16 units, common English word |
| A2 | `xqzpt` | Five UTF-16 units, arbitrary sequence |

ASCII, no leading or trailing spaces, no final newline. Submitted unchanged; no other pair was tried.

### Investigation B — Shared subwords

The canonical LAB-XXX sample files, read from disk by the script (UTF-8, LF line endings, no final newline):

| Case | File | Exact content | SHA-256 |
|---|---|---|---|
| B1 | `datasets/tokenization/portuguese.txt` | `O programador utiliza uma linguagem de programação para programar um programa.` | `ecb2cde091f21f7955dd0fec0e8028c5d2e6cbdeeb274e8ac463861a5836451a` |
| B2 | `datasets/tokenization/english.txt` | `A developer redeveloped the undeveloped code.` | `6297bf7cf77de44db4197c2953e55dfa65fb77323c40ecd4894d0b4d24652a9f` |

These sentences were chosen during LAB-XXX planning for their teaching property (the planning probe showed shared subword IDs; the English sample was replaced then). This is therefore a reproducible demonstration of an existence claim, not a blind or representative sampling study.

The optional descriptive observations of the Japanese, JSON and C# samples were not run.

### Versions

- Code: commit `5f557600894dc6021b02e2e131fc3b5125e7f5be` (branch `feature/add-tokenization-class`), working tree clean except for this experiment's files. LAB-002 specification at the same commit.
- API: `POST http://127.0.0.1:5080/api/labs/tokenization/run`, started with `dotnet run --project src/backend/AiEngineeringLab.Api --launch-profile http` (loopback only; no external service).
- Tokenizer: `Microsoft.ML.Tokenizers` 3.0.0 with `Microsoft.ML.Tokenizers.Data.O200kBase` 3.0.0, `TiktokenTokenizer.CreateForEncoding("o200k_base")`. Every response reports `"tokenizer": "Tiktoken (Microsoft.ML.Tokenizers 3.0.0)"` and `"encoding": "o200k_base"`.
- Tools: .NET SDK 10.0.402 (installed runtimes 10.0.3, 10.0.11 and 10.0.13; the exact runtime the API rolled forward to was not logged), Node.js v24.22.1, Windows 11 Home 10.0.26300.

## Configurations

One fixed tokenizer, encoding and package version for all four requests. Same request shape (`{"text": ...}`), the lab's ordinary-text policy, no normalization, no model execution. The independent variable is the text content: in A the UTF-16 length is held equal; in B each full sentence is encoded in context (words are not encoded separately).

## Metrics

From the API response (the same values the lab shows):
- **Characters** (`metrics.textLength`): UTF-16 code units of the submitted text, consistent with LAB-001. The script also checks it against the input's own length.
- **Tokens** (`metrics.tokenCount`): number of IDs in the full encoded sequence.

Computed by the experiment script (`EXP-002/run.mjs`), not shown by the lab:
- **Token count difference (A):** `tokenCount(A2) − tokenCount(A1)`, a neutral signed integer.
- **Shared subword evidence (B):** for every ID that occurs more than once, the word each occurrence belongs to (a maximal run of letters or digits; a token's leading space belongs to the token, not to the word) and whether the token covers the whole word. An ID counts as evidence only if its occurrences belong to at least two different words and at least one occurrence is a proper part of its word. Whitespace-only and punctuation-only tokens are excluded. Token positions come from adding up the lengths of the preceding token values; the script stops if any value is missing or if the values do not rebuild the text exactly (neither happened).

The same ID means the same vocabulary entry, not the same meaning. No latency, cost or quality metrics.

## Raw results

Exact requests and raw responses, saved by the script and byte-identical across two runs (SHA-256 of all eight files compared):
- [request-a1.json](EXP-002/request-a1.json), [response-a1.json](EXP-002/response-a1.json)
- [request-a2.json](EXP-002/request-a2.json), [response-a2.json](EXP-002/response-a2.json)
- [request-b1.json](EXP-002/request-b1.json), [response-b1.json](EXP-002/response-b1.json)
- [request-b2.json](EXP-002/request-b2.json), [response-b2.json](EXP-002/response-b2.json)

All four requests returned HTTP 200.

| Case | Characters (measured) | Tokens (measured) | Token IDs (in order) | Token values |
|---|---|---|---|---|
| A1 | 5 | 1 | 9983 | `house` |
| A2 | 5 | 4 | 87, 80, 89, 555 | `x`, `q`, `z`, `pt` |
| B1 | 78 | 14 | 46, 2193, 3723, 50420, 3030, 108504, 334, 98358, 1209, 2193, 277, 1713, 17957, 13 | `O`, `·program`, `ador`, `·utiliza`, `·uma`, `·linguagem`, `·de`, `·programação`, `·para`, `·program`, `ar`, `·um`, `·programa`, `.` |
| B2 | 45 | 9 | 32, 24261, 23286, 112997, 290, 63111, 112997, 3490, 13 | `A`, `·developer`, `·rede`, `veloped`, `·the`, `·unde`, `veloped`, `·code`, `.` |

`·` marks a leading space in this table only; the raw files hold the actual space.

Shared-token evidence (script output; positions are the API `index`, counted from 0):

| Case | Shared token value and ID | Positions | Words (token is a proper part of each) |
|---|---|---|---|
| B1 | `·program`, 2193 | 1 and 9 | `programador` (`·program` + `ador`), `programar` (`·program` + `ar`) |
| B2 | `veloped`, 112997 | 3 and 6 | `redeveloped` (`·rede` + `veloped`), `undeveloped` (`·unde` + `veloped`) |

No other ID occurs more than once in B1 or B2 apart from these two; the script found no repeated whitespace or punctuation tokens to exclude.

Script output (one line per case, then the A summary):

```text
{"case":"a1","input":"house","httpStatus":200,"tokenizer":"Tiktoken (Microsoft.ML.Tokenizers 3.0.0)","encoding":"o200k_base","textLength":5,"inputLength":5,"tokenCount":1,"ids":[9983],"values":["house"]}
{"case":"a2","input":"xqzpt","httpStatus":200,"tokenizer":"Tiktoken (Microsoft.ML.Tokenizers 3.0.0)","encoding":"o200k_base","textLength":5,"inputLength":5,"tokenCount":4,"ids":[87,80,89,555],"values":["x","q","z","pt"]}
{"case":"b1","file":"portuguese.txt","sha256":"ecb2cde091f21f7955dd0fec0e8028c5d2e6cbdeeb274e8ac463861a5836451a","httpStatus":200,"tokenizer":"Tiktoken (Microsoft.ML.Tokenizers 3.0.0)","encoding":"o200k_base","textLength":78,"inputLength":78,"tokenCount":14,"ids":[46,2193,3723,50420,3030,108504,334,98358,1209,2193,277,1713,17957,13],"values":["O"," program","ador"," utiliza"," uma"," linguagem"," de"," programação"," para"," program","ar"," um"," programa","."],"repeatedIds":[{"id":2193,"occurrences":2,"distinctWords":2,"properPart":true,"parts":[{"index":1,"value":" program","word":"programador","wholeWord":false},{"index":9,"value":" program","word":"programar","wholeWord":false}],"sharedSubwordEvidence":true}]}
{"case":"b2","file":"english.txt","sha256":"6297bf7cf77de44db4197c2953e55dfa65fb77323c40ecd4894d0b4d24652a9f","httpStatus":200,"tokenizer":"Tiktoken (Microsoft.ML.Tokenizers 3.0.0)","encoding":"o200k_base","textLength":45,"inputLength":45,"tokenCount":9,"ids":[32,24261,23286,112997,290,63111,112997,3490,13],"values":["A"," developer"," rede","veloped"," the"," unde","veloped"," code","."],"repeatedIds":[{"id":112997,"occurrences":2,"distinctWords":2,"properPart":true,"parts":[{"index":3,"value":"veloped","word":"redeveloped","wholeWord":false},{"index":6,"value":"veloped","word":"undeveloped","wholeWord":false}],"sharedSubwordEvidence":true}]}
{"investigation":"A","sameLength":true,"tokenCountDifference":3}
```

These IDs match the values recorded in the LAB-XXX backend tests (`TokenizationRunnerTests.Samples_ProduceTheRecordedIds`) and in the specification's "Static samples".

## Findings

**H1 — supported for this pair.** `house` and `xqzpt` both have 5 UTF-16 units, and the API confirmed `textLength` 5 for both. Under the same tokenizer, `house` is 1 token (ID 9983) and `xqzpt` is 4 tokens (`x`, `q`, `z`, `pt`): a signed difference of +3. So, for this tokenizer, equal character length did not mean equal token length. The observation shows that the vocabulary has one entry for the whole of `house` and none for `xqzpt`, which is split into smaller units that the vocabulary does contain. It does not say how often this happens, how large the difference usually is, or anything about other tokenizers.

**H2 — supported for these sentences, with the limits stated in the hypothesis.**
- In B1, `programador` and `programar` both start with the same token, `·program` (ID 2193), followed by different tokens (`ador`, `ar`).
- In B2, `redeveloped` and `undeveloped` both end with the same token, `veloped` (ID 112997), after different tokens (`·rede`, `·unde`).
- The same sentences also show the other half of H2: words with the same root do not always share tokens. In B1, `programação` (98358) and `programa` (17957) are single tokens with their own IDs and do not reuse 2193. In B2, `developer` is a single token (24261) and does not reuse 112997.
- The splits do not follow the grammatical parts of the words: the prefixes `re-` and `un-` are not separate tokens (`·rede`, `·unde`), and `veloped` is not a word part a grammar book would name. The tokenizer's vocabulary and rules decide the boundaries.
- A shared ID only means that both words contain the same vocabulary entry. It does not show that the words are related in meaning, or how a model would treat them.

**Connection to the lab.** Counting characters alone did not predict the number of tokens, and the count depends on the unit and on the tool that defines it. LAB-002 Text Vectorization is planned to build on counting units of text; classical vectorization usually counts words or n-grams, not this tokenizer's IDs (see the ML.NET sources recorded in the LAB-XXX specification and in `docs/roadmap.md`). Its design is decided in its own `/plan-lab`. No claim about answer quality or model performance is supported by this experiment.

## Limitations

- Two short fixed inputs for H1 and two curated teaching sentences for H2, one fixed vocabulary (`o200k_base`) and one library version. Not representative of all texts, languages or tokenizers.
- H2's sentences were selected to illustrate reuse; the experiment says nothing about how often related words share subwords.
- UTF-16 length is not the number of visible characters; A uses ASCII so the two coincide there. B1 contains `ç` and `ã`, which are one UTF-16 unit each in this file.
- Input token counts only. No model inference, provider request formatting (for example the extra tokens a chat service adds per message), output tokens, cost, latency, semantic similarity or response quality was measured.
- The word rule of the script (maximal runs of letters or digits) is a simple educational definition, not a linguistic one.
- The exact .NET runtime patch the API used was not logged.

## Sources

Checked as noted (America/Sao_Paulo). They support the motivation and the interpretation limits, not the measured outcomes, which come from the raw responses above:

- Microsoft Learn, [Understand tokens](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/understanding-tokens) (checked 2026-11-29): word, character and subword tokenization; "After the LLM completes tokenization, it assigns an ID to each unique token"; the trade-off that smaller tokens may reduce the vocabulary size while a text "is broken into more tokens". Supports H1/H2 motivation and the distinction between ID identity and what a model later does with it.
- Microsoft Learn, [Use Microsoft.ML.Tokenizers for text tokenization](https://learn.microsoft.com/en-us/dotnet/ai/how-to/use-tokenizers) (checked 2026-11-26): encoding, counting and decoding with a fixed tokenizer in .NET. Supports the measurement procedure.
- Microsoft Learn, [TiktokenTokenizer.CreateForEncoding](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.tokenizers.tiktokentokenizer.createforencoding?view=ml-dotnet) (checked 2026-11-26): creating the tokenizer from a fixed encoding name, as the lab does with `o200k_base`.
- Complementary source: OpenAI, [tiktoken core.py](https://github.com/openai/tiktoken/blob/main/tiktoken/core.py) (checked 2026-11-29): "BPE operates on bytes" and decoded bytes "are not guaranteed to be valid UTF-8". Supports caution when reading token values; no partial-character tokens occurred in these four inputs.

## Reproduction

1. From the repository root, start the API: `dotnet run --project src/backend/AiEngineeringLab.Api --launch-profile http` (listens on `http://127.0.0.1:5080`; `curl http://127.0.0.1:5080/api/health` returns `{"status":"ok"}`).
2. In another terminal, from the repository root: `node docs/experiments/EXP-002/run.mjs` (set `API_URL` for another address). It sends the four requests, overwrites the eight `request-*.json` and `response-*.json` files and prints one summary line per case plus the A summary. Exit status 0 means every request returned HTTP 200 and the token values rebuilt each sample exactly. The output should match [Raw results](#raw-results).
3. To see the same results in the UI (the lab was hidden from 2026-12-01 to 2026-12-12 and is shown again as LAB-006), follow the [LAB-006 reproduction steps](../labs/LAB-006-tokenization.md#reproduction): type `house`, then `xqzpt`, and press Run each time; load the Portuguese and English samples and hover over `·program` or `veloped` to see the matching IDs highlighted.

## Publication

Not published. Any public summary must reflect the measured outcomes above, disclose the fixed tokenizer and the limited, curated sample scope, and preserve the personal learning-oriented tone. No release claim or LinkedIn post is generated by this record.
