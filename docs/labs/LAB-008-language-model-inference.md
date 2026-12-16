# LAB-008 — Language Model Inference

## Status

Approved by the maintainer on 2026-12-16, after the critical review of `/plan-lab LAB-008` with the architecture and educational reviewers. Target release: v0.9.0, the last lab of Module 02 — Language Model Foundations. Related experiment: [EXP-008](../experiments/EXP-008-language-model-inference.md). Architecture: [ADR-012](../decisions/ADR-012.md).

The planning proposal of 2026-12-15 was written from the LAB-008 feasibility spike (2026-12-15, outside the repository). The review aligned the error codes, the time budget, cancellation and registration with the existing slices. It replaced the fail-fast model-digest check with a visible notice and rewrote the About text against CLAUDE.md. It also added the bilingual UI copy, recorded the model's effective defaults and checked the sources. With the approval, the maintainer also decided that LAB-008 uses the installed `qwen3:4b` artifact (Qwen3-4B-Thinking-2507), a bounded HTTP request with a 300-second budget (ADR-012 option 1) and an "unvalidated model" notice instead of an error when the digest differs. The About text and the UI copy were drafted in this review; **the maintainer reviews their wording during manual evaluation**. No result of this lab or of EXP-008 is recorded here.

Implemented on 2026-12-16 with `/implement-lab LAB-008` (see [Implementation notes](#implementation-notes-2026-12-16)); shown in the app and awaiting the maintainer's manual evaluation. Not accepted, reviewed or released.

## Prerequisites

LAB-006 Tokenization (text becomes an ordered sequence of tokens; a token can be a whole word with its leading space or part of a word) and LAB-007 Token Embeddings and Contextualization (the model turns tokens into numbers that depend on the tokens before them). These are conceptual prerequisites, not runtime dependencies. No knowledge of training, prompt writing, chat formats, retrieval, tool calling or reasoning models is required; the lab names these only to say that they are not covered here.

## Subtitle (beginner UI copy)

- en-US: How does a language model choose what to write next?
- pt-BR: Como um modelo de linguagem escolhe o que escrever a seguir?

## About this lab (beginner UI copy)

Continuous introductory text in three parts, with no visible headings and no card; the headings below are editorial only. No figure.

### en-US

In LAB-006, text became tokens, and in LAB-007 the model turned them into numbers that depend on the tokens before them. This lab shows the step that comes next: inference, which means using an already trained model to produce an output, here a continuation of your text. At each step, the model gives a score, called a logit, to every token of its vocabulary. Those scores are turned into probabilities: percentages that add up to 100% and say how likely the model finds each token as the next one. A separate selection step then chooses one token. This lab compares two ways to choose it:

- **Greedy selection:** always takes the most likely next token at each step. It is called greedy because it takes the option that looks best right now, without looking ahead. It is predictable: the same text usually gives the same continuation. But it never varies, and the most likely token at each step does not mean the text is correct or the best possible.
- **Sampling:** draws the next token at random, giving each candidate a chance that depends on its probability, so a less likely token can also be chosen. Before the draw, only the 20 most likely tokens are kept, and of those only the most likely ones that together reach 95%; these two filters are fixed in this lab. **Temperature** changes how strongly the draw favours the most likely candidates: lower values favour them more, higher values give less likely candidates more chances. The **seed** is the starting number of the random draw: the same seed with the same settings usually repeats the draw, but this is not guaranteed. Sampling gives variety, but it is less predictable and does not guarantee better text.

Think again of the application from LAB-006 and LAB-007 that receives an instruction such as “Summarize this manual in three sentences”, together with text extracted from PDF or Word files. After the steps of those labs, the model predicts the first token of the answer, the selection step chooses one, the token is added to the end of the text, and the model predicts again from the longer text. This repeated process is called autoregressive generation, and it is how every answer is written, one token at a time. It stops when the model produces a token that marks the end, or when the application's limit on new tokens is reached. To keep each step visible, this lab simplifies: it continues your text directly, without the instruction format that applications usually add around it, with a short limit and one small model that runs on your computer through Ollama, the program that runs the model locally. How an application finds the right passages of the manual and gives them to the model, and how instructions are written, are later topics and are not covered here.

No selection method is best for every case: greedy selection gives predictable continuations, and sampling gives variety at the cost of predictability. Try an example with Greedy selection, then with Sampling at a low and a high temperature, with the same seed and with a different one, and step through the generation to compare the chosen token with the most likely candidates. Each step shows up to five candidates with their probability in percent; “Other tokens” is the rest, shared by all the tokens not shown. A token can be a whole word with its leading space, as in LAB-006, or only part of a word. The probabilities are the model's before temperature and the two filters are applied, so they are the same in both methods; they say how likely the model finds a token, not whether a text is true. Each run also shows why it stopped (the token limit or a stop by the model) and how long it took in seconds; the first run can take minutes, because the model has to be loaded. Even greedy selection does not always give identical results: when two candidates are almost tied, small numerical differences between runs can change the choice. The model used here was trained to write out its thinking before answering, so after a few tokens the continuation may turn into text such as “Okay, the user is asking…”. Ollama does not report the tokens' IDs or logits, so the lab shows only the token texts and probabilities it reports. With one small model, short continuations and a few runs, this lab cannot measure the quality of a text or predict what other models would do. This is the last lab of Module 02.

### pt-BR

No LAB-006, o texto virou tokens, e no LAB-007 o modelo os transformou em números que dependem dos tokens anteriores. Este lab mostra a etapa seguinte: a inferência, que é usar um modelo já treinado para produzir uma saída, aqui uma continuação do seu texto. A cada passo, o modelo dá uma pontuação, chamada logit, a cada token do seu vocabulário. Essas pontuações são transformadas em probabilidades: percentuais que somam 100% e dizem o quanto o modelo considera provável cada token como o próximo. Depois, uma etapa separada de seleção escolhe um token. Este lab compara duas formas de fazer essa escolha:

- **Seleção gulosa:** sempre pega o próximo token mais provável a cada passo. Ela se chama gulosa porque pega a opção que parece melhor agora, sem olhar adiante. É previsível: o mesmo texto costuma gerar a mesma continuação. Mas nunca varia, e o token mais provável a cada passo não significa que o texto esteja correto nem que seja o melhor possível.
- **Amostragem:** sorteia o próximo token, dando a cada candidato uma chance que depende da sua probabilidade, então um token menos provável também pode ser escolhido. Antes do sorteio, só ficam os 20 tokens mais prováveis e, entre eles, só os mais prováveis que juntos chegam a 95%; esses dois filtros são fixos neste lab. A **temperatura** muda o quanto o sorteio favorece os candidatos mais prováveis: valores menores os favorecem mais, e valores maiores dão mais chances aos menos prováveis. A **semente** é o número inicial do sorteio: a mesma semente com as mesmas configurações costuma repetir o sorteio, mas isso não é garantido. A amostragem traz variedade, mas é menos previsível e não garante um texto melhor.

Pense de novo na aplicação do LAB-006 e do LAB-007 que recebe uma instrução como “Resuma este manual em três frases”, junto com o texto extraído de arquivos PDF ou Word. Depois das etapas desses labs, o modelo prevê o primeiro token da resposta, a etapa de seleção escolhe um, o token é acrescentado ao fim do texto, e o modelo prevê de novo a partir do texto mais longo. Esse processo repetido se chama geração autorregressiva, e é assim que toda resposta é escrita, um token de cada vez. Ele para quando o modelo produz um token que marca o fim, ou quando o limite de novos tokens da aplicação é atingido. Para deixar cada passo visível, este lab simplifica: ele continua o seu texto diretamente, sem o formato de instrução que as aplicações costumam colocar em volta dele, com um limite curto e um modelo pequeno que roda no seu computador por meio do Ollama, o programa que executa o modelo localmente. Como uma aplicação encontra os trechos certos do manual e os entrega ao modelo, e como as instruções são escritas, são assuntos posteriores e não são tratados aqui.

Nenhum método de seleção é o melhor para todos os casos: a seleção gulosa gera continuações previsíveis, e a amostragem traz variedade em troca de previsibilidade. Experimente um exemplo com Seleção gulosa, depois com Amostragem em temperatura baixa e alta, com a mesma semente e com outra, e percorra a geração passo a passo para comparar o token escolhido com os candidatos mais prováveis. Cada passo mostra até cinco candidatos com sua probabilidade em percentual; “Outros tokens” é o restante, dividido entre todos os tokens não exibidos. Um token pode ser uma palavra inteira com o espaço antes dela, como no LAB-006, ou só parte de uma palavra. As probabilidades são as do modelo antes da aplicação da temperatura e dos dois filtros, por isso são as mesmas nos dois métodos; elas dizem o quanto o modelo considera um token provável, não se um texto é verdadeiro. Cada execução também mostra por que parou (o limite de tokens ou uma parada do modelo) e quanto tempo levou, em segundos; a primeira execução pode levar minutos, porque o modelo precisa ser carregado. Mesmo a seleção gulosa nem sempre produz resultados idênticos: quando dois candidatos estão quase empatados, pequenas diferenças numéricas entre execuções podem mudar a escolha. O modelo usado aqui foi treinado para escrever seu raciocínio antes de responder, então, depois de alguns tokens, a continuação pode virar um texto como “Okay, the user is asking…”. O Ollama não informa os IDs dos tokens nem os logits, então o lab mostra apenas os textos dos tokens e as probabilidades que ele informa. Com um modelo pequeno, continuações curtas e poucas execuções, este lab não consegue medir a qualidade de um texto nem prever o que outros modelos fariam. Este é o último lab do Módulo 02.

## Scope

- Real next-token candidates, their probabilities as reported, the selected token and the autoregressive trace, from one local generation request per run.
- Greedy selection and sampling; temperature and seed for sampling; a limit on new tokens and the reported stop reason. Logits are explained as a concept only.
- Out of scope: synthetic results, the input's token split, token IDs, hidden states, the full vocabulary, raw logits, a reconstructed post-sampling distribution and any temperature simulation.
- Also out of scope: a chat playground, reasoning controls, training, a context-window experiment, retrieval (RAG), agents, tool calling, structured output, model selection in the UI, top-k/top-p/min-p controls, stop-sequence controls, a comparison view between runs and a shared provider framework.

## Inputs and parameters

Proposed limits are review decisions, not measured acceptance thresholds.

| Input | Default | Validation |
|---|---|---|
| `text` | Empty until the learner types or picks an example | Required and not blank (`TEXT_REQUIRED`); at most 300 UTF-16 code units (`TEXT_TOO_LONG`, parameter `max`); no unpaired surrogates (`INVALID_TEXT`). Kept exactly, including leading and trailing whitespace. The limit counts characters, not tokens. |
| `selection` | `greedy` | `greedy` or `sampling`; anything else, including a missing value, is `SELECTION_UNSUPPORTED`. |
| `temperature` | 0.6 for sampling (the model's own default) | Sampling only: required, 0.1–1.0 in steps of 0.1 (`TEMPERATURE_OUT_OF_RANGE`, parameters `min`, `max`). Ignored for greedy selection, where the backend always sends 0. |
| `seed` | 42 | Sampling only: required integer 0–2147483647 (`SEED_OUT_OF_RANGE`, parameters `min`, `max`). Ignored for greedy selection, where the backend always sends 42 (a seed has no effect at temperature 0). |
| `maxNewTokens` | 8 | Required integer 1–16 (`MAX_NEW_TOKENS_OUT_OF_RANGE`, parameters `min`, `max`). |

The temperature and seed controls are shown only when Sampling is selected. The effective values sent to Ollama are always returned and displayed, so a greedy result shows temperature 0 without a seed control.

Locale-specific example buttons fill the text box; choosing one is an explicit action and does not run the model: en-US `The sky is`, `The dog is a`, `Once upon a time, in a small village,`; pt-BR `O céu é`, `O cachorro é um`, `Era uma vez, em uma pequena vila,`. Changing the language does not change the existing text or results. Nothing runs when the page loads.

Fixed upstream request (`POST /api/generate` on Ollama): `model`, `prompt` (the text exactly), `raw: true`, `stream: false`, `logprobs: true`, `top_logprobs: 5`, and `options` with `temperature`, `seed`, `num_predict` (= `maxNewTokens`), `top_k: 20`, `top_p: 0.95`, `min_p: 0`, `repeat_penalty: 1`, `num_ctx: 4096`. `think` is not sent; no `stop` is sent. The model, address and fixed options come from configuration, never from the browser. The fixed options are listed in a tooltip next to the settings.

Effective model defaults, verified from the spike's `/api/show` record of the installed artifact: `temperature 0.6`, `top_k 20`, `top_p 0.95`, `repeat_penalty 1` and the stop strings `<|im_start|>` and `<|im_end|>`. The request sends the sampling values explicitly, so they no longer depend on the Modelfile; the two stop strings stay active in raw mode, so a run can end with `stop` when the model produces its end-of-turn token. `num_ctx` is fixed because changing it reloads the model (spike §6.8).

## Outputs and visualizations

### Layout and interaction

Exactly two cards: **Experiment** and **Under the hood**, after the subtitle and the About text. All text uses the body size; desktop browsers only (ADR-011).

- **Controls:** text box with character count, example buttons, the selection control (Greedy selection / Sampling), temperature and seed (sampling only), new-token limit, Run and Cancel.
- **Run** sends one request. While it runs, Run is disabled, an indeterminate waiting state says that the first run can take minutes, and Cancel aborts the request. Leaving the page also aborts it. No invented progress.
- A failed or cancelled run keeps the previous completed result on screen with a note. When the text or settings change after a run, the result shows an out-of-date note and keeps displaying the input and settings it was produced with.
- Step navigation (Previous, Next and a step indicator "Step n of N") works on the completed result only and never calls the API. Changing the language never calls the API and keeps the input, settings and result.

### Main visualization

1. **Text and continuation:** the original text as plain text (not token chips), followed by the generated pieces as separate, adjacent spans. The current step's piece is highlighted with an outline and an accessible label, not only by colour. Spaces, punctuation, line breaks and subwords are preserved; an empty or invisible piece gets a visible localized marker (for example "[space]", "[line break]", "[empty]") without changing the raw text.
2. **Candidates for the current step:** up to five candidates in the order reported, each with a horizontal bar on a fixed 0–100% scale and its percentage. The selected candidate is marked with text ("Chosen") as well as style. When the selected token is not in the list, it is shown below the list as "Chosen, outside the 5 most likely" with its own probability. An "Other tokens" row shows the remainder.
3. **Run summary:** stop reason, reported new-token count and total duration in seconds, plus the effective settings and the model identity (tag and short digest). Secondary details (load time, input token count, fixed options, full digest) are in tooltips that also open on keyboard focus.

No logits, token IDs or request/response JSON are shown. All model text is rendered as text, never HTML.

### Metrics and calculations

- **Probability (%)** = 100 × exp(logprob), for the selected token and each candidate. Tooltip: "How likely the model found this token as the next one, before temperature and the filters. It does not say whether the text is true."
- **Other tokens (%)** = 100 × (1 − Σ exp(logprob) over the displayed candidates), computed before rounding. The separately displayed selected token is not added again; candidates are not deduplicated or renormalized. Values within −1e-6 of 0 are clamped to 0; anything more negative marks the step `invalidProbability`. Tooltip: "The part of the probability shared by all tokens not shown."
- **Selected rank:** the position of the selected token in the candidate list, matched by text, bytes and probability (absolute tolerance 1e-6). If more than one candidate matches, or matching is impossible, the rank is null and the step carries `ambiguousSelection`; the UI then shows no "Chosen" marker inside the list and a neutral notice.
- **Durations:** seconds = nanoseconds / 1e9, formatted with the selected locale. Tooltip: "Includes loading the model and reading your text, not only generating."
- **Counts:** `eval_count` as "new tokens counted by Ollama" and `prompt_eval_count` as "tokens of your text read by Ollama", each nullable. Tooltip: "Counted by Ollama. It can differ from the number of steps shown, for example when a step ends inside a character."

### Incomplete or unusual traces

The runtime can merge steps that end inside a multi-byte character and rebuild their bytes from a replacement character (spike §A6). The backend never repairs or reconstructs data; it flags:

- step warnings `replacementCharacter` (the piece or a candidate contains U+FFFD), `emptyPiece` (the selected piece or a candidate is empty), `ambiguousSelection` and `invalidProbability`; when any of these applies, the UI hides the rank, the "Other tokens" row and the bars for that step and shows a localized notice;
- the trace warning `countMismatch` when `eval_count` differs from the number of steps; the UI says that some steps may be merged or hidden, without naming which ones;
- an empty trace with a valid stop, shown as "No steps were reported" with the stop reason.

### Stop reason

- `length`: "Reached the limit of new tokens."
- `stop`: "The model stopped." Tooltip: "Ollama reports this when the model produces its end-of-turn token. The end token itself is not shown."
- any other value: "Unknown stop reason reported: {{reason}}."

## API and architecture

Architecture decision: [ADR-012](../decisions/ADR-012.md).

### Backend design

New slice `src/backend/AiEngineeringLab.Api/Features/LanguageModelInference/`, registered in `Program.cs` like the other slices:

- `LanguageModelInferenceEndpoints.cs`: maps the route, reads the request with `LabRequestReader`, applies the gate and the single time budget, maps errors.
- `LanguageModelInferenceValidator.cs`: the validation rules above.
- `LanguageModelInferenceOllamaClient.cs`: typed `HttpClient` (`Timeout = Timeout.InfiniteTimeSpan`; the endpoint's token applies the limit); `GET /api/tags` for the digest, then `POST /api/generate`.
- `InferenceTraceMapper.cs`: probabilities, remainder, selected rank and warnings.
- `LanguageModelInferenceContracts.cs`, `LanguageModelInferenceOptions.cs`, `OperationGate.cs` (a copy of LAB-007's gate, no lock shared between labs).

No startup contact with Ollama, no preload, no new package, no SDK or AI framework. The embedding labs and LAB-007 are unchanged.

### Configuration

| Key | Default |
|---|---|
| `LanguageModelInference:OllamaBaseUrl` | `http://127.0.0.1:11434`; in Compose `LanguageModelInference__OllamaBaseUrl: http://ollama:11434` (required) |
| `LanguageModelInference:Model` | `qwen3:4b` |
| `LanguageModelInference:EvaluatedModelDigest` | `359d7dd4bcdab3d86b87d73ac27966f4dbb9f5efdfcc75d34a8764a09474fae7` (an optional `sha256:` prefix is ignored when comparing) |
| `LanguageModelInference:Timeout` | `00:05:00` (one budget for `/api/tags`, model loading and generation) |

Options are validated at startup without contacting Ollama.

### Endpoint and contract

`POST /api/labs/language-model-inference/run`

Request: `{ "text": string, "selection": "greedy" | "sampling", "temperature": number | null, "seed": integer | null, "maxNewTokens": integer }`. Maximum body size as in the other labs.

Response (camelCase; nullable where the runtime may not report a value):

- `input`: the request as validated (`text`, `selection`, `temperature`, `seed`, `maxNewTokens`).
- `settings`: effective `temperature`, `seed`, `maxNewTokens`, `topLogprobs` 5, `topK` 20, `topP` 0.95, `minP` 0, `repeatPenalty` 1, `contextLength` 4096.
- `model`: `tag`, `digest` (from `/api/tags`, nullable), `evaluatedDigest`, `validated` (true only when both digests are equal).
- `generatedText`: Ollama's `response`.
- `steps[]`: `index`, `text`, `bytes` (int[] or null), `logProbability`, `probability`, `candidates[]` (`text`, `bytes`, `logProbability`, `probability`), `selectedRank` (nullable), `otherProbability` (nullable), `warnings[]`.
- `traceWarnings[]`, `stopReason` (`length` | `stop` | `unknown`), `reportedStopReason` (raw string, nullable), `generatedTokenCount`, `promptTokenCount`, `totalDurationSeconds`, `loadDurationSeconds` (all nullable).

When `model.validated` is false, the UI shows a visible notice: the installed model is not the one this lab was evaluated with, so results may differ. The run is not blocked.

### Validation and errors

Errors use `LabProblems` with stable codes; the frontend lists every code in its `errorCodes`, so none becomes a network error.

| Status | Code | When |
|---|---|---|
| 400 / 413 | `INVALID_REQUEST` | Body cannot be read, wrong types, or too large (`LabRequestReader`) |
| 400 | `TEXT_REQUIRED`, `TEXT_TOO_LONG`, `INVALID_TEXT`, `SELECTION_UNSUPPORTED`, `TEMPERATURE_OUT_OF_RANGE`, `SEED_OUT_OF_RANGE`, `MAX_NEW_TOKENS_OUT_OF_RANGE` | Validation, with `field` and parameters |
| 409 | `OPERATION_BUSY` | Another LAB-008 run is in progress (`LabProblems.Conflict`) |
| 503 | `INFERENCE_SERVICE_UNAVAILABLE` | Ollama cannot be reached |
| 503 | `INFERENCE_MODEL_NOT_AVAILABLE` | The tag is not installed (`/api/tags` or Ollama's 404) |
| 504 | `INFERENCE_TIMEOUT` | The 300-second budget ran out (`LabProblems.Upstream`, parameter `seconds`) |
| 502 | `INVALID_INFERENCE_RESPONSE` | Ollama answered with an unexpected body |
| 502 | `INFERENCE_FAILED` | Ollama answered with another error status |
| 500 | `LANGUAGE_MODEL_INFERENCE_FAILED` | Unexpected failure in the API |

Frontend-only: `NETWORK_ERROR`, `UNKNOWN_ERROR`. No upstream error text, exception or learner text is returned or logged.

### Concurrency, time budget and cancellation

- The gate is taken before any upstream call and released on success, failure, timeout or cancellation; a second request gets `OPERATION_BUSY` at once.
- One linked token source per run combines `RequestAborted` with the 300-second limit (as in LAB-007), covering `/api/tags` and `/api/generate`.
- Browser abort: nginx closes the upstream connection (`proxy_ignore_client_abort` stays at its default, off), Kestrel signals `RequestAborted`, the HttpClient call is cancelled and Ollama stops the generation (observed in the spike, §8). The endpoint returns `Results.Empty` and does not log it as a timeout.
- nginx: a new `location = /api/labs/language-model-inference/run` with `proxy_read_timeout 330s`, repeating the `proxy_pass` and the three `proxy_set_header` lines of `location /api/`. No global change.
- Known limits: a cold load (217.6 s in the spike) plus 16 tokens at the slowest observed rate can exceed 300 s, and then the run ends with `INFERENCE_TIMEOUT`; a second run is then usually fast because the model stays loaded. The Vite dev proxy sets no shorter limit. Firefox's own response timeout was not verified and is a manual check. Ollama's `OLLAMA_LOAD_TIMEOUT` (default 5 minutes) detects a stalled load and does not limit a load that progresses.

### Changes to other files (for `/implement-lab`)

- `compose.yaml`: `LanguageModelInference__OllamaBaseUrl` and the `ai` profile comment (also `ollama pull qwen3:4b`).
- `src/frontend/nginx.conf`: the route-specific location above.
- `src/frontend/src/app/labs.ts`, `common.json` (navigation, home card; title kept in English in both languages, as LAB-007), and the tests in `App.test.tsx` and `modules.test.tsx` that list the visible labs.
- `docs/architecture.md`: LAB-008 paragraph, including the first lab budget above nginx's default 60 s.
- README (provisioning, memory and disk, latency, tested artifact and digest, opt-in model tests) and the roadmap status, only as the workflow advances.

Provisioning: `docker compose --profile ai up -d ollama`, then `docker compose exec ollama ollama pull qwen3:4b`. Evaluated artifact: Qwen3-4B-Thinking-2507, Q4_K_M, 2.5 GB download, about 3.2 GB loaded, Apache-2.0, on Ollama 0.40.19. Tags can move; the digest check above makes a change visible.

## Acceptance criteria

1. Ollama stays optional: with Ollama or the model missing, LAB-008 shows a localized, actionable error and the other labs work. No new service, package or AI framework.
2. A run shows the real trace of one request: pieces, candidates and probabilities as reported, the correct "Other tokens" value and the selected token inside or outside the list; no invented IDs, logits or post-sampling probabilities.
3. Both selection modes and all input bounds work with the error codes above; the exact text is kept; effective settings and model identity are shown; a different digest shows the unvalidated-model notice without blocking.
4. Step navigation, keyboard access, the out-of-date note, Cancel, the busy state, the timeout and retrying work; navigation and language switching never call the API.
5. Replacement characters, empty pieces, ambiguous matches, count mismatches and empty traces show the notices above; the stop reason is shown as reported and not over-interpreted.
6. Subtitle, About text (three parts, no heading, no card) and two cards follow CLAUDE.md in both languages; numbers and durations use the selected locale without changing raw text.
7. Earlier labs keep working; model tests are opt-in; CI uses fake HTTP fixtures only. README documents provisioning, resources, latency and the evaluated artifact.
8. The maintainer evaluates functionality, content and usability manually; `/review-lab` and `/run-experiment` follow.

## Tests

- **xUnit (CI, no model):** validation bounds and codes, `INVALID_REQUEST` and 413; Unicode and whitespace preservation; the exact upstream JSON (fixed options, greedy sends temperature 0 and seed 42, no `think`, no `stop`); options validation; digest equal, different and missing (`validated`); probability, remainder, selected outside the list, clamping and `invalidProbability`; duplicate candidates → `ambiguousSelection`; replacement characters and empty pieces; `countMismatch`; empty trace; unknown stop reason; nanoseconds to seconds; service unavailable, missing model, 4xx/5xx, malformed body; one budget across both upstream calls; timeout versus client abort; gate busy and released after failure. Fixtures are synthetic and labelled as such, shaped like the documented response; they are not observations.
- **Vitest:** mode-specific controls; examples fill the text without running; run, cancel and busy states; navigation without new requests; out-of-date note; kept previous result after a failure; every error code translated; empty and partial traces; invisible-piece markers; warnings hide rank and remainder; "Chosen" marker and outside-list row; keyboard and tooltip on focus; locale formatting; translation key parity; subtitle/About text equal to this specification; language switch keeps input, settings and result; `labs.ts`, `App.test.tsx` and `modules.test.tsx` updated for LAB-008.
- **Opt-in integration (local, real model):** one short greedy and one sampling run in both languages with the evaluated digest; cold and warm run through nginx; cancellation through nginx followed by a second run that is not blocked; Ollama stopped and model missing; EmbeddingGemma labs and LAB-007 still work. Assert structure and recorded observations, never exact wording or probabilities. Record the commands, results and skipped checks. No model download in CI.
- **Manual:** a run longer than 60 s completes through nginx; behaviour in Firefox for a run near the budget.

## Limitations

- Ollama returns at most 20 candidates per step (a request for 21 returned "top_logprobs must be between 0 and 20" in the spike); the lab requests 5. The probabilities are computed before temperature and the filters, for the evaluated Ollama/llama.cpp versions; another version may differ.
- No logits, token IDs, input token split, full distribution or internal states. A step that ends inside a multi-byte character can be merged with the next one, and its candidates' bytes can be lost (spike §A6).
- The end-of-turn token is never returned; `stop` cannot distinguish the model's end token from a configured stop string (none is configured here).
- Seed and temperature 0 do not guarantee identical results; prompt caching can change the numbers slightly (spike §A4–A5).
- The model is thinking-only: raw continuations can turn into reasoning text, sometimes in English after a Portuguese input (spike §A3). `think: false` does not turn this off.
- The 4096-token context is this lab's setting, not the model's maximum. Quantized CPU results are not those of the original BF16 model.
- Latency on the evaluation laptop (cold load 217.6 s; 0.20–1.91 new tokens per second) was measured under host memory pressure and is not a benchmark. A LAB-008 run and the embedding labs slow each other down; there is no lock across labs.

## Under the Hood

Links to backend code only, following the existing source-link convention: the endpoint (validation, gate, time budget, error mapping), the Ollama client (the exact generate request and the digest lookup) and the trace mapper (probabilities, "Other tokens", selected rank, warnings). Verify the final paths and function names after implementation.

## Implementation notes (2026-12-16)

- **Files.** Backend slice `src/backend/AiEngineeringLab.Api/Features/LanguageModelInference/` (endpoint, validator, Ollama client, trace mapper, contracts, options, gate), registered in `Program.cs`, with the `LanguageModelInference` section in `appsettings.json`. Frontend feature `src/frontend/src/features/language-model-inference/`, namespace `languageModelInference`, navigation and home card in `common.json` (title kept in English in both languages), entry in `labs.ts` and route in `App.tsx`. `compose.yaml` (variable and profile comment), `src/frontend/nginx.conf` (route location), README, `docs/architecture.md` and the roadmap status.
- **UI copy.** The table above now lists the keys as implemented. Besides the specified keys, the page needed `results.title`, `results.announce` (screen-reader announcement), `results.currentStep`, `results.moreInfo` (accessible name of the info buttons), `results.notReported`, `results.stop.label`, `results.settingsValue`, `results.settingsSeed` and `input.fixedOptionsLabel`. `results.duration` and `results.model` were each split into a label and a value (`durationLabel`/`seconds`, `modelLabel`/`modelValue`) for the summary list. `results.warnings.incompleteStep` is the notice for `replacementCharacter`, `emptyPiece` and `invalidProbability`; `ambiguousSelection` has its own. The navigation and home-card texts were written during implementation.
- **Controls.** Examples are buttons; selection is a radio group; temperature (0.1–1.0) and the new-token limit (1–16) are selects, so they only offer valid values; the seed is a text field checked by the page with the API's rule and code. The fixed options are in a tooltip next to the selection control and next to the settings of a result. The seed is shown as typed (no digit grouping).
- **Upstream request.** Built in `LanguageModelInferenceOllamaClient.BuildRequest`; greedy selection always sends temperature 0 and seed 42. JSON names are Ollama's (`top_logprobs`, `num_predict`…).
- **Verified (2026-12-16, Windows 11, Docker 29.9.3, Compose with the `ai` profile, Ollama 0.40.19, `qwen3:4b` digest `359d7dd4bcda…`):**
  - `dotnet test src/backend/AiEngineeringLab.slnx`: 620 passed, 0 failed, 19 skipped (opt-in Ollama, PostgreSQL and model tests). The LAB-008 tests alone: 64 passed, 2 skipped (opt-in).
  - `npm test`: 21 files, 681 tests passed; `npm run lint` and `npm run typecheck`: no findings.
  - `docker compose --profile ai up -d --build`, then through nginx (`http://127.0.0.1:8080`): a cold greedy run (`The sky is`, 4 tokens) answered 200 after 100.8 s (91.4 s model load), above nginx's default 60 s; its first-step candidates were " a" 21.41%, " blue" 17.10%, " the" 16.04%, the same values as the spike. A warm sampling run (`O céu é`, temperature 1.0, seed 1, 8 tokens) answered 200 in 4.5 s, with a chosen token outside the five candidates and subword pieces. Two concurrent runs: one 200, one 409 `OPERATION_BUSY`. A request aborted after 1 s: the API logged the client cancellation, Ollama logged "stop: cancel task", and the next run answered 200 in 1.5 s. With Ollama stopped: 503 `INFERENCE_SERVICE_UNAVAILABLE` while `/api/health` stayed ok. LAB-003 answered 200 during these checks. The API logs contained none of the texts sent.
- **Not verified:** the opt-in smoke tests (`Category=Ollama`), because Compose publishes no Ollama port and no native Ollama was installed; a run that exceeds the 300 s budget with the real model; the missing-model case with the real Ollama (the installed model was not removed); Firefox's own response timeout; the Vite dev server path (`npm run dev`); the page in a real browser (layout, tooltips, keyboard). The manual evaluation covers the last ones.

## Sources

Checked on 2026-12-16 during this review unless stated otherwise. Microsoft Learn first.

| Source | Supports | Does not support |
|---|---|---|
| Microsoft Learn, [How generative AI and LLMs work](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/how-genai-and-llms-work) (updated 2026-03-13) | "predict the next token in the sequence based on the preceding tokens"; "The output is built one token at a time" | Its "selects the most probable token" describes greedy selection only; no sampling, logits or temperature |
| Microsoft Learn, [Understanding tokens](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/understanding-tokens) (updated 2026-03-26) | "Output generation is an iterative operation"; one token at a time | Same greedy simplification |
| Microsoft Learn, [Prompt engineering techniques](https://learn.microsoft.com/en-us/azure/ai-foundry/openai/concepts/prompt-engineering) (updated 2026-06-05) | Higher temperature makes output "more random", lower "more focused"; top_p also controls randomness "in a different way" | The mechanism of top-p; written for Azure OpenAI |
| Microsoft Learn, [Reproducible output](https://learn.microsoft.com/en-us/azure/ai-foundry/openai/how-to/reproducible-output) (updated 2026-06-05; Foundry classic, preview) | A seed is "best effort"; "Determinism isn't guaranteed" — for Azure OpenAI | Ollama's behaviour, which comes from the spike observations |
| Microsoft Learn, ASP.NET Core best practices (cited by ADR-009) | "Do not wait for long-running tasks to complete as part of ordinary HTTP request processing" | — (ADR-012 explains the bounded exception) |
| Ollama, [Generate API](https://docs.ollama.com/api/generate) | `raw`, `logprobs`, `top_logprobs`, `think`, `options` (seed, temperature, top_k, top_p, min_p, num_ctx, num_predict); response fields and the logprob entry shape; durations in nanoseconds | `top_logprobs` maximum, `repeat_penalty`, and whether probabilities are before or after sampling (not documented) |
| Ollama, [Usage](https://docs.ollama.com/api/usage) | "All timing values are measured in nanoseconds"; meaning of the counts | — |
| Ollama, [Thinking](https://docs.ollama.com/capabilities/thinking) | "Models that cannot disable thinking use their lowest supported level instead" | — |
| Ollama [v0.40.19 source](https://github.com/ollama/ollama/tree/v0.40.19): `llm/llama_server.go` (`NProbs = max(TopLogprobs, 1)`), `server/logprob.go` (bytes rebuilt from the string), `envconfig/config.go` (`OLLAMA_LOAD_TIMEOUT` default 5 minutes, stall detection) | Request mapping, lost token IDs and bytes, load timeout | — |
| llama.cpp b12734 `tools/server/server-context.cpp` (`populate_token_probs`, pre-sampling branch, from the spike's saved copy) and `server-common.cpp` (`get_token_probabilities`: logits sorted, then softmax) | Probabilities computed from the raw logits before the sampler; the selected token's probability is reported even outside the top N | Behaviour of other versions or of backend (GPU) sampling |
| nginx, [ngx_http_proxy_module](https://nginx.org/en/docs/http/ngx_http_proxy_module.html) | `proxy_ignore_client_abort off` by default (closes the upstream connection on client abort) | The `proxy_read_timeout` default of 60 s was not read verbatim in this check; it is the value the repository already relies on (ADR-009) |
| Qwen, [Qwen3-4B-Thinking-2507 model card](https://huggingface.co/Qwen/Qwen3-4B-Thinking-2507) | "supports only thinking mode"; the template "automatically includes `<think>`"; Apache-2.0; suggested Temperature 0.6, TopP 0.95, TopK 20, MinP 0 | — |
| Ollama, [qwen3:4b](https://ollama.com/library/qwen3:4b) | Short digest `359d7dd4bcda`, 2.5 GB, Q4_K_M | The page does not name Thinking-2507; that identity comes from the spike's `/api/show` and model files |
| LAB-008 feasibility spike REPORT.md and raw records (2026-12-15, outside the repository; checked in this review: §A2–A7, §6.8, §8, `a1-show.json`, `a4-t05-repeat1-seed42.json` step 14) | Observed fields, effective defaults, latency, merged steps, thinking drift, cancellation | Not a benchmark and not EXP-008 data |

### Statements in the UI and where they come from

| Statement | Kind | Basis |
|---|---|---|
| The model predicts the next token from the earlier ones, one token at a time (autoregressive generation) | Established concept | How generative AI and LLMs work; Understanding tokens |
| Every token of the vocabulary gets a score (logit), turned into probabilities that add up to 100% | Established concept | llama.cpp `get_token_probabilities` (softmax over logits); not shown in the UI as numbers |
| A separate selection step chooses the token; greedy takes the most likely one | Established concept + lab test | Microsoft Learn's "most probable" wording; spike §A4 (temperature 0 always took rank 0) |
| Sampling draws a token with chances that depend on its probability; temperature changes how strongly likely tokens are favoured | Established concept, simplified | Prompt engineering (temperature and randomness); llama.cpp sampler chain (spike §A4) |
| Only the 20 most likely, then those that together reach 95%, are kept | Educational simplification of top-k and top-p | Fixed request options; Qwen model card values; the exact top-p computation is not described in the UI |
| The same seed usually repeats the draw, not guaranteed | Source + observation | Reproducible output ("best effort"); spike §A4–A5 |
| The probabilities are before temperature and the filters, so they are the same in both methods | Source code + observation | llama.cpp pre-sampling branch; spike §A4 (unchanged across temperatures) |
| A token can be a whole word with its space or part of a word | Observation + LAB-006 | Spike §A2 (" blue", " az", " mamm") |
| Greedy results can differ when candidates are almost tied | Observation | Spike §A5 (step 22, cache state) |
| The model writes out its thinking; continuations can turn into "Okay, the user is asking…" | Source + observation | Model card (thinking only); spike §A3, §A5 |
| Ollama does not report token IDs or logits | Source code + observation | Ollama `server/logprob.go`; spike §A1 |
| The first run can take minutes | Observation, not a benchmark | Spike §8 (217.6 s cold load) |
| Applications usually add an instruction format around the text | Project statement | Spike §A5 (the chat template adds tokens and `<think>`); formats are not taught here |

Established concepts: next-token prediction, logits and probabilities, greedy selection, sampling, temperature, autoregressive generation. Educational simplifications: raw continuation, short limits, five reported candidates with a remainder, a simplified description of the two filters. Project decisions: local Ollama, the retained artifact, the isolated slice, the limits, the gate, the 300-second budget and the digest notice. No experimental finding is claimed.

## Localization checklist

- [ ] Namespace `languageModelInference` with matching en-US/pt-BR keys; navigation and home card in `common.json`.
- [ ] Subtitle, About text and every string in the table below in both languages; error keys in camelCase.
- [ ] Locale-aware percentages and seconds; raw model text, bytes, digest and identifiers unchanged.
- [ ] Language detection, fallback, persistence, document `lang`, and switching without losing state or calling the API.

### Required UI copy (en-US / pt-BR)

| Key | en-US | pt-BR |
|---|---|---|
| `title` | Language Model Inference | Language Model Inference |
| `input.text` | Text to continue | Texto para continuar |
| `input.length` | {{count}} of {{max}} characters | {{count}} de {{max}} caracteres |
| `input.examples` | Examples | Exemplos |
| `input.selection` | Selection | Seleção |
| `input.greedy` | Greedy selection | Seleção gulosa |
| `input.sampling` | Sampling | Amostragem |
| `input.temperature` | Temperature | Temperatura |
| `input.seed` | Seed | Semente |
| `input.maxNewTokens` | New tokens (limit) | Novos tokens (limite) |
| `input.fixedOptions` | Fixed settings: 5 candidates shown, top-k 20, top-p 0.95, min-p 0, repetition penalty 1, context 4096 tokens, raw text without an instruction format. | Configurações fixas: 5 candidatos exibidos, top-k 20, top-p 0,95, min-p 0, penalidade de repetição 1, contexto de 4096 tokens, texto cru sem formato de instrução. |
| `input.run` | Run | Executar |
| `input.running` | Generating… The first run can take several minutes while the model loads. | Gerando… A primeira execução pode levar vários minutos enquanto o modelo é carregado. |
| `input.cancel` | Cancel | Cancelar |
| `input.fixedOptionsLabel` | Fixed settings | Configurações fixas |
| `results.title` | Generation step by step | Geração passo a passo |
| `results.announce` | Generation complete. | Geração concluída. |
| `results.currentStep` | current step | passo atual |
| `results.moreInfo` | More information: {{topic}} | Mais informações: {{topic}} |
| `results.notReported` | not reported | não informado |
| `results.stop.label` | Why it stopped | Por que parou |
| `results.settingsValue` | {{selection}} · temperature {{temperature}} · new tokens (limit) {{maxNewTokens}} | {{selection}} · temperatura {{temperature}} · novos tokens (limite) {{maxNewTokens}} |
| `results.settingsSeed` | seed {{seed}} | semente {{seed}} |
| `results.empty` | Run the model to see the generation step by step. | Execute o modelo para ver a geração passo a passo. |
| `results.stale` | The text or settings changed. This result is from the previous ones. | O texto ou as configurações mudaram. Este resultado é das anteriores. |
| `results.keptPrevious` | The last run did not finish. The previous result is still shown. | A última execução não terminou. O resultado anterior continua exibido. |
| `results.cancelled` | Run cancelled. | Execução cancelada. |
| `results.step` | Step {{current}} of {{total}} | Passo {{current}} de {{total}} |
| `results.previous` | Previous step | Passo anterior |
| `results.next` | Next step | Próximo passo |
| `results.yourText` | Your text | Seu texto |
| `results.generated` | Generated continuation | Continuação gerada |
| `results.candidates` | Most likely candidates at this step | Candidatos mais prováveis neste passo |
| `results.chosen` | Chosen | Escolhido |
| `results.chosenOutside` | Chosen, outside the 5 most likely | Escolhido, fora dos 5 mais prováveis |
| `results.otherTokens` | Other tokens | Outros tokens |
| `results.probabilityHelp` | How likely the model found this token as the next one, before temperature and the filters. It does not say whether the text is true. | O quanto o modelo considerou este token provável como o próximo, antes da temperatura e dos filtros. Não diz se o texto é verdadeiro. |
| `results.otherTokensHelp` | The part of the probability shared by all tokens not shown. | A parte da probabilidade dividida entre todos os tokens não exibidos. |
| `results.markers.space` | [space] | [espaço] |
| `results.markers.lineBreak` | [line break] | [quebra de linha] |
| `results.markers.empty` | [empty] | [vazio] |
| `results.noSteps` | No steps were reported for this run. | Nenhum passo foi informado nesta execução. |
| `results.warnings.incompleteStep` | Ollama reported this step incompletely (for example, part of a character). Its ranking and percentages are not shown. | O Ollama informou este passo de forma incompleta (por exemplo, parte de um caractere). A posição e os percentuais não são exibidos. |
| `results.warnings.ambiguousSelection` | The chosen token cannot be told apart from another candidate with the same text, so its position is not shown. | Não é possível distinguir o token escolhido de outro candidato com o mesmo texto, então a posição dele não é exibida. |
| `results.warnings.countMismatch` | Ollama counted {{counted}} new tokens but reported {{steps}} steps. Some steps may be merged or not shown. | O Ollama contou {{counted}} novos tokens, mas informou {{steps}} passos. Alguns passos podem estar juntos ou não aparecer. |
| `results.stop.length` | Reached the limit of new tokens. | Atingiu o limite de novos tokens. |
| `results.stop.stop` | The model stopped. | O modelo parou. |
| `results.stop.stopHelp` | Ollama reports this when the model produces its end-of-turn token. The end token itself is not shown. | O Ollama informa isso quando o modelo produz o token de fim de turno. O próprio token de fim não é exibido. |
| `results.stop.unknown` | Unknown stop reason reported: {{reason}}. | Motivo de parada desconhecido informado: {{reason}}. |
| `results.newTokens` | New tokens counted by Ollama | Novos tokens contados pelo Ollama |
| `results.promptTokens` | Tokens of your text read by Ollama | Tokens do seu texto lidos pelo Ollama |
| `results.countHelp` | Counted by Ollama. It can differ from the number of steps shown, for example when a step ends inside a character. | Contado pelo Ollama. Pode ser diferente do número de passos exibidos, por exemplo quando um passo termina no meio de um caractere. |
| `results.durationLabel` | Total time | Tempo total |
| `results.seconds` | {{seconds}} s | {{seconds}} s |
| `results.durationHelp` | Includes loading the model ({{load}} s) and reading your text, not only generating. | Inclui carregar o modelo ({{load}} s) e ler o seu texto, não só gerar. |
| `results.settings` | Settings used | Configurações usadas |
| `results.modelLabel` | Model | Modelo |
| `results.modelValue` | {{tag}} ({{digest}}) | {{tag}} ({{digest}}) |
| `results.unvalidatedModel` | The installed model is not the one this lab was evaluated with, so results may differ from the documentation. | O modelo instalado não é o mesmo com que este lab foi avaliado, então os resultados podem ser diferentes da documentação. |
| `errors.invalidRequest` | The request could not be read. Reload the page and try again. | Não foi possível ler a requisição. Recarregue a página e tente de novo. |
| `errors.textRequired` | Type a text to continue. | Digite um texto para continuar. |
| `errors.textTooLong` | The text can have at most {{max}} characters. | O texto pode ter no máximo {{max}} caracteres. |
| `errors.invalidText` | The text contains an invalid character. | O texto contém um caractere inválido. |
| `errors.selectionUnsupported` | Choose Greedy selection or Sampling. | Escolha Seleção gulosa ou Amostragem. |
| `errors.temperatureOutOfRange` | Temperature must be between {{min}} and {{max}}. | A temperatura deve estar entre {{min}} e {{max}}. |
| `errors.seedOutOfRange` | The seed must be a whole number between {{min}} and {{max}}. | A semente deve ser um número inteiro entre {{min}} e {{max}}. |
| `errors.maxNewTokensOutOfRange` | The limit of new tokens must be between {{min}} and {{max}}. | O limite de novos tokens deve estar entre {{min}} e {{max}}. |
| `errors.operationBusy` | Another run of this lab is in progress. Wait for it to finish. | Outra execução deste lab está em andamento. Aguarde até que termine. |
| `errors.serviceUnavailable` | Ollama is not running. Start it with: docker compose --profile ai up -d ollama | O Ollama não está em execução. Inicie-o com: docker compose --profile ai up -d ollama |
| `errors.modelNotAvailable` | The model is not installed. Download it with: docker compose exec ollama ollama pull qwen3:4b | O modelo não está instalado. Baixe-o com: docker compose exec ollama ollama pull qwen3:4b |
| `errors.timeout` | The model did not finish within {{seconds}} seconds. Try again (the model may now be loaded) or use fewer new tokens. | O modelo não terminou em {{seconds}} segundos. Tente de novo (o modelo pode já estar carregado) ou use menos tokens novos. |
| `errors.invalidResponse` | Ollama sent an unexpected answer. | O Ollama enviou uma resposta inesperada. |
| `errors.failed` | Ollama could not generate the continuation. | O Ollama não conseguiu gerar a continuação. |
| `errors.labFailed` | Something went wrong in the lab. Try again. | Algo deu errado no lab. Tente de novo. |
| `errors.networkError` | The API could not be reached. | Não foi possível acessar a API. |
| `errors.unknownError` | An unexpected error occurred. | Ocorreu um erro inesperado. |
| `underTheHood.intro` | The backend code that runs this experiment: | O código do backend que executa este experimento: |
| `underTheHood.files.endpoint` | Endpoint: validation, one run at a time, time limit and errors | Endpoint: validação, uma execução por vez, limite de tempo e erros |
| `underTheHood.files.client` | Ollama client: the exact generation request and the model check | Cliente do Ollama: a requisição exata de geração e a verificação do modelo |
| `underTheHood.files.mapper` | Trace mapping: probabilities, other tokens, chosen position and warnings | Mapeamento dos passos: probabilidades, outros tokens, posição escolhida e avisos |
