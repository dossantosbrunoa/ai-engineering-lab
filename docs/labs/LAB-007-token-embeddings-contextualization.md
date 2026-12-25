# LAB-007 — Token Embeddings and Contextualization

## Status

Approved by the maintainer on 2026-12-14, after the critical review of `/plan-lab LAB-007` with the architecture and educational reviewers. Target release: v0.8.0, the second lab of Module 02. Related experiment: [EXP-007](../experiments/EXP-007-token-embeddings-contextualization.md). Architecture: [ADR-010](../decisions/ADR-010.md).

Before the review, the maintainer chose the progression (LAB-006 Tokenization → LAB-007 Token Embeddings and Contextualization → LAB-008 Language Model Inference, with Training deferred and explained only as a concept), the runtime and the minimal lifecycle (2026-12-14). The review then confirmed the progression, recorded it in the [roadmap](../roadmap.md#restructuring-of-module-02-on-2026-12-14), and rewrote the draft against the template. It added the API contract, the error codes, the configuration, the model acquisition, the timeout and concurrency rules, the tokenizer construction, the test artifacts, a new About text in three parts, the bilingual UI copy, a figure and checked sources. It also removed the spike numbers that can no longer be verified. The About text, the figure and the UI labels were drafted in that review from the approved findings; **the maintainer reviews their wording before `/implement-lab`**. No result of this lab or of EXP-007 is recorded here.

**Implemented on 2026-12-14** (`/implement-lab`). **Refined on 2026-12-14** (`/refine-lab`, educational content and figures: see [Refinement of 2026-12-14](#refinement-of-2026-12-14)) and **on 2026-12-15** (`/refine-lab`, figures and a one-button experiment with examples: see [Refinement of 2026-12-15](#refinement-of-2026-12-15)), then again on 2026-12-15 to fix the findings of `/review-lab` (see [Review fixes of 2026-12-15](#review-fixes-of-2026-12-15)). **Accepted by the maintainer on 2026-12-15** and **released in v0.8.0 (2026-12-15)** ([release notes](../releases/v0.8.0.md)). [EXP-007](../experiments/EXP-007-token-embeddings-contextualization.md) was executed on 2026-12-15 and approved by the maintainer. See [Implementation notes (2026-12-14)](#implementation-notes-2026-12-14) for the deviations, the verification and what was not verified.

## Prerequisites

- LAB-006 Tokenization: tokens, token IDs, vocabulary, and tokens that hold only part of a character.
- LAB-003 Text Embeddings: a vector as a list of numbers, a text embedding, and cosine similarity. LAB-002 introduced representing text with numbers.
- No knowledge of generation, sampling or training algorithms. Training is named only as the origin of the numbers in the table, and the lab says that it does not teach it. Generation is named only as the subject of the next lab.

The subtitle uses "language model" and "token", explained in LAB-006, and "numbers". It uses neither "embedding" nor "vector", which the About text introduces.

## Subtitle (beginner UI copy)

- en-US: Does a language model represent the same token with the same numbers in every sentence?
- pt-BR: Um modelo de linguagem representa o mesmo token com os mesmos números em todas as frases?

## About this lab (beginner UI copy)

One continuous text in three parts, with no visible heading, no subheadings and no card. "Part" labels below are documentation only. It has two figures, both inside part 1 (see [Figures](#figures-fixed-examples)). Terms in bold are defined where they first appear. The title stays in English in both locales, like the other labs.

Rewritten in the refinement of 2026-12-14 (see [Refinement of 2026-12-14](#refinement-of-2026-12-14)): the text now starts from why a model needs these numbers (to predict the next token from the earlier ones), presents the two steps (table, then layers with attention) with a dictionary/reading analogy, explains attention with an example and a figure, and leaves the edge cases (position 0, rounding, the reference line, different positions) to the warnings and legends of the Experiment card.

### en-US

**Part 1 — Introduction (internal label, not rendered)**

In LAB-006, “bank” got the same ID in “I sat by the river bank.” and “I deposited money at the bank.”, although its meaning changes. A language model generates text by predicting which token comes next, based on the tokens before it. For that prediction, an ID is not enough: it only identifies a vocabulary entry and tells the model nothing about the token. The model needs numbers that it can calculate with and that take into account the sentence in which the token appears, because the words likely to come after “I deposited money at the bank” are not the same as those after “I sat by the river bank”. This lab shows how the model prepares those numbers; the prediction itself is left to the next lab.

The model does this in two steps. First, it looks up the **embedding table**, which has one row of numbers for each vocabulary entry: the ID says which row to read. That row is a vector, a list of numbers as in LAB-003, and is called the token’s **embedding**. Unlike the text embedding of LAB-003, which is a single vector for a whole text, here each token has its own. The numbers in the table were learned when the model was trained on large amounts of text, and they do not change after that; so, like a dictionary entry, the row of an ID is always the same, in any sentence. Then the model passes these vectors through a stack of **layers**: steps that each calculate a new vector for every token from the vectors of the previous layer, also taking into account each token’s **position** in the sentence, counted from 0. This lab calls the vectors that come out of a layer **contextual vectors**, because they come to depend on the other tokens of the sentence.

[Figure 1: two tracks, fixed example, see below.]

What carries information from one token to another is a step inside each layer called **attention**. To calculate the new vector of a token, attention examines the earlier tokens, works out how much each one should influence that token, and combines their information according to that weight. It is similar to what we do when reading: we understand a word through the words we have already read. In the figure below, to calculate the new vector of “bank” in “The savings bank closed”, the token of “savings” says more about which bank this is than “The”, so attention can give it more weight. “closed”, however, comes after “bank” and is not part of that calculation: in the kind of model used here, each token can use only itself and the tokens before it, like someone reading a text from left to right. This calculation repeats in every layer, and each layer starts from the result of the previous one.

[Figure 2: attention, fixed example, see below.]

**Part 2 — Use in the flow (internal label, not rendered)**

Think again of the application from LAB-006 that receives an instruction such as “Summarize this manual in three sentences”, together with text extracted from PDF or Word files. After the tokenizer produces the IDs, the model reads one row of its table for each ID and then calculates its layers, one after another. Only after the last layer does it predict the next token of the answer, a step that the next lab covers. This happens to every text the model receives, and the people who use the application never see these numbers.

This lab makes the first part of that path visible with a real model, Qwen3-0.6B-Base: a small, freely available language model (0.6B means about 0.6 billion learned numbers, called parameters), whose files you download once and which then runs on your computer. The calculation is done by code written for this lab in C#, a simplified educational reimplementation of the start of the model, not the way applications usually run models. Its results are compared in the lab’s tests with the model’s reference implementation: the model’s original code, run with the Hugging Face Transformers library. To use less memory and time, the lab runs only the first 8 of the model’s 28 layers, so the vectors after layer 8 are real intermediate results, not the model’s final representation. The lab uses Qwen’s own tokenizer, so the IDs can differ from those of LAB-006 for the same text.

**Part 3 — Conclusion (internal label, not rendered)**

In the experiment, you choose an example or write two sentences, and **Run** does everything at once: it splits the sentences into tokens, compares the table rows of the selected tokens (the examples come with the same token already selected in both sentences) and, when the token is the same, shows a chart of the cosine similarity of LAB-003 between the two vectors, for the table row and after each layer. The cosine similarity goes from −1 to 1, with no unit: the closer to 1, the more similar the direction of the two vectors. A second line, **Reference**, compares the token with another token of sentence A, to give a sense of scale. With the examples, check three things. The table row is exactly identical in both sentences. Changing only the text before the token, such as “river” and “savings”, can make the vectors different after the layers, sometimes only slightly. And changing only the text after it changes nothing: in “We met at the bank near the river” and “We met at the bank near the office”, the vectors of “bank” stay exactly identical in every layer, because when the model calculates “bank” it has not yet seen what comes after it. The other examples show the same token at different positions, and two different tokens, which read different rows of the table.

None of these vectors is the “right” one: the table row is the same in every sentence, and the contextual vectors change with what comes before. Running more layers would show more of the model but would take more memory and time; 8 layers are enough to see the numbers change, but not to see the final representation. A higher or lower cosine similarity does not prove that two tokens have the same or a different meaning: the lab shows that the numbers change, not what they mean. With one model, short sentences and 8 of its 28 layers, this lab cannot show how meaning is organized inside a model, explain why a particular number changes, or predict what other models would do. The next lab, LAB-008 Language Model Inference, explores how a trained language model chooses and generates new tokens, one at a time.

### pt-BR

**Part 1 — Introduction (internal label, not rendered)**

No LAB-006, “banco” recebeu o mesmo ID em “Sentei no banco da praça.” e em “Depositei dinheiro no banco.”, embora o significado mude. Um modelo de linguagem gera texto prevendo qual token vem a seguir, com base nos tokens anteriores. Para essa previsão, um ID não basta: ele só identifica uma entrada do vocabulário e não diz nada ao modelo sobre o token. O modelo precisa de números com os quais consiga fazer cálculos e que levem em conta a frase em que o token aparece, porque as palavras que provavelmente vêm depois de “Depositei dinheiro no banco” não são as mesmas que vêm depois de “Sentei no banco”. Este lab mostra como o modelo prepara esses números; a previsão em si fica para o próximo lab.

O modelo faz isso em duas etapas. Primeiro, ele consulta a **tabela de embeddings**, que tem uma linha de números para cada entrada do vocabulário: o ID diz qual linha ler. Essa linha é um vetor, uma lista de números como no LAB-003, e é chamada de **embedding** do token. Diferente do embedding de texto do LAB-003, que é um único vetor para um texto inteiro, aqui cada token tem o seu. Os números da tabela foram aprendidos quando o modelo foi treinado com grandes quantidades de texto e não mudam depois disso; por isso, como o verbete de um dicionário, a linha de um ID é sempre a mesma, em qualquer frase. Depois, o modelo passa esses vetores por uma pilha de **camadas**: etapas que calculam, cada uma, um novo vetor para cada token a partir dos vetores da camada anterior, levando em conta também a **posição** de cada token na frase, contada a partir de 0. Este lab chama os vetores que saem de uma camada de **vetores contextuais**, porque eles passam a depender dos outros tokens da frase.

[Figure 1: two tracks, fixed example, see below.]

Quem leva informações de um token para outro é uma etapa de cada camada chamada **atenção**. Para calcular o novo vetor de um token, a atenção examina os tokens anteriores, calcula quanto cada um deve influenciar esse token e combina as informações deles de acordo com esse peso. É parecido com o que fazemos ao ler: entendemos uma palavra pelas palavras que já lemos. Na figura abaixo, para calcular o novo vetor de “banco” em “O gerente do banco saiu”, os dois tokens de “gerente” dizem mais sobre de que banco se trata do que “O” ou “do”, então a atenção pode dar mais peso a eles. Já “saiu” vem depois de “banco” e não entra nesse cálculo: no tipo de modelo usado aqui, cada token só pode usar a si mesmo e os tokens anteriores, como quem lê um texto da esquerda para a direita. Esse cálculo se repete em cada camada, e cada camada parte do resultado da anterior.

[Figure 2: attention, fixed example, see below.]

**Part 2 — Use in the flow (internal label, not rendered)**

Pense de novo na aplicação do LAB-006 que recebe uma instrução como “Resuma este manual em três frases”, junto com texto extraído de arquivos PDF ou Word. Depois que o tokenizer produz os IDs, o modelo lê uma linha da sua tabela para cada ID e então calcula as suas camadas, uma após a outra. Só depois da última camada ele prevê o próximo token da resposta, etapa tratada no próximo lab. Isso acontece com todo texto que o modelo recebe, e as pessoas que usam a aplicação nunca veem esses números.

Este lab torna visível a primeira parte desse caminho com um modelo real, o Qwen3-0.6B-Base: um modelo de linguagem pequeno (0.6B quer dizer cerca de 0,6 bilhão de números aprendidos, chamados de parâmetros) e disponível gratuitamente, cujos arquivos você baixa uma vez e que depois roda no seu computador. O cálculo é feito por um código escrito para este lab em C#, uma reimplementação educacional simplificada do início do modelo, e não a forma como as aplicações costumam executar modelos. Nos testes do lab, os resultados desse código são comparados com a implementação de referência do modelo: o código original do modelo, executado com a biblioteca Hugging Face Transformers. Para usar menos memória e tempo, o lab executa apenas as 8 primeiras das 28 camadas do modelo; por isso, os vetores após a camada 8 são resultados intermediários reais, e não a representação final do modelo. O lab usa o tokenizer do próprio Qwen, então os IDs podem ser diferentes dos do LAB-006 para o mesmo texto.

**Part 3 — Conclusion (internal label, not rendered)**

No experimento, você escolhe um exemplo ou escreve duas frases, e **Executar** faz tudo de uma vez: divide as frases em tokens, compara as linhas da tabela dos tokens selecionados (os exemplos já vêm com o mesmo token selecionado nas duas frases) e, quando o token é o mesmo, mostra um gráfico com a similaridade de cosseno do LAB-003 entre os dois vetores, para a linha da tabela e após cada camada. A similaridade de cosseno vai de −1 a 1, sem unidade: quanto mais perto de 1, mais parecida é a direção dos dois vetores. Uma segunda linha, **Referência**, compara o token com outro token da frase A, para dar uma noção de escala. Com os exemplos, verifique três coisas. A linha da tabela é exatamente idêntica nas duas frases. Mudar só o texto antes do token, como “encosto” e “gerente”, pode deixar os vetores diferentes após as camadas, às vezes só um pouco. E mudar só o texto depois dele não muda nada: em “Sentei no banco da praça” e “Sentei no banco da agência”, os vetores de “banco” continuam exatamente idênticos em todas as camadas, porque, quando o modelo calcula “banco”, ele ainda não viu o que vem depois. Os outros exemplos mostram o mesmo token em posições diferentes e dois tokens diferentes, que leem linhas diferentes da tabela.

Nenhum desses vetores é o “certo”: a linha da tabela é a mesma em todas as frases, e os vetores contextuais mudam com o que vem antes. Executar mais camadas mostraria mais do modelo, mas exigiria mais memória e tempo; 8 camadas bastam para ver os números mudarem, mas não para ver a representação final. Uma similaridade de cosseno maior ou menor não prova que dois tokens têm o mesmo significado ou significados diferentes: o lab mostra que os números mudam, não o que eles significam. Com um modelo, frases curtas e 8 das suas 28 camadas, este lab não consegue mostrar como o significado se organiza dentro de um modelo, explicar por que um número específico muda nem prever o que outros modelos fariam. O próximo lab, LAB-008 Language Model Inference, explora como um modelo de linguagem treinado escolhe e gera novos tokens, um de cada vez.

### Figures (fixed examples)

Both figures are in part 1, show real HTML text at the body size, fit a desktop browser window (phones are not supported, [ADR-011](../decisions/ADR-011.md)), have nothing focusable, start with their visible "Fixed example" label, which is also their accessible name, have an accessible description and show no measured vector values or results: vectors are written with symbols (`[x₁, x₂, …, x₁₀₂₄]`), never with numbers. Their tokens, IDs, positions, the number of table rows and the attention weights live in `src/frontend/src/features/token-embeddings/aboutExamples.json`; the backend test `TokenEmbeddingsAboutExamplesTests` tokenizes every sentence with the lab's tokenizer (committed tokenizer files, see [Tests](#tests)) and checks the token lists, the IDs, the positions, the dimension against `hidden_size` and the number of table rows against `vocab_size`. The frontend only formats the values. Spaces before tokens are shown with LAB-006's `·` convention.

**Figure 1 — two tracks** (after the paragraph about the two steps). Three stages from top to bottom. "1. Token and ID" / "1. Token e ID" shows every token of both sentences with the target marked, and its ID and position; then "ID 6073 says which row to read" / "O ID 52465 diz qual linha ler". "2. Embedding table" / "2. Tabela de embeddings" is an HTML table with the columns "ID" and "Numbers (1,024 per row)" / "Números (1.024 por linha)" and the rows 0, 1, ⋮, ID − 1, **ID**, ID + 1, ⋮ and 151668, the last ID the tokenizer can produce (`</think>`, the last added token). The model's table has 151,936 rows (`vocab_size`); rows 151669–151935 are padding that no token uses, and the figure leaves them out as a simplification. The test checks the last row against `tokenizer_config.json` and the tokenizer. Only the target's row shows a vector, `[x₁, x₂, …, x₁₀₂₄]`, and an arrow with the target token "of sentences 1 and 2" / "das frases 1 e 2"; the other rows show only their ID and "…". "3. After the layers" / "3. Após as camadas" shows, for each sentence, a column "Go in" / "Entram" with the row of every token (`[x₁, x₂, …, x₁₀₂₄]` for the target, `[…]` for the others), an empty box "Layer 1" / "Camada 1", and a column "Come out" / "Saem" with a new vector for every token (`[a₁, a₂, …, a₁₀₂₄]` for the target of sentence 1, `[b₁, b₂, …, b₁₀₂₄]` for sentence 2). Below: "In this lab, layers 2 to 8 (of the model's 28) repeat this calculation…", "Going in, the vector of “bank” is the same in both sentences: cosine similarity 1." and "Coming out, the two vectors can differ: the cosine similarity can fall below 1." The layer box is empty on purpose: the text, not the figure, says what happens inside a layer. A last line recalls LAB-006's convention: "As in LAB-006, · marks a space before a token."

- en-US: "The river bank" and "The savings bank": tokens `The` ` river` ` bank` and `The` ` savings` ` bank`; target ` bank`, ID 6073, position 2.
- pt-BR: "O encosto do banco" and "O gerente do banco": tokens `O` ` enc` `osto` ` do` ` banco` and `O` ` ger` `ente` ` do` ` banco`; target ` banco`, ID 52465, position 4.

**Figure 2 — attention** (after the attention paragraph), centred. The second default sentence followed by one more word, as tokens, with the target marked and the later tokens dashed. Under "Attention calculates the new vector of" / "A atenção calcula o novo vetor de" the target, one line per earlier token and the target itself, each with a box filled with a colour gradient in proportion to an illustrative weight (a longer fill reaches a darker colour), the weight as a number with two decimals, and a word ("more weight" / "mais peso", "less weight" / "menos peso", "the token itself" / "o próprio token"); then the later tokens with "comes later: not used" / "vem depois: não é usado", a gradient scale from "less weight" to "more weight", and "Result: attention's part of the new vector of" / "Resultado: a parte da atenção no novo vetor de" the target. The weight is said in numbers and words, not by the colour alone. The caption adds "Simplified: the model calculates several such sets of weights in each layer (16 in this model), and a layer has other steps besides attention." (16 query heads, from the model card and `config.json`; the other steps are the RMSNorm and MLP of `Qwen3PartialModel.cs`).

- en-US: tokens `The` ` savings` ` bank` ` closed`; more weight: ` savings`; illustrative weights The 0.10, savings 0.55, bank 0.35.
- pt-BR: tokens `O` ` ger` `ente` ` do` ` banco` ` sa` `iu`; more weight: ` ger` `ente`; illustrative weights O 0,05, ger 0,30, ente 0,30, do 0,05, banco 0,30.
- **The weights are illustrative, not measured.** The lab does not compute or show attention weights (out of scope). Which earlier tokens get "more weight", and the numbers, are an educational choice that follows the kind of example Microsoft Learn gives ("heard" and "dog" weigh more than "I" or "a" for "bark"). The figure says so in its caption: "Illustrative weights: this lab does not measure attention." / "Pesos ilustrativos: este lab não mede a atenção." The backend test checks only that the sentence prefix equals the second default sentence, that at least one token follows the target, that the highlighted tokens come before it, and that there is one weight per token up to the target, adding up to 1, with each highlighted token weighing more than the other earlier tokens. The text does not claim that real attention weights add up to 1.

Visible label of both figures: "Fixed example, not a result of your input" / "Exemplo fixo, não é resultado da sua entrada".

**Sentence pair of part 3.** The text suggests "We met at the bank near the river" / "We met at the bank near the office" (en-US) and "Sentei no banco da praça" / "Sentei no banco da agência" (pt-BR): the "suffix" example of the Experiment card (see [Inputs and parameters](#inputs-and-parameters)). A frontend test checks that the text quotes both sentences of that example.

Source of the default sentences: the pre-registered S03 v2 fixture of the Module 02 spike (sets E1 and P1). The test above is the authority, not the spike.

## Scope

- Show that a token ID selects one row of the model's embedding table (an educational simplification of an index lookup), and that the same ID always gives exactly the same row.
- Compare the rows of two different tokens with the cosine similarity of LAB-003, and show that IDs that are close as numbers do not have similar rows.
- Run the first 8 of the 28 layers of Qwen3-0.6B-Base on two sentences and compare the vectors of the same token after each layer.
- Show the causal rule as a checkable result: changing only the text after a token leaves its vectors exactly identical; changing text before it can change them.
- Introduce in plain words: embedding table, position, layer, attention (functional description only) and contextual vector. Training is named only as the origin of the numbers.
- Distinguish token embeddings from LAB-003's text embeddings.
- Use only real computed values. The two figures are labelled fixed examples with no results; the attention weights in the second are labelled as illustrative.

Out of scope: running all 28 layers; the final normalization; scores over the vocabulary (logits); generation; sampling; KV cache; attention weights or heat maps; nearest-neighbour search over the table; semantic clustering; training; a generic model runtime; a new service; ONNX Runtime; llama.cpp; Ollama. LAB-008 covers inference with Ollama and does not reuse this lab's model or code.

## Inputs and parameters

- **Sentence A and sentence B:** free text, one text box each, in either locale. Each is limited to **400 UTF-16 code units** before tokenization (`TEXT_TOO_LONG`) and to **32 tokens** after (`TOO_MANY_TOKENS`). The input is never truncated. The counter under each box shows its number of tokens, out of 32, after Run.
- **Example** (a select box above the text boxes): four sentence pairs per locale, each with its token preselected in both sentences, from `aboutExamples.json` (`experiments`). Choosing one fills the two text boxes; a short hint under the select box says what the example shows. When the texts match no example of the current locale, the select box shows "Your own sentences" / "Frases próprias". The first example is the default pair, loaded on first access in the initial locale; the texts do not change when the language changes, just as LAB-006's samples do not. The backend test checks each pair with the lab's tokenizer: positions ≥ 1, at most 32 tokens, and the condition of its kind.

  | Key | en-US | pt-BR | Checked condition |
  |---|---|---|---|
  | `prefix` (default) | "The river bank" / "The savings bank", positions 2 / 2 | "O encosto do banco" / "O gerente do banco", 4 / 4 | same ID and position, different tokens before it |
  | `suffix` | "We met at the bank near the river" / "… office", 4 / 4 | "Sentei no banco da praça" / "… agência", 4 / 4 | same IDs up to and including the token, different after it |
  | `position` | "The bank" / "Yesterday the savings bank", 1 / 3 | "O banco" / "Ontem o gerente do banco", 1 / 6 | same ID, different positions |
  | `different` | "The savings bank" / "The savings office", 2 / 2 | "O gerente do banco" / "O gerente do hotel", 4 / 4 | different IDs |

- **Selected token in each sentence:** chosen by position, on the token boxes, with a pointer or with the keyboard. Repeated tokens are told apart by position. Tokens that hold only part of a character follow LAB-006's convention (`⋯`, dashed border). After Run, an example's positions are preselected; on the same texts, a new selection is kept and used by the next Run; other texts start with no selection, and the page asks to select one token in each sentence and run again.
- **Run** (one button) sends, in order, `tokenize`, `compare-rows` for the selected positions (any IDs and positions, including 0) and, when both tokens have the same ID at positions ≥ 1, `run-layers`. When the IDs differ or a position is 0, the run stops after the table rows and the page says why the layers are not compared; the backend checks the same rules again. A step that fails stops the run and shows its error.
- **Fixed, not learner settings:** 8 layers; the model and revision; parallelism (`TokenEmbeddings:MaxDegreeOfParallelism`, default 2); the request timeout (`TokenEmbeddings:Timeout`, default 50 s). The last two are appsettings options, like other labs' timeouts, and are not shown in the UI.
- **Out of date:** when either sentence changes after Run, the tokens and results stay visible with a note that they belong to the previous text. When the selection changes after Run, a note says that the results are for the previous tokens. In both cases Run updates everything.

## Outputs and visualizations

### Layout and interaction

Subtitle, About text with the two figures, then exactly two cards.

**Experiment** card, top to bottom:
1. The **Example** select box with its hint, the two text boxes with their counters, and **Run**, with a status line for the step in progress (tokens, table rows, layers; the layers step says that the first run also loads the model).
2. The token boxes of each sentence: the value (LAB-006 convention), with ID and position in a tooltip that also opens on focus. The selected token of each sentence is highlighted with a non-colour cue too. The model identity appears once: "Qwen3-0.6B-Base (revision da87bfb), Qwen tokenizer".
3. **Table rows** of the two selected tokens: the ID and position of each; the first 8 and the last 3 numbers of each row ("First 8 and last 3 of 1,024 numbers"), formatted for the locale with 4 decimals; the cosine similarity (4 decimals); "Exactly identical" or "Not identical". A tooltip gives the largest difference between corresponding numbers.
4. **Layers**, in the same run when they apply: the label "Partial run: 8 of 28 layers. The last vectors are intermediate, not the model's final output." Then the selected IDs and positions, the position warning when they differ, and the main visualization (below), with the reference token's ID, position and value. When they do not apply, the reason instead.
5. Warnings, progress, empty, out-of-date and error states, all localized. A failed tokenization keeps the previous result, marked as from the previous run; a failure in a later step keeps the tokens (and the table rows, if the layers failed) of the current run.

**Under the hood** card: links to the backend files and functions only (see [Under the Hood](#under-the-hood)).

### Main visualization

A line chart with 9 points on the x axis: "Table row", then "Layer 1" to "Layer 8". The y axis shows cosine similarity, without a unit. The y range runs from the lowest shown value, rounded down to 0.1 (never below −1), to 1. The range is written on the axis, because the values can be close to 1.
- **Line 1, "Same token: sentence A × sentence B":** cosine between the selected positions, per state. All points use the same marker: whether the two vectors are exactly identical is in each point's tooltip and accessible name, and the values near 1 can be seen in the chart (refinement of 2026-12-15). The plot leaves room above 1 so the top label and markers are not cut.
- **Line 2, "Reference: different token in sentence A":** cosine between the selected token of sentence A and the reference position in sentence A, per state. It is not drawn when no reference exists, and a note says why.
- Each point is focusable. Its tooltip gives the state, the cosine with up to 7 significant digits, "exactly identical" or the largest difference between corresponding numbers (3 significant digits), and, for line 2, the reference token.
- No table repeats the chart. The values for screen readers are in the tooltips and in an accessible description of the chart.

**Reference rule (deterministic):** the nearest position *before* the selected position in sentence A that has a different ID and is not position 0. If there is none, the nearest such position after it. If there is still none (for example, a sentence with only two tokens), there is no reference and a note explains this. The reference uses states that are already computed. It needs no extra calculation pass.

### Metrics

All three are calculated by the lab from the vectors. The model does not output them.
- **Cosine similarity**, the same as in LAB-003: `dot(a, b) / (‖a‖ × ‖b‖)`, accumulated in double precision from the float32 components. It is `null` when either norm is 0, with the reason `zeroVector`. Tooltip: "Compares the direction of the two vectors, from −1 to 1. It does not measure meaning."
- **Exactly identical:** every float32 component has the same bit pattern. This is the authority for the causal checks, not a rounded cosine.
- **Largest difference:** `max_i |a_i − b_i|`, in the same units as the numbers in the vectors. Tooltip: "The largest difference between corresponding numbers of the two vectors."

Comparisons are always between the same state (table row with table row, layer n with layer n). No ranking across layers or languages is shown.

### Required additional UI copy (en-US / pt-BR)

Namespace `tokenEmbeddings`; navigation and home card in `common.json`. This table mirrors `src/frontend/src/i18n/locales/{en-US,pt-BR}/tokenEmbeddings.json` (regenerated from them on 2026-12-15, at the second refinement; the subtitle and About text are in their own sections above, and a frontend test compares those with the JSON files). Error keys are camelCase, as in the other labs, because i18next reserves `_` for plural and context suffixes; the API codes stay as in the error table.

| Key | en-US | pt-BR |
|---|---|---|
| `title` | Token Embeddings and Contextualization | Token Embeddings and Contextualization |
| `figure.label` | Fixed example, not a result of your input | Exemplo fixo, não é resultado da sua entrada |
| `figure.tracks.description` | Two sentences with the same token. Step 1: in both, the token has the same ID and position. Step 2: the embedding table, drawn as a table with one row per ID; the token of both sentences reads the same row, and the other rows show only their ID. Step 3: in each sentence, the rows of all its tokens enter layer 1, drawn as an empty box, and new vectors come out. The token enters with the same vector in both sentences and can come out with different vectors. The vectors are written with symbols, not numbers. | Duas frases com o mesmo token. Etapa 1: nas duas, o token tem o mesmo ID e a mesma posição. Etapa 2: a tabela de embeddings, desenhada como uma tabela com uma linha por ID; o token das duas frases lê a mesma linha, e as outras linhas mostram só o seu ID. Etapa 3: em cada frase, as linhas de todos os seus tokens entram na camada 1, desenhada como uma caixa vazia, e saem vetores novos. O token entra com o mesmo vetor nas duas frases e pode sair com vetores diferentes. Os vetores são escritos com símbolos, não com números. |
| `figure.tracks.stageToken` | 1. Token and ID | 1. Token e ID |
| `figure.tracks.stageTable` | 2. Embedding table | 2. Tabela de embeddings |
| `figure.tracks.stageLayers` | 3. After the layers | 3. Após as camadas |
| `figure.tracks.sentence` | Sentence {{number}} | Frase {{number}} |
| `figure.tracks.token` | ID {{id}} · position {{position}} | ID {{id}} · posição {{position}} |
| `figure.tracks.lookup` | ID {{id}} says which row to read | O ID {{id}} diz qual linha ler |
| `figure.tracks.tableId` | ID | ID |
| `figure.tracks.tableNumbers` | Numbers ({{count}} per row) | Números ({{count}} por linha) |
| `figure.tracks.tableReadBy` | Read by | Lida por |
| `figure.tracks.pointer` | of sentences 1 and 2 | das frases 1 e 2 |
| `figure.tracks.toLayers` | The rows of all the tokens of a sentence enter the layers | As linhas de todos os tokens de uma frase entram nas camadas |
| `figure.tracks.input` | Go in | Entram |
| `figure.tracks.layer` | Layer 1 | Camada 1 |
| `figure.tracks.output` | Come out | Saem |
| `figure.tracks.repeat` | In this lab, layers 2 to 8 (of the model’s 28) repeat this calculation, each one starting from what the previous one produced. | Neste lab, as camadas 2 a 8 (das 28 do modelo) repetem esse cálculo, cada uma a partir do que a anterior produziu. |
| `figure.tracks.inputSame` | Going in, the vector of “{{token}}” is the same in both sentences: cosine similarity 1. | Na entrada, o vetor de “{{token}}” é o mesmo nas duas frases: similaridade de cosseno 1. |
| `figure.tracks.outputDiffer` | Coming out, the two vectors can differ: the cosine similarity can fall below 1. | Na saída, os dois vetores podem ser diferentes: a similaridade de cosseno pode ficar abaixo de 1. |
| `figure.tracks.spaceNote` | As in LAB-006, · marks a space before a token. | Como no LAB-006, · marca um espaço antes de um token. |
| `figure.attention.description` | How attention calculates its part of the new vector of “bank” in “The savings bank closed”: it uses the earlier tokens and the token itself, each with a weight drawn as a box filled with a colour gradient and written as a number: The 0.10, savings 0.55 (more weight), bank 0.35 (the token itself); “closed” comes later and is not used. The weights are illustrative. | Como a atenção calcula a sua parte do novo vetor de “banco” em “O gerente do banco saiu”: ela usa os tokens anteriores e o próprio token, cada um com um peso desenhado como uma caixa preenchida com um degradê de cor e escrito como número: O 0,05, ger 0,30 e ente 0,30 (mais peso), do 0,05, banco 0,30 (o próprio token); “saiu” vem depois e não é usado. Os pesos são ilustrativos. |
| `figure.attention.sentence` | Sentence | Frase |
| `figure.attention.heading` | Attention calculates the new vector of | A atenção calcula o novo vetor de |
| `figure.attention.more` | more weight | mais peso |
| `figure.attention.less` | less weight | menos peso |
| `figure.attention.self` | the token itself | o próprio token |
| `figure.attention.later` | comes later: not used | vem depois: não é usado |
| `figure.attention.result` | Result: attention’s part of the new vector of | Resultado: a parte da atenção no novo vetor de |
| `figure.attention.illustrative` | Illustrative weights: this lab does not measure attention. | Pesos ilustrativos: este lab não mede a atenção. |
| `figure.attention.simplified` | Simplified: the model calculates several such sets of weights in each layer (16 in this model), and a layer has other steps besides attention. | Simplificado: o modelo calcula vários conjuntos de pesos como este em cada camada (16 neste modelo), e uma camada tem outras etapas além da atenção. |
| `examples.label` | Example | Exemplo |
| `examples.custom` | Your own sentences | Frases próprias |
| `examples.customHint` | Your own sentences: after Run, select one token in each sentence and run again. | Frases próprias: depois de Executar, selecione um token em cada frase e execute de novo. |
| `examples.prefix.label` | Different text before the token | Texto diferente antes do token |
| `examples.prefix.hint` | The same token at the same position, after different words. The table row is identical; after the layers, the vectors can differ. | O mesmo token, na mesma posição, depois de palavras diferentes. A linha da tabela é idêntica; após as camadas, os vetores podem ficar diferentes. |
| `examples.suffix.label` | Different text only after the token | Texto diferente só depois do token |
| `examples.suffix.hint` | The sentences differ only after the token. Its vectors stay exactly identical in every layer. | As frases só mudam depois do token. Os vetores dele continuam exatamente idênticos em todas as camadas. |
| `examples.position.label` | Same token at different positions | Mesmo token em posições diferentes |
| `examples.position.hint` | The token is at a different position in each sentence, and the tokens before it differ too. Both can change the numbers; this example cannot separate the two effects. | O token está em uma posição diferente em cada frase, e os tokens antes dele também são diferentes. Os dois podem mudar os números; este exemplo não separa os dois efeitos. |
| `examples.different.label` | Two different tokens | Dois tokens diferentes |
| `examples.different.hint` | Two different tokens read different rows of the table. The layers are compared only for the same token. | Dois tokens diferentes leem linhas diferentes da tabela. As camadas só são comparadas para o mesmo token. |
| `input.sentenceA` | Sentence A | Frase A |
| `input.sentenceB` | Sentence B | Frase B |
| `input.count` | Tokens: {{value}} of {{max}} | Tokens: {{value}} de {{max}} |
| `input.countUnknown` | Tokens: — of {{max}} (Run to count) | Tokens: — de {{max}} (execute para contar) |
| `input.length` | Characters: {{value}} · Lab maximum: {{max}} | Caracteres: {{value}} · Máximo deste lab: {{max}} |
| `run.button` | Run | Executar |
| `run.running` | Running… | Executando… |
| `run.stepTokenize` | Splitting the sentences into tokens… | Dividindo as frases em tokens… |
| `run.stepCompare` | Comparing the table rows… | Comparando as linhas da tabela… |
| `tokens.identity` | Model: {{model}} (file version {{revision}}) · Tokenizer: Qwen | Modelo: {{model}} (versão dos arquivos {{revision}}) · Tokenizer: Qwen |
| `tokens.select` | The selected token of each sentence is marked with ✓. To compare other tokens, select one in each sentence (click, tap, or Enter on the keyboard) and select Run again. | O token selecionado de cada frase está marcado com ✓. Para comparar outros tokens, selecione um em cada frase (clique, toque ou Enter no teclado) e acione Executar de novo. |
| `tokens.tooltip` | ID {{id}} · position {{position}} | ID {{id}} · posição {{position}} |
| `tokens.partial` | Contains part of a character | Contém parte de um caractere |
| `tokens.listLabel` | Tokens of {{sentence}} | Tokens da {{sentence}} |
| `tokens.selected` | selected | selecionado |
| `tokens.whitespace` | whitespace | espaço em branco |
| `compare.heading` | Table rows of the selected tokens | Linhas da tabela dos tokens selecionados |
| `compare.preview` | First {{first}} and last {{last}} of {{count}} numbers | {{first}} primeiros e {{last}} últimos de {{count}} números |
| `compare.cosine` | Cosine similarity | Similaridade de cosseno |
| `compare.identical` | Exactly identical | Exatamente idênticos |
| `compare.notIdentical` | Not identical | Não idênticos |
| `compare.maxDiff` | Largest difference | Maior diferença |
| `layers.running` | Running the model's layers… The first run also loads the model and can take longer. | Executando as camadas do modelo… A primeira execução também carrega o modelo e pode demorar mais. |
| `layers.heading` | Selected token after each layer | Token selecionado após cada camada |
| `layers.partial` | Partial run: 8 of 28 layers. The last vectors are intermediate, not the model's final output. | Execução parcial: 8 de 28 camadas. Os últimos vetores são intermediários, e não a saída final do modelo. |
| `layers.axisX.row` | Table row | Linha da tabela |
| `layers.axisX.layer` | Layer {{n}} | Camada {{n}} |
| `layers.axisY` | Cosine similarity (shown range {{min}} to 1) | Similaridade de cosseno (faixa exibida de {{min}} a 1) |
| `layers.same` | Same token: sentence A × sentence B | Mesmo token: frase A × frase B |
| `layers.reference` | Reference: different token in sentence A ({{value}}, position {{position}}) | Referência: token diferente na frase A ({{value}}, posição {{position}}) |
| `layers.noReference` | No reference: sentence A has no other token, apart from position 0, with a different ID. | Sem referência: a frase A não tem outro token, além da posição 0, com ID diferente. |
| `layers.chartLabel` | Cosine similarity of the selected token between sentence A and sentence B, for the table row and after each of the 8 layers | Similaridade de cosseno do token selecionado entre a frase A e a frase B, para a linha da tabela e após cada uma das 8 camadas |
| `layers.point` | {{state}}: cosine similarity {{value}} | {{state}}: similaridade de cosseno {{value}} |
| `layers.pointIdentical` | exactly identical | exatamente idênticos |
| `layers.pointDifference` | largest difference {{value}} | maior diferença {{value}} |
| `layers.referencePoint` | {{state}}, reference: cosine similarity {{value}} | {{state}}, referência: similaridade de cosseno {{value}} |
| `layers.undefined` | not defined | não definida |
| `layers.referenceToken` | reference token “{{value}}”, position {{position}} | token de referência “{{value}}”, posição {{position}} |
| `tooltip.cosine` | Compares the direction of the two vectors, from −1 to 1. It does not measure meaning. | Compara a direção dos dois vetores, de −1 a 1. Não mede significado. |
| `tooltip.maxDiff` | Largest difference between corresponding numbers: {{value}} | Maior diferença entre números correspondentes: {{value}} |
| `tooltip.zeroVector` | Not defined: one of the vectors has only zeros. | Não definida: um dos vetores tem apenas zeros. |
| `warning.idsDiffer` | The layers are compared only for the same token (same ID) in both sentences, so this run compared only the table rows. | As camadas só são comparadas para o mesmo token (mesmo ID) nas duas frases; por isso, esta execução comparou só as linhas da tabela. |
| `warning.positionZero` | Position 0 has nothing before it, so its vectors are the same in any sentence that starts with this token. Choose a later token. | A posição 0 não tem nada antes dela, então os seus vetores são os mesmos em qualquer frase que comece com esse token. Escolha um token posterior. |
| `warning.positionsDiffer` | The token is at position {{a}} in sentence A and {{b}} in sentence B, so the tokens before it differ too. Both can change the numbers, and this comparison cannot separate them. | O token está na posição {{a}} na frase A e {{b}} na frase B, então os tokens antes dele também são diferentes. Os dois podem mudar os números, e esta comparação não consegue separá-los. |
| `warning.selectBoth` | Select one token in each sentence, then select Run again. | Selecione um token em cada frase e acione Executar de novo. |
| `results.empty` | Choose an example or write two sentences, then select Run. | Escolha um exemplo ou escreva duas frases e acione Executar. |
| `results.stale` | Showing results for the previous text. Select Run again to use the edited text. | Exibindo resultados do texto anterior. Acione Executar de novo para usar o texto editado. |
| `results.keptPrevious` | The results below are from your last successful run. | Os resultados abaixo são da sua última execução bem-sucedida. |
| `results.errorsIntro` | The lab did not run: | O lab não foi executado: |
| `results.selectionChanged` | The selection changed: the results below are for the previous tokens. Select Run to update them. | A seleção mudou: os resultados abaixo são dos tokens anteriores. Acione Executar para atualizá-los. |
| `underTheHood.intro` | Every token, number and comparison on this page comes from the backend; the page only counts characters, keeps your selections, decides which of the three requests to send and draws the chart. The C# code reads the model's files and calculates the vectors itself, without an AI framework. RMSNorm, RoPE and MLP, below, are the technical names of steps inside a layer; this lab does not explain them. These are the files: | Todo token, número e comparação desta página vem do backend; a página apenas conta caracteres, guarda as suas seleções, decide quais das três requisições enviar e desenha o gráfico. O código em C# lê os arquivos do modelo e calcula os vetores ele mesmo, sem um framework de IA. RMSNorm, RoPE e MLP, abaixo, são os nomes técnicos de etapas dentro de uma camada; este lab não os explica. Estes são os arquivos: |
| `underTheHood.files.tokenizerLoader` | Checks the tokenizer files in the model folder and builds Qwen's tokenizer from them (Microsoft.ML.Tokenizers) | Confere os arquivos do tokenizer na pasta do modelo e monta o tokenizer do Qwen a partir deles (Microsoft.ML.Tokenizers) |
| `underTheHood.files.tokenizer` | Splits a sentence into tokens and applies LAB-006's rule for tokens that hold part of a character | Divide uma frase em tokens e aplica a regra do LAB-006 para tokens que contêm parte de um caractere |
| `underTheHood.files.reader` | Reads the safetensors file: checks the header, then reads one row of the embedding table or one tensor at its byte offset | Lê o arquivo safetensors: confere o cabeçalho e depois lê uma linha da tabela de embeddings ou um tensor na sua posição em bytes |
| `underTheHood.files.modelLoader` | Checks the model's configuration, loads the weights of the layers that run and reads the embedding table row of a token ID | Confere a configuração do modelo, carrega os pesos das camadas executadas e lê a linha da tabela de embeddings de um ID de token |
| `underTheHood.files.bf16` | Widens the stored 16-bit numbers (BF16) to 32-bit numbers (float32) for the calculation | Converte os números armazenados em 16 bits (BF16) para números de 32 bits (float32) para o cálculo |
| `underTheHood.files.model` | Runs layers 0 to 7 of the code (layers 1 to 8 on this page): RMSNorm, attention with the causal mask and RoPE, then the MLP | Executa as camadas 0 a 7 do código (camadas 1 a 8 nesta página): RMSNorm, atenção com a máscara causal e RoPE, e depois o MLP |
| `underTheHood.files.comparison` | Cosine similarity, exact identity and largest difference: calculated by the lab, not output by the model | Similaridade de cosseno, identidade exata e maior diferença: calculadas pelo lab, não produzidas pelo modelo |
| `underTheHood.files.holder` | Opens the files when first needed and loads the layers once, inside the gate that lets one calculation run at a time | Abre os arquivos quando são necessários pela primeira vez e carrega as camadas uma vez, dentro da trava que permite um cálculo por vez |
| `underTheHood.files.service` | Tokenizes again, checks the positions, runs both sentences and chooses the reference token | Tokeniza de novo, confere as posições, executa as duas frases e escolhe o token de referência |
| `errors.invalidRequest` | Invalid request. | Solicitação inválida. |
| `errors.textRequired` | Enter a sentence. | Digite uma frase. |
| `errors.textTooLong` | The sentence has {{actual}} characters; this lab accepts up to {{max}}. | A frase tem {{actual}} caracteres; este lab aceita até {{max}}. |
| `errors.tooManyTokens` | The sentence has {{actual}} tokens; this lab accepts up to {{max}}. | A frase tem {{actual}} tokens; este lab aceita até {{max}}. |
| `errors.positionOutOfRange` | The selected token no longer exists. Run again. | O token selecionado não existe mais. Execute de novo. |
| `errors.positionZeroNotAllowed` | Position 0 cannot be used to run the layers. | A posição 0 não pode ser usada para executar as camadas. |
| `errors.tokenIdsDiffer` | The selected tokens have different IDs ({{idA}} and {{idB}}). | Os tokens selecionados têm IDs diferentes ({{idA}} e {{idB}}). |
| `errors.modelFilesMissing` | The model files are missing. Follow the steps in the README to download them, then try again. | Os arquivos do modelo estão faltando. Siga os passos do README para baixá-los e tente de novo. |
| `errors.modelFilesInvalid` | The model files are invalid ({{reason}}). Download them again with the README steps. | Os arquivos do modelo são inválidos ({{reason}}). Baixe-os de novo com os passos do README. |
| `errors.operationBusy` | The model is already running for another request. Try again in a moment. | O modelo já está executando para outra solicitação. Tente de novo em instantes. |
| `errors.computationTimeout` | The calculation took longer than {{seconds}} s and was stopped. | O cálculo levou mais de {{seconds}} s e foi interrompido. |
| `errors.failed` | The lab could not complete the calculation. | O lab não conseguiu concluir o cálculo. |
| `errors.networkError` | Could not reach the local API. Try again. | Não foi possível acessar a API local. Tente novamente. |
| `errors.unknownError` | Unexpected response from the API (HTTP status {{status}}). Check that the API is running. | Resposta inesperada da API (status HTTP {{status}}). Verifique se a API está em execução. |
| `errors.field` | {{field}}: {{message}} | {{field}}: {{message}} |

Each lab keeps its own `invalidRequest`, `networkError` and `unknownError` messages, as LAB-006 does.

## API and architecture

The architecture decisions are in [ADR-010](../decisions/ADR-010.md). This section is the contract.

### Backend design

- Feature slice `src/backend/AiEngineeringLab.Api/Features/TokenEmbeddings/`, registered in `Program.cs` like the other labs. It imports nothing from other features. Candidate files (reviewers may adapt the names):
  - `TokenEmbeddingsEndpoints.cs` and `TokenEmbeddingsContracts.cs`: routes, DTOs, error codes and their HTTP mapping;
  - `TokenEmbeddingsOptions.cs`: the configuration;
  - `QwenTokenizerFactory.cs`: the tokenizer (below);
  - `SafetensorsReader.cs`: header parsing, validation, row reads and tensor reads by offset;
  - `Bf16.cs`: BF16 to float32 widening;
  - `Qwen3PartialModel.cs`: config validation, loading layers 0–7, and the calculation;
  - `ModelHolder.cs`: lazy load, publication and the gate;
  - `VectorComparison.cs`: cosine, exact equality and largest difference. It is a copy, not an import, of LAB-003's cosine. It returns `null` instead of throwing for a zero vector.
- **Tokenizer:** `BpeTokenizer.Create(new BpeOptions(vocab.json, merges.txt) { ByteLevel = true, PreTokenizer = new RegexPreTokenizer(<pattern>, specialTokens), Normalizer = <NFC>, SpecialTokens = specialTokens })` from `Microsoft.ML.Tokenizers` 3.0.0, the existing dependency. The pattern is copied verbatim from `tokenizer.json` (`pre_tokenizer.pretokenizers[0].pattern.Regex`). The model folder is validated against it at load, and a mismatch gives `MODEL_FILES_INVALID` with reason `tokenizer`. The normalizer is a feature-local NFC `Normalizer` (`tokenizer.json` declares `"normalizer": {"type": "NFC"}`). The special tokens are the 26 entries of `tokenizer_config.json` `added_tokens_decoder` (IDs 151643–151668; `tokenizer.json` lists only 22 of them). `add_bos_token` is false, so position 0 is the first token of the text. The spike built the tokenizer this way and recorded 0 mismatches against the reference (REPORT revision 3, §3). The lab re-verifies this with its own golden tests. One instance is created per loaded model folder and reused.
- **Special-token text in the input** (for example `<|endoftext|>`) is encoded as its special ID, as the library does. This is the same policy as LAB-006, documented as a limitation and covered by a test. There is no error code for it.
- **Value rule:** the same as LAB-006. `value` is the token's slice of the normalized text when decoding the ID alone gives exactly that slice; otherwise it is `null`. Because the text is NFC-normalized before encoding, offsets refer to the normalized text, and the response returns that text.
- **Valid IDs:** 0–151668 (151,643 vocabulary entries and 26 added tokens). The table has 151,936 rows (`vocab_size`); rows 151,669–151,935 are padding and are never read. The tokenizer cannot produce them, and the reader rejects them as a defensive check.
- **Rows** are read on demand with `RandomAccess` at `data_offset + id × 1024 × 2` bytes and widened to float32. The 311 MB table is never loaded whole. The table rows need no gate, and their request does not load the layers.
- **Layers 0–7** (UI layers 1–8): RMSNorm, q/k RMSNorm per head, RoPE (`rope_theta` 1,000,000, rotate-half form), grouped-query attention (16 query heads, 8 key/value heads, head dimension 128) with a causal mask, and a SwiGLU MLP. Weights stay in memory as BF16 (`ushort[]`) and are widened to float32 for the arithmetic. Each sentence is calculated separately, with no padding, batch or cache. The calculation returns the states 0–8 of every position. State 0 is the table row and state *n* is the output of layer *n*, before any final normalization.
- **Supported checkpoint:** the loader checks `model_type` `qwen3`, `hidden_size` 1024, `num_hidden_layers` ≥ 8, `num_attention_heads` 16, `num_key_value_heads` 8, `head_dim` 128, `torch_dtype` `bfloat16`, the BF16 dtype and shape of every tensor it reads, and that offsets fall inside the file. Anything else gives `MODEL_FILES_INVALID` with a `reason`. `tie_word_embeddings` is true and `lm_head.weight` is absent. The loader does not require it, because the lab has no output head. `model.norm.weight` (the final norm) is never read.
- **Platform:** BF16 widening assumes a little-endian CPU. The loader checks `BitConverter.IsLittleEndian` and fails with `TOKEN_EMBEDDINGS_FAILED` otherwise. Supported and tested: win-x64 (host) and linux-x64 (Docker). arm64 is not validated, and the README says so.

### Configuration and model files

| Key | Host default | Compose | Meaning |
|---|---|---|---|
| `TokenEmbeddings:ModelDirectory` | `../../../models/qwen3-0.6b-base` (relative to the API content root) | `/models/qwen3-0.6b-base` | Folder with the model files |
| `TokenEmbeddings:Timeout` | `00:00:50` | — | Whole Run layers request, load included |
| `TokenEmbeddings:MaxDegreeOfParallelism` | `2` | — | Threads used by one calculation |

The API refuses to start when `Timeout` is not greater than zero or `MaxDegreeOfParallelism` is below 1 (options validation at start-up, added 2026-12-15), because such values would fail every request without the lab's own error code.

- **Folder:** `models/qwen3-0.6b-base/` in the repository. It holds `README.md`, `prepare_model.mjs` and `manifest.json`, which lists the 10 files of revision `da87bfb608c14b7cf20ba1ce41287e8de496c0cd` with size and SHA-256. The downloaded files are ignored by Git. The folder always exists, so the bind mount never creates it.
- **Acquisition** (explicit learner action, like Ollama's `pull`): `node models/qwen3-0.6b-base/prepare_model.mjs` uses Node's built-in `fetch` and `crypto` with no npm packages. It downloads each file from `https://huggingface.co/Qwen/Qwen3-0.6B-Base/resolve/<revision>/<file>` into a temporary name, checks size and SHA-256, and only then renames it. It is idempotent and keeps `LICENSE` (Apache-2.0) next to the weights. No Python. The API never downloads anything. *(2026-12-22, [ADR-013](../decisions/ADR-013.md): with Docker Compose, the `model-files-init` service runs this script at every start, so the download is no longer an explicit learner action there; without Docker it still is.)*
- **Integrity:** full hashes at download only. At first use, the API checks that the required files exist (`config.json`, `tokenizer.json`, `tokenizer_config.json`, `vocab.json`, `merges.txt`, `model.safetensors`), that `model.safetensors` has the manifest's size, and the structure above. It does not re-hash 1.19 GB on each start.
- **Expected SHA-256** (checked on 2026-12-14). The model file matches the hash that Hugging Face shows for this revision; the other files were hashed from the spike's download of the same revision:
  - `model.safetensors` `cd2a512003e2f9f3cd3c32a9c3573f820bb28c940f73c57b1ddaa983d9223eba`
  - `config.json` `504a6b58c4271583724e66584b6b7698aea18450209df6b2f7582df0e89cee59`
  - `tokenizer.json` `c0382117ea329cdf097041132f6d735924b697924d6f6fc3945713e96ce87539`
  - `tokenizer_config.json` `3c04ed3ca964ea2f6b2b5faf0dc4d31aec1cb1e8b4bcf63f402d295046b422b5`
  - `vocab.json` `ca10d7e9fb3ed18575dd1e277a2579c16d108e32f27439684afa0e10b1440910`
  - `merges.txt` `8831e4f1a044471340f7c0a83d7bd71306a5b867e95fd870f74d0c5308a904d5`
  - `generation_config.json` `8c970692323e3ea0e9b8b0a4dca79388d31226e41f83c9fd6014804280ebf6e8`
  - `LICENSE` `832dd9e00a68dd83b3c3fb9f5588dad7dcf337a0db50f7d9483f310cd292e92e`

  `README.md` and `.gitattributes` are not needed. `/implement-lab` hashes them from the download if the manifest keeps them.
- **Compose:** on the `api` service, outside the `ai` profile: `./models/qwen3-0.6b-base:/models/qwen3-0.6b-base:ro` and `TokenEmbeddings__ModelDirectory`. LAB-007 needs neither Ollama nor PostgreSQL. The API starts without the model files. *(2026-12-22: the `ai` profile was removed; `model-files-init` mounts the same folder writable and fills it, [ADR-013](../decisions/ADR-013.md).)*

### Endpoints and contract

All POST, JSON camelCase, under `/api/labs/token-embeddings`. The backend tokenizes again on every request and never trusts vectors, IDs or paths from the client.

```ts
interface ModelIdentity { name: 'Qwen3-0.6B-Base'; revision: string; layersRun: 8; layersTotal: 28; dimension: 1024 }
interface Token { position: number; id: number; value: string | null }
interface Sentence { text: string /* NFC-normalized text the offsets refer to */; tokens: Token[] }

// POST /tokenize  { textA, textB }
interface TokenizeResponse { model: ModelIdentity; a: Sentence; b: Sentence; maxTokens: 32 }

// POST /compare-rows  { textA, textB, positionA, positionB }
interface CompareRowsResponse {
  model: ModelIdentity;
  tokenA: Token; tokenB: Token;
  previewA: number[]; previewB: number[];   // first 8 float32 components, as JSON numbers (round-trip)
  tailA: number[]; tailB: number[];         // last 3 float32 components (added 2026-12-15)
  cosine: number | null; zeroVector: boolean;
  exactlyIdentical: boolean; maxAbsDifference: number;
}

// POST /run-layers  { textA, textB, positionA, positionB }
interface RunLayersResponse {
  model: ModelIdentity;
  tokenA: Token; tokenB: Token; reference: Token | null;  // reference position is in sentence A
  states: Array<{
    state: number;                       // 0 = table row, 1..8 = after layer n
    cosine: number | null; exactlyIdentical: boolean; maxAbsDifference: number;
    referenceCosine: number | null;      // null when there is no reference or a zero vector
  }>;
}
```

The responses carry summaries and the first 8 and last 3 numbers of each row, not whole vectors. EXP-007 verifies equality through `exactlyIdentical`, which the backend computes from the full float32 vectors, and through the backend tests that check it. There is no diagnostic endpoint.

### Validation and errors

The existing problem details (`LabProblems`). The frontend localizes from `code` and `parameters`.

| HTTP | Code | Endpoints | Field / parameters |
|---|---|---|---|
| 400 | `INVALID_REQUEST` | all | malformed or oversized body (1 MiB) |
| 400 | `TEXT_REQUIRED` | all | `textA` / `textB` |
| 400 | `TEXT_TOO_LONG` | all | field, `max` 400, `actual` |
| 400 | `TOO_MANY_TOKENS` | all | field, `max` 32, `actual` |
| 400 | `POSITION_OUT_OF_RANGE` | compare-rows, run-layers | `positionA` / `positionB`, `max` |
| 400 | `POSITION_ZERO_NOT_ALLOWED` | run-layers | `positionA` / `positionB` |
| 400 | `TOKEN_IDS_DIFFER` | run-layers | `idA`, `idB` |
| 409 | `MODEL_FILES_MISSING` | all | `files` (names only) |
| 409 | `MODEL_FILES_INVALID` | all | `reason`: `config`, `tokenizer`, `header`, `dtype`, `shape`, `offset`, `size` |
| 409 | `OPERATION_BUSY` | run-layers | — |
| 504 | `COMPUTATION_TIMEOUT` | run-layers | `seconds` |
| 500 | `TOKEN_EMBEDDINGS_FAILED` | all | — (logged without the learner's text) |

- `MODEL_FILES_MISSING` comes from Tokenize too: there is no data package for the Qwen tokenizer, so the tokenizer exists only when the model folder does. 409 matches LAB-004/005's `CORPUS_MISSING`.
- `COMPUTATION_TIMEOUT` uses a new `LabProblems.Timeout(title, error)` helper (504, server type) with a problem body and a known code. `labApi.ts` treats a 504 as a network error only when it carries no known code, so this error stays localized.

### Concurrency, loading and timeout

- **Gate:** one feature-local `OperationGate` (a copy of LAB-005's pattern; no lock shared between labs). Only Run layers takes it, and the lazy load happens inside it. A concurrent request, including a second first request during the load, gets `OPERATION_BUSY` at once. Tokenize and Compare table rows take no gate. They use the thread-safe tokenizer and positional reads, and they need only the files, not the loaded layers.
- **Lazy load:** the first Run layers request reads and validates the files and loads layers 0–7 (about 240 MiB of BF16 weights, from the size of the tensors). The model is published only when the load is complete. A failure or cancellation discards the partial model, and the next request starts over. The model then stays loaded until the API stops. There is no unload, forced GC, progress job or fixed-output fallback. Nothing is loaded at start-up. ADR-009 background jobs are not used because the load is bounded and is part of one request.
- **Timeout:** `TokenEmbeddings:Timeout` (50 s) covers the whole Run layers request, load included. The default nginx proxy limit is 60 s (no `proxy_read_timeout` is set), so the API answers before the proxy does. The 45 s limits of LAB-003–005 cover HTTP calls to Ollama; this limit covers in-process CPU work, so the values differ on purpose. If `/implement-lab` measures a cold load in Docker that does not fit this budget on the maintainer's machine, it stops and reports. It does not raise this limit or any other lab's limit to hide the problem.
- **Cancellation:** the request's token (client disconnect) and the timeout are checked between layers, heads and matrix row blocks. The gate is released only after the calculation has actually stopped, so an abandoned calculation never overlaps a new one. A disconnected client needs no response.
- **Contention:** the calculation uses `MaxDegreeOfParallelism` threads (default 2) and can slow the Ollama-backed labs while it runs. That is a documented limitation, not a cross-lab lock (see [Limitations](#limitations)).

### Changes to earlier labs and documents

- **LAB-006 About text** (`tokenization.json` and the LAB-006 specification, with a dated refinement note there). The LAB-006 tests that check these sentences change with them:
  - en-US, part 2, replacing "how a model learns to produce text and how it generates answers are planned for later labs of this module." with "how a model represents tokens internally and how it generates answers are planned for later labs of this module."
  - en-US, last sentence, replacing "The next lab, LAB-007 Token Embeddings, is planned to investigate that question." with "The next lab, LAB-007 Token Embeddings and Contextualization, investigates that question."
  - pt-BR, part 2, replacing "como um modelo aprende a produzir texto e como ele gera respostas serão tratados em labs futuros deste módulo." with "como um modelo representa os tokens internamente e como ele gera respostas serão tratados em labs futuros deste módulo."
  - pt-BR, last sentence, replacing "O próximo lab, LAB-007 Token Embeddings, está previsto para investigar essa pergunta." with "O próximo lab, LAB-007 Token Embeddings and Contextualization, investiga essa pergunta."
  - No other LAB-006 change. Historical records keep their wording.
- **App:** `src/frontend/src/app/labs.ts` gets the LAB-007 entry in Module 02, with route `/labs/token-embeddings`, and the module tests change accordingly. Frontend feature `src/frontend/src/features/token-embeddings/`, namespace files `tokenEmbeddings.json`.
- **Documents:** README (model download, run and test commands, opt-in tests, memory note), `docs/architecture.md` (the slice, and model files next to the "Datasets" rules, per ADR-010), `compose.yaml` comments, `.gitignore` (downloaded model files).
- **Roadmap:** already updated by this review ([Restructuring of Module 02 on 2026-12-14](../roadmap.md#restructuring-of-module-02-on-2026-12-14)).

## Acceptance criteria

1. **Layout:** subtitle; the About text in three continuous parts with the two labelled figures in part 1 (the attention weights labelled as illustrative); exactly the Experiment and Under the hood cards; body-size text everywhere except headings and highlighted values; the same conventions as LAB-006.
2. **Tokens:** two free-text inputs in either locale, bounded at 400 characters and 32 tokens per sentence, with visible counts and no silent truncation, and an Example select box with four checked pairs whose tokens are preselected. Real Qwen IDs, values and positions are shown, repeated tokens can be selected by position, and partial-character tokens follow LAB-006's convention. The defaults, the examples and the figure's IDs and positions pass their test.
3. **Table rows:** one Run compares two selected tokens with any IDs and positions (including 0) and shows IDs, positions, the first 8 and last 3 of the 1,024 numbers, the cosine similarity, exactly identical or not, and the largest difference in a tooltip. This works without loading the layers. Two different tokens with close IDs show different rows (a backend test, with the pair chosen and recorded from the tokenizer before the vectors are looked at).
4. **Layers:** the same Run runs the layers only for the same ID at positions ≥ 1, and shows the reason otherwise. It shows the partial-run label and a chart of the 9 states with the same-token line (exact identity in the tooltips) and the reference line chosen by the deterministic rule, or the no-reference note. A position mismatch shows its warning and still runs.
5. **Causal checks** (backend tests on the tiny checkpoint, and opt-in on the full model): state 0 is exactly identical for the same ID; with the same prefix and a different suffix, every state of the target is exactly identical; with a different prefix, at least one state differs in the registered cases. These are structural checks of this implementation.
6. **States:** localized empty, loading (with the first-load note), out-of-date, warnings, `MODEL_FILES_MISSING`/`INVALID`, `OPERATION_BUSY`, `COMPUTATION_TIMEOUT`, validation and network errors. A failure keeps the previous result, marked as such. No fixed or simulated result replaces a live one.
7. **Locale:** switching language changes only the presentation. It keeps both texts, the selections, the results and the errors, and sends no request. Numbers use the locale's format; IDs, token values and the model name do not change.
8. **Backend:** the API starts and the other labs work without the model files. The weights are never downloaded by the API, only layers 0–7 are kept in memory, and the table is read by row. There are no cross-feature imports and no new NuGet package. LAB-001–006 tests and behaviour do not change, apart from the LAB-006 text above.
9. **Parity claim:** the About sentence "Its results are compared with the model's reference implementation in the lab's tests" ships only after the opt-in full-model parity test has passed, with its result (date, machine, tolerances) recorded in this specification. Otherwise `/implement-lab` removes the sentence from both locales and reports it.
10. **Documentation:** Under the hood links to existing backend files and functions only, and the README has verified download, run and test commands.

## Tests

### Backend (default CI: no model download, no Python)

- **Committed fixtures** in `src/backend/AiEngineeringLab.Tests/Fixtures/TokenEmbeddings/`:
  - `qwen3-tokenizer/`: `vocab.json`, `merges.txt`, `tokenizer.json`, `tokenizer_config.json`, `config.json` and `LICENSE` (Apache-2.0) from the pinned revision, about 11.5 MB, with a README that names their source and revision. These let the tokenizer, defaults and figure tests run in CI.
  - `golden-tokens.json`: IDs produced by Hugging Face `tokenizers` at the pinned revision for about 30 cases: en, pt (accents, NFC and NFD input), emoji and partial characters, repeated pieces, spaces and line breaks, digits, code, and special-token text. Generated offline. The generator script and its pinned versions are committed next to it.
  - `tiny-qwen3/`: a randomly initialized Qwen3-architecture checkpoint (for example hidden 64, 4 heads, 2 key/value heads, head dimension 16, intermediate 128, vocabulary 512, **3 layers**, the same `rope_theta`, `tie_word_embeddings` true), saved as BF16 safetensors (well under 1 MB). It comes with the hidden states that PyTorch/transformers produces for a few ID sequences. The lab code runs it with a layer count of 2, so no comparison touches the last entry of `hidden_states`, which may be normalized. The generator script, its seed and the pinned versions are committed (reference image: torch 2.15.0+cpu, transformers 4.57.6, as in the spike). Python is needed only to regenerate the fixture.
- **Unit tests:** tokenizer against the golden IDs; the regex check against `tokenizer.json`; special-token text; the value rule and NFC offsets. Reader tests: malformed or truncated headers, offsets out of range, wrong dtype or shape, padding rows rejected, missing tensors, `lm_head` not required. BF16 widening (including subnormal, ±0, ±infinity and NaN bit patterns). Vector comparison: identical vectors, a zero vector (`null`, `zeroVector`) and sign changes. Reference rule: before, after, none, position 0 excluded, repeated IDs.
- **Calculation tests:** tiny checkpoint against the PyTorch states for every position and state, with a per-position tolerance on the relative maximum difference (≤ 1e-5) and an absolute bound, not cosine alone. The causal checks of criterion 5. Repeated runs give exactly identical results on the same machine.
- **Integration tests:** missing folder or single files (`MODEL_FILES_MISSING` from all endpoints) with the API still starting; invalid files; oversized input; mismatched IDs; position 0; out-of-range positions; concurrent first requests (each answers 200 or `OPERATION_BUSY`, at least one 200, and the gate is free afterwards); busy while the gate is held; timeout (a one-tick timeout, so the load is cancelled; the gate is released and nothing stays loaded); a client that disconnects after its request has arrived, during the first load and during the layer calculation of a loaded model (the handler's own branch answers with no body, the gate is free afterwards and a retry succeeds; a mutation check on 2026-12-15 confirmed that the test fails without that branch); a request cancelled before it is sent; invalid options stopping the API at start-up; recovery from a failed load. There is no separate shutdown test. *(Updated on 2026-12-15 to describe the tests as they are.)* The figure and the defaults are checked against the committed tokenizer.
- **Opt-in tests** (local only, never in CI; environment variable `AI_LAB_QWEN3_MODEL_DIR` pointing to the downloaded folder; reported as skipped, not passed, when it is unset): golden IDs and `tokenizer.json` regex on the real files; full-model parity for states 0–8 at every position of the parity prompts, against reference states generated offline at the pinned revision, with per-position relative and absolute tolerances (the spike observed a relative maximum difference ≤ 3.5e-6 for its full native model, REPORT revision 3 §1; the lab's own result is recorded when the test runs); the causal checks on the real model; the R1 row pair. The tests do not assert bitwise parity across CPUs.

### Frontend

Both locales; translation parity; the UI copy table against the JSON files; the example select box and its preselected tokens; one Run sending the three requests in order, and stopping after the table rows for different IDs; the step status line, a second click ignored and the tokens read-only while tokenizing; a failed row comparison (no layers request, no "previous run" note); position 0 stopping after the table rows; an unexpected error reported as UNKNOWN_ERROR; the request aborted when the page closes; the reference token in the reference points' names; examples recognised in either language after a switch; selection kept on the same texts and the selection-changed note; selection by pointer and keyboard; partial-character display; the Run states; warnings and the reasons the layers are not compared; the chart with one marker for all points, the reference line and the no-reference note, and its accessible description; tooltips that also open on focus; out-of-date and kept-previous states; every error code; locale switch keeping state with no new request; the labels, tokens and structure of both figures (table rows, the empty layer box, symbolic vectors, the attention weights as numbers and fills), and the sentence pair quoted in part 3. The frontend does no vector math: it formats values returned by the API.

### Manual and release checks (outside this specification's acceptance)

Manual bilingual evaluation by the maintainer; a cold and a warm Run in Docker on the maintainer's machine against the 50 s budget; memory of the `api` container after load; running LAB-007 while LAB-003/005 are used, with the result recorded as a limitation. These belong to `/refine-lab`, `/review-lab` and `/prepare-release`. Pre-registering fixtures belongs to EXP-007.

## Limitations

- Only 8 of 28 layers run. The last vector shown is intermediate, not the model's final output. Nothing here shows what the remaining layers do.
- One model and checkpoint, BF16 weights calculated in float32 by a simplified reimplementation. Results can differ slightly on other CPUs; arm64 is not validated.
- Cosine similarity compares directions, not meaning. In the spike's pre-registered test (REPORT revision 3, §5.1), the vectors of en " bank" separated by sense in most states, but pt " banco" did not separate in any state, and en/pt " virus" only weakly. The lab therefore makes no claim about grouping by meaning.
- Position and tokenization confound comparisons: the same word can be split differently, and in a causal model a token at a different position also has different tokens before it, so the lab cannot separate the effect of the position from the effect of those tokens (the `position` example and its warning say so).
- **Memory:** after the first Run layers, the `api` process keeps layers 0–7 (about 240 MiB of weights, plus working memory) until the API stops (`docker compose restart api`). No memory limit is set on `api`; ADR-010 records why. The model files take 1.2 GB on disk, although only part of them is loaded.
- **CPU sharing:** while a calculation runs, it competes for the CPU with Ollama. In the spike (REPORT revision 3, §5.7, full-model passes back to back, a throttled laptop), Ollama-backed labs slowed about tenfold and two LAB-003 requests hit their 45 s limit. This lab's parallelism bound and single gate reduce but do not remove that effect. There is no cross-lab lock.
- The spike's later phases (partial-model parity, in-API measurements) were run, but their report was not kept, so none of their numbers are used here.

## Under the Hood

The card lists these backend files and functions (`TokenEmbeddingsLabPage.tsx`, `sourceFiles`); no frontend files and no request/response JSON. The intro says that the page only counts characters, keeps the selections, decides which of the three requests to send and draws the chart, and that RMSNorm, RoPE and MLP are not explained in this lab.
- [`QwenTokenizerLoader.cs`](../../src/backend/AiEngineeringLab.Infrastructure/Files/Qwen3/QwenTokenizerLoader.cs): `QwenTokenizerLoader.Load`.
- [`QwenTokenizer.cs`](../../src/backend/AiEngineeringLab.Domain/TokenEmbeddings/QwenTokenizer.cs): `QwenTokenizer.Encode` (named `QwenTokenizerFactory` in the plan).
- [`SafetensorsReader.cs`](../../src/backend/AiEngineeringLab.Infrastructure/Files/Qwen3/SafetensorsReader.cs): `SafetensorsReader.Open`, `SafetensorsReader.ReadBf16Row`.
- [`Qwen3ModelLoader.cs`](../../src/backend/AiEngineeringLab.Infrastructure/Files/Qwen3/Qwen3ModelLoader.cs): `Qwen3ModelLoader.Load`, `Qwen3ModelLoader.ReadEmbeddingRow`.
- [`Bf16.cs`](../../src/backend/AiEngineeringLab.Domain/TokenEmbeddings/Bf16.cs): `Bf16.ToSingle`.
- [`Qwen3PartialModel.cs`](../../src/backend/AiEngineeringLab.Domain/TokenEmbeddings/Qwen3PartialModel.cs): `Qwen3PartialModel.Run`, `Qwen3PartialModel.CausalAttention`; the card says that code layers 0–7 are page layers 1–8.
- [`VectorComparison.cs`](../../src/backend/AiEngineeringLab.Domain/TokenEmbeddings/VectorComparison.cs): `VectorComparison.Compare`, identified as lab calculations, not model outputs.
- [`ModelHolder.cs`](../../src/backend/AiEngineeringLab.Infrastructure/Files/Qwen3/ModelHolder.cs): `ModelHolder.GetOrLoadModel` (lazy load inside the gate).
- [`TokenEmbeddingsUseCase.cs`](../../src/backend/AiEngineeringLab.Application/UseCases/TokenEmbeddings/TokenEmbeddingsUseCase.cs): `TokenEmbeddingsUseCase.Tokenize`, `TokenEmbeddingsUseCase.CompareRows`, `TokenEmbeddingsUseCase.RunLayers`.
- [`TokenEmbeddingsValidator.cs`](../../src/backend/AiEngineeringLab.Application/UseCases/TokenEmbeddings/TokenEmbeddingsValidator.cs): `TokenEmbeddingsValidator.ValidateCounts`, `TokenEmbeddingsValidator.ValidateSelection`.
- [`SentenceTokens.cs`](../../src/backend/AiEngineeringLab.Domain/TokenEmbeddings/SentenceTokens.cs): `SentenceTokens.ReferenceFor`.

## Implementation notes (2026-12-14)

Implemented with `/implement-lab LAB-007` on 2026-12-14. At the start, the maintainer confirmed the About text, the figure, the UI labels and the four LAB-006 sentences without changes, approved a temporary pinned Python reference image to generate the test fixtures, and chose the real download with the new script.

**Deviations and clarifications** (none changes a requirement):
- **Interface:** since 2026-12-24 ([ADR-021](../decisions/ADR-021.md)), the runner uses `ModelHolder` through `IModelHolder`. Since 2026-12-25 ([ADR-022](../decisions/ADR-022.md)) the code is in one project per layer, the runner is `TokenEmbeddingsUseCase`, and both `IModelHolder` and `ModelFilesException` are next to it.
- **File names:** the tokenizer lives in `QwenTokenizer.cs` (planned as `QwenTokenizerFactory`); the runner is `TokenEmbeddingsRunner.cs` (now `TokenEmbeddingsUseCase.cs`); `ModelFilesException.cs` carries the stable reasons. `ModelSpec` (in `TokenEmbeddingsOptions.cs`) holds the supported checkpoint shape; tests replace it with the tiny checkpoint's shape. *(2026-12-23, [ADR-016](../decisions/ADR-016.md): the files are now in `Endpoints/`, `Application/`, `Domain/` and `Infrastructure/`; `ModelSpec` has its own file; reading the model folder moved from `Qwen3PartialModel` and `QwenTokenizer` to `Qwen3ModelLoader` and `QwenTokenizerLoader`.)*
- **Translation keys:** error keys are camelCase (`errors.modelFilesMissing`, not `errors.MODEL_FILES_MISSING`), as in every other lab. Keys added at implementation: `input.countUnknown`, `compare.running`, `compare.heading`, `layers.heading`, `layers.runningShort`, `layers.chartLabel`, `layers.point*`, `layers.referencePoint`, `layers.undefined`, `tokens.listLabel`, `tokens.selected`, `tokens.whitespace`, `warning.selectBoth`, `results.errorsIntro`, `figure.description`, `figure.sentence`, `figure.token`, `underTheHood.*` and `errors.field` (names the sentence a field error belongs to). `layers.identicalMarker` has no ■: the legend draws the square in the series color. The UI copy table above was regenerated from the JSON files.
- **Tokenize** preselects the target token when the two texts are the default sentences of either language, so Run layers works at once; otherwise nothing is selected.
- **The chart** is HTML positioned over an SVG (lines and gridlines), so text keeps the body size and markers keep their size. It has a minimum width of 34rem and scrolls sideways on narrow phones (the About figure stacks instead). Colors: categorical slots 1 and 2 of the dataviz reference palette (`#257de0`, `#f47230`), validated with its script (CVD separation ΔE 26.6). The orange is below 3:1 on white, so the reference line is also dashed, named in the legend, and every point has a tooltip. Each line is one Tab stop; the arrow keys move between its points.
- **BF16 widening** is done in blocks (`Vector.Widen` and a 16-bit shift), tested bit for bit against value-by-value widening for every 16-bit pattern.
- **Fixtures:** the committed tokenizer files take 11.5 MB; the tiny checkpoint 291 KB (random weights scaled to 0.2 and norms 1 ± 0.1, larger than the default initialization, so every layer changes the vectors visibly); `full-reference.bin` 2.3 MB (10 cases, 63 positions), committed so that the opt-in test needs no Python. `.gitattributes` keeps them byte for byte.
- **`LabProblems.Timeout`** (504, server type) was added as planned.
- **Host runs in Debug are too slow** (see the verification below): the README tells learners to run the API with `-c Release` outside Docker. The default run command of the other labs was not changed; whether to change it is the maintainer's decision.
- During implementation, a `git stash` run by mistake moved the tracked changes aside for a moment. They were restored at once with `git stash pop`, and the stash list is empty. No content was lost.

**Verification on 2026-12-14** (Windows 11, Intel i5-1334U reporting 1.3 GHz, .NET SDK 10.0.402, Node.js 24.22.1; Docker Desktop with an 8 GB VM):
- `node models/qwen3-0.6b-base/prepare_model.mjs`: downloaded the 8 files from Hugging Face; every size and SHA-256 matched the manifest (exit 0).
- Backend, `dotnet test src/backend/AiEngineeringLab.slnx`: 545 passed, 17 skipped (opt-in tests of LAB-003 to LAB-007), 0 failed.
- Opt-in, with `AI_LAB_QWEN3_MODEL_DIR` set: 4 passed. **Parity (criterion 9):** 63 positions × 9 states compared with the PyTorch/transformers reference at the pinned revision (eager attention, float32); worst max|diff| / max|reference| 2.07 × 10⁻⁶, worst max|diff| 3.42 × 10⁻³, within the tolerance of 10⁻⁵ relative plus 10⁻⁴ absolute per position. The About sentence about the comparison therefore stays. The causal checks held on the real model. IDs 6073 and 6074 have different rows (cosine 0.136).
- Frontend, in `src/frontend`: `npm run lint` 0 warnings, `npm run typecheck` and `npm run build` exit 0 (the build prints Vite’s chunk-size advice; whether it appeared before this lab was not checked), `npx vitest run --maxWorkers=2`: 20 files, 628 tests passed. A run with the default number of workers on this throttled laptop had 3 time-outs in other labs’ tests, which passed when run again with 2 workers. On this machine Vitest also needs the drive letter in upper case (`C:\...`); started from `c:\...` it fails to find its suites.
- End to end, host, Release build: Tokenize, Compare table rows and Run layers answered 200. Run layers of the default sentences took 7.3 s the first time (load included) and 0.5–1.4 s after; a 29-token pair took 2.9–6.6 s (the CPU was throttled for the later runs); a second request during a calculation got 409 `OPERATION_BUSY`; the API process used 453 MiB (peak 466 MiB) after the load. In a Debug build the same 29-token pair took 37–50 s and twice reached the 50 s limit (504 `COMPUTATION_TIMEOUT`).
- End to end, Docker Compose (no profile; through nginx on 127.0.0.1:8080): the page answered 200; the first Run layers took 7.6 s (load included), later ones 0.4–1.3 s; the 29-token pair 22.7 s the first time and 8.4 s the second; the `api` container used 376 MiB after the load. The cold run fits the 50 s budget on this machine. These Docker numbers were measured before the BF16 widening was changed to blocks (bit-identical results). After that change the image was rebuilt and measured again, with the CPU at 1.3 GHz: right after the build, a direct API call that loaded the tokenizer and the layers together answered 200 in 50.1 s, at the limit; after restarting the `api` container, the first Tokenize took 6.2 and 12.4 s (it loads the tokenizer) and the first Run layers after it 18.3 and 19.1 s (it loads the layers); a later Run layers took 2.5 s; the container used 334 MiB. The page always tokenizes before Run layers, so a learner meets the second case, but the margin to the 50 s limit is small on this throttled machine. The limit was not raised; whether to raise it, or to load the layers with the tokenizer, is left to the maintainer’s evaluation.
- These timings come from one throttled laptop; they are not benchmarks and not EXP-007 results. Linux and Windows results differ in the last digits (for example a reference cosine of 0.5377933654913243 in Docker and 0.5377934308567804 on the host), as the specification expects.

**Not verified:** the page in a real browser (phone layout, tooltips, keyboard use and screen reader output were checked only by the component tests in jsdom); arm64; a calculation while LAB-003 to LAB-005 use Ollama (contention); behaviour with less memory than this machine.

## Refinement of 2026-12-14

Feedback from the maintainer's manual evaluation (`/refine-lab LAB-007`): the educational content was unclear, more concerned with clarifying non-intuitive details than with teaching; it did not say why a language model needs these operations or how they connect to the rest of Module 02; the figure was not intuitive. After the plan, the maintainer chose the "problem + analogy" narrative, the two-track figure and keeping the default sentences, and asked to develop the attention example further, with a figure if needed.

**Changes (educational content and figures only; no change to the API, the algorithm, the controls or the chart):**
- **About text** rewritten in both locales (see [About this lab](#about-this-lab-beginner-ui-copy)). Part 1 opens with LAB-006's "bank" example and the reason a model needs these numbers (it predicts the next token from the earlier ones), then the two steps: the **embedding table** (like a dictionary entry: always the same) and the **layers** with **attention** (like understanding a word through what has been read). A new paragraph explains attention with an example ("The savings bank closed" / "O gerente do banco saiu"). Part 3 lists three short checks, including a new sentence pair whose only difference comes after the token. The edge cases (position 0, rounding to 1, the reference line, different positions) left the text: the Experiment card already explains them in its warnings and legend at the moment they apply.
- **Figure 1** (two tracks) replaces the earlier figure; **Figure 2** (attention) is new. See [Figures](#figures-fixed-examples).
- `aboutExamples.json` gained the token lists of both sentences, the attention sentence and the sentence pair; `TokenEmbeddingsAboutExamplesTests` checks them with the lab's tokenizer. The default sentences, IDs and positions did not change.
- Translation keys: `about.introduction.p3` added; `figure.description`, `figure.sentence`, `figure.token`, `figure.row` and `figure.after` replaced by `figure.tracks.*` and `figure.attention.*` (`figure.label` kept). The subtitle did not change.
- The two Microsoft Learn sources were rechecked on 2026-12-14 for the new statements (see [Sources](#sources)).

The verification of this refinement is reported to the maintainer with the actual commands and results; the manual check of the page in a browser (both figures on a wide screen and on a phone) is the maintainer's.

## Refinement of 2026-12-15

Feedback from the maintainer's manual evaluation (`/refine-lab LAB-007`): the educational content improved, but the figures needed changes. The embedding table should look like a real table, with the token of both sentences pointing to its row and the other rows showing only an ID. "After the layers" said little about what happens: it should show which vectors go into layer 1, drawn as an empty column, and which come out. The attention figure should use a colour gradient and numbers, centred. The experiment should offer a series of examples, with the same token preselected in both sentences, and one button that tokenizes, compares the table rows and runs the layers at once. The chart cut the label "1.0", and exact identity needed no special symbol. The row comparison should also show the last 3 numbers.

The feedback asked the figure to show vectors "converging to a higher cosine similarity". The lab shows the opposite for the same token in two sentences: the rows are identical (cosine 1) and the vectors after the layers can differ (cosine below 1). The maintainer approved the version that matches the lab, with symbols and no numbers in the vectors, keeping the selection for the learner's own sentences until the next Run, and the four examples below.

**Changes:**
- **Figure 1:** stage 2 is an HTML table (rows 0, 1, ⋮, ID − 1, ID, ID + 1, ⋮, 151935) with a pointer from the token of both sentences to its row; stage 3 shows, per sentence, the rows of every token going into an empty "Layer 1" box and new vectors coming out, written with symbols, and two sentences about the cosine similarity going in (1) and coming out (can fall below 1). See [Figures](#figures-fixed-examples).
- **Figure 2:** centred; every weight is a box filled with a gradient, a number and a word; a gradient scale. The weights are illustrative and stored in `aboutExamples.json`.
- **Experiment:** an Example select box with four checked pairs per locale (`prefix`, `suffix`, `position`, `different`), the tokens preselected; one **Run** button that sends `tokenize`, `compare-rows` and, when it applies, `run-layers`; "Load default sentences", "Tokenize", "Compare table rows" and "Run layers" removed. A new selection on the same texts is kept and a note says the results are for the previous tokens. See [Inputs and parameters](#inputs-and-parameters) and [Layout and interaction](#layout-and-interaction).
- **Table rows:** the last 3 numbers of each row are shown after the first 8. API: `compare-rows` gained `tailA` and `tailB` (additive; `TailLength` in `CompareRowsResponse`).
- **Chart:** a single marker for all points (exact identity stays in the tooltips and accessible names); room above the plot so the label "1.0" and the markers at 1 are no longer cut by the horizontal scroll area.
- **About text:** part 3 now describes the examples and the Run button (both locales). The other parts and the subtitle did not change.
- **Translation keys:** added `examples.*`, `run.*`, `results.selectionChanged` and `figure.tracks.{lookup, tableId, tableNumbers, tableReadBy, pointer, toLayers, input, layer, output, repeat, inputSame, outputDiffer}`; removed `input.defaults`, `input.tokenize`, `input.tokenizing`, `compare.run`, `compare.running`, `compare.dimension`, `layers.run`, `layers.runningShort`, `layers.identicalMarker` and `figure.tracks.{row, same, vector, from, differ}`; reworded the keys that named the old buttons. The UI copy table was regenerated.
- **Tests:** `TokenEmbeddingsAboutExamplesTests` checks the examples, the attention weights and the number of table rows (the suffix-pair test became the `suffix` example check); the endpoint test checks `tailA` and `tailB`; the frontend tests cover the new flow and figures.
- No new technical claim and no new source: the figures restate the text, and the illustrative weights are labelled as before.

The verification of this refinement is reported to the maintainer with the actual commands and results; the manual check of the page in a browser (figures on a wide screen and on a phone, the Run flow) is the maintainer's.

## Review fixes of 2026-12-15

*Re-review (2026-12-15, after these fixes, with [ADR-011](../decisions/ADR-011.md) applied):* the earlier findings were confirmed fixed. Two more were fixed in the same cycle: two pt-BR messages still said "Clique em Executar", and the client-disconnect test first cancelled while the request body was read, before the handler ran (now rewritten and checked by a mutation test). The re-review also found new medium and low findings. The maintainer accepted the lab without fixing them and decided not to run another review (2026-12-15). They are known limitations of v0.8.0:

- **Medium.** Part 2 calls the reference "the model’s original code"; more precisely, it is the implementation of this model in the Transformers library, and the real-model comparison is an opt-in test.
- **Medium.** A chart point can read "1" (7 significant digits) next to a largest difference that is not 0, with no note about rounding; the chart does not explain "largest difference".
- **Low (content).** The "B" of 0.6B is not explained in pt-BR. `·` is both a separator ("ID … · position …") and LAB-006’s space marker. The reference token in the legend and tooltips does not use the `·` marker, and a partial-character token is quoted. The reason position 0 is never the reference is not given. "Causal mask" (Under the hood) is not explained. The selection hint says "tap" and does not mention the arrow keys. A few older lines of this specification were not updated, and two statements lack a row in the Statements table.
- **Low (code).** A timeout under 1 s would be reported as "0 s" (the default is 50 s). The token picker has no visual read-only state while tokenizing, and the arrow keys can scroll the page then. Screen readers can read each figure’s description twice. The attention weights in `figure.attention.description` are not checked against `aboutExamples.json` by a test. `Math.Max(1, …)` in `TokenEmbeddingsService` is redundant after the options validation.

Findings of `/review-lab LAB-007` (architecture and educational reviewers, sources checked) fixed with `/refine-lab`. The maintainer also decided that the labs target desktop browsers and phones are not supported ([ADR-011](../decisions/ADR-011.md)); CLAUDE.md, `.claude/rules/frontend.md`, the `/review-lab` skill and the educational-reviewer agent were updated, and the phone-layout finding was closed without a change.

**Content:** the `position` example and `warning.positionsDiffer` no longer say that the position alone changes the numbers: a different position also means different tokens before it, and the example cannot separate the two. `warning.positionZero` says that position 0's vectors are the same in any sentence starting with that token (they do change from layer to layer). Figure 1 ends its table at the last valid ID (151668) and says "In this lab, layers 2 to 8 (of the model's 28)", and recalls the `·` convention. Figure 2 says "attention's part of the new vector" and its caption says that the model calculates 16 sets of weights per layer and that a layer has other steps. Part 2 of the About text explains 0.6B and the reference implementation; part 3 names the **Reference** line and says what goes from −1 to 1. The model identity says "file version" instead of "revision"; the largest difference is a plain decimal, not scientific notation; the Under the hood intro says that the page decides which requests to send and that RMSNorm, RoPE and MLP are not explained. In pt-BR, "clique em Executar" became "acione Executar".

**Behaviour and accessibility:** the tokens are read-only while a run tokenizes, so a click is not silently overwritten; an unexpected error is reported as `UNKNOWN_ERROR`; the example select box and its hint recognise an example of either language, as Run does; the ✓ sentence appears only when a token is selected in each sentence; both figures start with their "Fixed example" label, which is their accessible name, and the long description is their accessible description; the largest-difference button is named "Largest difference"; the reference points' names include the reference token.

**Backend and tests:** options validation at start-up (`Timeout` > 0, `MaxDegreeOfParallelism` ≥ 1); the row test checks the first 8 and last 3 numbers bit for bit against the row; a client that disconnects after its request has arrived is tested during the first load and during the layer calculation (status 200 with no body from the handler's branch, the gate released, nothing left loaded by a cancelled load, a later request succeeds; the test fails when that branch is removed); the figure's last row is checked against the tokenizer; new frontend tests for the Run chain.

The new statements and their sources are in the [Statements](#statements-in-the-ui-and-where-they-come-from) table; the model card was rechecked on 2026-12-15 ("Number of Parameters: 0.6B").

## Sources

Checked on 2026-12-14 unless stated otherwise.

| Source | Supports | Does not support |
|---|---|---|
| Microsoft Learn, [Fundamentals of generative AI — Large language models](https://learn.microsoft.com/en-us/training/modules/fundamentals-generative-ai/3-language-models) | "we assign each token a vector"; "Initially, the token vector values are assigned randomly"; vectors learned as the model "is exposed to larger volumes of text"; "positional encoding that indicates where the token appears in the sequence"; an attention layer "considers each token in turn, within the context of the sequence"; "masked attention; in which the tokens after the current token are ignored"; *(rechecked 2026-12-14 for the refinement)* "The attention layer examines each token in turn, and determines how it's influenced by the tokens around it"; the example where "heard" and "dog" "will be assigned more weight than "I" or "a"" for "bark"; prediction with attention over "the tokens that *precede* the token we're trying to predict" ("When my dog was a ..." → "puppy") | It describes a simplified Transformer with encoder and decoder blocks; it does not say "decoder-only" or name Qwen. The page calls its description "greatly simplified". |
| Microsoft Learn, [Understand tokens](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/understanding-tokens) (page updated 2026-03-26) | "The model assigns an embedding to each token"; "the learned embeddings of the individual tokens"; the vocabulary and an ID per unique token | It does not describe the ID as a row index, or attention, layers or position. |
| Microsoft Learn, [How generative AI and LLMs work](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/how-genai-and-llms-work) (page updated 2026-03-13) | Prediction "based on the preceding tokens"; during training the model "ignores all tokens after the one currently being considered"; *(rechecked 2026-12-14 for the refinement)* "The goal is to predict the next token in the sequence based on the preceding tokens"; "The output is built one token at a time"; *(rechecked 2026-12-15)* "The model assigns a weight to each token in the existing sequence, representing its relative influence on the next token" | It does **not** say that a token's representation changes with context; it is not cited for that. |
| Microsoft Learn, [Use Microsoft.ML.Tokenizers](https://learn.microsoft.com/en-us/dotnet/ai/how-to/use-tokenizers) (checked by the spike on 2026-12-13, not rechecked) | Library and tokenizer construction | Qwen parity, which rests on the lab's golden tests. |
| Qwen, [Qwen3-0.6B-Base model card](https://huggingface.co/Qwen/Qwen3-0.6B-Base) and [config.json](https://huggingface.co/Qwen/Qwen3-0.6B-Base/blob/main/config.json) | "Type: Causal Language Models"; "Training Stage: Pretraining"; "Number of Layers: 28"; *(rechecked 2026-12-15)* "Number of Parameters: 0.6B"; 16 Q / 8 KV heads; licence apache-2.0; `hidden_size` 1024, `vocab_size` 151936, `rope_theta` 1000000, `tie_word_embeddings` true, `torch_dtype` bfloat16 | — |
| Hugging Face, [commits of Qwen3-0.6B-Base](https://huggingface.co/Qwen/Qwen3-0.6B-Base/commits/main) and [model.safetensors at da87bfb](https://huggingface.co/Qwen/Qwen3-0.6B-Base/blob/da87bfb608c14b7cf20ba1ce41287e8de496c0cd/model.safetensors) | `da87bfb…` ("Create LICENSE", 2025-07-26) is the latest commit; the file's SHA256 `cd2a5120…3eba`, 1.19 GB; the 10 files of the revision | — |
| Qwen Team, [Qwen3 Technical Report](https://arxiv.org/abs/2505.09388), v1 2025-05-14, §2 | The dense models use "Grouped Query Attention (GQA", "Rotary Positional Embeddings (RoPE" and "QK-Norm" | — |
| Su et al., [RoFormer](https://arxiv.org/abs/2104.09864), abstract | RoPE "encodes the absolute position with a rotation matrix" and "incorporates the explicit relative position dependency in self-attention" | The About text says only that the model receives the position; it does not explain RoPE. |
| Hugging Face Transformers, [Model outputs](https://huggingface.co/docs/transformers/en/main_classes/output) (v5.27.0 docs) | `hidden_states`: "one for the output of the embeddings … + one for the output of each layer" | Whether Qwen3's last entry is before or after the final norm. The tests avoid that entry. |
| Vaswani et al., [Attention Is All You Need](https://arxiv.org/abs/1706.03762) (cited by the spike on 2026-12-13, not rechecked) | Masking future positions in the decoder's self-attention | — |
| Hugging Face, [safetensors](https://github.com/huggingface/safetensors) (cited by the spike on 2026-12-13, not rechecked) | Header with dtype, shape and data offsets | — |
| Module 02 feasibility spike, REPORT revision 3 (2026-12-14; kept by the maintainer in `ai-lab-spike-module-02.zip`, outside the repository, not versioned) | Tokenizer construction with 0 mismatches (§3); full native model parity ≤ 3.5e-6 (§1); S03 v2 results (§5.1); CPU sharing (§5.7) | Observations on one throttled laptop, not benchmarks. Revision 4 and the phase 3–4 evidence were not kept and are not used. |

### Statements in the UI and where they come from

| Statement | Kind | Basis |
|---|---|---|
| An ID only identifies an entry; it tells the model nothing on its own | Project statement, carried over from LAB-006 | Understand tokens (ID per unique token); LAB-006 |
| A table with one row of numbers per vocabulary entry; the ID says which row to read | Educational simplification of an index lookup | Fundamentals ("assign each token a vector"); Understand tokens ("assigns an embedding to each token"); the lab code reads `embed_tokens` row `id` |
| The numbers started random and were adjusted during training; the lab only reads them | Source + project fact | Fundamentals ("assigned randomly", then learned); the lab never writes weights |
| Token embedding ≠ LAB-003 text embedding | Project statement | Understand tokens (an overall embedding is calculated from the token embeddings); LAB-003 uses a separate embedding model |
| The model receives each token's position | Source | Fundamentals ("positional encoding"); Qwen3 report (RoPE) |
| Layers each calculate a new vector per position; attention combines information from other positions | Educational simplification | Fundamentals (attention "within the context of the sequence"); HF Model outputs (one output per layer) |
| A position uses only itself and earlier positions | Source + lab test | Fundamentals ("masked attention"); model card ("Causal Language Models"); causal tests |
| 8 of 28 layers; the vectors after layer 8 are intermediate | Project decision + source | Model card (28 layers); ADR-010 |
| Results compared with the reference implementation in tests | Lab test (criterion 9) | Opt-in parity test; shown only after it has passed |
| Same suffix change → exactly identical vectors | Lab test | Causal tests on the tiny and the full model |
| A language model generates text by predicting the next token from the earlier ones; this is why it needs numbers that depend on the sentence (refinement) | Source + educational framing | How generative AI and LLMs work ("predict the next token … based on the preceding tokens"); Fundamentals ("When my dog was a ..."). The "bank" example is the project's, carried over from LAB-006; no source uses it |
| The table row is like a dictionary entry; attention is like understanding a word through the words already read (refinement) | Educational analogy | Project decision; not from a source. The text states the precise behaviour next to each analogy |
| Attention works out how much each earlier token should influence a token and combines their information by that weight (refinement) | Educational simplification | Fundamentals ("determines how it's influenced by the tokens around it"; "assigned more weight"); How generative AI and LLMs work ("assigns a weight to each token in the existing sequence") |
| The tokens of "gerente" / "savings" can get more weight than "O", "do" / "The" (text and Figure 2) | Illustrative example, not measured | Follows the kind of example in Fundamentals ("heard" and "dog" for "bark"); the lab does not compute attention weights, and the figure is labelled "Illustrative weights" |
| Changing only the text after the token leaves its vectors exactly identical, for the suggested pairs (refinement) | Lab test | Causal tests (criterion 5) + `Experiments_HaveThePositionsAndIdsTheirKindNeeds`, `suffix` example (same IDs up to the target) |
| Cosine similarity does not show meaning | Project statement | LAB-003; spike S03 v2 (pt " banco" did not separate) |
| A token at a different position also has different tokens before it, so the `position` example cannot separate the two effects (review fix) | Project statement | Causal masking (Fundamentals, model card "Causal Language Models"); RoPE uses relative positions (RoFormer). Replaces "the position alone can change the numbers", which had no basis |
| Position 0's vectors are the same in any sentence that starts with that token (review fix) | Lab test | Causal tests: with nothing before it, the first token's states depend only on its ID |
| 0.6B means about 0.6 billion learned numbers, called parameters (review fix) | Source | Model card ("Number of Parameters: 0.6B"); the About text already says the numbers were learned in training |
| The reference implementation is the model's original code, run with Hugging Face Transformers (review fix) | Project fact | The parity test's reference states were generated with PyTorch/transformers ([Tests](#tests)) |
| The model calculates several sets of attention weights per layer (16 here), and a layer has other steps (review fix) | Source + project fact | Model card ("16 for Q and 8 for KV"); `Qwen3PartialModel.cs` (RMSNorm, attention, MLP) |
| The figure's table ends at ID 151668; the padding rows are left out (review fix) | Educational simplification | `config.json` (`vocab_size` 151936) and `tokenizer_config.json` (last added token 151668); [Backend design](#backend-design) ("rows 151,669–151,935 are padding") |

**Kinds:** established concepts are lookup, learned weights, position, attention, layers and causal masking. Simplified educational implementations are the row-index description, the functional explanation of attention, and the partial C# reimplementation. Project decisions are the checkpoint, the 8 layers, the runtime, the limits and the ownership (ADR-010).

## Reproduction

Commands are confirmed by `/implement-lab` and copied to the README. Planned steps:
1. Host only: `node models/qwen3-0.6b-base/prepare_model.mjs` (needs Node 24 and internet access once; downloads 1.2 GB and checks the hashes). With Docker, `docker compose up --build` runs it in `model-files-init`.
2. Host: `dotnet run --project src/backend/AiEngineeringLab.Api` and `npm run dev` in `src/frontend`. Docker: `docker compose up --build`.
3. Open `/labs/token-embeddings`, choose an example (the first is loaded) and select Run.
4. Tests: `dotnet test` and `npm test` (default). Opt-in: set `AI_LAB_QWEN3_MODEL_DIR` to the model folder and run `dotnet test`.
5. Regenerating fixtures (optional, Python in the pinned reference image): the scripts next to `golden-tokens.json` and `tiny-qwen3/`.

## Localization checklist

- [x] Both languages include labels, the subtitle and About text, both figures, the experiment, tooltips, warnings and errors.
- [x] Matching translation keys; locale-aware numbers; IDs, token values and model name unchanged.
- [x] Language switch and state preservation verified by tests, with no new request; persistence is covered by the shared i18n tests.
