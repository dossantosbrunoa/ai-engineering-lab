# LAB-003 — Text Embeddings

## Status

Approved by the maintainer on 2026-12-02, after the `/plan-lab LAB-003` critical review (with architecture and educational reviewers). The review aligned the subtitle with the roadmap, replaced image files with figures drawn as inline SVG in React, fixed the illustrative vectors, chose a direct HTTP client for Ollama, lowered the input limit so no token concept is needed, and made the shared error handling able to show service failures. Target release: `v0.4.0`. Related experiment: [EXP-004](../experiments/EXP-004-text-embeddings.md). Baseline: v0.3.0 archive commit `fc665cb685e6a10c9b7b0a3e042f95f64dbfc854`. Implemented on 2026-12-02 (`/implement-lab`); awaiting the maintainer's manual evaluation. The verification before implementation was run against a real local Ollama; its results and the implementation notes are recorded below. [EXP-004](../experiments/EXP-004-text-embeddings.md) was executed on 2026-12-03, after the acceptance; H1, H2 and H3 were supported for its cases. Refined on 2026-12-03 (`/refine-lab`, two rounds): two-column Experiment layout with columns of equal height, loading inside the result box, the first 22 values plus the last value of each vector, the similarity below the vectors, and an explanation of why opposite meanings can get close values. A third round on the same day fixed the `/review-lab` findings (About text, sample label, error handling and messages, screen-reader announcement, tests and this specification). A fourth round fixed the second review's findings (sources for the search instructions and Ollama's 404 wordings, the screen-reader announcement on language switch, logging, a connection that ends early, small wording changes); awaiting the maintainer's manual validation and a new review. A fifth round fixed the third review's findings, except one (see below); the maintainer then accepted the lab. **Accepted by the maintainer on 2026-12-03**, who decided that no further refinement or review round is needed. **Released in v0.4.0 (2026-12-03)** ([release notes](../releases/v0.4.0.md)). **Refined after release on 2026-12-07** (cross-lab educational review; About text and documentation only): see [Refinement 2026-12-07 (cross-lab review)](#refinement-2026-12-07-cross-lab-review). Validated by the maintainer on 2026-12-07, who waived a new review. **Released in v0.5.1 (2026-12-07)** ([release notes](../releases/v0.5.1.md)).

### Refinement 2026-12-03 (third review findings) and acceptance

The maintainer asked to fix the third `/review-lab` finding about sources and all of its low-severity findings, and to accept the lab after this round. Fixed: sources recorded for the About text's statements about learned relations, the units of text an embedding can represent and vector databases, with the statement about counting words recorded as project wording; the About text now names the model by its exact Ollama tag, shows the similarity instruction and says that training on many languages does not mean equal quality in all of them (and three pt-BR wording fixes); Ollama's JSON is read as UTF-8 whatever the declared character set; the trailing slash of the Ollama address no longer changes an escaped path or a query; a run whose texts changed while it was running is no longer announced as complete; stronger and additional tests; three corrections to this specification. **Not fixed, by the maintainer's decision:** field errors found by the page are not announced to screen readers (see Limitations); LAB-001 and LAB-002 use the same pattern, so a change belongs to a later cross-lab decision.

### Refinement 2026-12-07 (cross-lab review)

A read-only cross-lab educational review (2026-12-07) reported findings T1 to T4 for this lab; the maintainer reviewed them with an independent technical reviewer and approved fixing them in the About text, keeping the samples, the code and the recorded results of [EXP-004](../experiments/EXP-004-text-embeddings.md). Classification: educational content.

- **T1 — opposites.** The conclusion asked the learner to compare “Opposites (happy and sad)” with “Unrelated words”, after the introduction said that a model may place opposites close together. In EXP-004, `Happy`/`Sad` (0.6138) and `Feliz`/`Triste` (0.6156) scored lower than `Dog`/`Computer` (0.7003) and `Cachorro`/`Computador` (0.6767), and these pairs have different anchors, so the suggested comparison did not support the sentence before it. The introduction now says that a model does not necessarily place opposites in opposite directions, and that in the experiment recorded for this lab opposite words got positive values, far from -1 (0.61 to 0.83 for the four opposite pairs), some above and some below the value of the unrelated pair of the same language (`Hot`/`Cold` and `Quente`/`Frio` above, `Happy`/`Sad` and `Feliz`/`Triste` below). The samples were not changed.
- **T2 — values above zero.** The introduction adds that, in the same experiment, no pair got a value near zero (none below 0.57) and some differences between pairs were small (`Cachorro`/`Gato` minus `Cachorro`/`Computador`: 0.023).
- **T3 — negation and word order.** The conclusion asks the learner to compare pairs that share a text (“Related words”, “Two animals” and “Unrelated words” all start with “Dog” / “Cachorro”) and to try “Opposites (happy and sad)”, “Negation” and “Word order”, which can get values close to or even above those of the paraphrase samples: in EXP-004, negation scored 0.82 and 0.85 and word order 0.98 and 0.97 (en-US and pt-BR), above the English paraphrase (0.78), though below the Portuguese one (0.91). It says that a high value means that the model relates the texts, not that they have the same meaning, and that the values depend on the model, the instruction and the texts tested, so they should not be compared with values obtained with another model or instruction (LAB-004 uses other instructions).
- **T4 — relevance.** Part 2 no longer says that later labs find "the most relevant passages": they find the closest ones and also discuss why the closest passage does not always answer the question.
- **Test:** a new test checks that the samples named in the conclusion exist in both languages and that “Related words”, “Two animals” and “Unrelated words” share their first text in both sample files.
- **Not changed:** the samples, the figures, the code and the results of EXP-004 (it gets only a dated clarification of its stale status line).
- **Checks (2026-12-07):** in `src/frontend`, `npx vitest run --maxWorkers=1`: 17 files, 531 tests passed (exit 0), including the tests that compare each lab's About text with this specification and the translation parity tests; `npm run lint` and `npm run build` passed. `dotnet test` (no backend change): 388 passed, 6 skipped (opt-in), 0 failed. An earlier full run was discarded because a stopped run kept writing to the same log and the two runs at once made Vitest workers fail to start. Reviewed by the educational and architecture reviewers; their confirmed findings were applied. **Not checked:** the pages in a browser, on a phone or with a screen reader; no experiment was run again.

### Update 2026-12-08 (renaming of LAB-004)

LAB-004 was renamed from Vector Database to Vector Search. The last sentence of the conclusion, in both languages, now names the next lab, Vector Search, and says that it covers storing many embeddings, for example in a vector database, and quickly finding the ones most similar to a new text. The phrase "a vector database, a database designed for this kind of data" and its source are kept. No code, sample or result changed. **Released in v0.5.2 (2026-12-08)** ([release notes](../releases/v0.5.2.md)).

## Prerequisites

LAB-002 Text Vectorization provides motivation, not a runtime dependency. LAB-001 is helpful for understanding document fragments. No prior knowledge of linear algebra, tokenization, neural networks, training, vector databases or semantic search is required. LAB-XXX remains hidden.

## Subtitle (beginner UI copy)

The same question as the LAB-003 row of the [roadmap](../roadmap.md).

- en-US: How can a text be represented by a list of numbers that reflects its meaning?
- pt-BR: Como um texto pode ser representado por uma lista de números que reflete seu significado?

## About this lab (beginner UI copy)

Use the following equivalent texts as three continuous parts, without visible headings or separators. Figure markers identify insertion positions, not literal UI copy. No alternative list is needed because there is one model and one comparison method. Quoted examples are real text, not images.

### en-US

**Part 1 — Introduction**

Imagine the sentences “The dog is sleeping”, “The hound is resting” and “The computer needs maintenance”. They use different words, yet we can tell that the first two describe similar situations and the third is about something else. A program that only checks which words appear and how often, like Bag of Words, N-grams and TF-IDF from the previous lab, finds only “The” and “is” in common between the first two sentences. The goal of this lab is to represent texts with numbers that reflect their meaning, and to compare those numbers.

Text embeddings are lists of numbers that represent a word, a sentence, a paragraph or a whole document. They are produced by an embedding model: a program that has already learned, from large amounts of text, which words and sentences tend to be related. How models learn is not covered in this lab. An ordered list of numbers like this is called a vector, and each position in the list is a dimension of the vector. For example, a model could represent four words with these vectors:

[Figure 1]

In the previous lab, each position of a vector had a known meaning, such as how many times a word appears. In an embedding, the values come from what the model learned, and a single number usually has no meaning we can name: a dimension does not have to stand for animals or electronic devices. It is the combination of values that represents the relationships the model learned, such as those between “dog”, “hound” and “cat”, or between sentences that describe similar situations. Real models produce hundreds or even thousands of numbers for each text; the model in this lab produces 768. To illustrate the idea, the example uses only two dimensions, one on each axis:

[Figure 2]

The arrows of “dog”, “hound” and “cat” point in similar directions, while the arrow of “computer” points in a clearly different direction. To compare two vectors with one number, this lab uses cosine similarity. Imagine each vector as an arrow that starts at the same point, as in the figure above. Cosine similarity looks only at the angle between the two arrows, not at their lengths: the smaller the angle, the higher the value.

[Figure 3]

The result is a number with no unit, from -1 to 1. Values near 1 mean similar directions, values near 0 mean an angle close to 90 degrees, and values near -1 mean opposite directions. The same calculation works with 768 dimensions. Applied to embeddings, it estimates how related two texts are according to the model. Opposite meanings are not the same as opposite directions: opposites such as “happy” and “sad” are about the same subject and often appear in the same kinds of sentences, like “I am very happy today” and “I am very sad today”, so a model does not necessarily place them in opposite directions: in the experiment recorded for this lab, opposite words got positive values, far from -1, some above and some below the value of two unrelated words. With real models, even texts about unrelated subjects may get values above zero: in the same experiment, no pair got a value near zero, and some differences between pairs were small. So compare the values of different pairs with each other instead of reading one value on its own.

**Part 2 — Use in the flow**

Imagine an application that helps someone find information in a long product manual. A person asks “How do I fix a slow computer?”, and a passage of the manual says “Improve your device's performance”. The question and the passage can each be turned into an embedding and compared, even though they share almost no words. The text can come from PDF or Word files, including chunks like those of LAB-001, and it does not need Bag of Words, N-grams or TF-IDF first. Some models, including the one in this lab, expect a short instruction (a prefix) before each text that says what the embedding is for. In a search, the question and the passages get different instructions; this lab gives both texts the instruction for comparing two texts with each other, “task: sentence similarity | query:”. Storing many embeddings and finding the closest ones are covered in later labs, which also discuss why the closest passage does not always answer the question; this lab compares only two texts.

**Part 3 — Conclusion**

Embeddings can capture relationships that counting words cannot, but they have a cost: they need a model that must be downloaded and run, they usually take more computation than counting words, and, unlike the counts of the previous lab, the meaning of each number cannot be checked one by one. Results also depend on the model. This lab uses EmbeddingGemma, a model already trained by Google with text in more than 100 languages. Being trained on many languages does not mean it works equally well in all of them. It runs on your own computer through Ollama, a free program that runs AI models locally; the Experiment shows the model by its exact name in Ollama, embeddinggemma:300m-qat-q4_0. The model turns each text into a vector of 768 numbers, and our application calculates the cosine similarity between the two vectors. Try identical texts, related words, unrelated subjects, opposite meanings, texts in different languages and one word with two meanings, such as “bank” in “I sat by the river bank” and “I deposited money at the bank”: in each sentence, the surrounding words give it a different meaning. To read a value, compare it with the values of other pairs, preferably pairs that share a text: the samples “Related words”, “Two animals” and “Unrelated words” all start with “Dog”. Also try “Opposites (happy and sad)”, “Negation” and “Word order”: a sentence and its negation, or the same words in another order, can get values close to or even above those of two sentences that say the same thing in other words, although they say different things. A high value means that the model relates the two texts, not that they have the same meaning, and the value is not a percentage of shared meaning. The values depend on the model, on the instruction added before each text and on the texts tested, so they should not be compared with values obtained with another model or instruction, and one model with a few examples cannot show whether embeddings work well in general. The next lab, Vector Search, covers storing many embeddings, for example in a vector database, a database designed for this kind of data, and quickly finding among them the ones most similar to a new text.

### pt-BR

**Parte 1 — Introdução**

Imagine as frases “O cachorro está dormindo”, “O cão está descansando” e “O computador precisa de manutenção”. Elas usam palavras diferentes, mas conseguimos perceber que as duas primeiras descrevem situações semelhantes e que a terceira trata de outro assunto. Um programa que apenas verifica quais palavras aparecem e com que frequência, como Bag of Words, N-grams e TF-IDF do lab anterior, encontra em comum entre as duas primeiras frases apenas “O” e “está”. O objetivo deste lab é representar textos com números que reflitam seu significado e comparar esses números.

Embeddings de texto (em inglês, text embeddings) são listas de números que representam uma palavra, uma frase, um parágrafo ou um documento inteiro. Eles são produzidos por um modelo de embeddings: um programa que já aprendeu, a partir de grandes quantidades de texto, quais palavras e frases costumam estar relacionadas. Como os modelos aprendem não faz parte deste lab. Uma lista ordenada de números como essa é chamada de vetor, e cada posição da lista é uma dimensão do vetor. Por exemplo, um modelo poderia representar quatro palavras com estes vetores:

[Figure 1]

No lab anterior, cada posição de um vetor tinha um significado conhecido, como quantas vezes uma palavra aparece. Em um embedding, os valores vêm do que o modelo aprendeu, e um número isolado normalmente não tem um significado que possamos nomear: uma dimensão não precisa representar animais ou aparelhos eletrônicos. É a combinação dos valores que representa as relações aprendidas pelo modelo, como as relações entre “cachorro”, “cão” e “gato”, ou entre frases que descrevem situações semelhantes. Modelos reais produzem centenas ou até milhares de números para cada texto; o modelo deste lab produz 768. Para ilustrar a ideia, o exemplo usa apenas duas dimensões, uma em cada eixo:

[Figure 2]

As setas de “cachorro”, “cão” e “gato” apontam em direções parecidas, enquanto a seta de “computador” aponta em uma direção claramente diferente. Para comparar dois vetores com um único número, este lab usa a similaridade de cosseno. Imagine cada vetor como uma seta que parte do mesmo ponto, como na figura acima. A similaridade de cosseno considera apenas o ângulo entre as duas setas, não o comprimento delas: quanto menor o ângulo, maior o valor.

[Figure 3]

O resultado é um número sem unidade, de -1 a 1. Valores próximos de 1 indicam direções parecidas, valores próximos de 0 indicam um ângulo próximo de 90 graus, e valores próximos de -1 indicam direções opostas. O mesmo cálculo funciona com 768 dimensões. Aplicado a embeddings, ele estima o quanto dois textos estão relacionados de acordo com o modelo. Significados opostos não são o mesmo que direções opostas: opostos como “feliz” e “triste” tratam do mesmo assunto e costumam aparecer nos mesmos tipos de frase, como “Estou muito feliz hoje” e “Estou muito triste hoje”, por isso um modelo não necessariamente os coloca em direções opostas: no experimento registrado para este lab, palavras opostas receberam valores positivos, longe de -1, alguns acima e outros abaixo do valor de duas palavras sem relação. Com modelos reais, até textos sobre assuntos sem relação podem receber valores acima de zero: no mesmo experimento, nenhum par recebeu valor perto de zero, e algumas diferenças entre pares foram pequenas. Por isso, compare os valores de pares diferentes entre si, em vez de ler um valor isoladamente.

**Parte 2 — Uso no fluxo**

Imagine uma aplicação que ajuda alguém a encontrar informações em um longo manual de produto. Uma pessoa pergunta “Como resolver a lentidão do computador?”, e um trecho do manual diz “Melhore o desempenho do seu dispositivo”. A pergunta e o trecho podem ser transformados em embeddings e comparados, embora quase não tenham palavras em comum. O texto pode vir de arquivos PDF ou Word, inclusive de fragmentos como os do LAB-001, e não precisa passar antes por Bag of Words, N-grams ou TF-IDF. Alguns modelos, incluindo o deste lab, esperam uma breve instrução (um prefixo) antes de cada texto, indicando para que o embedding será usado. Em uma busca, a pergunta e os trechos recebem instruções diferentes; este lab dá aos dois textos a instrução para comparar dois textos entre si, “task: sentence similarity | query:”. Armazenar muitos embeddings e encontrar os mais próximos são assuntos de labs futuros, que também discutem por que o trecho mais próximo nem sempre responde à pergunta; este lab compara apenas dois textos.

**Parte 3 — Conclusão**

Embeddings podem capturar relações que a contagem de palavras não captura, mas têm um custo: precisam de um modelo que deve ser baixado e executado, costumam exigir mais processamento do que contar palavras e, diferentemente das contagens do lab anterior, o significado de cada número não pode ser conferido um a um. Os resultados também dependem do modelo. Este lab usa o EmbeddingGemma, um modelo já treinado pelo Google com textos em mais de 100 idiomas. Ter sido treinado em muitos idiomas não significa que funcione igualmente bem em todos. Ele roda no seu próprio computador por meio do Ollama, um programa gratuito que executa modelos de IA localmente; o Experimento mostra o modelo pelo seu nome exato no Ollama, embeddinggemma:300m-qat-q4_0. O modelo transforma cada texto em um vetor de 768 números, e nossa aplicação calcula a similaridade de cosseno entre os dois vetores. Experimente textos idênticos, palavras relacionadas, assuntos sem relação, significados opostos, textos em idiomas diferentes e uma palavra com dois significados, como “banco” em “Sentei no banco da praça” e “Depositei dinheiro no banco”: em cada frase, as palavras ao redor dão à palavra um significado diferente. Para interpretar um valor, compare-o com os valores de outros pares, de preferência pares que tenham um texto em comum: os exemplos “Palavras relacionadas”, “Dois animais” e “Palavras sem relação” começam todos com “Cachorro”. Experimente também “Opostos (feliz e triste)”, “Negação” e “Ordem das palavras”: uma frase e sua negação, ou as mesmas palavras em outra ordem, podem receber valores próximos ou até acima dos de duas frases que dizem a mesma coisa com outras palavras, embora digam coisas diferentes. Um valor alto indica que o modelo relaciona os dois textos, não que eles tenham o mesmo significado, e o valor não é uma porcentagem de significado em comum. Os valores dependem do modelo, da instrução adicionada antes de cada texto e dos textos testados; por isso, não devem ser comparados com valores obtidos com outro modelo ou outra instrução, e um único modelo com poucos exemplos não consegue mostrar se os embeddings funcionam bem em geral. O próximo lab, Vector Search, trata de armazenar muitos embeddings, por exemplo em um banco de dados vetorial, um banco de dados feito para esse tipo de dado, e de encontrar rapidamente entre eles os mais similares a um novo texto.

### Figures (implementation notes, not UI headings)

The three figures are React components of the lab (`src/frontend/src/features/text-embeddings/components/`), following the approach of `vectorization/components/AboutFigure.tsx` and ADR-003 (revision 2026-11-30). No image files, no locale-specific assets, no external image service, Mermaid, ASCII, interactive chart or screenshot.

- **Drawing:** axes, arrows and angle arcs are inline SVG inside the component, marked `aria-hidden="true"`. One drawing serves both languages.
- **Text:** every label, value and caption is real HTML text from the `textEmbeddings` namespace at the body size (`text-base`), placed next to or over the drawing. Labels are never SVG text scaled by the `viewBox`, so they keep the body size on a phone. Numbers use the locale's decimal separator.
- **Accessibility:** each figure is a `<figure>` with a `<figcaption>` that starts with the visible fixed-example label. The values a screen reader needs are in visible HTML (a list or table), not only in the drawing. No focusable elements. Each figure fits a 360 px wide screen without horizontal scrolling, and works in light and dark themes.
- **Values:** stored in `src/frontend/src/features/text-embeddings/aboutExamples.json`. The frontend only displays them and maps coordinates to drawing positions; it never calculates a vector or a similarity. A backend test reads the same file, as `VectorizationAboutExamplesTests` does for LAB-002.

Fixed illustrative values for Figures 1 and 2 (not model outputs). The same coordinates and labels are used in both figures and both languages. All animal–computer pairs have a small positive cosine similarity, so the figure does not suggest that unrelated texts get negative values. The English label “hound” is a related term, not an exact synonym for every use of “dog”.

| en-US | pt-BR | Vector | Cosine similarity with Dog/Cachorro (approx.) |
|---|---|---|---|
| Dog | Cachorro | [0.8, 0.6] | 1 |
| Hound | Cão | [0.78, 0.62] | 0.9996 |
| Cat | Gato | [0.6, 0.8] | 0.96 |
| Computer | Computador | [0.87, -0.5] | 0.39 |

The approximate values in the last column are for reviewers only; they are not shown in the figure. The backend test checks them.

- **Figure 1 — Text to embeddings:** the four words, each passing separately through the same embedding model to its own two-number vector. The layout must not suggest that the four words are merged into one embedding. Caption EN: “Fixed example: words represented as two-dimensional embeddings. The values are illustrative, not results of the model.” PT: “Exemplo fixo: palavras representadas por embeddings de duas dimensões. Os valores são ilustrativos, não resultados do modelo.”
- **Figure 2 — Vector space:** a plane with equal scale on both axes, a common origin, axis labels (Dimension 1 / Dimension 2; Dimensão 1 / Dimensão 2), an arrow from the origin to each coordinate above and non-overlapping word labels. The axes include negative values on the vertical axis, because Computer is below the horizontal axis. Not a projection of real model outputs. Caption EN: “Fixed example: the illustrative vectors of the previous figure drawn as arrows.” PT: “Exemplo fixo: os vetores ilustrativos da figura anterior desenhados como setas.”
- **Figure 3 — Cosine similarity:** three panels, each with two arrows from one origin: A = (1, 0) and B = (cos θ, sin θ) for θ = 15°, 90° and 180°, stored in the fixture with six decimal places. Each panel shows its angle and its similarity rounded to two decimal places: 0.97, 0.00 and -1.00 (pt-BR: 0,97, 0,00 e -1,00). The panels show geometry, not predictions about texts. Caption EN: “Fixed example: the angle between two vectors and their cosine similarity.” PT: “Exemplo fixo: o ângulo entre dois vetores e sua similaridade de cosseno.” No formula in the UI.

## Scope

One real multilingual pretrained model, EmbeddingGemma, run by a local Ollama; two text inputs; cosine similarity implemented explicitly in C#; the dimensions and the first values of both real embeddings shown with the result. The lab teaches learned representations and how to compare them, not model training or internal architecture. Out of scope: Word2Vec/GloVe/FastText, model comparison, vector databases, search, tokens, retrieval pipelines, charts of real embeddings, an interactive angle control, cosine distance and Euclidean distance (neither implemented nor shown; this specification only records why cosine similarity is the single metric), thresholds, percentages and quality rankings. No cloud, paid services, GPU requirement or model weights in Git. Do not implement other model providers or general orchestration.

## Inputs and parameters

- **Texts:** `textA` and `textB`, required and not blank. They accept words, sentences and short passages in Portuguese, English or mixed languages. The exact submitted strings are kept, including case and accents; learner input is never normalized or translated. Malformed Unicode (an unpaired surrogate) is rejected.
- **Limits:** at most **600 UTF-16 code units** per field and a 32 KiB request body. Nothing is truncated silently. The limit is chosen so that even text made only of rare characters stays inside the model's 2K input limit (assumption: at most 3 model input pieces per code unit, plus the task prefix; see [Verification before implementation](#verification-before-implementation)). The UI never mentions tokens.
- **Model:** one configured model, no selector and no tuning settings: `embeddinggemma:300m-qat-q4_0` (239 MB in the Ollama catalog, digest prefix `101341d65c2c` on 2026-12-02). Record the full digest and the Ollama version before EXP-004. No `latest` fallback. The model is downloaded explicitly by the learner, never at app startup, build or CI.
- **Input preparation:** both texts get the same prefix, `task: sentence similarity | query: ` (the model card's semantic similarity format), applied exactly once by the backend, regardless of the UI locale. The request to Ollama sets `truncate: false`, so an input that does not fit causes an error instead of being cut. The `dimensions` field is not sent; the model's default of 768 is used and checked.
- **Samples:** `datasets/text-embeddings/portuguese.json` and `datasets/text-embeddings/english.json`, arrays of objects with stable `id`, `textA` and `textB`. They are imported through `@datasets` and `?raw` (ADR-005); no server endpoint and no copies in code. Selecting a sample fills both fields but does not run. Switching the language never replaces existing input or results; loading a sample uses the current language. Category names are translation keys (`samples.<id>`).

| ID | pt-BR A | pt-BR B | en-US A | en-US B |
|---|---|---|---|---|
| identical | Cachorro | Cachorro | Dog | Dog |
| related-word | Cachorro | Cão | Dog | Hound |
| animal | Cachorro | Gato | Dog | Cat |
| unrelated | Cachorro | Computador | Dog | Computer |
| association | Médico | Hospital | Doctor | Hospital |
| functional | Carro | Combustível | Car | Fuel |
| antonym | Feliz | Triste | Happy | Sad |
| contrast | Quente | Frio | Hot | Cold |
| multilingual | Cachorro | Dog | Dog | Cachorro |
| ambiguity | Sentei no banco da praça | Depositei dinheiro no banco | I sat by the river bank | I deposited money at the bank |
| context | Banco da praça | Assento de madeira | River bank | Riverside |
| paraphrase | O cachorro está dormindo | O cão está descansando | The dog is sleeping | The hound is resting |
| hunger | Estou com muita fome | Preciso comer alguma coisa | I am very hungry | I need something to eat |
| question | Qual é o horário de funcionamento? | A que horas a loja abre? | What are the opening hours? | When does the shop open? |
| negation | Eu gosto de café | Eu não gosto de café | I like coffee | I do not like coffee |
| order | O cachorro mordeu o homem | O homem mordeu o cachorro | The dog bit the man | The man bit the dog |
| support | O computador está lento | Meu notebook está demorando para responder | The computer is slow | My laptop takes a long time to respond |
| multilingual-sentence | O gato está dormindo | The cat is sleeping | The cat is sleeping | O gato está dormindo |

## Outputs and visualizations

Exactly two `LabLayout` cards.

**Experiment** has two columns on wide screens (one column, in this order, on narrow screens):
- **left column (inputs), in this order:** the two labelled text areas (Text A / Texto A, Text B / Texto B), the sample selector, the fixed model name (`embeddinggemma:300m-qat-q4_0`) as plain text and one button, Compare texts / Comparar textos;
- **right column (results):** the error state, then one box that shows the empty state before the first run and the loading state during a run (the result, with its “Result” title, appears only once the run is complete), then the result:
  - for each text, the number of dimensions in the heading and the **first 22 values** of its embedding, then an ellipsis, then the **last value** (position 768), each with four decimal places in the current locale, in cells of equal width that fill the column: 3, 4 or 6 columns depending on the width of the result (container queries), so the 24 cells always fill complete rows. The list has `role="list"`, because Safari drops list semantics when list markers are hidden. No caption about how many values are shown; the last value carries a screen-reader-only label with its position (“value 768” / “valor 768”), and no `value` attribute, so its position is not read twice. Always visible; no disclosure and no full list in the UI. The full vectors stay in the API response for EXP-004;
  - below the two vectors, the signed cosine similarity as the highlighted value, with four decimal places in the current locale, and its tooltip (opens on hover and keyboard focus).

The model name is shown once, in the left column; the result does not repeat it. On wide screens both columns have the same height and line up at the top and the bottom: the empty or loading box fills the right column; the result keeps its title at the top and the similarity at the bottom, in line with the run button, with the vectors between them; when the result is taller than the inputs, the text areas grow instead. After a failed run the previous result stays below the error, as before.

No chart, angle simulation, history, comparison between runs or extra summary. The unit and how to read the value are explained in the About text, not repeated next to the result. Raw values stay unchanged in state. No absolute value, percentage or similar/not-similar label. If Ollama fails, no fallback values are shown. If the inputs change after a run, the result stays with a note that it is out of date; a failed request never looks like a fresh result. Duplicate submissions are blocked and late responses from an older request are ignored. Switching the language keeps input and results.

**Metric:** for finite, nonzero vectors of equal length, `sum(a[i]*b[i]) / (sqrt(sum(a[i]^2)) * sqrt(sum(b[i]^2)))`, accumulated in `double`. Only a tiny floating-point overshoot beyond [-1, 1] is clamped; invalid vectors and larger out-of-range results are rejected. No threshold. Vectors are not renormalized: the Ollama documentation does not say whether they are normalized, so the full formula is always used. Tooltip EN: “Compares the directions of the two vectors. A higher value means closer directions, not necessarily the same meaning. Unrelated texts may also get positive values, so compare it with other pairs.” PT: “Compara as direções dos dois vetores. Um valor maior indica direções mais próximas, não necessariamente o mesmo significado. Textos sem relação também podem receber valores positivos; por isso, compare com outros pares.”

**Why only cosine similarity (refinement of 2026-12-03).** The maintainer asked whether more metrics would describe opposite meanings better, since “happy” and “sad” got about 0.6 in a manual run. No metric was added:
- Euclidean distance and the dot product do not add information here. For vectors of the same length, the distance between their tips gives the same order as cosine similarity; for length-1 vectors (as this model artifact returned in the verification below), the dot product equals cosine similarity and the distance equals `sqrt(2 - 2 * cosine)`.
- Opposite meanings are not opposite directions. Antonyms often occur in similar contexts, and measures based on context tend to treat them as related. Telling opposites apart needs another kind of model or task, outside this lab.
- The About text and the tooltip explain this instead, and suggest comparing the “Opposites (happy and sad)” sample with “Unrelated words”. The relation between distance and cosine similarity stays in this specification; it is not taught in the UI, because the lab shows no distance and the learner cannot check it there.

**Screen-reader announcement:** a visually hidden `aria-live="polite"` paragraph is always mounted in the results column. It says “Comparison complete.” / “Comparação concluída.” only after the latest run succeeded, and is empty during a run, after a failure, after a text changes and after a language switch. The text is stored already translated when the run succeeds, so a language switch empties it instead of translating it, which a screen reader would announce again. A run that ends after a text was changed is not announced: its result is shown as out of date instead.

## API and architecture

**Endpoint:** `POST /api/labs/text-embeddings/run` with `{ "textA": "Cachorro", "textB": "Cão" }`. Success response (schema illustration, not a real result): `{ "model": "<configured tag>", "dimensions": <positive integer>, "embeddingA": [<numbers>], "embeddingB": [<numbers>], "cosineSimilarity": <number> }`. The vectors are the real Ollama outputs in input order, not rounded or renormalized.

**Backend** (one project per layer since 2026-12-25, [ADR-022](../decisions/ADR-022.md); paths under `src/backend/`):
- `AiEngineeringLab.Api/Features/TextEmbeddings/TextEmbeddingsEndpoints.cs`: `AddTextEmbeddings(IServiceCollection, IConfiguration)` registers the settings and the use case; `MapTextEmbeddingsEndpoints` maps the route, reads the body with `LabRequestReader`, validates and calls the use case.
- `AiEngineeringLab.Api/Features/TextEmbeddings/TextEmbeddingsContracts.cs`: request and response records. The error codes are next to the use case, the text limit in the validator and the body limit in the endpoints.
- `AiEngineeringLab.Application/UseCases/TextEmbeddings/TextEmbeddingsValidator.cs`: required, length, malformed Unicode. JSON can carry an unpaired surrogate only as an escape (`\uD800`), which the JSON reader rejects first, so over HTTP such a text gives `INVALID_REQUEST` with no field. The page checks the texts before sending them and shows `INVALID_TEXT` next to the right text; the validator stays as a second check for direct callers.
- `AiEngineeringLab.Infrastructure/Configuration/TextEmbeddingsOptions.cs` (`OllamaEmbeddingOptions`) and `AiEngineeringLab.Application/UseCases/TextEmbeddings/TextEmbeddingsSettings.cs` (only `Model`): `OllamaBaseUrl` (default `http://127.0.0.1:11434`), `Model`, `ExpectedDimensions` (768) and `Timeout` (45 s), bound from the `TextEmbeddings` configuration section.
- `AiEngineeringLab.Infrastructure/Ollama/TextEmbeddingsOllamaClient.cs`: a typed `HttpClient` that, through `OllamaEmbeddings` (shared code since 2026-12-25), sends one `POST /api/embed` with `model`, both prefixed texts in `input` and `truncate: false`, maps the HTTP outcome and checks the answer (two vectors, expected dimensions, finite values, nonzero, response model equals the configured one). Since 2026-12-24 ([ADR-021](../decisions/ADR-021.md)), the use case uses it through `AiEngineeringLab.Application/UseCases/TextEmbeddings/ITextEmbeddingsOllamaClient.cs`.
- `AiEngineeringLab.Application/UseCases/TextEmbeddings/TextEmbeddingsUseCase.cs`: gets both embeddings and calls `CosineSimilarity`. It returns the result or an error code.
- `AiEngineeringLab.Domain/Embeddings/CosineSimilarity.cs`: the explicit calculation.
- `AiEngineeringLab.Domain/Embeddings/EmbeddingFormats.cs`: the similarity prefix sent before each text (since 2026-12-23, [ADR-017](../decisions/ADR-017.md)).

No new NuGet packages; no OllamaSharp, Microsoft.Extensions.AI, Semantic Kernel, caching, telemetry, retries or provider factories. `Program.cs` calls `builder.Services.AddTextEmbeddings(builder.Configuration)` and `app.MapTextEmbeddingsEndpoints()`.

**Timeout and cancellation:** `HttpClient.Timeout` is infinite. The client uses a token linked to `HttpContext.RequestAborted` with `CancelAfter(options.Timeout)`. If the learner's request was cancelled, nothing is returned and the event is logged at Information level. If the timeout fired, the response is 504. The 45 s timeout stays below nginx's default 60 s proxy timeout. The first call after Ollama starts is slower because the model is loaded; the README says so.

**Shared code (changes for every lab):**
- `Http/LabProblems.cs`: one helper, `Upstream(int status, string title, LabError error)`, with its own problem `type` (`.../errors/upstream`), used for 502, 503 and 504.
- `src/frontend/src/lib/labApi.ts`: for 502, 503 and 504, read the body first. Only when it has no known problem error, return `NETWORK_ERROR`, as today when the API process is not running.

**Frontend slice** `src/frontend/src/features/text-embeddings/`: the page, `api.ts`, `types.ts`, `format.ts`, `samples.ts`, `aboutExamples.json` and `.ts`, and components (`AboutFigures.tsx` with the three figures, and `ResultView.tsx`; the text fields are rendered by the page). The `textEmbeddings` namespace is in `src/frontend/src/i18n/locales/{en-US,pt-BR}/textEmbeddings.json`. `src/app/labs.ts` gets `{ id: 'textEmbeddings', path: '/labs/text-embeddings' }` after `vectorization`, plus the common navigation and home keys. Features do not import from each other.

**Stable error codes** (localized in both languages; no provider details or learner text in responses or logs):

| HTTP | Code | When | Field / parameters |
|---|---|---|---|
| 400 / 413 | INVALID_REQUEST | existing reader contract | — |
| 400 | TEXT_REQUIRED | missing or blank text | `textA` or `textB` |
| 400 | TEXT_TOO_LONG | more than 600 code units | `textA` or `textB`; `maxLength`, `actual` |
| 400 | INVALID_TEXT | malformed Unicode, found by the page before sending (see the `TextEmbeddingsValidator.cs` note in the backend slice above) | `textA` or `textB` |
| 503 | EMBEDDING_SERVICE_UNAVAILABLE | Ollama cannot be reached, or the connection ends while the answer is read | — |
| 503 | EMBEDDING_MODEL_NOT_AVAILABLE | Ollama answers 404 with a `model ... not found` error (model not downloaded; both wordings in Ollama's `server/routes.go`) | `model` |
| 504 | EMBEDDING_TIMEOUT | no answer within the timeout | — |
| 502 | EMBEDDING_FAILED | Ollama answers another error status, or a 404 that does not name a missing model (a wrong address or another service on the port) | — |
| 502 | INVALID_EMBEDDING_RESPONSE | success status, but invalid body, count, dimensions, values or model (the body is read as UTF-8, whatever character set its `Content-Type` declares) | — |
| 500 | EMBEDDING_FAILED | unexpected failure in the API (`LabProblems.ServerError`) | — |

The messages for the two 503 codes give short local setup instructions (README). The health endpoint and earlier labs work without Ollama; the app never waits for Ollama at startup.

**Local distribution:**
- **Native development:** install Ollama 0.11.10 or later, run `ollama pull embeddinggemma:300m-qat-q4_0`. Ollama listens on `127.0.0.1:11434` by default, the configured default.
- **Docker Compose:** an `ollama` service under the `ai` profile, with a pinned `ollama/ollama` image version (0.11.10 or later; chosen and recorded during implementation), a named volume for the models and **no published port**. The `api` service gets `TextEmbeddings__OllamaBaseUrl=http://ollama:11434` and no `depends_on` on `ollama`, so `docker compose up` keeps working without it. Commands: `docker compose --profile ai up -d --build`, then `docker compose exec ollama ollama pull embeddinggemma:300m-qat-q4_0`. *(2026-12-22, [ADR-013](../decisions/ADR-013.md): the `ai` profile was removed. `ollama` always starts, and the `ollama-init` service downloads the model at startup when it is missing; the only command is `docker compose up -d --build`. `api` still has no `depends_on` on either.)*
- Only these two modes are supported. The mixed case (API in Compose, Ollama installed on the host) is documented as unsupported.
- The README records the model size (239 MB) separately from the Ollama image size, the Gemma Terms of Use, and that results were not measured for speed.

## Verification before implementation

Run on 2026-12-02 against a real Ollama in Docker (image `ollama/ollama:0.40.19`, image digest `sha256:7e8c7ba387b11b09dcce1eff1118b1ab433564ed263434a7730c209f2ee346f4`), CPU only, on the maintainer's Windows machine (12 logical CPUs available to Docker, 8 GB for the Docker VM; the machine had little free memory during the run). Model `embeddinggemma:300m-qat-q4_0`: manifest digest `sha256:101341d65c2ccbf23f16650b79d30b9fca94a45ffa09a9984c600157b81a58df`, weights blob `sha256:98e0321ff4472646a1f3a1301a051f80388fdb0e8d2e3dc7b814cd734c90b717` (238,530,688 bytes). The script and its output are not part of the repository; the opt-in smoke tests repeat the key checks.

1. **Confirmed.** `POST /api/embed` with two inputs returned two vectors of 768 numbers. Swapping the inputs swapped the vectors exactly (maximum difference 0), so the order is kept. Both vectors had length 1.0: this artifact returns normalized vectors, which the Ollama documentation does not state. The backend still uses the full cosine formula.
2. **Confirmed.** `ollama show --modelfile` gives `TEMPLATE {{ .Prompt }}` and `num_ctx 2048`: Ollama adds no prefix, so the backend applies `task: sentence similarity | query: ` exactly once.
3. **Confirmed, with a time limitation.** Two texts of 600 code units of rare characters were accepted with `truncate: false` (CJK U+9F00 range: 2,968 input pieces for both texts; CJK Extension A: 3,500; 300 emoji: 716), so each text stays below the 2,048 limit. They took 44 s to 64 s on this CPU, which is above the 45 s timeout: in the app, such extreme input can end with `EMBEDDING_TIMEOUT`. Ordinary texts are far below the limit.
4. **Confirmed.** An input over the limit with `truncate: false` returns 400 `{"error":"the input length exceeds the context length"}` (the lab maps it to 502 `EMBEDDING_FAILED`). A missing model returns 404 `{"error":"model '<tag>' not found"}`.
5. **Confirmed.** Two short sentences: 12.2 s for the first request (model loading) and 3.1 s for the second. Not a benchmark.

### Implementation notes

Decisions taken during implementation, within the approved scope:
- The Ollama image is pinned to `ollama/ollama:0.40.19`, the latest stable tag on 2026-12-02. It is 8.55 GB uncompressed.
- Figure 1 is an HTML table (word, embedding model, vector). Each row has its own small SVG arrow, so the figure does not suggest that the words are merged. Figures 2 and 3 use inline SVG with HTML labels positioned over the drawing. The plane coordinates live in `figureGeometry.ts`.
- The page opens with the `paraphrase` sample of the interface language, the same sentences as the About text. The sample selector shows the sample whose two texts match the fields, and a placeholder otherwise.
- Every vector value shown is formatted with four decimal places, and a rounded `-0.0000` is shown as `0.0000`.
- The opt-in smoke tests run when `AI_LAB_OLLAMA_URL` is set (`[Trait("Category", "Ollama")]`). The 600 code unit test of rare characters (the CJK U+9F00 range; verification item 3 found CJK Extension A even longer for the model, and it was accepted too) uses a 2-minute time limit: it shows that the model accepts the longest allowed input, not that the app's 45 s limit is enough for it (see verification item 3).
- `OllamaBaseUrl` always gets a trailing slash (`OllamaHttp.WithTrailingSlash`, also used by the smoke tests), so a path in the configured address is kept when `api/embed` is added.
- The model name in the left column is a frontend constant (`modelName` in `types.ts`), checked against `appsettings.json` by a test. A different model configured only through the environment would not change it; the backend still rejects answers from any model other than the configured one.
- `src/lib/labApi.ts` returns the lab's own code for a 502/503/504 problem body. It still returns `NETWORK_ERROR` when the body has no code the lab knows.

## Acceptance criteria

- LAB-003 is visible after LAB-002; LAB-XXX is still hidden; existing routes and tests are unaffected.
- Equivalent subtitle, About text, labels, sample categories, figure captions and labels, tooltip and errors in both locales. The About text has at most three continuous parts without visible headings; exactly the Experiment and Under the hood cards; body-sized text as the repository rules require.
- The three figures are React components with inline SVG drawings and real HTML text, labelled as fixed examples, readable on a 360 px screen in both themes, with values that match the backend tests.
- Two editable inputs and explicit sample loading. On wide screens the inputs (Text A, Text B, sample, model, run button) are in the left column and the results in the right one. A real run returns two vectors and one signed similarity; the page shows the dimensions, the first 22 values and the last value of each vector, then the similarity below them. Both columns line up at the top and the bottom; loading appears inside the result box, and the result appears only when complete.
- Missing service or model, timeout, invalid response, invalid input and out-of-date results are handled clearly, with no fake values. Switching the language keeps input and results and formats numbers for the locale.
- Service errors (502/503/504 with a problem body) reach the UI with their localized message in every lab; a proxy error without a body still shows the network error.
- Earlier labs start and work without Ollama or model weights. Native and Compose setup is documented; no automatic large download, no model files in Git, no paid calls. *(2026-12-22, [ADR-013](../decisions/ADR-013.md): Compose now downloads the models at startup, in a separate service the API does not wait for; the native setup and the API itself still download nothing.)*
- Under the hood lists the actual backend files. Automated tests and the manual review are complete before EXP-004. The opt-in real smoke test is recorded separately from mocked tests.

## Tests

**Backend (xUnit):**
- `CosineSimilarity`: identical, orthogonal, opposite, same direction with different length, symmetry, values near the limits, unequal length, zero vector, NaN and infinity.
- About examples: read `aboutExamples.json`; check the Figure 1/2 vectors give Hound > Cat > Computer relative to Dog, every animal–computer pair is positive and lower than every animal–animal pair, and the Figure 3 values match the rounded 0.97, 0.00 and -1.00.
- Validator: blank, missing, 600 and 601 code units, unpaired surrogate, exact strings preserved.
- Endpoint, with a fake `HttpMessageHandler` registered through `ConfigureTestServices` on the shared `WebApplicationFactory<Program>` fixture, customized per test with `WithWebHostBuilder`:
  - The request sent to Ollama contains the configured model, both texts with the prefix exactly once and in order, and `truncate: false`.
  - The response keeps vector order and the signed score.
  - Ollama 404 naming a missing model (both wordings) → 503 `EMBEDDING_MODEL_NOT_AVAILABLE`.
  - Connection refused, or a connection that ends while the answer is read → 503.
  - Timeout → 504.
  - Learner cancellation → no 504.
  - Other Ollama error → 502 `EMBEDDING_FAILED`.
  - Wrong count (one or three vectors, none, or a null vector), dimensions, NaN, zero vector or model → 502 `INVALID_EMBEDDING_RESPONSE`.
  - No provider text in responses.
  - Body limit → 413; malformed JSON → 400.
- `LabProblems.Upstream` envelope.
- Refinement (2026-12-03): a lone surrogate sent as a JSON escape gives `INVALID_REQUEST`; a 404 without “model … not found” and a non-JSON 404 give `EMBEDDING_FAILED`; `NaN` and `Infinity` literals in Ollama's JSON give `INVALID_EMBEDDING_RESPONSE`; a learner cancellation cancels the request to Ollama with no timeout; an unexpected exception gives 500 `EMBEDDING_FAILED` without its text.
- Refinement (2026-12-03, third review): the `NaN` and `Infinity` cases use 768 values, so only the literal makes the answer invalid; an unknown character set in `Content-Type` is read as UTF-8 (a 200 succeeds, a missing-model 404 is still recognized); a learner cancellation ends with an information log entry and no error; the trailing slash keeps an escaped path (`%2F`) and goes before a query; `CosineSimilarity` clamps a rounding result of 1.0000000000000002 to 1. Its `InvalidOperationException` for a clearly out-of-range result guards against a bug in the formula and cannot be reached with finite inputs, so it has no test.
- An opt-in smoke test against a real Ollama, skipped unless an environment variable is set (name chosen in implementation and documented in README). It checks model identity, 768 dimensions, finite values, self-similarity close to 1, Portuguese and English input, and a 600 code unit input of rare characters. No semantic score assertions in CI. Record the exact commands and results; never claim an unrun test.

**Frontend (Vitest):**
- The lab registry and route; LAB-XXX still hidden.
- Sample files parse with the expected IDs in both languages; selecting a sample fills both fields without running.
- Subtitle, About parts, figure captions and fixed-example labels in both locales. Figure values come from the fixture and are formatted per locale (decimal comma in pt-BR). The drawing positions match the fixture coordinates (including the inverted y axis). No focusable elements in figures.
- Translation key parity and namespace registration.
- `labApi`: a 503 with a problem body returns its code; a 503 without a body returns `NETWORK_ERROR`. The existing tests of every lab pass.
- Layout: the order of the left column (Text A, Text B, sample, model, run button) and that the results are in the right column, vectors before the similarity. During a run, the result box shows only the loading message, with no “Result” title and no previous result. Heights and alignment cannot be checked in jsdom; they are part of the manual review.
- Errors: every general error code (including an unknown code as `UNKNOWN_ERROR`) and every text error code from the API, localized in both languages; the screen-reader announcement only after a successful run; a request still running when the learner leaves the page is aborted and its answer ignored; a language switch reformats the vector values and keeps the out-of-date note.
- Result: four decimal places per locale, including negative values, with raw values unchanged; dimensions, first 22 values, ellipsis and last value (position 768, labelled for screen readers), no count caption; out-of-date note; loading and duplicate prevention; late response ignored; every error code localized; language switch keeps state; tooltip opens on focus.

**Manual:** both languages, both themes, desktop and 360 px wide; earlier labs without Ollama; then a real CPU-only run after setup, native and Compose. No UI test is presented as evidence about meaning.

## Limitations

One model and selected examples cannot establish general semantic quality. Related does not mean equivalent; antonyms, ambiguity, word order and negation may produce surprising values. Being trained on many languages does not guarantee equal quality in all of them. The values are not probabilities and have no universal threshold. Embeddings from different models or settings must not be compared directly; this includes LAB-004, which uses the same model with other instructions. The values observed in EXP-004 (for example, no pair below 0.57) describe this model, its similarity instruction and the tested samples only. The lab uses the model's similarity mode, which the model card says is not intended for retrieval; search uses other input formats. The two-dimensional figures are invented teaching examples. The model artifact, input preparation, runtime and hardware can affect results. The quality and resource use of the quantized model are not measured. Errors that the page finds in a text before sending it (for example an empty text) are shown under the text and linked to it, but not announced to screen readers when the button is pressed; LAB-001 and LAB-002 behave the same, and the maintainer left a change for a later decision across labs (2026-12-03). The character counter counts UTF-16 code units, the unit of the 600 limit, and calls them characters to keep the UI simple: an emoji or another character outside the basic range counts as 2. No training, internal model representations, dimensionality reduction, storage or retrieval in this lab.

## Under the Hood

Backend files only, reconciled with the actual file names after implementation:
- `AiEngineeringLab.Api/Features/TextEmbeddings/TextEmbeddingsEndpoints.cs` (HTTP boundary and registration)
- `AiEngineeringLab.Application/UseCases/TextEmbeddings/TextEmbeddingsValidator.cs` (input limits)
- `AiEngineeringLab.Infrastructure/Ollama/OllamaEmbeddings.cs` (the exact request to Ollama: model, prefixed inputs, `truncate: false`, and the check of the answer)
- `AiEngineeringLab.Domain/Embeddings/EmbeddingFormats.cs` (the similarity prefix)
- `AiEngineeringLab.Application/UseCases/TextEmbeddings/TextEmbeddingsUseCase.cs` (generate, compare)
- `AiEngineeringLab.Domain/Embeddings/CosineSimilarity.cs` (the calculation)

Follow the existing Under the hood conventions; link only files and symbols that exist. No frontend files and no JSON.

## Sources

Checked 2026-12-02 during the `/plan-lab` review (Microsoft first):

- Microsoft Learn, [Embeddings in .NET](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/embeddings). Supports that embeddings are “numeric representations of non-numeric data” encoded as “a vector (a long array of numbers)”. It does not describe how to compare vectors and says nothing about the meaning of individual dimensions.
- Microsoft Learn, [Understand embeddings in Azure OpenAI](https://learn.microsoft.com/en-us/azure/ai-foundry/openai/concepts/understand-embeddings) (canonical URL `https://learn.microsoft.com/en-us/azure/foundry-classic/openai/concepts/understand-embeddings`). Supports that “cosine similarity measures the cosine of the angle between two vectors” and that it is commonly used to compare embeddings. It does not say anything about normalized vectors.
- Microsoft Learn, [Use the IEmbeddingGenerator interface](https://learn.microsoft.com/en-us/dotnet/ai/iembeddinggenerator). Shows `OllamaApiClient` used as an `IEmbeddingGenerator`. It was the alternative considered and rejected for this lab (see API and architecture). The page shows no provider-specific option such as `truncate`.
- Ollama, [Generate embeddings](https://docs.ollama.com/api/embed). Supports the `model`, `input`, `truncate` (default `true`; when `false`, “returns an error”) and `dimensions` fields and the response fields. It does not say whether the embeddings are normalized.
- Ollama, [Errors](https://docs.ollama.com/api/errors). Supports “404: Not Found (model doesn't exist, etc.)” and the JSON `error` property.
- Google, [EmbeddingGemma model card](https://gemma.ai/models/embeddinggemma/model-card-v1/) (the former `ai.google.dev/gemma/docs/embeddinggemma/model_card` URL redirects here). Supports:
  - an output of 768 dimensions (with 512, 256 or 128 via MRL);
  - a “maximum input context length of 2K”;
  - training data “in 100+ spoken languages”;
  - the `task: sentence similarity | query:` format, with the note “This is not intended for retrieval use cases”;
  - a “Terms of Use” entry that links to Google's terms (the page itself does not quote them), with no open-source license named on the page.
- Ollama, [EmbeddingGemma](https://ollama.com/library/embeddinggemma). Supports that the model “requires Ollama v0.11.10 or later”. It mentions no prompt template or prefix.
- Ollama, [EmbeddingGemma tags](https://ollama.com/library/embeddinggemma/tags). Supports the tag `300m-qat-q4_0`, its 239 MB size, digest prefix `101341d65c2c` and 2K context.

Added 2026-12-03 during `/refine-lab LAB-003` (checked that day):

- Google for Developers, Machine Learning, [Measuring similarity from embeddings](https://developers.google.com/machine-learning/clustering/dnn-clustering/supervised-similarity?hl=en). Supports that when vector lengths are normalized to 1, “the three measures become proportional to each other” (Euclidean distance, cosine and dot product), with Euclidean distance `sqrt(2 - 2cos)`. Used for the decision not to add more metrics.
- Kim Anh Nguyen, Sabine Schulte im Walde, Ngoc Thang Vu (2016), [Integrating Distributional Lexical Contrast into Word Embeddings for Antonym–Synonym Distinction](https://aclanthology.org/P16-2074/), ACL 2016. Supports that “antonyms and synonyms often occur in similar contexts, which makes it challenging to automatically distinguish between them” and that distributional models “tend to retrieve both synonyms ... and antonyms ... as related words”. Read from the PDF (abstract and introduction).
- Kawin Ethayarajh (2019), [How Contextual are Contextualized Word Representations?](https://aclanthology.org/D19-1006/), EMNLP-IJCNLP 2019. Supports that in almost all layers of BERT, ELMo and GPT-2 “the representations of all words occupy a narrow cone in the vector space” and that “the average cosine similarity between uniformly randomly sampled words is non-zero”. It does not study EmbeddingGemma or sentence-embedding models.
- Microsoft Learn, [Foundry Models sold by Azure](https://learn.microsoft.com/en-us/azure/ai-foundry/openai/concepts/models) (checked 2026-12-03). Its embeddings table lists output dimensions “text-embedding-ada-002 (version 2) 8,192 1,536” and “text-embedding-3-large 8,192 3,072” (max request tokens, output dimensions). Supports “hundreds or even thousands of numbers for each text”.
- Ollama, [LICENSE](https://github.com/ollama/ollama/blob/main/LICENSE) (checked 2026-12-03): “MIT License … Permission is hereby granted, free of charge”. Supports calling Ollama a free program.
- Google, [EmbeddingGemma model card](https://gemma.ai/models/embeddinggemma/model-card-v1/) (checked again 2026-12-03, review round 2). Its prompt table recommends “Retrieval (Query)”: `task: search result | query:` and “Retrieval (Document)”: `title: {title | "none"} | text: {content}`. Supports “In a search, the question and the passages get different instructions”.
- Ollama, [server/routes.go](https://github.com/ollama/ollama/blob/main/server/routes.go) (main branch, checked 2026-12-03). Its 404 answers for a missing model use two wordings: `model '%s' not found` and `model %q not found, try pulling it first`. Supports matching a missing model by “starts with `model ` and contains ` not found`”.
Added 2026-12-03 during the third review round (checked that day):

- Microsoft Learn, [Embeddings in .NET](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/embeddings) (checked again): “Embeddings are the way LLMs capture semantic meaning. They're numeric representations of non-numeric data that an LLM can use to determine relationships between concepts.” and “Vector databases are designed to store and process vectors, so they're a natural home for embeddings.” Supports, with the model card row below, “which words and sentences tend to be related”, and “a vector database, a database designed for this kind of data”.
- Microsoft Learn, [Vector databases for .NET AI apps](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/vector-databases): “Embeddings are numeric representations of data that preserve semantic meaning. Words, documents, images, audio, and other types of data can all be vectorized.” With the Azure OpenAI page (“The embedding is an information dense representation of the semantic meaning of a piece of text”), supports “a word, a sentence, a paragraph or a whole document”.
- Google, [EmbeddingGemma model card](https://gemma.ai/models/embeddinggemma/model-card-v1/) (checked again): “This model was trained on a dataset of text data that includes a wide variety of sources totaling approximately 320 billion tokens.” Supports “has already learned, from large amounts of text” (the UI does not mention tokens).
- Microsoft Learn, [Understand embeddings in Azure OpenAI](https://learn.microsoft.com/en-us/azure/foundry-classic/openai/concepts/understand-embeddings) (checked again): it says that counting “the number of common words between documents” “doesn't scale”, because larger documents share more words “even among disparate topics”. This supports only part of “Embeddings can capture relationships that counting words cannot”, which is therefore recorded as project wording below.
- Checked and not used: the Microsoft Learn page *Understand embeddings in Azure OpenAI* (listed above) does not say anything about normalized vectors or equal rankings; the abstract of Samenko et al. (2020), *Intuitive Contrasting Map for Antonym Embeddings* (arXiv 2004.12835), does not support the claim about antonyms and contexts.

**Established concepts:** embeddings as learned numerical representations of words or whole documents (Microsoft Learn *Embeddings in .NET* and *Vector databases for .NET AI apps*, EmbeddingGemma model card); the cosine similarity formula (standard mathematics); for vectors that all have the same length, ranking pairs from the smallest to the largest distance between their tips gives the same order as ranking them from the highest to the lowest cosine similarity (standard mathematics; see the Google page above). The last one is recorded here only; the UI does not teach it.

**Simplified educational examples:** the two-dimensional vectors and the angles of the figures.

**Simplified educational statements (project wording, no source):** that a single number of an embedding “usually has no meaning we can name”; that embeddings “usually take more computation than counting words” (not measured in this lab); that embeddings “can capture relationships that counting words cannot” (the Azure OpenAI page above supports only part of it, and the lab's samples show examples, not proof); that being trained on many languages “does not mean it works equally well in all of them” (a caution: the model card claims no equal quality, and the lab does not measure it).

**Project decisions:**
- one multilingual model and its similarity prefix;
- the signed score with four decimal places;
- the first 22 values and the last value shown, with no count caption;
- the two-column Experiment layout, with columns of equal height;
- cosine similarity as the only metric (see Outputs and visualizations);
- figures as React components;
- a direct HTTP client;
- the 600 code unit limit and the 45 s timeout;
- the optional Compose profile;
- the error codes, including a 404 that does not name a missing model being reported as `EMBEDDING_FAILED`;
- an unexpected failure is logged with the exception type and the two text lengths only, never the exception message (it could repeat the learner's text);
- the model name shown from a frontend constant;
- the always-mounted screen-reader announcement of a completed run.

**Supported for other models, hedged for this one:** that antonyms may get close values (Nguyen et al. 2016, about distributional models) and that unrelated texts may get values above zero (Ethayarajh 2019, about ELMo, BERT and GPT-2). Neither source studies EmbeddingGemma; the text says “may”, and EXP-004 is where values for this model are observed.

**Hypothesis, not verified:** the identical similarity prefix makes up most of the input when each text is a single word, and may raise the values of short pairs. Not tested by EXP-004 (executed 2026-12-03), whose protocol always sends the prefix; not stated in the UI. Also unverified: the worst-case assumption of at most 3 model input pieces per code unit, checked in [Verification before implementation](#verification-before-implementation).

**Added on 2026-12-07 (cross-lab review refinement):**
- **Observed with this lab's model, from [EXP-004](../experiments/EXP-004-text-embeddings.md) (recorded results, not a general property):** opposite words got positive values, far from -1 (`Happy`/`Sad` 0.61, `Feliz`/`Triste` 0.62, `Hot`/`Cold` 0.74, `Quente`/`Frio` 0.83); no pair scored below 0.57; some differences between pairs were small (`Cachorro`/`Gato` − `Cachorro`/`Computador` = 0.023); negation (0.82, 0.85) and word order (0.98, 0.97) scored very high. The About text says "in the experiment recorded for this lab" for these observations. That a model "does not necessarily place [opposites] in opposite directions" rests on Nguyen et al. (2016), above, and on these observations.
- Microsoft Learn, [Information retrieval (RAG)](https://learn.microsoft.com/en-us/azure/architecture/ai-ml/guide/rag/rag-information-retrieval) (checked 2026-12-07): "Vector similarity measures like cosine distance capture general semantic relatedness, but they don't evaluate whether a specific chunk actually answers the query." Supports the Part 2 sentence that the closest passage does not always answer the question. The page is about answering a query, not about equivalence of meaning: "a high value means that the model relates the two texts, not that they have the same meaning" rests on the negation and word-order observations of EXP-004 above.
- **Project statements:** comparing pairs that share a text is project advice (the samples “Related words”, “Two animals” and “Unrelated words” share their first text, which a test checks); that values obtained with another model or instruction should not be compared follows from the Limitations above and from LAB-004's different instructions.

## Localization checklist

*(Checked 2026-12-03 during the v0.4.0 release preparation: each item is covered by the tests listed above and by the samples in `datasets/text-embeddings/`.)*

- [x] Both locales include the title, subtitle, the three About parts, figure captions and labels, sample categories, Experiment labels, the tooltip, the screen-reader label of the last vector value and every error code.
- [x] Matching `textEmbeddings.json` keys in `en-US` and `pt-BR`; common navigation and home keys; namespace registration.
- [x] Locale-aware numbers with raw data unchanged; language switching keeps state; persistence and fallback tested.
- [x] Samples are equivalent teaching cases; the ambiguity examples are culturally appropriate (river bank in English, park bench in Portuguese); the cross-language samples stay mixed-language.
