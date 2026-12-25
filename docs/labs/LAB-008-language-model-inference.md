# LAB-008 — Language Model Inference

## Status

Approved by the maintainer on 2026-12-16, after the critical review of `/plan-lab LAB-008` with the architecture and educational reviewers. Target release: v0.9.0, the last lab of Module 02 — Language Model Foundations. Related experiment: [EXP-008](../experiments/EXP-008-language-model-inference.md). Architecture: [ADR-012](../decisions/ADR-012.md).

The planning proposal of 2026-12-15 was written from the LAB-008 feasibility spike (2026-12-15, outside the repository). The review aligned the error codes, the time budget, cancellation and registration with the existing slices. It replaced the fail-fast model-digest check with a visible notice and rewrote the About text against CLAUDE.md. It also added the bilingual UI copy, recorded the model's effective defaults and checked the sources. With the approval, the maintainer also decided that LAB-008 uses the installed `qwen3:4b` artifact (Qwen3-4B-Thinking-2507), a bounded HTTP request with a 300-second budget (ADR-012 option 1) and an "unvalidated model" notice instead of an error when the digest differs. The About text and the UI copy were drafted in this review; **the maintainer reviews their wording during manual evaluation**. No result of this lab or of EXP-008 is recorded here.

Implemented on 2026-12-16 with `/implement-lab LAB-008` (see [Implementation notes](#implementation-notes-2026-12-16)); shown in the app and awaiting the maintainer's manual evaluation. Refined on 2026-12-16 and on 2026-12-21 (see [Refinement of 2026-12-21](#refinement-of-2026-12-21)); `/review-lab` on 2026-12-21, findings fixed the same day (see [Review fixes of 2026-12-21](#review-fixes-of-2026-12-21)). **Accepted by the maintainer on 2026-12-21** after the manual validation of those fixes; the maintainer decided that no further review is needed. [EXP-008](../experiments/EXP-008-language-model-inference.md) was executed on 2026-12-22 and approved by the maintainer. **Released in v0.9.0 (2026-12-22)** ([release notes](../releases/v0.9.0.md)).

## Prerequisites

LAB-006 Tokenization (text becomes an ordered sequence of tokens; a token can be a whole word with its leading space or part of a word) and LAB-007 Token Embeddings and Contextualization (the model turns tokens into numbers that depend on the tokens before them). These are conceptual prerequisites, not runtime dependencies. No knowledge of training, prompt writing, chat formats, retrieval, tool calling or reasoning models is required; the lab names these only to say that they are not covered here.

## Subtitle (beginner UI copy)

- en-US: How does a language model choose what to write next?
- pt-BR: Como um modelo de linguagem escolhe o que escrever a seguir?

## About this lab (beginner UI copy)

Continuous introductory text in three parts, with no visible headings and no card; the headings below are editorial only. Part 1 has three paragraphs (what LAB-006 and LAB-007 covered, what is new after the last layer, then the selection) with the illustrative inference-path figure after the second, and each alternative's bullet contains its figure (see [Figures](#figures-fixed-examples)). In pt-BR, the names of the methods and settings stay in English (Greedy selection, Sampling, temperature, seed, top-k, top-p, logit), as they are used day to day (maintainer's decision, 2026-12-16).

### en-US

LAB-007 stopped after the first layers of a language model, with numbers for each token that depend on the tokens before it. This lab explains the rest of the path, until the model writes the first token of an answer. Take an application that receives the question “What color is the sky?”. As in LAB-006, the question is split into tokens, each with its ID. As in LAB-007, the ID says which row of the embedding table to read, and the vectors pass through all the layers of the model, with attention bringing in information from the earlier tokens, until they become contextual vectors. This lab uses another model of the same Qwen3 family, larger than the one in LAB-007: it has 36 layers and 2,560 numbers per vector, and its IDs can differ from those of LAB-006.

What is new comes after the last layer. The model can calculate a prediction from the vector of every position, each one for the token that would come after that position; to continue the question, it uses the prediction from the vector of the last token, which has taken every token of the question into account. The vectors of the other tokens have already contributed, through attention. The model compares that vector with an output table, which has one row of learned numbers for each entry of its vocabulary (151,936 rows, some of which no token uses; in the model of this lab, it is the embedding table itself, used again), and each comparison gives a score, called a logit: the higher the score, the more the model expects that token to come next. A calculation called softmax turns the scores into probabilities, percentages that add up to 100%. The figure below follows the whole path with made-up numbers, because this lab cannot read the vectors or the logits of the model:

[Figure: inference path, illustrative example, see below.]

Up to this point the model has not written anything: a separate step, the selection, chooses one token, and that token is the first piece of the answer. The token is then added to the end of the text and the same path repeats, one token at a time, until the model produces a token that marks the end, as in the last part of the figure. Using an already trained model to produce an output in this way is called inference. This lab compares two ways to make the selection:

- **Greedy selection:** always takes the most likely next token at each step. It is called greedy because it takes the option that looks best right now, without looking ahead. It is predictable: the same text usually gives the same continuation. But it offers no variety, because it never tries the other candidates, and the most likely token at each step does not mean the text is correct or the best possible.
- **Sampling:** draws the next token at random, giving each candidate a chance that depends on its probability, so a less likely token can also be chosen. Before the draw, only the 20 most likely tokens are kept (top-k), and of those only the most likely ones that together reach 95% (top-p); these two filters are fixed in this lab. **Temperature** changes how strongly the draw favours the most likely candidates: lower values favour them more, higher values give less likely candidates more chances. The **seed** is the starting number of the random draw: the same seed with the same settings usually repeats the draw, but this is not guaranteed. Sampling gives variety, but it is less predictable and does not guarantee better text.

The application from LAB-006 and LAB-007 that receives an instruction such as “Summarize this manual in three sentences”, together with text extracted from PDF or Word files, follows the same path: the model predicts the first token of the answer, the selection step chooses one, the token is added to the end of the text, and the model predicts again from the longer text. This repeated process is called autoregressive generation, and it is how every answer is written, one token at a time. It stops when the model produces a token that marks the end, or when the application's limit on new tokens is reached. To keep each step visible, this lab simplifies: it continues your text directly, without the instruction format that applications usually add around it, with a short limit and one small model that runs on your computer through Ollama, the program that runs the model locally. How an application finds the right passages of the manual and gives them to the model, and how instructions are written, are not covered here.

No selection method is best for every case: greedy selection gives predictable continuations, and sampling gives variety at the cost of predictability. Try an example with Greedy selection, then with Sampling at a low and a high temperature, with the same seed and with a different one, and step through the generation to compare the chosen token with the most likely candidates. Each step shows up to five candidates with their probability in percent; “Other tokens” is the rest, shared by all the tokens not shown. A token can be a whole word with its leading space, shown as ·, as in LAB-006, or only part of a word. The probabilities are the model's before temperature and the two filters are applied, so they are the same in both methods; they say how likely the model finds a token, not whether a text is true. Each run also shows why it stopped (the token limit or a stop by the model) and how long it took in seconds; the first run can take minutes, because the model has to be loaded.

This lab also has limits. Typing the question of the figure here does not give “The sky is blue.”: the lab continues your text without the instruction format that applications add, and the model used here was trained to write out its thinking before answering, so after a few tokens the continuation may turn into text such as “Okay, the user is asking…”. Even greedy selection does not always give identical results: when two candidates are almost tied, small numerical differences between runs can change the choice. Ollama does not report the tokens' IDs or logits, so the lab shows only the token texts and probabilities it reports. With one small model, short continuations and a few runs, this lab cannot measure the quality of a text or predict what other models would do.

This lab closes Module 02, Language Model Foundations. In LAB-006, text became a sequence of token IDs; in LAB-007, each ID became numbers that change with the tokens before it; here, those numbers become scores, probabilities and one chosen token, again and again until the generation stops. This is how a language model writes: it continues a text from what it learned during training and from the text it receives. A fluent continuation can therefore still be wrong, and the model does not know the content of a manual it was not trained on. The next module, Retrieval-Augmented Generation (RAG), brings the two modules together: the search of Module 01 finds the relevant passages of the manual, they are given to the model together with the question, and the answer is generated from them.

### pt-BR

O LAB-007 parou nas primeiras camadas de um modelo de linguagem, com números para cada token que dependem dos tokens anteriores. Este lab explica o resto do caminho, até o modelo escrever o primeiro token de uma resposta. Pense em uma aplicação que recebe a pergunta “De que cor é o céu?”. Como no LAB-006, a pergunta é dividida em tokens, cada um com seu ID. Como no LAB-007, o ID diz qual linha da tabela de embeddings ler, e os vetores passam por todas as camadas do modelo, com a atenção trazendo informação dos tokens anteriores, até virarem vetores contextuais. Este lab usa outro modelo da mesma família Qwen3, maior que o do LAB-007: ele tem 36 camadas e 2.560 números por vetor, e seus IDs podem ser diferentes dos do LAB-006.

A novidade vem depois da última camada. O modelo pode calcular uma previsão a partir do vetor de cada posição, cada uma para o token que viria depois daquela posição; para continuar a pergunta, ele usa a previsão do vetor do último token, que levou em conta todos os tokens da pergunta. Os vetores dos outros tokens já contribuíram, por meio da atenção. O modelo compara esse vetor com uma tabela de saída, que tem uma linha de números aprendidos para cada entrada do seu vocabulário (151.936 linhas, algumas sem uso por nenhum token; no modelo deste lab, é a própria tabela de embeddings, usada de novo), e cada comparação dá uma pontuação, chamada logit: quanto maior a pontuação, mais o modelo espera que aquele token venha a seguir. Um cálculo chamado softmax transforma as pontuações em probabilidades, percentuais que somam 100%. A figura abaixo acompanha todo o caminho com números inventados, porque este lab não consegue ler os vetores nem os logits do modelo:

[Figure: inference path, illustrative example, see below.]

Até aqui o modelo ainda não escreveu nada: uma etapa separada, a seleção, escolhe um token, e esse token é o primeiro pedaço da resposta. Em seguida, o token é acrescentado ao fim do texto e o mesmo caminho se repete, um token de cada vez, até o modelo produzir um token que marca o fim, como na última parte da figura. Usar um modelo já treinado dessa forma para produzir uma saída se chama inferência. Este lab compara duas formas de fazer a seleção:

- **Greedy selection:** sempre pega o próximo token mais provável a cada passo. O nome greedy (“guloso”) vem de pegar a opção que parece melhor agora, sem olhar adiante. É previsível: o mesmo texto costuma gerar a mesma continuação. Mas não oferece variedade, porque nunca experimenta os outros candidatos, e o token mais provável a cada passo não significa que o texto esteja correto nem que seja o melhor possível.
- **Sampling:** sorteia o próximo token, dando a cada candidato uma chance que depende da sua probabilidade, então um token menos provável também pode ser escolhido. Antes do sorteio, só ficam os 20 tokens mais prováveis (top-k) e, entre eles, só os mais prováveis que juntos chegam a 95% (top-p); esses dois filtros são fixos neste lab. A **temperature** muda o quanto o sorteio favorece os candidatos mais prováveis: valores menores os favorecem mais, e valores maiores dão mais chances aos menos prováveis. A **seed** é o número inicial do sorteio: a mesma seed com as mesmas configurações costuma repetir o sorteio, mas isso não é garantido. O sampling traz variedade, mas é menos previsível e não garante um texto melhor.

A aplicação do LAB-006 e do LAB-007 que recebe uma instrução como “Resuma este manual em três frases”, junto com o texto extraído de arquivos PDF ou Word, segue o mesmo caminho: o modelo prevê o primeiro token da resposta, a etapa de seleção escolhe um, o token é acrescentado ao fim do texto, e o modelo prevê de novo a partir do texto mais longo. Esse processo repetido se chama geração autorregressiva, e é assim que toda resposta é escrita, um token de cada vez. Ele para quando o modelo produz um token que marca o fim, ou quando o limite de novos tokens da aplicação é atingido. Para deixar cada passo visível, este lab simplifica: ele continua o seu texto diretamente, sem o formato de instrução que as aplicações costumam colocar em volta dele, com um limite curto e um modelo pequeno que roda no seu computador por meio do Ollama, o programa que executa o modelo localmente. Como uma aplicação encontra os trechos certos do manual e os entrega ao modelo, e como as instruções são escritas, não são tratados aqui.

Nenhum método de seleção é o melhor para todos os casos: a greedy selection gera continuações previsíveis, e o sampling traz variedade em troca de previsibilidade. Experimente um exemplo com Greedy selection, depois com Sampling em temperature baixa e alta, com a mesma seed e com outra, e percorra a geração passo a passo para comparar o token escolhido com os candidatos mais prováveis. Cada passo mostra até cinco candidatos com sua probabilidade em percentual; “Outros tokens” é o restante, dividido entre todos os tokens não exibidos. Um token pode ser uma palavra inteira com o espaço antes dela, mostrado como ·, como no LAB-006, ou só parte de uma palavra. As probabilidades são as do modelo antes da aplicação da temperature e dos dois filtros, por isso são as mesmas nos dois métodos; elas dizem o quanto o modelo considera um token provável, não se um texto é verdadeiro. Cada execução também mostra por que parou (o limite de tokens ou uma parada do modelo) e quanto tempo levou, em segundos; a primeira execução pode levar minutos, porque o modelo precisa ser carregado.

Este lab também tem limites. Digitar aqui a pergunta da figura não dá “O céu é azul.”: o lab continua o seu texto sem o formato de instrução que as aplicações acrescentam, e o modelo usado aqui foi treinado para escrever seu raciocínio antes de responder, então, depois de alguns tokens, a continuação pode virar um texto como “Okay, the user is asking…”. Mesmo a greedy selection nem sempre produz resultados idênticos: quando dois candidatos estão quase empatados, pequenas diferenças numéricas entre execuções podem mudar a escolha. O Ollama não informa os IDs dos tokens nem os logits, então o lab mostra apenas os textos dos tokens e as probabilidades que ele informa. Com um modelo pequeno, continuações curtas e poucas execuções, este lab não consegue medir a qualidade de um texto nem prever o que outros modelos fariam.

Este lab encerra o Módulo 02, Fundamentos dos Modelos de Linguagem. No LAB-006, o texto virou uma sequência de IDs de tokens; no LAB-007, cada ID virou números que mudam com os tokens anteriores; aqui, esses números viram pontuações, probabilidades e um token escolhido, de novo e de novo, até a geração parar. É assim que um modelo de linguagem escreve: ele continua um texto a partir do que aprendeu no treinamento e do texto que recebe. Por isso, uma continuação fluente ainda pode estar errada, e o modelo não conhece o conteúdo de um manual com que não foi treinado. O próximo módulo, Retrieval-Augmented Generation (RAG), junta os dois módulos: a busca do Módulo 01 encontra os trechos relevantes do manual, eles são entregues ao modelo junto com a pergunta, e a resposta é gerada a partir deles.

### Figures (fixed examples)

Three figures. The first, the inference path, is in part 1 before the alternatives; the other two are inside each alternative's bullet. All are always visible, use real translated text at the body size, and have no focusable elements. The greedy and sampling figures carry the label “Fixed example from one run of this lab, not a result of your input”; their values come from `src/frontend/src/features/language-model-inference/aboutExamples.json`: the first two steps of real greedy runs of this lab through nginx on 2026-12-16 (qwen3:4b, digest `359d7dd4bcda…`, Ollama 0.40.19), `The sky is` (en-US, from a 4-token run) and `O céu é` (pt-BR, a 2-token run, which shows the subword pieces " az" + "ul"). The model text in the figures is raw data and is not translated. `LanguageModelInferenceAboutExamplesTests` maps the recorded log probabilities with the lab's own `InferenceStep.From` and checks every probability, "Other tokens" value and the greedy choice; the page only formats them.

1. **Greedy selection (two steps).** For each step: the text so far, the five candidates as bars with their percentages and “Other tokens”, and the chosen (most likely) candidate marked with text, then added to the text.
2. **Sampling (one draw).** The first step's candidates as one strip, each segment as wide as the candidate's probability, plus a segment for “Other tokens”, with a numbered legend. A marker shows where an **illustrative** draw lands (the second candidate); the figure labels this draw as illustrative, because it is not a sampled result. Temperature and the filters are explained in the text only; the caption says that the probabilities come from a greedy run, are the same before the draw, and that the figure does not simulate temperature or the filters (review fix of 2026-12-21).

**Inference path (illustrative, refinement of 2026-12-21).** It shows how a question becomes an answer: en-US “What color is the sky?” → “The sky is blue.”, pt-BR “De que cor é o céu?” → “O céu é azul.”. Its label is “Fixed example with made-up numbers, not a result of your input or of a run of this lab”, followed by a sentence saying that only the tokens and IDs are real and that a real vector has 2,560 numbers, of which 3 made-up ones are shown. Five numbered stages from top to bottom, separated by decorative arrows:

1. The question as tokens, each with its ID (LAB-006).
2. A table with, for every token, the made-up first numbers of its embedding-table row, an arrow for the 36 layers with attention (with the same text for screen readers), and the made-up first numbers of its contextual vector after the last layer. The last token's row is highlighted and marked “used for the prediction”, and a sentence says that only that vector predicts the next token.
3. The comparison with the output table: four candidates for the first token of the answer with a made-up logit and a probability, plus “All the other tokens”.
4. The selection: the most likely candidate becomes the first token of the answer.
5. The answer growing one token per step (the question in its own dashed box, the answer so far, the new token with a border, and the made-up probability of the chosen token, each part named for screen readers), ending with “[end token]”, and the full answer. A line under the label recalls that `·` marks a space before a token.

The caption says what is simplified: the instruction format an application adds, the steps between the last layer and the comparison, and the thinking this lab's model writes before an answer. The data are in `aboutExamples.json` (`path`). **Only the tokens and IDs are real**: `LanguageModelInferenceAboutExamplesTests` encodes the question, the answer and every candidate with the Qwen3 tokenizer committed for LAB-007: it checks the question's tokens and IDs (the only IDs shown), the answer's tokens, and that every candidate is a single token. That tokenizer splits ordinary text like the qwen3:4b model: on 2026-12-21, `vocab.json` and the merges of Qwen3-4B-Thinking-2507's tokenizer on Hugging Face were identical to the committed ones, and the only difference was four added special tokens (IDs 151665–151668: `<tool_response>`, `</tool_response>`, `<think>`, `</think>`), which ordinary text never produces. Everything else is made up, and the test checks only its consistency: every vector shows exactly 3 values, as the figure says, the same ID shows the same table row, each probability is exp(logit − `logSumExp`) (softmax, with `logSumExp` a made-up stand-in for the whole vocabulary), “All the other tokens” is the rest, the candidates are single tokens in decreasing order, the first answer step is the most likely candidate with its probability, and the answer's steps, then the end token, are the answer's tokens. The page only formats the values. The maintainer chose a fully illustrative example over a recorded run (2026-12-21), because a real run of this thinking-only model on a question first writes its reasoning.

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
- A failed or cancelled run keeps the previous completed result on screen with a note. When the text or settings change after a run, an out-of-date note appears right below the input text box, and the result keeps displaying the input and settings it was produced with (refinement of 2026-12-16).
- Step navigation (Previous, Next and a step indicator "Step n of N") works on the completed result only and never calls the API. Changing the language never calls the API and keeps the input, settings and result.

### Main visualization

1. **Text and continuation:** the first element of the results column, with a label like the input's, so the box lines up with the input text box. The original text as plain text (not token chips), followed by the generated pieces as separate, adjacent spans, each with a solid border; the current step's piece has a thicker, coloured border, a background and an accessible label, not only a colour (refinement of 2026-12-16). Spaces, punctuation, line breaks and subwords are preserved; a space inside a piece or a candidate is displayed as `·`, LAB-006's convention (review fix of 2026-12-21), without changing the raw text; an empty or invisible piece gets a visible localized marker (for example "[space]", "[line break]", "[empty]") without changing the raw text.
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

Registered in `Program.cs` like the other labs (one project per layer since 2026-12-25, [ADR-022](../decisions/ADR-022.md); paths under `src/backend/`):

- `AiEngineeringLab.Api/Features/LanguageModelInference/LanguageModelInferenceEndpoints.cs`: maps the route, reads the request with `LabRequestReader`, applies the gate and the single time budget, maps errors.
- `AiEngineeringLab.Application/UseCases/LanguageModelInference/LanguageModelInferenceValidator.cs`: the validation rules above.
- `AiEngineeringLab.Application/UseCases/LanguageModelInference/LanguageModelInferenceUseCase.cs` (moved out of the endpoint on 2026-12-23): one run, from the validated input to the trace or an error code.
- `AiEngineeringLab.Domain/LanguageModelInference/InferenceSettings.cs`: the decoding settings of a run (`For`).
- `AiEngineeringLab.Infrastructure/Ollama/LanguageModelInferenceOllamaClient.cs` (since 2026-12-22, ADR-015): typed `HttpClient` (`Timeout = Timeout.InfiniteTimeSpan`; the endpoint's token applies the limit); `GET /api/tags` for the digest, then `POST /api/generate`. Since 2026-12-24 ([ADR-021](../decisions/ADR-021.md)), the use case uses it through `AiEngineeringLab.Application/UseCases/LanguageModelInference/ILanguageModelInferenceOllamaClient.cs`.
- `AiEngineeringLab.Domain/LanguageModelInference/InferenceModel.cs` (since 2026-12-23): the model that answered and whether it is the evaluated one.
- `AiEngineeringLab.Domain/LanguageModelInference/InferenceStep.cs`: one step, with its probabilities, remainder, selected rank and warnings (`From`, `FindSelectedRank`).
- `AiEngineeringLab.Domain/LanguageModelInference/InferenceTrace.cs`: the whole generation, with its stop reason and the warning about the token count.
- `AiEngineeringLab.Api/Features/LanguageModelInference/LanguageModelInferenceContracts.cs`, `AiEngineeringLab.Application/UseCases/LanguageModelInference/LanguageModelInferenceSettings.cs`, `AiEngineeringLab.Infrastructure/Configuration/LanguageModelInferenceOptions.cs`, `AiEngineeringLab.Application/UseCases/LanguageModelInference/LanguageModelInferenceGate.cs` (its own gate, no lock shared between labs).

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
| 502 | `INVALID_INFERENCE_RESPONSE` | Ollama answered with an unexpected body, or with a log probability that gives no finite probability (released in v0.10.5, 2026-12-23) |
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

Provisioning: `docker compose --profile ai up -d ollama`, then `docker compose exec ollama ollama pull qwen3:4b`. *(2026-12-22, [ADR-013](../decisions/ADR-013.md): the `ai` profile was removed; `docker compose up -d --build` starts `ollama`, and `ollama-init` downloads `qwen3:4b` when it is missing. A native Ollama still needs `ollama pull qwen3:4b`.)* Evaluated artifact: Qwen3-4B-Thinking-2507, Q4_K_M, 2.5 GB download, about 3.2 GB loaded, Apache-2.0, on Ollama 0.40.19. Tags can move; the digest check above makes a change visible.

## Acceptance criteria

1. Ollama stays optional: with Ollama or the model missing, LAB-008 shows a localized, actionable error and the other labs work. No new service, package or AI framework.
2. A run shows the real trace of one request: pieces, candidates and probabilities as reported, the correct "Other tokens" value and the selected token inside or outside the list; no invented IDs, logits or post-sampling probabilities.
3. Both selection modes and all input bounds work with the error codes above; the exact text is kept; effective settings and model identity are shown; a different digest shows the unvalidated-model notice without blocking.
4. Step navigation, keyboard access, the out-of-date note, Cancel, the busy state, the timeout and retrying work; navigation and language switching never call the API.
5. Replacement characters, empty pieces, ambiguous matches, count mismatches and empty traces show the notices above; the stop reason is shown as reported and not over-interpreted.
6. Subtitle, About text (three parts, no heading, no card, the illustrative inference-path figure in part 1 and one fixed-example figure inside each alternative's bullet, with values checked by a backend test) and two cards follow CLAUDE.md in both languages; numbers and durations use the selected locale without changing raw text.
7. Earlier labs keep working; model tests are opt-in; CI uses fake HTTP fixtures only. README documents provisioning, resources, latency and the evaluated artifact.
8. The maintainer evaluates functionality, content and usability manually; `/review-lab` and `/run-experiment` follow.

## Tests

- **xUnit (CI, no model):** options validated at start-up (relative address, empty model, zero timeout) and a missing evaluated digest reported as not validated; validation bounds and codes, `INVALID_REQUEST` and 413; Unicode and whitespace preservation; the exact upstream JSON (fixed options, greedy sends temperature 0 and seed 42, no `think`, no `stop`); options validation; digest equal, different and missing (`validated`); probability, remainder, selected outside the list, clamping and `invalidProbability`; duplicate candidates → `ambiguousSelection`; replacement characters and empty pieces; `countMismatch`; empty trace; unknown stop reason; nanoseconds to seconds; service unavailable, missing model, 4xx/5xx, malformed body; one budget across both upstream calls; timeout versus client abort; gate busy and released after failure. Fixtures are synthetic and labelled as such, shaped like the documented response; they are not observations. The About-figure test also reads the Qwen3 tokenizer of the LAB-007 fixtures (`Fixtures/TokenEmbeddings/qwen3-tokenizer`, listed in that folder's README), in tests only; the production slices stay separate.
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

Links to backend code only, following the existing source-link convention: the endpoint (validation, gate, time budget, error mapping), the runner (one run), the decoding settings, the Ollama client (the exact generate request and the digest lookup) and the trace mapper (probabilities, "Other tokens", selected rank, warnings). Verify the final paths and function names after implementation.

## Implementation notes (2026-12-16)

- **Files.** Backend slice `Features/LanguageModelInference/` of that time (endpoint, validator, Ollama client, trace mapper, contracts, options, gate), registered in `Program.cs`, with the `LanguageModelInference` section in `appsettings.json`. Frontend feature `src/frontend/src/features/language-model-inference/`, namespace `languageModelInference`, navigation and home card in `common.json` (title kept in English in both languages), entry in `labs.ts` and route in `App.tsx`. `compose.yaml` (variable and profile comment), `src/frontend/nginx.conf` (route location), README, `docs/architecture.md` and the roadmap status.
- **UI copy.** The table above now lists the keys as implemented. Besides the specified keys, the page needed `results.title`, `results.announce` (screen-reader announcement), `results.currentStep`, `results.moreInfo` (accessible name of the info buttons), `results.notReported`, `results.stop.label`, `results.settingsValue`, `results.settingsSeed` and `input.fixedOptionsLabel`. `results.duration` and `results.model` were each split into a label and a value (`durationLabel`/`seconds`, `modelLabel`/`modelValue`) for the summary list. `results.warnings.incompleteStep` is the notice for `replacementCharacter`, `emptyPiece` and `invalidProbability`; `ambiguousSelection` has its own. The navigation and home-card texts were written during implementation.
- **Controls.** Examples are buttons; selection is a radio group; temperature (0.1–1.0) and the new-token limit (1–16) are selects, so they only offer valid values; the seed is a text field checked by the page with the API's rule and code. The fixed options are in a tooltip next to the selection control and next to the settings of a result. The seed is shown as typed (no digit grouping).
- **Upstream request.** Built in `LanguageModelInferenceOllamaClient.BuildRequest` from the settings of `InferenceSettings.For` (moved out of the client on 2026-12-22, [ADR-015](../decisions/ADR-015.md)); greedy selection always sends temperature 0 and seed 42. JSON names are Ollama's (`top_logprobs`, `num_predict`…).
- **Verified (2026-12-16, Windows 11, Docker 29.9.3, Compose with the `ai` profile, Ollama 0.40.19, `qwen3:4b` digest `359d7dd4bcda…`):**
  - `dotnet test src/backend/AiEngineeringLab.slnx`: 620 passed, 0 failed, 19 skipped (opt-in Ollama, PostgreSQL and model tests). The LAB-008 tests alone: 64 passed, 2 skipped (opt-in).
  - `npm test`: 21 files, 681 tests passed; `npm run lint` and `npm run typecheck`: no findings.
  - `docker compose --profile ai up -d --build`, then through nginx (`http://127.0.0.1:8080`): a cold greedy run (`The sky is`, 4 tokens) answered 200 after 100.8 s (91.4 s model load), above nginx's default 60 s; its first-step candidates were " a" 21.41%, " blue" 17.10%, " the" 16.04%, the same values as the spike. A warm sampling run (`O céu é`, temperature 1.0, seed 1, 8 tokens) answered 200 in 4.5 s, with a chosen token outside the five candidates and subword pieces. Two concurrent runs: one 200, one 409 `OPERATION_BUSY`. A request aborted after 1 s: the API logged the client cancellation, Ollama logged "stop: cancel task", and the next run answered 200 in 1.5 s. With Ollama stopped: 503 `INFERENCE_SERVICE_UNAVAILABLE` while `/api/health` stayed ok. LAB-003 answered 200 during these checks. The API logs contained none of the texts sent.
- **Not verified:** the opt-in smoke tests (`Category=Ollama`), because Compose publishes no Ollama port and no native Ollama was installed; a run that exceeds the 300 s budget with the real model; the missing-model case with the real Ollama (the installed model was not removed); Firefox's own response timeout; the Vite dev server path (`npm run dev`); the page in a real browser (layout, tooltips, keyboard). The manual evaluation covers the last ones.

## Refinement of 2026-12-16

Maintainer's feedback after the manual evaluation, approved on 2026-12-16:
- **Transition from LAB-007:** Part 1 now starts where LAB-007 stops (the numbers after the first layers) and goes on to the last layer, the scores, the probabilities, the selection and the word *inference*.
- **English terms in pt-BR:** Greedy selection, Sampling, temperature, seed, top-k, top-p and logit stay in English in the pt-BR text and labels (also in the pt-BR error messages and result settings). Top-k and top-p are now named in both languages.
- **Figures:** one fixed-example figure inside each alternative's bullet ([Figures](#figures-fixed-examples)), from real greedy runs of this lab recorded on 2026-12-16 (a new pt-BR run, `O céu é`, 2 tokens, was made for it), checked by `LanguageModelInferenceAboutExamplesTests`. The sampling figure's draw is labelled illustrative; temperature is not simulated.
- **Result text:** every generated piece has a solid border, not only the current one.
- **Layout:** the text-and-continuation box is the first element of the results column, under a label like the input's, so it lines up with the input text box; the out-of-date note is right below the input text box. `results.title` now names that box.
- **End of Module 02:** Part 3 gains a second paragraph that sums up LAB-006 to LAB-008, says why a fluent continuation can still be wrong and introduces Module 03, Retrieval-Augmented Generation, with no mention of a provisional sequence. The roadmap's Module 03 row was updated, and LAB-005's text no longer says that Module 02's sequence is provisional (see the LAB-005 specification).

## Refinement of 2026-12-21

Maintainer's feedback: the transition from LAB-007 was still too abrupt; show, with an example and a diagram (made-up numbers allowed), how the token vectors move through the model until the answer starts, and make clear how the input question becomes the generated answer. Approved on 2026-12-21; the maintainer chose a question-and-answer example with fully illustrative numbers.
- **Part 1** now has two paragraphs around a new figure. The first follows LAB-007's numbers to the end: tokens and IDs, embedding-table rows, the 36 layers with attention, only the last token's vector used for the prediction, the output table (in this model, the embedding table used again), logits and softmax. The second paragraph covers the selection, the repetition until the end token and the word *inference*. New terms, each explained in one sentence: output table, softmax.
- **Inference-path figure:** see [Figures](#figures-fixed-examples). Real tokens and IDs; made-up vectors, logits and probabilities, labelled as such.
- **Part 2** starts by saying that the manual application follows the same path, instead of repeating the transition.
- No change to the API, the backend slice, the Experiment card or the other two figures.

## Review fixes of 2026-12-21

`/review-lab` (educational and architecture reviewers, source check) on 2026-12-21; the maintainer approved fixing every finding the same day.
- **About text.** Part 1 now has three paragraphs: what LAB-006 and LAB-007 covered (with LAB-007's wording: "the ID says which row to read", contextual vectors), what is new after the last layer (a prediction for every position, the last one used; the output table with 151,936 rows, some unused; logit; softmax), then the selection and inference. It names the model change (same Qwen3 family, larger: 36 layers, 2,560 numbers; IDs can differ from LAB-006). The conclusion has three paragraphs: what to try and how to read the values, the limits (including that typing the figure's question does not give its answer), and the end of Module 02. Greedy selection "offers no variety" instead of "never varies".
- **Figures.** The sampling caption says the probabilities come from a greedy run and that temperature and the filters are not simulated. Spaces inside tokens are shown as `·` in all figures and in the Experiment card (display only), with a note in the inference-path figure and in the conclusion. The inference-path figure names each part of an answer step for screen readers, gives the arrow column a text, and puts the question in its own dashed box.
- **Experiment card.** The step buttons use `aria-disabled`, so the keyboard focus stays on them at the first and last step; Cancel moves the focus to Run; the current step survives a failed or cancelled run. The out-of-date note, the fixed-settings tooltip (min-p, repetition penalty, context) and the two Ollama messages (the configured model name, the native installation) were reworded.
- **Backend.** A missing evaluated digest makes the model "not validated" instead of failing the run. New tests: options validation, missing digest; the busy test's wait is bounded; the figure test requires exactly 3 values per vector.
- **Documentation.** README: the evaluated Ollama version for LAB-008. ADR-012 status. The LAB-007 fixtures README lists the LAB-008 figure test. Sources: inference definition, Ollama Modelfile parameters, nginx defaults read verbatim.

### Verification (2026-12-21, Windows 11)

- Verified after the refinement and these fixes: `dotnet test src/backend/AiEngineeringLab.slnx`: 629 passed, 0 failed, 19 skipped (opt-in Ollama, PostgreSQL and model tests); `npm test`: 21 files, 689 tests passed; `npm run lint` and `npm run typecheck`: no findings. Before these fixes, after the refinement alone: 624 passed / 19 skipped and 687 tests passed. The tokenizer comparison with Qwen3-4B-Thinking-2507 was done on 2026-12-21 with files downloaded outside the repository.
- Not verified: the page in a real browser (layout of the inference-path figure, `·` markers, focus after Cancel and at the last step, screen-reader output), the opt-in model tests, and a run with the real model after these changes. The manual evaluation covers the browser checks.

## Sources

Checked on 2026-12-16 during this review unless stated otherwise. Microsoft Learn first.

| Source | Supports | Does not support |
|---|---|---|
| Microsoft Learn, [How generative AI and LLMs work](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/how-genai-and-llms-work) (updated 2026-03-13) | "predict the next token in the sequence based on the preceding tokens"; "The output is built one token at a time" | Its "selects the most probable token" describes greedy selection only; no sampling, logits or temperature |
| Microsoft Learn, [Understanding tokens](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/understanding-tokens) (updated 2026-03-26) | "Output generation is an iterative operation"; one token at a time | Same greedy simplification |
| Microsoft Learn, [Prompt engineering techniques](https://learn.microsoft.com/en-us/azure/ai-foundry/openai/concepts/prompt-engineering) (updated 2026-06-05) | Higher temperature makes output "more random", lower "more focused"; top_p also controls randomness "in a different way" | The mechanism of top-p; written for Azure OpenAI |
| Microsoft Learn, [Reproducible output](https://learn.microsoft.com/en-us/azure/ai-foundry/openai/how-to/reproducible-output) (updated 2026-06-05; Foundry classic, preview) | A seed is "best effort"; "Determinism isn't guaranteed" — for Azure OpenAI | Ollama's behaviour, which comes from the spike observations |
| Microsoft Learn, [Endpoints for inference in production](https://learn.microsoft.com/en-us/azure/machine-learning/concept-endpoints) (updated 2026-10-19; checked 2026-12-21) | "Inference is the process of applying new input data to a machine learning model or pipeline to generate outputs" | Azure Machine Learning context; used only for the definition |
| Ollama, [Modelfile parameters](https://docs.ollama.com/modelfile) (checked 2026-12-21) | `num_ctx`: "Sets the size of the context window used to generate the next token"; `repeat_penalty`: "Sets how strongly to penalize repetitions" (default 1.0, "disabled"); `min_p`: tokens below p × the probability of the most likely token are filtered out (worked example) | It does not say in words that `min_p` 0 removes nothing; the tooltip derives it from the documented rule (0 × anything = 0) |
| Microsoft Learn, ASP.NET Core best practices (cited by ADR-009) | "Do not wait for long-running tasks to complete as part of ordinary HTTP request processing" | — (ADR-012 explains the bounded exception) |
| Microsoft Learn, [Retrieval-augmented generation (RAG) for .NET](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/rag) (updated 2026-09-15; checked 2026-12-16) | "This context and the user's question then go to the LLM in a prompt, and the LLM provides a response based on your data"; LLMs "still require additional training to understand your specific data"; RAG makes data available "without training them on it first" | — |
| Microsoft Learn, [RAG and generative AI (Azure AI Search)](https://learn.microsoft.com/en-us/azure/search/retrieval-augmented-generation-overview) (updated 2026-12-11; checked 2026-12-16) | The LLM "formulates an answer using the flattened result set from the query"; retrieval can be "vector search, keyword search, or hybrid search" | Product-specific (Azure AI Search); used only together with the .NET page |
| Ollama, [Generate API](https://docs.ollama.com/api/generate) | `raw`, `logprobs`, `top_logprobs`, `think`, `options` (seed, temperature, top_k, top_p, min_p, num_ctx, num_predict); response fields and the logprob entry shape; durations in nanoseconds | `top_logprobs` maximum, `repeat_penalty`, and whether probabilities are before or after sampling (not documented) |
| Ollama, [Usage](https://docs.ollama.com/api/usage) | "All timing values are measured in nanoseconds"; meaning of the counts | — |
| Ollama, [Thinking](https://docs.ollama.com/capabilities/thinking) | "Models that cannot disable thinking use their lowest supported level instead" | — |
| Ollama [v0.40.19 source](https://github.com/ollama/ollama/tree/v0.40.19): `llm/llama_server.go` (`NProbs = max(TopLogprobs, 1)`), `server/logprob.go` (bytes rebuilt from the string), `envconfig/config.go` (`OLLAMA_LOAD_TIMEOUT` default 5 minutes, stall detection) | Request mapping, lost token IDs and bytes, load timeout | — |
| llama.cpp b12734 `tools/server/server-context.cpp` (`populate_token_probs`, pre-sampling branch, from the spike's saved copy) and `server-common.cpp` (`get_token_probabilities`: logits sorted, then softmax) | Probabilities computed from the raw logits before the sampler; the selected token's probability is reported even outside the top N | Behaviour of other versions or of backend (GPU) sampling |
| Hugging Face, [Qwen3-4B-Thinking-2507 `config.json`](https://huggingface.co/Qwen/Qwen3-4B-Thinking-2507/raw/main/config.json) (checked 2026-12-21) | `"hidden_size": 2560`, `"num_hidden_layers": 36`, `"vocab_size": 151936`, `"tie_word_embeddings": true` (the output table is the embedding table) | The Q4_K_M artifact's values; quantization does not change these sizes |
| Hugging Face, Qwen3-4B-Thinking-2507 `tokenizer.json`, `vocab.json`, `merges.txt` (downloaded and compared 2026-12-21, outside the repository) | Same vocabulary and merges as the LAB-007 test tokenizer; four extra special tokens only | — |
| Vaswani et al., [Attention Is All You Need](https://arxiv.org/abs/1706.03762) (2017), §3.4 (HTML v7, checked 2026-12-21) | "the usual learned linear transformation and softmax function to convert the decoder output to predicted next-token probabilities"; the same weight matrix can be shared between the embedding layers and that transformation | Qwen3's exact layers (the paper describes the original Transformer) |
| Hugging Face Transformers, [Generation strategies](https://huggingface.co/docs/transformers/main/en/generation_strategies) (checked 2026-12-21) | Code of a greedy decoding loop: `logits = model(input_ids).logits` (a prediction for every position) and `next_token_logits = logits[:, -1, :]` (the last position's is used to continue) and `torch.cat((input_ids, next_tokens[:, None]), dim=-1)` (the token is appended) | A code sample, not prose |
| Microsoft Learn, [Understanding tokens](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/understanding-tokens) (rechecked 2026-12-21) | "The model appends the predicted token to the sequence so far and uses that as the input for the next iteration" | — |
| nginx, [ngx_http_proxy_module](https://nginx.org/en/docs/http/ngx_http_proxy_module.html) (rechecked 2026-12-21) | "Default: proxy_ignore_client_abort off;" (closes the upstream connection on client abort); "Default: proxy_read_timeout 60s;" | — |
| Qwen, [Qwen3-4B-Thinking-2507 model card](https://huggingface.co/Qwen/Qwen3-4B-Thinking-2507) | "supports only thinking mode"; the template "automatically includes `<think>`"; Apache-2.0; suggested Temperature 0.6, TopP 0.95, TopK 20, MinP 0 | — |
| Ollama, [qwen3:4b](https://ollama.com/library/qwen3:4b) | Short digest `359d7dd4bcda`, 2.5 GB, Q4_K_M | The page does not name Thinking-2507; that identity comes from the spike's `/api/show` and model files |
| LAB-008 feasibility spike REPORT.md and raw records (2026-12-15, outside the repository; checked in this review: §A2–A7, §6.8, §8, `a1-show.json`, `a4-t05-repeat1-seed42.json` step 14) | Observed fields, effective defaults, latency, merged steps, thinking drift, cancellation | Not a benchmark and not EXP-008 data |

### Statements in the UI and where they come from

| Statement | Kind | Basis |
|---|---|---|
| After its last layer, the model uses the numbers of LAB-007 to give a score to every token of its vocabulary (refinement) | Established concept, simplified | Understanding tokens ("evaluates all potential tokens from these vectors"); LAB-007 (the prediction comes after the last layer) |
| The model writes from what it learned in training and from the text it receives; it does not know a manual it was not trained on (refinement) | Source | RAG for .NET (LLMs "still require additional training to understand your specific data") |
| RAG: the search of Module 01 finds the relevant passages, which go to the model with the question, and the answer is generated from them (refinement) | Source + project roadmap | RAG for .NET; RAG and generative AI (keyword, vector or hybrid search); roadmap, Module 03 |
| Figure values (probabilities, "Other tokens", greedy choice) (refinement) | Real runs of this lab + lab test | aboutExamples.json; LanguageModelInferenceAboutExamplesTests |
| The sampling figure's draw | Illustrative, labelled as such | Not a sampled result |
| The model can calculate a prediction from every position's vector, each for the token after that position; to continue, it uses the last token's, which took every token into account; the others contributed through attention (review fix of 2026-12-21) | Established concept, simplified | Transformers generation loop (logits for every position, `logits[:, -1, :]`); LAB-007 (each token uses only itself and earlier tokens) |
| Using an already trained model to produce an output is called inference | Source | Microsoft Learn, Endpoints for inference in production |
| Tooltip: min-p 0 removes no token, repetition penalty 1 penalizes nothing, the context is the window used to predict each token (review fix of 2026-12-21) | Source, simplified | Ollama Modelfile parameters |
| The output table has 151,936 rows, some of which no token uses (review fix of 2026-12-21) | Source + LAB-007 | `config.json` (`vocab_size`); LAB-007 (rows 151669–151935 are padding) |
| The vector is compared with an output table, one learned row per vocabulary token, giving logits; softmax turns them into probabilities (refinement of 2026-12-21) | Established concept, simplified ("compares" stands for a learned linear transformation) | Vaswani et al. §3.4 |
| The model of this lab, larger than LAB-007's and of the same Qwen3 family, has 36 layers, 2,560 numbers per vector, 151,936 table rows, and its output table is the embedding table used again (refinement of 2026-12-21) | Source | Qwen3-4B-Thinking-2507 `config.json` |
| Inference-path figure: tokens and IDs (refinement of 2026-12-21) | Real, lab test | Qwen3 tokenizer (LAB-007 fixture, compared with qwen3:4b's); LanguageModelInferenceAboutExamplesTests |
| Inference-path figure: vectors, logits and probabilities (refinement of 2026-12-21) | Illustrative, labelled as such | Made up; the test checks only their consistency |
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
| `figures.fixedExample` | Fixed example from one run of this lab, not a result of your input | Exemplo fixo de uma execução deste lab, não é resultado da sua entrada |
| `figures.step` | Step {{number}} | Passo {{number}} |
| `figures.textSoFar` | Text so far | Texto até aqui |
| `figures.chosen` | Chosen (most likely) | Escolhido (mais provável) |
| `figures.added` | Added to the text | Acrescentado ao texto |
| `figures.otherTokens` | Other tokens | Outros tokens |
| `figures.greedyCaption` | Greedy selection, two steps: at each step, the most likely candidate is chosen and added to the end of the text. | Greedy selection, dois passos: a cada passo, o candidato mais provável é escolhido e acrescentado ao fim do texto. |
| `figures.samplingCaption` | Sampling: each candidate gets a part of the strip as wide as its probability, and “Other tokens” gets the rest. The draw can land on a less likely candidate. The probabilities come from a run with Greedy selection; they are the same before the draw, because they are calculated before temperature and the two filters, which the figure does not simulate. | Sampling: cada candidato recebe uma parte da faixa tão larga quanto a sua probabilidade, e “Outros tokens” recebe o restante. O sorteio pode cair em um candidato menos provável. As probabilidades vêm de uma execução com Greedy selection; elas são as mesmas antes do sorteio, porque são calculadas antes da temperature e dos dois filtros, que a figura não simula. |
| `figures.illustrativeDraw` | Illustrative draw: it lands on candidate {{number}}, “{{token}}”. | Sorteio ilustrativo: cai no candidato {{number}}, “{{token}}”. |
| `figures.drawMarker` | draw | sorteio |
| `figures.spaceNote` | As in LAB-006, · marks a space before a token. | Como no LAB-006, · marca um espaço antes de um token. |
| `figures.path.label` | Fixed example with made-up numbers, not a result of your input or of a run of this lab | Exemplo fixo com números inventados, não é resultado da sua entrada nem de uma execução deste lab |
| `figures.path.illustrative` | Only the tokens and their IDs are real (from the model's tokenizer). The vectors, scores and probabilities are made up for teaching: a real vector has 2,560 numbers, and only 3 are shown here. | Só os tokens e seus IDs são reais (do tokenizer do modelo). Os vetores, as pontuações e as probabilidades foram inventados para fins didáticos: um vetor real tem 2.560 números, e aqui só aparecem 3. |
| `figures.path.question` | Question | Pergunta |
| `figures.path.stageTokens` | 1. The question becomes tokens, each with its ID (LAB-006) | 1. A pergunta vira tokens, cada um com seu ID (LAB-006) |
| `figures.path.id` | ID {{id}} | ID {{id}} |
| `figures.path.stageLayers` | 2. The ID says which row of the embedding table to read, and the vectors pass through the 36 layers (LAB-007) | 2. O ID diz qual linha da tabela de embeddings ler, e os vetores passam pelas 36 camadas (LAB-007) |
| `figures.path.token` | Token | Token |
| `figures.path.embeddingRow` | Row of the embedding table | Linha da tabela de embeddings |
| `figures.path.layers` | 36 layers, with attention | 36 camadas, com atenção |
| `figures.path.lastLayer` | Contextual vector after the last layer | Vetor contextual após a última camada |
| `figures.path.used` | used for the prediction | usado na previsão |
| `figures.path.lastOnly` | Only the vector of the last token, “{{token}}”, is used to predict the next token. | Só o vetor do último token, “{{token}}”, é usado para prever o próximo token. |
| `figures.path.stageScores` | 3. That vector is compared with the output table, one row per token of the vocabulary: each comparison gives a logit, and softmax turns the logits into probabilities | 3. Esse vetor é comparado com a tabela de saída, uma linha por token do vocabulário: cada comparação dá um logit, e o softmax transforma os logits em probabilidades |
| `figures.path.candidate` | Candidate for the first token of the answer | Candidato a primeiro token da resposta |
| `figures.path.logit` | Logit | Logit |
| `figures.path.probability` | Probability | Probabilidade |
| `figures.path.otherTokens` | All the other tokens | Todos os outros tokens |
| `figures.path.stageSelection` | 4. The selection chooses one token, here the most likely, “{{token}}”: it is the first token of the answer. | 4. A seleção escolhe um token, aqui o mais provável, “{{token}}”: ele é o primeiro token da resposta. |
| `figures.path.stageAnswer` | 5. The token is added to the end of the text and the path repeats, one token per step, until the end token | 5. O token é acrescentado ao fim do texto e o caminho se repete, um token por passo, até o token de fim |
| `figures.path.end` | [end token] | [token de fim] |
| `figures.path.answerSoFar` | Answer so far | Resposta até aqui |
| `figures.path.newToken` | New token | Token novo |
| `figures.path.chosenProbability` | Probability of the chosen token | Probabilidade do token escolhido |
| `figures.path.answer` | Answer: {{answer}} | Resposta: {{answer}} |
| `figures.path.vectorSeparator` | ,  | ;  |
| `figures.path.caption` | Simplified: an application also adds an instruction format around the question, which is not shown; some steps between the last layer and the comparison are left out; and the model of this lab writes out its thinking before the answer. Each step shows the probability of the token chosen at that step. | Simplificado: uma aplicação também coloca um formato de instrução em volta da pergunta, que não aparece aqui; algumas etapas entre a última camada e a comparação foram omitidas; e o modelo deste lab escreve seu raciocínio antes da resposta. Cada passo mostra a probabilidade do token escolhido naquele passo. |
| `input.text` | Text to continue | Texto para continuar |
| `input.length` | {{count}} of {{max}} characters | {{count}} de {{max}} caracteres |
| `input.examples` | Examples | Exemplos |
| `input.selection` | Selection | Seleção |
| `input.greedy` | Greedy selection | Greedy selection |
| `input.sampling` | Sampling | Sampling |
| `input.temperature` | Temperature | Temperature |
| `input.seed` | Seed | Seed |
| `input.maxNewTokens` | New tokens (limit) | Novos tokens (limite) |
| `input.fixedOptionsLabel` | Fixed settings | Configurações fixas |
| `input.fixedOptions` | Fixed settings: 5 candidates shown; top-k 20; top-p 0.95; min-p 0 (a third filter, which removes tokens much less likely than the most likely one; at 0 it removes none); repetition penalty 1 (repeated tokens are not penalized); context 4096 tokens (the size of the text window the model uses to predict each token); raw text without an instruction format. | Configurações fixas: 5 candidatos exibidos; top-k 20; top-p 0,95; min-p 0 (um terceiro filtro, que remove tokens muito menos prováveis que o mais provável; com 0, não remove nenhum); penalidade de repetição 1 (tokens repetidos não são penalizados); contexto de 4096 tokens (o tamanho da janela de texto que o modelo usa para prever cada token); texto cru sem formato de instrução. |
| `input.run` | Run | Executar |
| `input.running` | Generating… The first run can take several minutes while the model loads. | Gerando… A primeira execução pode levar vários minutos enquanto o modelo é carregado. |
| `input.cancel` | Cancel | Cancelar |
| `results.title` | Your text and the continuation | Seu texto e a continuação |
| `results.empty` | Run the model to see the generation step by step. | Execute o modelo para ver a geração passo a passo. |
| `results.stale` | The text or settings changed. This result uses the previous text and settings. | O texto ou as configurações mudaram. Este resultado usa o texto e as configurações anteriores. |
| `results.keptPrevious` | The last run did not finish. The previous result is still shown. | A última execução não terminou. O resultado anterior continua exibido. |
| `results.cancelled` | Run cancelled. | Execução cancelada. |
| `results.announce` | Generation complete. | Geração concluída. |
| `results.step` | Step {{current}} of {{total}} | Passo {{current}} de {{total}} |
| `results.previous` | Previous step | Passo anterior |
| `results.next` | Next step | Próximo passo |
| `results.currentStep` | current step | passo atual |
| `results.yourText` | Your text | Seu texto |
| `results.generated` | Generated continuation | Continuação gerada |
| `results.candidates` | Most likely candidates at this step | Candidatos mais prováveis neste passo |
| `results.chosen` | Chosen | Escolhido |
| `results.chosenOutside` | Chosen, outside the 5 most likely | Escolhido, fora dos 5 mais prováveis |
| `results.otherTokens` | Other tokens | Outros tokens |
| `results.moreInfo` | More information: {{topic}} | Mais informações: {{topic}} |
| `results.probabilityHelp` | How likely the model found this token as the next one, before temperature and the filters. It does not say whether the text is true. | O quanto o modelo considerou este token provável como o próximo, antes da temperature e dos filtros. Não diz se o texto é verdadeiro. |
| `results.otherTokensHelp` | The part of the probability shared by all tokens not shown. | A parte da probabilidade dividida entre todos os tokens não exibidos. |
| `results.markers.space` | [space] | [espaço] |
| `results.markers.lineBreak` | [line break] | [quebra de linha] |
| `results.markers.empty` | [empty] | [vazio] |
| `results.noSteps` | No steps were reported for this run. | Nenhum passo foi informado nesta execução. |
| `results.warnings.incompleteStep` | Ollama reported this step incompletely (for example, part of a character). Its ranking and percentages are not shown. | O Ollama informou este passo de forma incompleta (por exemplo, parte de um caractere). A posição e os percentuais não são exibidos. |
| `results.warnings.ambiguousSelection` | The chosen token cannot be told apart from another candidate with the same text, so its position is not shown. | Não é possível distinguir o token escolhido de outro candidato com o mesmo texto, então a posição dele não é exibida. |
| `results.warnings.countMismatch` | Ollama counted {{counted}} new tokens but reported {{steps}} steps. Some steps may be merged or not shown. | O Ollama contou {{counted}} novos tokens, mas informou {{steps}} passos. Alguns passos podem estar juntos ou não aparecer. |
| `results.stop.label` | Why it stopped | Por que parou |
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
| `results.notReported` | not reported | não informado |
| `results.settings` | Settings used | Configurações usadas |
| `results.settingsValue` | {{selection}} · temperature {{temperature}} · new tokens (limit) {{maxNewTokens}} | {{selection}} · temperature {{temperature}} · novos tokens (limite) {{maxNewTokens}} |
| `results.settingsSeed` | seed {{seed}} | seed {{seed}} |
| `results.modelLabel` | Model | Modelo |
| `results.modelValue` | {{tag}} ({{digest}}) | {{tag}} ({{digest}}) |
| `results.unvalidatedModel` | The installed model is not the one this lab was evaluated with, so results may differ from the documentation. | O modelo instalado não é o mesmo com que este lab foi avaliado, então os resultados podem ser diferentes da documentação. |
| `errors.invalidRequest` | The request could not be read. Reload the page and try again. | Não foi possível ler a requisição. Recarregue a página e tente de novo. |
| `errors.textRequired` | Type a text to continue. | Digite um texto para continuar. |
| `errors.textTooLong` | The text can have at most {{max}} characters. | O texto pode ter no máximo {{max}} caracteres. |
| `errors.invalidText` | The text contains an invalid character. | O texto contém um caractere inválido. |
| `errors.selectionUnsupported` | Choose Greedy selection or Sampling. | Escolha Greedy selection ou Sampling. |
| `errors.temperatureOutOfRange` | Temperature must be between {{min}} and {{max}}. | A temperature deve estar entre {{min}} e {{max}}. |
| `errors.seedOutOfRange` | The seed must be a whole number between {{min}} and {{max}}. | A seed deve ser um número inteiro entre {{min}} e {{max}}. |
| `errors.maxNewTokensOutOfRange` | The limit of new tokens must be between {{min}} and {{max}}. | O limite de novos tokens deve estar entre {{min}} e {{max}}. |
| `errors.operationBusy` | Another run of this lab is in progress. Wait for it to finish. | Outra execução deste lab está em andamento. Aguarde até que termine. |
| `errors.serviceUnavailable` | Ollama is not running. Start the application with: docker compose up -d (or start your native Ollama installation). | O Ollama não está em execução. Inicie a aplicação com: docker compose up -d (ou inicie a sua instalação nativa do Ollama). |
| `errors.modelNotAvailable` | The model {{model}} is not installed. With Docker Compose it is downloaded when the application starts; follow the download with: docker compose logs -f ollama-init. With a native installation, download it with: ollama pull {{model}}. | O modelo {{model}} não está instalado. Com o Docker Compose, ele é baixado quando a aplicação inicia; acompanhe o download com: docker compose logs -f ollama-init. Em uma instalação nativa, baixe-o com: ollama pull {{model}}. |
| `errors.timeout` | The model did not finish within {{seconds}} seconds. Try again (the model may now be loaded) or use fewer new tokens. | O modelo não terminou em {{seconds}} segundos. Tente de novo (o modelo pode já estar carregado) ou use menos tokens novos. |
| `errors.invalidResponse` | Ollama sent an unexpected answer. | O Ollama enviou uma resposta inesperada. |
| `errors.failed` | Ollama could not generate the continuation. | O Ollama não conseguiu gerar a continuação. |
| `errors.labFailed` | Something went wrong in the lab. Try again. | Algo deu errado no lab. Tente de novo. |
| `errors.networkError` | The API could not be reached. | Não foi possível acessar a API. |
| `errors.unknownError` | An unexpected error occurred. | Ocorreu um erro inesperado. |
| `underTheHood.intro` | The backend code that runs this experiment: | O código do backend que executa este experimento: |
| `underTheHood.files.endpoint` | Endpoint: validation, one run at a time, time limit and errors | Endpoint: validação, uma execução por vez, limite de tempo e erros |
| `underTheHood.files.runner` | Use case: decides the settings, calls the Ollama client, compares the installed model with the evaluated one and maps the trace | Caso de uso: define as configurações, chama o cliente do Ollama, compara o modelo instalado com o avaliado e mapeia os passos |
| `underTheHood.files.settings` | Decoding settings: greedy selection is temperature 0 with a fixed seed; the fixed options of every run | Configurações de decodificação: a seleção greedy é temperatura 0 com uma seed fixa; as opções fixas de toda execução |
| `underTheHood.files.client` | Ollama client: the exact generation request and the model check | Cliente do Ollama: a requisição exata de geração e a verificação do modelo |
| `underTheHood.files.mapper` | Trace mapping: probabilities, other tokens, chosen position and warnings | Mapeamento dos passos: probabilidades, outros tokens, posição escolhida e avisos |