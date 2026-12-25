# LAB-001 — Introduction to Chunking

pt-BR name: **Introdução ao Chunking**. The identifier `LAB-001`, the route `/labs/chunking`, the endpoint `POST /api/labs/chunking/run` and the technical names in code (`chunking` namespace, `Features/Chunking`) are unchanged.

## Introductory nature

*(Added 2026-11-25.)*
- This lab is an **introduction** to chunking, not a complete treatment of the subject.
- The three strategies implemented here (fixed size, paragraphs and sentences) are **not all the chunking strategies that exist**. They were chosen because they can be understood without any concept from later labs.
- The implementations are **deliberately simplified for teaching**. They count characters, not tokens. The sentence rule is plain punctuation, not language analysis. Chunk size has no relation to any model limit.
- More advanced strategies (for example token-based, recursive or semantic chunking) may be explored after the labs that introduce the knowledge they need. See [Possible future evolution](../roadmap.md#possible-future-evolution-not-scheduled) in the roadmap.

## Status

Specification **approved** by the maintainer (2026-11-24), with the change recorded in [ADR-005](../decisions/ADR-005.md): the sample text is a static frontend resource and the API has a single endpoint.

**Implemented (2026-11-25). Accepted by the maintainer on 2026-11-26** after six `/review-lab` cycles, with the four low-severity findings of the sixth review deferred by the maintainer (see [Deferred at acceptance](#deferred-at-acceptance)). Before that: Automated tests pass and a manual smoke test passed locally and with Docker Compose. Implementation notes that refine this specification are marked *(implementation note)* below.

**First `/review-lab` (2026-11-25):** no high-severity findings. The medium and low findings were fixed by `/refine-lab` on the same day (see [Refinement after the first review](#refinement-after-the-first-review)).

**Second `/review-lab` (2026-11-26):** no high-severity findings; three medium (tooltip copy and sources) and several low findings, fixed by `/refine-lab` on the same day (see [Refinement after the second review](#refinement-after-the-second-review)).

**Third `/review-lab` (2026-11-26):** no high- or medium-severity findings; the low findings were fixed by `/refine-lab` on the same day (see [Refinement after the third review](#refinement-after-the-third-review)).

**Fourth `/review-lab` (2026-11-26):** no high- or medium-severity findings; the low findings (spec traceability and test robustness) were fixed by `/refine-lab` on the same day, together with a change to the Run button that the maintainer approved (see [Refinement after the fourth review](#refinement-after-the-fourth-review)). After that refinement the full test suite was run again (backend 90/90, frontend 130/130).

**Fifth `/review-lab` (2026-11-26):** no high- or medium-severity findings; two low findings and one cosmetic adjustment were fixed by `/refine-lab` on the same day (see [Refinement after the fifth review](#refinement-after-the-fifth-review)). 

**Sixth `/review-lab` (2026-11-26):** no high- or medium-severity findings; its four low findings were deferred when the maintainer accepted the lab (see [Deferred at acceptance](#deferred-at-acceptance)).

**Released in v0.1.0** (tag `v0.1.0` on commit `c98eae8`, 2026-11-26; status recorded on 2026-11-30). **Updated in v0.3.0 (2026-12-02):** a new last paragraph of the About text and no “Real measurement” note. **Refined on 2026-12-07** (cross-lab educational review; About text only): see [Refinement 2026-12-07 (cross-lab review)](#refinement-2026-12-07-cross-lab-review). Validated by the maintainer on 2026-12-07, who waived a new review. **Released in v0.5.1 (2026-12-07)** ([release notes](../releases/v0.5.1.md)).

### Refinement after the first review

*(2026-11-25, approved by the maintainer.)*
- **Subtitle in every lab:** one plain-language sentence with the practical question, right below the title and before the About text ([ADR-003](../decisions/ADR-003.md)). It uses no term that only the About text explains.
- **One text size:** the subtitle, the About text and all text inside the cards and tooltips use the body size. Only headings and the highlighted value of a summary metric are larger.
- **Copy:** the About text now says that the three strategies are simplified for teaching, says how paragraphs are detected, names the Chunk size setting and uses "labs" instead of "lessons". The pt-BR copy uses "fragmentos" consistently. Tooltips explain Start/End, the unit, percentage points and what "cuts inside words" does not check.
- **Errors:** `TOO_MANY_CHUNKS` has a message for fixed size (estimate, change chunk size or overlap) and one for paragraphs and sentences (exact count, use a shorter text). A decimal in a number field is rejected next to that field before any request (`NOT_A_WHOLE_NUMBER`).
- **Accessibility:** the chunk list is a single Tab stop (roving tabindex: arrow keys, Home and End move between boxes). The text length is no longer a live region. The settings form uses `noValidate`, so the browser's own validation (in the browser's language) never hides the backend's validation errors; `min`/`max` stay as hints.
- **Display:** chunks are numbered from 1 in the UI; the raw `index` in the API response still starts at 0.
- **Spec fixes:** dates, per-strategy volume values (now asserted by a backend test), source layout, sources for the copy, and a limitation of `midWordCuts`.

*(2026-11-26, approved by the maintainer.)*
- **Home page:** the "How every lab works" section, the lab status badges ("Planned", "In review", "Available") and the text explaining them were removed from the home page and the side menu. The project status is tracked in the README, the roadmap and this document.

### Refinement after the second review

*(2026-11-26, approved by the maintainer.)*
- **Subtitle rewritten** as a real question about where to cut and what changes (see [About this lab](#about-this-lab-beginner-ui-copy)).
- **Tokens named only to say they come later:** the About text says sizes are counted in characters, not in tokens, and that tokens are covered in a later lab.
- **Tooltips:** "Chunks" no longer says that more chunks means smaller pieces (overlap gives more chunks of the same size); "Repeated characters" now matches its formula (extra copies, so a character in three chunks counts twice); "Text volume increase" no longer claims what later steps will store. The unit note states that a letter written with a separate accent mark can be split.
- **pt-BR:** measured values use "Comprimento" ("Tamanho do fragmento" is only the setting) and the copy uses "lab" consistently.
- **Sources:** the statements in the subtitle, the About text and the tooltips are mapped to a quote, or listed as a definition, a project decision or behavior observable in this lab (see [References](#references)); the third review completed the lists.
- **Behavior:** a new run puts the keyboard position back on the first chunk; text that is not a number in a number field (for example "1e") is rejected next to the field instead of being sent as missing; Enter in a settings field does nothing while a run is in progress; the chunk list is named once, by its region.
- **Home page copy:** the introduction says the lab "points to" the backend code (paths and functions, not the code itself), and the LAB-001 card mentions the three strategies instead of only overlap.

### Refinement after the third review

*(2026-11-26, approved by the maintainer.)*
- **Tooltips:** "Chunks" says a smaller chunk size or a larger overlap *usually* gives more chunks (the rule that keeps emoji whole can move a cut by one unit); "Repeated characters" says "a character that appears in three chunks counts twice".
- **Copy:** the conclusion names the metrics exactly as the UI does (Chunks, Repeated characters, Cuts inside words); pt-BR says "desde o comprimento do texto", matching "length" in en-US.
- **Focus:** if a chunk box has the keyboard focus when a new result arrives, the focus moves to the first new box instead of being lost.
- **Sources:** the References lists now also cover what the third review found missing (see [References](#references)).

### Refinement after the fourth review

*(2026-11-26, approved by the maintainer.)*
- **Run button:** it uses `aria-disabled` instead of `disabled` during a run. A disabled button loses the keyboard focus in some browsers, so the focus could fall to the page body; now it stays on the button, the button is still announced as unavailable, and the form ignores a submit while a run is in progress.
- **Spec:** "very different sizes" is described as visible with texts whose paragraphs differ in length; the Definitions note covers the first sentence of Chunks and Cuts inside words and the position note; the UI description and the Tests list describe the focus behavior.
- **Tests:** the focus tests use a delayed response, cover a failed run and the Run button, and wait with `waitFor`.

### Refinement after the fifth review

*(2026-11-26, approved by the maintainer.)*
- **Under the hood:** the introduction no longer says that the backend computes every result. It says that every result comes from the backend and that the page only divides two of its numbers for Text volume increase and subtracts the two runs in the comparison (both languages).
- **Spec:** the sample paragraph lengths are exact (95, 141 and 113 characters).
- **Run button:** the hover effect no longer appears while a run is in progress (`aria-disabled:hover:bg-primary`).

### Deferred at acceptance

*(2026-11-26, maintainer decision: the current code is accepted and no further refinement is needed for v0.1.0.)* Open low-severity findings of the sixth `/review-lab`, kept for a later cycle:
- This specification says only one calculation happens in the frontend ("Metrics shown in the UI" and "Scope"); there are two: text volume increase and the Difference column of the comparison. The UI text already says so.
- A test comment in `ChunkingLabPage.test.tsx` still says "The backend computes every result".
- The Under the hood sentence could be clearer for beginners (name the Difference column, avoid "its numbers").
- The status lines did not record the test run after the fifth refinement; the release check on 2026-11-26 ran the full suite on a clean clone (backend 90/90, frontend 132/132).

Not verified at acceptance: the keyboard focus and hover of the Run button during a run in a real browser (jsdom cannot reproduce them; covered by automated tests only).

Also deferred earlier: the cleanup of the unused parts of `components/ui/sidebar.tsx` and a dedicated error code for request bodies over 1 MB.

### Later change to shared UI copy

*(2026-11-29, approved by the maintainer during the LAB-XXX refinement.)* The "Real measurement" note at the top of the Experiment card is the shared `common:labLayout.resultKind.measured` string, so it changed for this lab too. It read "Real measurement: computed by the actual implementation from your input." / "Medição real: calculada pela implementação real a partir da sua entrada." It now reads "Real measurement: computed from your input by this lab's code, not illustrative values (see Under the hood)." / "Medição real: calculada a partir da sua entrada pelo código deste lab, e não valores ilustrativos (veja Por dentro do código)." Reason: "actual implementation" could suggest a production implementation, and a sentence that names only the backend would contradict this lab's Under the hood text (the page computes text volume increase and the comparison differences). No algorithm, metric or test value of this lab changed; its tests check only the start "Real measurement".

*(2026-12-01, approved by the maintainer during a LAB-002 refinement.)* This note was removed from all the labs: results without a label are real, and only simulations have a label (see [ADR-003](../decisions/ADR-003.md#revision-2026-12-01-second)). Nothing else in this lab changed. Its test now checks that the note does not appear.

### Link to the next lab

*(2026-12-01, approved by the maintainer.)* Because the Tokenization lab is now hidden, Text Vectorization (LAB-002) comes after this lab (see [Renumbering of 2026-12-01](../roadmap.md#renumbering-of-2026-12-01)). The About text has a new last paragraph: chunks are still text, many algorithms need numbers, and the next lab represents texts as lists of numbers. It also says that the text does not have to be split first, so the next lab does not depend on this one. LAB-002 does not mention this lab in its introduction, because the maintainer had removed that link. This lab's experiment, algorithms, API and other text did not change. The full frontend suite passed, and the paragraph was checked in Edge in both languages at 1280 and 360 pixels (see the [LAB-002 checks](LAB-002-text-vectorization.md#refinement-2026-12-01-simpler-experiment-and-renumbered-labs)).

### Refinement 2026-12-07 (cross-lab review)

*(Approved by the maintainer after a read-only cross-lab educational review.)* Classification: educational content. The algorithms, the metrics and their tooltips did not change.
- **Overlap and cuts inside words.** The guided step compares Cuts inside words without and with overlap, while the Fixed size bullet says that overlap helps keep continuity. In [EXP-001](../experiments/EXP-001-chunking-overlap.md) the count went from 1 to 3 with overlap, because the chunks start at other places and the cut points land inside other words, while each word cut at a chunk end appeared whole in the next chunk (findings 3 and 4). The step now says that the count may go up instead of down, and that what overlap adds is a repeated stretch at the start of each chunk, where a word cut at the end of the previous chunk can appear whole; the learner checks it in the chunks. Until now this was only in the metric's tooltip.
- **Sentence boundaries.** The scope paragraph said that sentences are found "only by punctuation"; `SentenceChunker` also ends a sentence at a blank line, because it splits each paragraph (see [`sentence`](#sentence)). It now says "punctuation and blank lines".
- **Relative size.** The Sentences bullet said that the strategy "produces smaller chunks than Paragraphs". Sentence chunks are taken from inside paragraphs, so a paragraph with one sentence gives the same chunk: they are usually smaller and never larger.
- **Checks (2026-12-07):** in `src/frontend`, `npx vitest run --maxWorkers=1`: 17 files, 531 tests passed (exit 0), including the tests that compare each lab's About text with this specification and the translation parity tests; `npm run lint` and `npm run build` passed. `dotnet test` (no backend change): 388 passed, 6 skipped (opt-in), 0 failed. An earlier full run was discarded because a stopped run kept writing to the same log and the two runs at once made Vitest workers fail to start. Reviewed by the educational and architecture reviewers; their confirmed findings were applied. **Not checked:** the pages in a browser, on a phone or with a screen reader; no experiment was run again.

## Problem

Many AI applications must work with documents that are too long to handle at once. A common first step is **chunking**: splitting the document into smaller pieces ("chunks") that can be searched or processed separately. The way the text is split changes what each piece contains. This lab lets the learner split a real text with different settings and see exactly where the cuts fall and how much text is repeated.

Practical question (the UI subtitle): *Where should a long document be cut into pieces, and what changes when it is cut differently?* In technical terms: how do chunk size, overlap and splitting strategy change the chunks?

## Terms used in this lab

Chunk, chunk size, overlap and strategy are explained in the About text, before the controls. Character and offset are explained where they appear: the unit note under the summary and the note at the end of each chunk tooltip ("Positions in the original text, counted from 0. End is the first position after the chunk.").

| Term | Plain meaning |
|---|---|
| Chunk | One piece of the original text. |
| Chunk size | The maximum number of characters in a fixed-size chunk. |
| Overlap | Characters at the end of one chunk that are repeated at the start of the next chunk. |
| Strategy | The rule used to decide where to cut: every N characters, at blank lines (paragraphs) or at sentence endings. |
| Offset | The position of a character in the original text, counted from 0. `start` is inclusive and `end` is exclusive, so a chunk is `text[start..end)`. |
| Character (in this lab) | One UTF-16 code unit, the unit JavaScript and .NET use for string length. Most letters, including accented letters like "é", count as 1. Some emoji count as 2. See [Counting convention](#counting-convention). |

## About this lab (beginner UI copy)

*(Revised on 2026-11-25, [ADR-003](../decisions/ADR-003.md).)* The UI shows the text right below the subtitle (see below), with no visible heading, not inside a card and with no optional block after it. "About this lab" ("Sobre este lab") is only its accessible name. It is continuous text of three parts with no subheadings:
1. **Introduction:** what chunking is, that many strategies exist and this introductory lab explores three of them, followed by a bullet list with the pros and cons of each, strategy names in bold.
2. **Use in the flow:** where chunking is used in an AI application, explained with an example.
3. **Conclusion:** three paragraphs.
   - The trade-off and what to try.
   - The introductory scope of the lab and what it cannot prove.
   - *(Added on 2026-12-01.)* Why the next lab represents texts as numbers.

Overlap is described inside the Fixed size bullet, because it is a setting of that strategy, not a strategy of its own. *(Revised 2026-11-25: new copy from the maintainer that stresses the introductory nature of the lab. Revised again on 2026-11-25 after the first review: simplifications stated, paragraph rule explained, Chunk size named, "labs" instead of "lessons".)*

**Subtitle** *(2026-11-25, every lab; rewritten 2026-11-26)*: one sentence between the title and the About text, with the practical question of the lab. It comes before any explanation, so it uses no term that only the About text explains (here: no "chunk size" or "overlap").
- en-US: Where should a long document be cut into pieces, and what changes when it is cut differently?
- pt-BR: Onde cortar um documento longo em pedaços, e o que muda quando o corte é feito de outro jeito?

The text below is the source of truth. It is copied verbatim into `chunking.json`:
- `subtitle` holds the subtitle above;
- `about.introduction` holds the opening sentences;
- `about.strategies.{fixed,paragraph,sentence}` hold the bullet texts;
- `about.usage` holds the example paragraph;
- `about.conclusion`, `about.scope` and `about.nextLab` hold the three conclusion paragraphs (`about.nextLab` since 2026-12-01).

The bold names are not duplicated in the text keys: they are the same `config.strategy.options.*.label` translations used by the Configuration section, so the text and the controls always use the same names. A frontend test fails if the UI text differs from this document.

**en-US**

Chunking is the process of splitting a long text into smaller pieces called chunks. There are many chunking strategies, which can take into account anything from the length of the text to its structure and meaning. In this introductory lab, we will explore three simple strategies:

- **Fixed size**: splits the text into chunks of up to N characters, where N is the Chunk size setting. It is simple, predictable, and produces chunks of similar sizes, but it can split words and sentences in half. In this lab, it is the only strategy that uses overlap, an optional setting that repeats some characters from the end of one chunk at the beginning of the next. Overlap helps keep continuity and context near the split points, at the cost of duplicated text.
- **Paragraphs**: keeps each paragraph the author wrote together (paragraphs are separated by a blank line), but produces chunks of very different sizes, and a long paragraph stays long.
- **Sentences**: produces chunks that are usually smaller than those of Paragraphs (never larger) and tries to keep sentences whole, but a sentence on its own can lose the context of its neighbors, and the simple punctuation rule used in this lab can get abbreviations such as "Dr." wrong.

Imagine an AI-powered application that needs to answer questions about a manual containing hundreds of pages. Instead of sending the entire manual to the AI model with every question, we can prepare the document in advance by splitting its content into smaller chunks. When someone asks a question, the application can retrieve only the relevant chunks and provide them to the model to help generate an answer. This reduces the amount of information processed and avoids sending unnecessary content. The same principle can be applied to PDF documents, Word files, web pages, and other text sources. In later labs, we will explore how these chunks can be stored, retrieved, and used by AI. For now, our focus is on understanding how different ways of splitting a document can influence this process.

There is no single way of splitting that works best in every case. Smaller chunks can provide more specific information but may lose context; larger chunks keep more context but may include text that does not matter to the question. In this lab, the sample is already loaded (Load sample restores it). Use the Fixed size strategy to split it into chunks of 80 characters without overlap and then with 20 characters of overlap, and compare Chunks, Repeated characters and Cuts inside words. With overlap, Cuts inside words may go up instead of down: the chunks start at other places, so the cut points move and can fall inside other words. What overlap adds is a repeated stretch at the start of each chunk, where a word cut at the end of the previous chunk can appear whole; look at the chunks to check it. Then try the other strategies.

This lab presents the fundamentals of splitting text. Its three strategies are simplified for teaching: sizes are counted in characters, not in tokens, the units AI models use to measure text (tokens are covered in a later lab), and are not tied to the input limit of any model; paragraphs are found only by blank lines, and sentences only by punctuation and blank lines. More advanced strategies may be explored in later labs, as new concepts are introduced. The lab shows how the text is divided, but it does not measure the quality of an AI's answers: no AI model is used here.

At the end of this lab, the document is split into chunks, but each chunk is still text. Many algorithms used to group texts or find information need numbers. In the next lab, we will see how to represent a text as a list of numbers based on the words it contains. This text can be a whole document or a single chunk: splitting the document is not required. To make each number easy to follow, we will use very short texts.

**pt-BR**

Chunking é dividir um texto longo em pedaços menores, chamados fragmentos (chunks). Existem diversas estratégias de chunking, que podem considerar desde o comprimento do texto até sua estrutura e significado. Neste lab introdutório, vamos explorar três estratégias simples:

- **Tamanho fixo**: corta o texto em fragmentos de até N caracteres, em que N é a configuração Tamanho do fragmento. É simples, previsível e gera fragmentos de tamanho parecido, mas pode cortar palavras e frases ao meio. Neste lab, é a única estratégia que utiliza overlap, uma configuração opcional que repete alguns caracteres do fim de um fragmento no início do próximo. O overlap ajuda a manter a continuidade e o contexto perto dos pontos de corte, ao custo de texto repetido.
- **Parágrafos**: mantém juntos os parágrafos que o autor escreveu (os parágrafos são separados por uma linha em branco), mas gera fragmentos de tamanhos muito diferentes, e um parágrafo longo continua longo.
- **Frases**: gera fragmentos geralmente menores que os de Parágrafos (nunca maiores) e procura preservar frases completas, mas uma frase sozinha pode perder o contexto das vizinhas, e a regra simples de pontuação utilizada neste lab pode errar em abreviações como "Dr." (doutor).

Imagine uma aplicação de inteligência artificial que precisa responder perguntas sobre um manual de centenas de páginas. Em vez de enviar todo o manual ao modelo de IA a cada pergunta, podemos preparar o documento antecipadamente, dividindo seu conteúdo em fragmentos menores. Quando alguém faz uma pergunta, a aplicação pode buscar apenas os fragmentos relevantes e fornecê-los ao modelo para ajudar na construção da resposta. Isso reduz a quantidade de informações processadas e evita enviar conteúdo desnecessário. O mesmo princípio pode ser aplicado a documentos PDF, arquivos Word, páginas web e outras fontes de texto. Nos próximos labs, veremos como esses fragmentos podem ser armazenados, buscados e utilizados pela IA. Por enquanto, nosso foco é entender como a forma de dividir um documento pode influenciar esse processo.

Não existe uma forma de cortar que seja a melhor para todos os casos. Fragmentos pequenos podem fornecer informações mais específicas, mas perder contexto; fragmentos grandes guardam mais contexto, mas podem trazer texto que não importa para a pergunta. Neste lab, o exemplo já vem carregado (Carregar exemplo o restaura). Use a estratégia Tamanho fixo para cortar em fragmentos de 80 caracteres sem overlap e depois com 20 caracteres de overlap, e compare Fragmentos, Caracteres repetidos e Cortes no meio de palavras. Com overlap, Cortes no meio de palavras pode subir em vez de cair: os fragmentos começam em outros lugares, então os pontos de corte mudam e podem cair no meio de outras palavras. O que o overlap acrescenta é um trecho repetido no início de cada fragmento, onde uma palavra cortada no fim do fragmento anterior pode aparecer inteira; observe os fragmentos para conferir. Depois, experimente as outras estratégias.

O lab apresenta os fundamentos da fragmentação de textos. As três estratégias são simplificadas para fins didáticos: os tamanhos são contados em caracteres, não em tokens, as unidades que os modelos de IA usam para medir texto (os tokens serão vistos em um lab futuro), e não têm relação com o limite de entrada de nenhum modelo; os parágrafos são identificados apenas por linhas em branco, e as frases, apenas pela pontuação e por linhas em branco. Estratégias mais avançadas poderão ser exploradas nos próximos labs, conforme novos conceitos forem introduzidos. O lab mostra como o texto fica dividido, mas não mede a qualidade das respostas de uma IA: nenhum modelo de IA é usado aqui.

Ao final deste lab, o documento está dividido em fragmentos, mas cada fragmento ainda é um texto. Muitos algoritmos usados para agrupar textos ou encontrar informações precisam de números. No próximo lab, veremos como representar um texto por uma lista de números com base nas palavras que ele contém. Esse texto pode ser um documento inteiro ou um fragmento: dividir o documento não é obrigatório. Para acompanhar cada número, usaremos textos bem curtos.

Scope note: the second paragraph explains the idea with an example and leaves storage and retrieval to later labs. Embeddings, vector databases and retrieval are covered by later labs (see the roadmap); this lab does not implement them. The copy does not explain tokens, embeddings or meaning-based (semantic) splitting, because those concepts belong to later labs. It names tokens once, only to say that sizes are not counted in them and that a later lab covers them (CLAUDE.md: "Name later concepts only to say they will be covered later"; maintainer decision, 2026-11-26).

## Scope

In scope:
- Three strategies: `fixed` (fixed size with optional overlap), `paragraph` and `sentence`.
- Real backend processing; the frontend only displays results.
- Colored chunk boxes with overlap highlights and per-chunk data (offsets, length, overlap, mid-word cut) in tooltips; summary metrics; comparison with the previous run; backend code references.

Out of scope: embeddings, vector search, LLM calls, token-based chunking, recursive chunking, semantic chunking and other advanced strategies, language-aware sentence detection, persistence of runs on the server, file upload (paste or sample only).

## References

Checked on 2026-11-25 and again on 2026-11-26 (both pages loaded and every quote below found on them during the reviews). Only what these pages say is attributed to them. Below, **[A]** is *Chunk Documents* and **[B]** is *Chunking Phase*.

- Microsoft Learn, *Chunk Documents* (Azure AI Search): <https://learn.microsoft.com/en-us/azure/search/vector-search-how-to-chunk-documents>.
  - It describes **fixed-size chunks** with **overlap**. It gives "10-15%" as an example and suggests starting with 512 tokens and 25% overlap.
  - It describes **variable-sized chunks** based on end-of-sentence punctuation, end-of-line markers or document structure.
  - It describes **semantic chunks**.
  - It notes that chunk length can be measured in characters or tokens (token chunking is marked as preview).
  - Its reason for chunking is that it helps "stay under the maximum token input limits of chat completion and embedding models".
- Microsoft Learn, *Develop a RAG Solution on Azure - Chunking Phase* (Azure Architecture Center): <https://learn.microsoft.com/en-us/azure/architecture/ai-ml/guide/rag/rag-chunking-phase>.
  - It lists **fixed-size parsing, with overlap** (characters or tokens), **sentence-based parsing** and **semantic chunking** (using embeddings).
  - It also lists custom code, language model augmentation, document layout analysis and graph-based chunking.
- Neither page presents "recursive chunking" as a strategy. It appears only as the name of a third-party tool (LangChain's recursive text splitter). The roadmap lists it as a possible topic, not as a Microsoft classification.

How this lab relates to these references:
- Its **Fixed size** strategy corresponds to fixed-size chunking with overlap, measured in characters only.
- Its **Sentences** strategy is a simplified form of sentence-based chunking.
- Its **Paragraphs** strategy is a simple structure-based split at blank lines.

Statements in the UI (subtitle, About text and tooltips) and where they come from (checked 2026-11-26):

| Statement in the UI | Source | What the source says |
|---|---|---|
| Many strategies exist; they can take into account the length of the text, its structure or its meaning. | [A] | The strategy table has rows for "Fixed-size chunks", "Variable-sized chunks based on content characteristics" and "Semantic chunks" ("Break content into meaningful units that preserve context and semantic relationships"). |
| Fixed size is simple. | [B] (partly) | For fixed-size parsing: "Engineering effort: Low", "Processing cost: Low". "Predictable", "similar sizes" and "can split words" are observable in this lab (see below). |
| Overlap helps keep continuity and context near the split points, at the cost of duplicated text. | [A] | "overlapping a small amount of text between chunks can help maintain continuity and context"; an overlap "duplicates a small amount of content in each chunk". |
| A sentence on its own can lose the context of its neighbors. | [B] | For sentence-based parsing: "each chunk might not capture the full context of an idea or meaning". |
| The application retrieves only the relevant chunks instead of sending the whole manual; this reduces what is processed. | [B] | "pass relevant information, and remove irrelevant information"; "If you try to pass entire documents or oversized chunks, it's expensive, might overwhelm the token limits of the model". |
| The same principle applies to PDF documents and web pages. | [A]; [B] | [A] applies its examples to "NASA's Earth at Night e-book PDF file" (its page description also says "chunking PDFs, HTML files, and other large documents"). [B] lists "web pages" among semi-structured documents. |
| There is no single way of splitting that works best in every case. | [A]; [B] | [A]: "The optimal choice of parameters depends on how the chunks are used"; "The optimal overlap might vary depending on your content type and use case". [B]: "experiment with various chunking approaches". |
| Smaller chunks may lose context; larger chunks keep more context. | [B]; [A] | [B]: "Chunks that are too small and don't contain sufficient context to address the query can result in poor outcomes". [A]: "Larger chunks and overlapping strategies help preserve context". |
| Larger chunks may include text that does not matter to the question. | [B] (partly) | "If you pass information to a language model that's not relevant to the query, you can get inaccurate or unrelated responses." The page does not tie this to chunk size directly. |
| Sizes are not counted in tokens, the units AI models use to measure text, and are not tied to the input limit of any model. | [A] | "maximum token input limits of chat completion and embedding models"; "each token is around four characters of text for common OpenAI models"; chunk length is "the maximum number of characters or tokens". |
| (Tooltip "Chunks") A larger overlap usually gives more chunks for the same text. | [A] | Its example table gives 172 chunks for `pages` with length 1000 and overlap 0, and 216 with overlap 200. Also observable in this lab. |

**Link to the next lab:**

| Statement in the UI | Source | Notes |
|---|---|---|
| Many algorithms used to group texts or find information need numbers. | Source (machine learning), simplified + project inference (search) | scikit-learn, [Feature extraction, text section](https://scikit-learn.org/stable/modules/feature_extraction.html#text-feature-extraction): most algorithms expect "numerical feature vectors with a fixed size rather than the raw text documents with variable length", about machine learning algorithms; it also covers grouping. For finding information, it says only that TF-IDF was first a term weighting scheme for information retrieval, so that part is a project inference (the project's reading, which the page does not state directly). Recorded in the [LAB-002 sources](LAB-002-text-vectorization.md#sources), checked again on 2026-12-01. |
| The next lab represents a text, whole or split, as a list of numbers based on its words, and uses very short texts. | Project statement | It describes LAB-002, where each document has at most 60 characters. Splitting is not required there. |

**Observable in this lab (shown by the lab's own results, not cited):**
- Fixed size produces chunks of similar sizes (all but the last reach the chunk size, or one unit less to keep an emoji whole), is predictable (the same input always gives the same chunks) and can cut words and sentences ("Cuts inside words"; the chunk boxes show cuts in the middle of sentences).
- (Tooltip "Chunks") For the same text, a smaller chunk size usually gives more chunks. The estimate `ceil((textLength - overlap) / (chunkSize - overlap))` grows as the chunk size shrinks; the rule that keeps emoji whole can move a cut by one unit, which is why the copy says "usually".
- Paragraphs keep each paragraph the author wrote together and produce chunks of very different sizes, which is visible with texts whose paragraphs differ in length (the sample paragraphs have 95, 141 and 113 characters, so the difference there is moderate; [A] also names "Variable-sized chunks based on content characteristics"); a long paragraph stays one long chunk, because paragraphs are never split (see [Limitations](#limitations)).
- Sentences produce smaller chunks than Paragraphs (with the sample: 6 chunks against 3) and keep each sentence whole by cutting only after sentence-ending punctuation; the punctuation rule splits "Dr." (asserted by `SentenceChunkerTests.Abbreviation_IsSplit_KnownLimitation`).
- A letter written with a separate accent mark can be split between chunks (see [Limitations](#limitations)).
- (Tooltip "Cuts inside words") With overlap, a word cut at the end of one chunk may appear whole in the next, and the count does not check that (see [Limitations](#limitations)).

**Definitions, not claims:** the tooltips that say what a metric is and how it is computed (Original text, Total chunk length, Average chunk length, Repeated characters, Text volume increase, and the first sentence of Chunks and of Cuts inside words) follow [Metrics shown in the UI and their formulas](#metrics-shown-in-the-ui-and-their-formulas). The unit note follows [Counting convention](#counting-convention). The position note in each chunk tooltip follows the "Offset" row of [Terms used in this lab](#terms-used-in-this-lab). The Under the hood introduction ("Every result on this page comes from the backend; the page only divides two of its numbers to compute Text volume increase and subtracts the two runs in the comparison") follows the same metrics section, which documents that only those two calculations happen in the frontend.

**Project decisions (simplified teaching statements, not attributed to a source):**
- "Word files" is a teaching example of another common text source; neither page names Word.
- "We can prepare the document in advance by splitting its content" describes the example application; the sources describe chunking as a step before retrieval, but do not use this wording.
- "Smaller chunks can provide more specific information". The closest wording found is [A]: "you might get better results if you chunk at a finer grain" for content with many sub-topics.
- "Larger chunks may include text that does not matter to the question": the link between chunk size and irrelevant text is a teaching simplification of the partly supporting quote in the table above.
- (Tooltip "Cuts inside words") "Cuts like these can separate information that belongs together".
- (Tooltips "Chunks" and "Text volume increase") each chunk, and any extra text, is something "the next steps of the application" have to handle. Those steps (storage, retrieval) are covered by later labs.
- (Comparison note) "Whether a change is good or bad depends on what you need" follows the project rule that comparisons stay neutral (CLAUDE.md: never imply that one configuration is universally optimal).

## Counting convention

- All lengths and offsets are **UTF-16 code units**, the same unit as `string.Length` in .NET and `String.prototype.length` in JavaScript. The frontend can therefore highlight a chunk with `text.slice(start, end)`.
- **Surrogate pairs** (for example most emoji, such as 🙂) are never split. If a fixed-size boundary would fall between the two halves of a pair, the boundary moves back by one code unit, so that chunk is one unit shorter. The real length of every chunk is reported.
- **Known limitation:** characters built from several code points (a letter plus a separate combining accent, flag emoji, emoji joined with zero-width joiners) can be split between chunks. This is documented in Limitations. *(Revised 2026-11-25: the optional "How characters are counted" explanation was removed from the UI. The unit note under the summary explains the unit in plain words: characters as JavaScript and .NET count them, most letters including "é" count as 1, some emoji count as 2.)*
- **No text normalization.** The API processes the text exactly as received. Browsers convert line breaks in a `<textarea>` to `\n`, so pasted Windows (`\r\n`) text arrives with `\n`. The API still accepts `\r\n` (for example from curl) and counts each `\r` as one unit.

## Algorithms

All strategies are deterministic: the same input always produces the same output.

### `fixed`
1. `start = 0`.
2. `end = min(start + chunkSize, textLength)`. If `end < textLength` and `text[end-1]` is a high surrogate, `end = end - 1`.
3. Emit chunk `text[start..end)`.
4. If `end == textLength`, stop. Otherwise `nextStart = end - overlap`; if `text[nextStart]` is a low surrogate, `nextStart = nextStart - 1`, which keeps the pair whole and repeats one more unit.
   *(Implementation note)* With `overlap = chunkSize - 1`, the two surrogate adjustments can cancel the step (`nextStart <= start`), which would make the loop never finish. A progress guard then sets `nextStart = start + 1`, or `start + 2` if that position is the second half of a pair. Covered by `FixedSizeChunkerTests.MaximumOverlap_WithEmoji_StillTerminatesAndNeverSplitsPairs`.
5. Whitespace is kept exactly as is; chunks are never trimmed.

Worked examples (no longer shown in the UI; kept as hand-checked algorithm examples and asserted by `FixedSizeChunkerTests.WorkedExample_*`):
- "The cat sat on the mat." (23 units), size 10, overlap 0 → `The cat sa` · `t on the m` · `at.`; overlap 3 → `The cat sa` · ` sat on th` · ` the mat.`.
- "O gato subiu no telhado." (24 units), size 10, overlap 0 → `O gato sub` · `iu no telh` · `ado.`; overlap 3 → `O gato sub` · `subiu no t` · `o telhado.`.

### `paragraph`
- Paragraph separator: a line break followed by one or more lines containing only spaces or tabs, then a line break. Regex: `\r?\n([ \t]*\r?\n)+`.
- Each paragraph is trimmed of leading and trailing whitespace. Offsets point to the trimmed span in the original text. Empty paragraphs are skipped.
- `chunkSize` and `overlap` do not apply. Paragraphs are never split or merged, so very long paragraphs stay long.

### `sentence`
- A sentence ends after `.`, `!`, `?` or `…` (with any directly following closing quotes or brackets `"”'’)]`) **when followed by whitespace or the end of the text**. A paragraph separator also ends a sentence.
- Each sentence is trimmed; offsets point to the trimmed span. Empty sentences are skipped.
- `chunkSize` and `overlap` do not apply.
- Known simplifications, shown as limitations: abbreviations such as "Dr. Silva" or "e.g. this" are split; decimals such as "3.14" are not split, because no whitespace follows the dot; text without these punctuation marks becomes one sentence.

For `paragraph` and `sentence`, whitespace between chunks is not part of any chunk. The metric `uncoveredLength` makes that visible.

## Inputs and parameters

| Field | Type | Rules |
|---|---|---|
| `text` | string | Required; must contain at least one non-whitespace character; maximum 100,000 code units. |
| `strategy` | `"fixed"` \| `"paragraph"` \| `"sentence"` | Required. |
| `chunkSize` | integer | Required for `fixed`; 10–5,000. Ignored by the other strategies. |
| `overlap` | integer | Optional for `fixed` (default 0); `0 <= overlap < chunkSize`. Ignored by the other strategies. |

The request body is limited to 1 MB. A fixed-size run that would produce more than 10,000 chunks is rejected before processing; the estimated count is `ceil((textLength - overlap) / (chunkSize - overlap))`.

UI defaults: sample text, `fixed`, `chunkSize` 80, `overlap` 0, matching the experiment. The chunk size and overlap fields are shown only when the strategy is `fixed`.

Sample: `datasets/chunking/sample.txt` (354 code units, LF line endings, English). The sample is raw data and is **not translated**: the same text is used in both languages so results are comparable.

The sample is a **static frontend resource**, not an API responsibility ([ADR-005](../decisions/ADR-005.md)):
- `datasets/chunking/sample.txt` is the single source of truth. Its content is never copied by hand into source code or other files.
- The frontend imports it at build time with Vite's raw import (`?raw`) through a `@datasets` alias that points to the repository `datasets/` folder. The text becomes part of the frontend bundle, so "Load sample" works instantly and needs no request.
- Vite's dev server must be allowed to read that folder (`server.fs.allow`), because it is outside the frontend project root.
- "Load sample" only fills the textarea; the learner still presses Run, which sends the text to `POST /api/labs/chunking/run` like any pasted text.

## API and architecture

### Endpoint
`POST /api/labs/chunking/run` is the **only** endpoint of this lab. It receives the text and configuration, runs the algorithm and returns the chunks and all metrics. The API has no knowledge of the sample file.

### Successful response (200)
```json
{
  "strategy": "fixed",
  "configuration": { "chunkSize": 80, "overlap": 20 },
  "countingUnit": "utf16-code-unit",
  "chunks": [
    { "index": 0, "start": 0, "end": 80, "length": 80, "overlapWithPrevious": 0, "endsMidWord": true, "content": "..." }
  ],
  "metrics": {
    "textLength": 354,
    "chunkCount": 0,
    "totalChunkLength": 0,
    "coveredLength": 0,
    "uncoveredLength": 0,
    "repeatedLength": 0,
    "redundancyRatio": 0.0,
    "minChunkLength": 0,
    "maxChunkLength": 0,
    "averageChunkLength": 0.0,
    "midWordCuts": 0
  }
}
```
Numbers in this example are placeholders showing the shape only; they are not results.

Definitions:
- `configuration` echoes only the parameters that were **applied**: `chunkSize` and `overlap` are `null` for `paragraph` and `sentence`.
- `overlapWithPrevious` is the number of code units this chunk shares with the previous chunk: `max(0, previous.end - start)`.
- `endsMidWord` is true when the character before `end` and the character at `end` are both letters or digits (`char.IsLetterOrDigit`). It is always false for the last chunk.
- `totalChunkLength` is the sum of chunk lengths. `coveredLength` is the number of source positions inside at least one chunk. `uncoveredLength = textLength - coveredLength`. `repeatedLength = totalChunkLength - coveredLength`. `redundancyRatio = repeatedLength / coveredLength`.
- `midWordCuts` is the number of chunks with `endsMidWord = true`.

### Metrics shown in the UI and their formulas

*(Revised 2026-11-25.)* The API keeps returning **every** metric above; the contract and the algorithms did not change. The UI shows only a selection, so the main view teaches the concept and the technical detail stays available on demand. All values come from the API response. Only "text volume increase" is computed in the frontend, as a division of two returned numbers (`src/frontend/src/features/chunking/summaryMetrics.ts`).

| Metric (UI label) | Formula | Shown for |
|---|---|---|
| Chunks | `chunkCount` | all strategies |
| Original text | `textLength` | all strategies |
| Total chunk length | `totalChunkLength` = Σ chunk lengths | all strategies |
| Average chunk length | `averageChunkLength` = `totalChunkLength / chunkCount` | all strategies |
| Repeated characters | `repeatedLength` = `totalChunkLength − coveredLength` | fixed size only |
| Text volume increase | `(totalChunkLength − textLength) / textLength` | fixed size only |
| Cuts inside words | `midWordCuts` | fixed size only |

**Redundancy vs text volume increase.**
- **Redundancy** (`redundancyRatio`, returned by the API but not shown) is `repeatedLength / coveredLength`: the share of the *covered* text that is repeated. It ignores text that is in no chunk.
- **Text volume increase** is `(totalChunkLength − textLength) / textLength`: how much more text there is to store and process compared with the *whole* original document. It can be negative when a strategy drops the whitespace between chunks (blank lines, line breaks and spaces).
- For **fixed size** every character is covered (`coveredLength = textLength`), so both values are **equal**. With the sample, size 80 and overlap 20: 100 / 354 = 28.2 %.
- For **paragraph** and **sentence** they differ: nothing is repeated (redundancy 0 %), and the volume changes only by the whitespace that is in no chunk. The UI does not show either value for these strategies, because overlap does not apply there. With the sample (3 paragraphs of 2 sentences each):
  - **paragraph**: 3 chunks, total 349; the 2 blank lines (2 units each) and the final line break are dropped: −5 / 354 = −1.4 %;
  - **sentence**: 6 chunks, total 346; the space between the 2 sentences of each paragraph is dropped too: −8 / 354 = −2.3 %.

  These values come from the real implementation and are asserted by `ChunkingUseCaseTests.Sample_ParagraphAndSentence_DropOnlyWhitespaceAndNeverCutInsideWords`.

**Why some metrics are fixed-size only.** Overlap only exists in the fixed-size strategy. Paragraph and sentence chunks always end at punctuation or a blank line, so `endsMidWord` is always false for them, and `midWordCuts` is always 0 (asserted with the sample by the same test).

Metrics returned by the API but not shown: `coveredLength`, `uncoveredLength`, `redundancyRatio`, `minChunkLength`, `maxChunkLength`. Developers can read them from the raw response (see [Reproduction](#reproduction)).

### Error contract (400)
RFC 7807 problem details with a stable `errors` list. The `title` is English and meant for developers; the UI never shows it and localizes `code` with `parameters` instead.

```json
{
  "type": "https://github.com/ai-engineering-lab/errors/validation",
  "title": "Invalid chunking request",
  "status": 400,
  "errors": [
    { "code": "OVERLAP_OUT_OF_RANGE", "field": "overlap", "parameters": { "min": 0, "max": 79, "actual": 80 } }
  ]
}
```
The `type` URI is a placeholder until a public repository URL exists.

| Code | Field | Parameters |
|---|---|---|
| `INVALID_REQUEST` | — | — (malformed JSON or wrong types) |
| `TEXT_REQUIRED` | `text` | — |
| `TEXT_TOO_LONG` | `text` | `max`, `actual` |
| `STRATEGY_REQUIRED` | `strategy` | — |
| `STRATEGY_UNSUPPORTED` | `strategy` | `actual`, `supported` |
| `CHUNK_SIZE_REQUIRED` | `chunkSize` | — |
| `CHUNK_SIZE_OUT_OF_RANGE` | `chunkSize` | `min`, `max`, `actual` |
| `OVERLAP_OUT_OF_RANGE` | `overlap` | `min`, `max`, `actual` |
| `TOO_MANY_CHUNKS` | — | `max`, `estimated` |

Frontend-only codes: `NOT_A_WHOLE_NUMBER` (a decimal, or text that is not a number such as "1e" (`validity.badInput`), in the chunk size or overlap field; checked before the request and shown next to that field, because the API answers a decimal with `INVALID_REQUEST`, which has no field), `NETWORK_ERROR` (API unreachable, including 502/503/504 from the Vite or nginx proxy) and `UNKNOWN_ERROR` (unexpected status or body, or an error code the frontend does not know). The settings form uses `noValidate`: the browser's own validation would block the request with a message in the browser's language, so every other rule is left to the API. All independent validation errors are returned together; `OVERLAP_OUT_OF_RANGE` is only checked when `chunkSize` is valid.

*(Implementation notes)*
- A body over 1 MB returns **HTTP 413** with `INVALID_REQUEST`. No new code was added, because the UI cannot produce such a body: 100,000 code units serialize to well under 1 MB.
- `TOO_MANY_CHUNKS` is checked before processing for `fixed` (estimate) and after splitting for `paragraph` and `sentence`. For those two strategies `estimated` is the actual count. The UI therefore has two messages, chosen by the strategy of the request that failed: `errors.tooManyChunks` (fixed size: "about N", use a larger chunk size or a smaller overlap) and `errors.tooManyChunksStructural` (paragraphs and sentences: the exact count, use a shorter text). The API contract is unchanged.
- Translation keys for errors are camelCase (`errors.invalidRequest`, `errors.overlapOutOfRange`, ...). i18next reserves `_` for plural and context suffixes, so the API codes are mapped to keys in `src/frontend/src/features/chunking/format.ts` (`errorTranslationKeys`). The codes themselves are unchanged in data.

### Source layout
```
src/backend/                  (one project per layer since 2026-12-25, ADR-022)
  AiEngineeringLab.Api/Features/Chunking/
    ChunkingEndpoints.cs      maps /api/labs/chunking/run
    ChunkingContracts.cs      request/response records and their mapping
  AiEngineeringLab.Application/UseCases/Chunking/
    ChunkingUseCase.cs        validation + strategy dispatch + metrics
    ChunkingValidator.cs, ChunkingErrorCodes.cs
    ChunkingInput.cs, ChunkingResult.cs
  AiEngineeringLab.Domain/Chunking/
    FixedSizeChunker.cs
    ParagraphChunker.cs
    SentenceChunker.cs
    SourceSpan.cs             a range of the text, and its whitespace trimming
    Chunk.cs                  one chunk, and the chunks of a list of spans
    ChunkingMetrics.cs        the summary metrics and their calculation
    ChunkingStrategies.cs
  AiEngineeringLab.Tests/     Unit/ and Integration/, with the same folders as the projects
src/frontend/src/features/chunking/
  ChunkingLabPage.tsx         uses LabLayout
  api.ts                      typed fetch call and error parsing
  sample.ts                   imports @datasets/chunking/sample.txt?raw
  format.ts                   locale number formatting, error messages, run labels
  summaryMetrics.ts           metrics shown per strategy, text volume increase
  types.ts                    mirrors the backend contracts
  components/                 ChunkBoxes, SummaryCards, RunComparison, MetricLabel
src/frontend/src/i18n/locales/{en-US,pt-BR}/chunking.json
```

*(2026-11-30: reading the request and returning problem details moved to the API's `Http/` folder, and sending the request and reading its errors moved to `src/frontend/src/lib/labApi.ts`. All labs share this code, and this lab's behavior did not change. See [Shared HTTP code](LAB-002-text-vectorization.md#shared-http-code).)*

Plain functions, no interfaces or DI beyond what Minimal APIs need. Since 2026-12-24 ([ADR-021](../decisions/ADR-021.md)), `ChunkingUseCase` (then `ChunkingRunner`) is a class injected into the endpoint, like the runners of the other labs; the algorithms are still plain functions. No new NuGet or npm packages: the chunk boxes use plain CSS and the tooltips use the shadcn/ui Tooltip already in the project.

Infrastructure changes (approved):
- **API Docker build: unchanged.** Its context stays `src/backend`.
- **Frontend Docker build context stays `src/frontend`.** Compose gives the build read access to the datasets folder as a named additional context (`additional_contexts: { datasets: ./datasets }`), and the Dockerfile copies it with `COPY --from=datasets`. Inside the image the frontend lives at `/repo/src/frontend` and the datasets at `/repo/datasets`, mirroring the repository, so the same relative alias works locally, in CI and in Docker. This needs Docker Compose 2.17 or later, which must be stated in the README.
- `vite.config.ts`: a `@datasets` alias to `../../datasets` and `server.fs.allow` including that folder. `tsconfig.app.json`: the matching path. A `*.txt?raw` module type comes from `vite/client`.
- Add `.gitattributes` with `datasets/** text eol=lf` so the sample keeps 354 code units on every OS once git is initialized.
- Add route `/labs/chunking` and a navigation link. *(2026-11-26: the home card and side menu no longer show a lab status such as "In review" or "Available"; the project status is tracked in the README, the roadmap and this document.)*

## Outputs and visualizations (UI)

In order, inside `LabLayout`:
1. **Subtitle** and **About this lab**: the subtitle right below the title, then the text above, with no heading, no card and no optional block after it.
2. **Experiment** card ("Experimento"), with real results and no label (only simulations have one), and with every element of the experiment:
   - **Settings (top, one row):** strategy radio group with the strategy names only (their pros and cons are in "About this lab"); chunk size and overlap inputs, with ranges in their help text and as `min`/`max` hints (the overlap maximum follows the chunk size), **shown only when Fixed size is selected**. For the other strategies they are invisible, not focusable and hidden from screen readers, but keep their space, so the panels below do not move when the strategy changes. Their values are kept. Enter in either field runs the lab, except while a run is in progress.
   - **Left:** labelled textarea with the maximum length in its help text and the current length below it (part of the textarea's description, not a live region); buttons "Load sample" (fills the textarea from the bundled sample, with no request), "Clear" and "Run", in that order ("Run" shows "Running…" during a run and is unavailable through `aria-disabled`, so it keeps the keyboard focus); the sample file path.
   - **Alignment:** the left and right panels share the rows of one grid (CSS subgrid on large screens): title, help line, box, footer. The text box and the chunk box always start and end at the same height.
   - **Right:** the text returned by the API, one colored box per chunk in order. Whitespace is preserved (`pre-wrap`). The overlapping prefix uses the previous chunk's color and is underlined (not color alone), with accessible text "repeated from previous chunk". A tooltip on each box (hover or keyboard focus) shows the chunk number (from 1; the raw `index` in the data starts at 0), start, end and length, then a note that positions are counted from 0 and End is the first position after the chunk; **for fixed size only**, also the overlap with the previous chunk and whether it ends inside a word. The list is a single Tab stop (roving tabindex): the arrow keys, Home and End move between boxes, and Tab leaves the list. If a chunk box has the focus when a new result arrives, the focus moves to the first new box; otherwise the focus is not moved. The sentence about underlined overlap in the legend also appears only for fixed size. Loading, error (localized, listing every error) and empty states appear in this panel.
   - **Summary cards:** one compact card per metric shown for the strategy (see [Metrics shown in the UI](#metrics-shown-in-the-ui-and-their-formulas)), with the unit "characters" under lengths. Each name has an information button whose tooltip (hover or keyboard focus) explains, in plain words, what the metric is and why it matters.
   - **Comparison** (from the second run on): the settings of each run (strategy, plus chunk size and overlap for fixed size), then a table with the columns Metric | Previous run | Current run | Difference.
     - Only metrics relevant for **both** strategies are listed.
     - Difference = current − previous: signed integers, one decimal for the average, percentage points for the volume increase.
     - The difference is neutral: no colors, and no "better/worse" wording.
     - If the two runs used different texts, a discreet note says that this is not a controlled comparison on the same document.
3. **Under the hood** card: repository-relative paths and function names of the **backend** implementation only (for example `src/backend/AiEngineeringLab.Domain/Chunking/FixedSizeChunker.cs — FixedSizeChunker.Split`).

The text inside both cards lines up horizontally with the "About this lab" text. The subtitle, the About text, all text inside both cards (help lines, notes, legends, table, buttons, code paths, the text box and the chunk boxes) and the tooltips use the same size as the body text. Only the headings and the highlighted value of each summary metric are larger.

Removed on 2026-11-25 ([ADR-003](../decisions/ADR-003.md)):
- the "Questions to explore" section, the "Download JSON" button, the request JSON shown under the hood and the frontend file reference;
- later the same day: the separate Input, Configuration and Processing and results sections (merged into the Experiment card); the chunk table, length distribution and source view (replaced by the colored boxes and their tooltips); the strategy descriptions under the radio buttons and the "not applicable" note (the fields are hidden instead).

Display rules: numbers use `Intl.NumberFormat` with the current language (1234 → "1,234" / "1.234"; the ratio is a percent with 1 decimal → "12.5%" / "12,5%"). Offsets, raw text and chunk content are never localized. Changing language keeps the text, configuration, current and previous results and error state.

## Localization

- Namespace `chunking` in `src/frontend/src/i18n/locales/{en-US,pt-BR}/chunking.json`, registered in `src/i18n/index.ts`. Shared labels (states, layout headings) stay in `common`.
- Top-level keys: `title`, `subtitle`, `about.*`, `input.*`, `config.strategy.options.{fixed,paragraph,sentence}.label`, `config.chunkSize.*`, `config.overlap.*`, `config.run`, `results.*` (chunk boxes and their tooltip, metrics and their tooltip explanations, previous run, states), `underTheHood.*`, `errors.<key>`. Card headings ("Experiment", "Under the hood") and the accessible name "About this lab" live in `common` under `labLayout`.
- Error messages interpolate parameters, for example en-US `"Overlap must be between {{min}} and {{max}} (received {{actual}})."` and pt-BR `"O overlap deve estar entre {{min}} e {{max}} (recebido: {{actual}})."`. Interpolated numbers are formatted with the current locale.
- **No plural-suffixed keys** (`_one`, `_other`): CLDR plural categories differ between English and Portuguese, which would break key parity. Use "Label: value" formats instead (for example "Chunks: 4" / "Fragmentos: 4").
- Strategy identifiers (`fixed`, `paragraph`, `sentence`) and error codes are stable identifiers, never translated in data; only their labels are translated.

## Acceptance criteria

1. **Bilingual education:** the subtitle, right below the title, then the "About this lab" text (three parts, no heading, no card, no subheadings: introduction with a bullet per strategy, use in the flow, conclusion), are visible before the controls in en-US and pt-BR, with the copy in this document. The simplifications of the three strategies are stated in that text.
2. **Complete translation:** every control, help text, table heading, metric label and unit, state and error message (all codes above) exists in both `chunking.json` files with identical keys; nothing user-facing is hardcoded.
3. **Language switch:** switching keeps the input, configuration, current and previous results and displayed errors (re-rendered in the new language), with no new request.
4. **Input:** editable text, sample loading from the static frontend resource built from `datasets/chunking/sample.txt` (no hand-made copy and no sample endpoint), three strategies, and controls that match the validation rules.
5. **Real results:** only actual backend output is displayed, all inside the single Experiment card, with no label (only simulations have one):
   - one colored box per chunk with overlap highlights;
   - per-chunk offsets and length in tooltips (mouse and keyboard), plus overlap and mid-word marker for fixed size only;
   - summary cards with the metrics for the strategy and plain-language tooltips;
   - a neutral comparison with the previous run (shared metrics only, settings of both runs, note when the texts differ).
   
   The API contract and the full set of returned metrics are unchanged.
6. **States:** loading, empty, network error and validation errors are shown and localized. No fake or placeholder results are ever displayed.
7. **No JSON in the UI:** neither the request nor the response is shown or offered for download as JSON.
8. **Transparency:** Under the Hood names the real backend files and functions; limitations are visible.
9. **Accessibility:** all controls are labelled and keyboard-operable; the chunk list is a single Tab stop with arrow-key navigation; highlights do not rely on color alone; errors are announced (`role="alert"`) and linked to their fields (`aria-describedby`), including a decimal or text that is not a number in a number field.
10. **One text size:** the subtitle, the About text, the text inside both cards and the tooltips use the body size; only headings and the highlighted metric values are larger.
11. **Tests:** all tests listed below pass; the README and this document contain the reproduction steps.

## Tests

Backend (xUnit):
- Validation: each error code with its parameters; several errors returned together; malformed JSON → `INVALID_REQUEST`; boundaries chunkSize 9/10/5000/5001, overlap −1/0/size−1/size.
- Empty and whitespace-only text → `TEXT_REQUIRED`; 100,000 accepted, 100,001 → `TEXT_TOO_LONG`; `TOO_MANY_CHUNKS` for fixed (estimate), sentence and paragraph (exact count after splitting).
- Sample: paragraph → 3 chunks, total 349; sentence → 6 chunks, total 346; no repeated text and `midWordCuts == 0` for both.
- Fixed: text shorter than the size → 1 chunk; length exactly equal to the size → 1 chunk; length 2 × size → 2 chunks; overlap offsets and `overlapWithPrevious`; overlap = size − 1; whitespace preserved; both worked examples produce exactly the documented chunks.
- Unicode: an emoji at the boundary is not split (and reported lengths shrink accordingly); "é" counts as 1; a combining accent may be split (documents the limitation).
- Paragraph: `\n\n`, `\r\n\r\n`, blank lines containing spaces, a single paragraph, leading/trailing blank lines.
- Sentence: `. ! ? …`, closing quotes, "3.14" not split, an abbreviation split (documented), no punctuation → one sentence, `\n` and `\r\n` after a terminator, `\r\n\r\n` as a paragraph break.
- Invariant for all strategies: `content == text[start..end)`, chunks ordered, metrics consistent with chunks.
- Determinism: the same request twice → identical response.
- Integration (`WebApplicationFactory`): the run endpoint, the 400 problem details shape, and `GET /api/labs/chunking/sample` → 404 (the endpoint must not exist).

Frontend (Vitest + Testing Library; `fetch` is mocked **in tests only**):
- Page order in both locales: title, subtitle (verbatim from this document, no "chunk size" or "overlap"), then the "About this lab" text (no heading, no card, no optional block) before the controls, in three parts (introduction with one bullet per strategy named like the Configuration options and overlap only under Fixed size, use in the flow, conclusion), identical to this document; no "Questions to explore".
- Under the hood lists only backend files.
- Single source for the sample: the text loaded by "Load sample" is byte-for-byte equal to `datasets/chunking/sample.txt` read from disk in the test (354 code units, no `\r`), and loading it makes no `fetch` call.
- Running, and rendering of the chunk boxes (content, overlap marks, numbers from 1) and summary cards from a response; chunk tooltips on hover and keyboard focus with the position note, without overlap or mid-word data for paragraph and sentence; metric explanations in tooltips (hover and keyboard).
- The chunk list is a single Tab stop; arrow keys, Home and End move the focus and the Tab stop; a new run starts again on the first chunk; if a chunk box has the focus when a new result arrives, the focus moves to the first new box, and otherwise the focus is not moved (a failed run keeps the focus where it is); the Run button keeps the focus during a run (`aria-disabled`, not `disabled`) and a second click or Enter does not start another run; the list is named once, by its region.
- One text size: no `text-xs`, `text-sm` or `text-lg` in the subtitle, the About text or either card; the chunk tooltip and the metric tooltips at body size.
- `TOO_MANY_CHUNKS` message per strategy, kept when the strategy changes after the error, in both languages; a decimal, or text that is not a number (`validity.badInput`), is rejected next to its field without a request; Enter does not start a second run while one is in progress; input limits shown on the controls (text maximum, overlap `max` following the chunk size).
- Summary cards: 7 metrics for fixed size, 4 for paragraph and sentence.
- Comparison: column order; settings of both runs; shared metrics only (fixed vs paragraph → 4); signed, neutral differences (no better/worse wording or colors); note when the texts differ.
- `summaryMetrics.ts` unit tests: volume increase equals redundancy for fixed size and differs when text is uncovered; metric selection per strategy.
- Every experiment element is inside the single Experiment card, input before the result panel.
- Every error code localized in both languages with parameters; network error.
- Chunk size and overlap fields shown only for `fixed`, with their values kept when switching back.
- State preserved on language switch (input, configuration, results, previous run, errors).
- Locale number formatting (en-US vs pt-BR).
- No request/response JSON and no JSON download after a run, in both locales.
- Translation parity for `chunking` (extends the existing parity test automatically).

Build checks: `npm run build` and `docker compose build` succeed with the sample bundled. CI runs both.

Manual end-to-end (recorded in the review, not automated): run the API and UI, both locally and with Docker Compose; check that "Load sample" works in both; perform the EXP-001 steps in both languages; check keyboard navigation.

## Limitations

- Characters are UTF-16 code units, not what a person sees as a "letter"; combined characters can be split.
- "Cuts inside words" (`midWordCuts`) uses `char.IsLetterOrDigit` on the two units around the cut. A cut just before a combining accent (U+0301) or between two letters outside the Basic Multilingual Plane is not counted, because those units are not letters on their own. With overlap, a word cut at the end of one chunk may appear whole in the next; the count does not check that.
- Sentence and paragraph detection uses simple punctuation and blank-line rules; it is not linguistic analysis and works best for English and Portuguese prose.
- Paragraph and sentence chunks have no maximum size.
- The lab shows how text is fragmented; it does not measure retrieval quality, answer quality or token counts (tokens are covered in a later lab).
- Processing time is not measured; on this input size it would mostly reflect noise.
- The lab is introductory. Its three strategies are simplified educational implementations and do not cover every chunking strategy. Token-based, recursive, semantic and other advanced strategies are not implemented (see [Introductory nature](#introductory-nature)).

## Under the Hood

The same list is shown in the UI (`sourceFiles` in `ChunkingLabPage.tsx`). Only backend files are listed:

| File (under `src/backend/`) | Symbol | Role |
|---|---|---|
| `AiEngineeringLab.Api/Features/Chunking/ChunkingEndpoints.cs` | `ChunkingEndpoints.RunAsync` | `POST /api/labs/chunking/run`: reads the body, returns problem details |
| `AiEngineeringLab.Application/UseCases/Chunking/ChunkingUseCase.cs` | `ChunkingUseCase.Run` | Validates, picks the strategy, builds the response |
| `AiEngineeringLab.Application/UseCases/Chunking/ChunkingValidator.cs` | `ChunkingValidator.Validate` | Rules, limits and error codes |
| `AiEngineeringLab.Domain/Chunking/FixedSizeChunker.cs` | `FixedSizeChunker.Split` | Fixed size, overlap, surrogate-pair rule, progress guard |
| `AiEngineeringLab.Domain/Chunking/ParagraphChunker.cs` | `ParagraphChunker.Split` | Blank-line rule |
| `AiEngineeringLab.Domain/Chunking/SentenceChunker.cs` | `SentenceChunker.Split` | Punctuation rule |
| `AiEngineeringLab.Domain/Chunking/Chunk.cs` | `Chunk.FromSpans` | Chunk fields, such as position, length and overlap |
| `AiEngineeringLab.Domain/Chunking/ChunkingMetrics.cs` | `ChunkingMetrics.For` | Summary metrics |

## Reproduction

1. Start the API and frontend (see README), or run `docker compose up --build`.
2. Open `/labs/chunking` (`http://127.0.0.1:5173/labs/chunking` locally, `http://127.0.0.1:8080/labs/chunking` with Docker). The sample is already loaded; "Load sample" restores it.
3. Keep `fixed`, size 80, overlap 0, then Run.
4. Change overlap to 20 and Run; the comparison table under the summary shows the previous and the current run.
5. Record the summary metrics shown on screen for both runs (per-chunk data is in the tooltip of each colored box) (used by [EXP-001](../experiments/EXP-001-chunking-overlap.md)).

For developers, the raw API response can be obtained without the UI with curl (Git Bash or any POSIX shell, from the repository root):
```bash
python -c "import json;print(json.dumps({'text':open('datasets/chunking/sample.txt',encoding='utf-8').read(),'strategy':'fixed','chunkSize':80,'overlap':20}))" \
  | curl -s -X POST http://127.0.0.1:5080/api/labs/chunking/run -H "Content-Type: application/json" --data-binary @-
```
The curl command is given for convenience and was not run during implementation; the same requests were sent with PowerShell `Invoke-RestMethod`.

## Localization checklist
- Both languages include labels, the subtitle and About text, the experiment and errors.
- Matching translation keys; locale-aware display; raw data unchanged.
- Language switch, persistence and state preservation verified.
