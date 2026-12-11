# LAB-XXX — Tokenization

## Status

### Hidden since 2026-12-01

Released as **LAB-002** in v0.2.0, and hidden in the app in v0.3.0 (2026-12-02). On 2026-12-01, the maintainer hid this lab in the app, because its topic will be covered much later, and renamed it LAB-XXX until it has a new position (see [Renumbering of 2026-12-01](../roadmap.md#renumbering-of-2026-12-01)). Only its title, comments, specification name and references changed. In the tests, only the expected titles and the path to this file changed. Its behavior, API, samples and all other text are the same, and its tests still run. The entries below marked as records of the old roadmap, and the planning baseline, keep the numbers of their time: the approval paragraph (the update of 2026-11-29), "Roadmap alignment 2026-11-29", "Refinement 2026-11-29 (introduction and transition)" and "Copy correction 2026-11-30".

Checked on 2026-12-01: the complete frontend and backend suites passed, including this lab's tests, and its API returned the same ID for `house` as in EXP-002. The home page and menu do not show the lab, and its address shows "Page not found", in both languages (see the [LAB-002 checks](LAB-002-text-vectorization.md#refinement-2026-12-01-simpler-experiment-and-renumbered-labs)).

*(2026-12-01, approved by the maintainer during a LAB-002 refinement.)* The shared "Real measurement" note was removed from all the labs, because only simulations need a label (see [ADR-003](../decisions/ADR-003.md#revision-2026-12-01-second)). The code of this lab's page did not change: the note came from the shared layout. In its test, only the check for the note changed, and it now checks that the note does not appear. The notes about its text in the history below describe earlier versions.

Before showing it again:
- Give it a number and update its title and references.
- Review the About text in both languages. The introduction says "In the previous lab, we split long texts…" and the conclusion says "The next lab will show…". These sentences described the order of the labs in v0.2, so they may not be true for the new position.
- Remove `hidden: true` from its entry in `src/frontend/src/app/labs.ts`, give it a `module` (since 2026-12-08, Tokenization is intended to open Module 02 — Language Model Foundations, a provisional sequence; see the [roadmap](../roadmap.md#modules)), and update the tests in `src/frontend/src/app/App.test.tsx` and `src/frontend/src/app/modules.test.tsx` that check that it is hidden.

### Approval and release

Specification approved by the maintainer on 2026-11-26 after a `/plan-lab` critical review (sources verified, real tokenizer probed on the candidate samples, English sample replaced, special-token and partial-character policies set). Released in `v0.2.0` (2026-11-30). Implemented on 2026-11-26 by `/implement-lab`; refined on 2026-11-27 (maintainer feedback, then the first `/review-lab` findings) and on 2026-11-29 (the second to sixth `/review-lab` findings, maintainer feedback on About part 2 and two copy suggestions). On 2026-11-29 the maintainer updated the roadmap (LAB-003 is now Classical Text Vectorization) and the introduction and conclusion were aligned with it. The seventh `/review-lab` (2026-11-29) found no high- or medium-severity issues; [EXP-002](../experiments/EXP-002-tokenization.md) was executed the same day. **Accepted by the maintainer on 2026-11-30**, with the seventh review's low-severity findings deferred (see [Deferred at acceptance](#deferred-at-acceptance)). **Released in v0.2.0 (2026-11-30); updated in v0.2.1 (2026-11-30).** The update is described in the copy correction and refinement notes of 2026-11-30 below and in the [v0.2.1 release notes](../releases/v0.2.1.md). Record agreed implementation deviations here; do not silently expand scope.

### Implementation notes (2026-11-26)

Small decisions taken during implementation, within the approved scope:

- **Title:** "LAB-XXX — Tokenization" / "LAB-XXX — Tokenização", following the LAB-001 title convention ("LAB-001 — Introduction to Chunking"); the table below lists the bare name.
- **Translation keys:** error messages use camelCase keys (`errors.textTooLong`, ...) instead of the `errors.TEXT_TOO_LONG` names in the table below, because i18next reserves `_` for plural suffixes (same rule as LAB-001). Counts use a `{{value}}` placeholder, not `{{count}}`, to avoid plural keys. Three strings were added: `errors.unknownError` (an API answer the page does not recognize), `results.errorsIntro` and `results.keptPrevious` (as in LAB-001).
- **Tokenizer identity:** the response's `tokenizer` field names the tokenizer and the library that actually ran (`Tiktoken (Microsoft.ML.Tokenizers 3.0.0)`): "Tiktoken" is fixed text that matches the `TiktokenTokenizer` instance, and the library name and version are read from the assembly; until 2026-11-29 it showed only the library, which contains several tokenizers; `encoding` is `o200k_base`. The UI shows both under the results.
- **Lone surrogates:** System.Text.Json rejects a lone surrogate escape such as `"\ud800"` while reading the body, so the API answers `INVALID_REQUEST` for it. `INVALID_UNICODE` remains for strings that reach the validator with a lone surrogate (covered by unit tests).
- **Sample guidance:** the guidance sentence and the file path appear under the sample buttons whenever the text box contains exactly one sample's text, and the matching button is marked as pressed (`aria-pressed`). Editing the text removes them.
- **Submitted text:** shown in a small read-only box under the results only when the displayed result belongs to an edited input (stale) or contains part-of-a-character tokens, so the exact input of the result stays available.
- **Whitespace markers:** the boxes show `·` for a space, `↵` for a line break (followed by a new row of boxes), `␍` for a carriage return and `→` for a tab; part-of-a-character tokens show `⋯` with a dashed border. Markers are presentation only; the tooltip shows the same value with markers and labels whitespace-only tokens as "Whitespace".
- **Highlight cue:** every occurrence of the hovered or focused ID gets the highlight color, an outline and an underline; all other boxes fade (refinement 2026-11-27, see below).
- **Refinement 2026-11-27 (after `/review-lab`):** controlled tooltips (click, tap and focus open them; Esc clears the selection); faded boxes use gray text for contrast; whitespace is named for screen readers; memoized token boxes; `TEXT_TOO_LONG` is checked before a request (same parameters as the API) and previous errors are cleared when a run starts; the frontend validates the full response shape (`countingUnit` is the literal `utf16-code-unit`); the 500 response uses its own problem type (`.../errors/server`). Copy: sourced or observational wording in About part 2, a conclusion that says how to find shared IDs, how to compare texts of the same length, the trade-off and that the samples are not representative; "Encoding (name of the vocabulary and rules)"; "Contains part of a character"; "lab" instead of "laboratório" in pt-BR, as in LAB-001.
- **Refinement 2026-11-29 (second `/review-lab`):** the highlight is derived from the one open token (Radix-opened first, otherwise the selected one), so highlight and tooltip always show the same token, and the arrow keys take over from a resting pointer; a tap or click outside the list clears the selection; a click re-selects a token that kept the focus after Esc; tooltips hide when their token scrolls out of view (`hideWhenDetached`); the box announces "Token N of M: value" and the tooltip adds only "ID x, occurrences: n" (Radix `aria-label`), so nothing is read twice; whitespace markers use `slate-600`; each box state sets its own background (a shared `bg-slate-50` overrode the highlight's `bg-indigo-100` in the generated CSS); lone surrogates are rejected as `INVALID_UNICODE` before a request; the response must have `tokenCount == tokens.length` and indexes 0..n-1. Copy: memory/processing cost in the trade-off, why the count matters (pricing and a token limit covered in a later lab), a single-factor format observation (JSON on one line vs indented), an honest note that the other samples do not isolate a cause, clearer same-length instructions, the trade-off that one tokenizer cannot show, the byte explanation for partial tokens, ␍ in the legend, and what the page computes itself. "Encoding" stays untranslated in pt-BR (maintainer decision): "codificação" would bring back the confusion with character encoding.
- **Refinement 2026-11-29 (maintainer feedback on About part 2):** the paragraph no longer suggests using the lab to check text before sending it to an AI service, or that learners could send tokens to one. It now says that tokenization happens inside the application, that users send text, and that this lab makes the step visible with a tokenizer running on the learner's computer, without connecting to any AI service. The statement about tokens added by services to format a request was removed from the About text (the limitation on provider requests remains).
- **Refinement 2026-11-29 (third `/review-lab`):** a selection ends on a click outside the results box instead of on `pointerdown`, so dragging the results scrollbar or a touch scroll keeps it; the tooltip can take the focus (`tabIndex=-1`), so a click inside it keeps the selection and the ID can be selected and copied, and Esc or the focus leaving the tooltip ends it. Copy: tokenization happens "inside the system that runs the model"; the token limit is in "a future lab" (it is not the next lab); the JSON observation and the "do not show which factor" caveat moved to the conclusion; "esse equilíbrio" instead of an unexplained "trade-off" in pt-BR; the conclusion says the lab cannot show what a specific AI service would count or charge; the partial-token note says UTF-8 is the format the tokenizer works with; the Japanese hint names the Characters and Tokens metrics.
- **Roadmap alignment 2026-11-29:** the maintainer replaced the roadmap (LAB-003 Classical Text Vectorization; Token-based Chunking and Context Window are no longer labs). The introduction now recalls LAB-001 and separates chunks (fragments of a document) from tokens (much smaller units of any text); the token limit is stated without promising a lab; the conclusion leads to LAB-003 with "counts like these" (a pedagogical link: classical vectorization usually counts words or n-grams, not these subword IDs). Also "sample" in en-US and "não consegue mostrar" in pt-BR.
- **Refinement 2026-11-29 (introduction and transition):** the introduction says that a model works with numbers rather than directly with letters (which also holds for character-level tokens in p4), introduces "tokens" once in p1 and opens p2 with the reason (mathematical operations) and the names tokenization and tokenizer; the transition to LAB-003 says what the next lab "will show" instead of stating its content as settled.
- **Refinement 2026-11-29 (fourth `/review-lab`):** a gesture that starts inside the results box or the tooltip and ends outside keeps the selection (the press position is recorded by a capture `pointerdown`); Esc inside the tooltip returns the focus to the token; the duplicate tooltip blur handler was removed (the tooltip's blur bubbles through the portal to the list); the results-box test now describes a press that does not move the focus; the tokenizer identity reads "Tiktoken (Microsoft.ML.Tokenizers 3.0.0)". Copy: home text names the project ("AI Engineering Lab is…"); p3 invites checking the example words in the experiment; part 2 names the later steps covered by later labs; the conclusion is split into what to try, what the lab cannot show, and the transition; "tokenize" instead of "run" a word; "navegue com o teclado até" and "modelos de IA" in pt-BR. The approved subtitle stays.
- **Refinement 2026-11-29 (pending copy suggestions of the fourth review):** introduction p2 says that what tokens mean is learned by the model in a separate process, covered in later labs ("later steps" could suggest that the model learns while it is used); the home text says that learners experiment with the code that actually runs, shows the results it produces and points to where that code lives in the backend ("real implementation" could suggest a production implementation, and pt-BR repeated "real… reais").
- **Refinement 2026-11-29 (fifth `/review-lab`):** introduction p3 says that the tokenizer's rules "do not necessarily" follow grammar or meaning (the lab does not state a rule for every tokenizer); p2 says that what tokens mean is learned during training, a separate process covered in later labs (now sourced); the C# sample guidance says "names in the code" instead of "identifiers", which p2 uses for token IDs; the length hint and the TEXT_TOO_LONG message call 5,000 the lab's maximum, not a model limit; the home text says that learners run the code on their own inputs; the shared `common:labLayout.resultKind.measured` note (also shown by LAB-001) no longer says "actual implementation". A press that starts on a token and ends outside the results box keeps the selection (the outside-click listeners stay registered for the whole life of the list, and the press position is kept in a ref). Tests: recorded IDs for all five samples, the full emoji sequence with its values and the offset of token 61138; the About test compares the complete paragraph list with the spec, and a new test compares every row of the UI copy table with the JSON files.
- **Refinement 2026-11-29 (sixth `/review-lab`):** the shared "Real measurement" note no longer says that everything is computed in the backend (LAB-001 and LAB-XXX both compute a few values in the page, as their Under the hood text says): it now says "computed from your input by this lab's code, not illustrative values (see Under the hood)"; the home text says "code that applies it" instead of "code that actually implements it" (in LAB-XXX the library implements the algorithm). A click outside takes the focus from a token only while a token is open (after Esc, a click on a button that does not take the focus, as in Safari, leaves it on the token, so a new result can move it to its first token); a right-click or a cancelled gesture no longer counts as a press inside. Tests: the UI copy table is read in full and checked both ways (every lab string except title, subtitle and About is in it); the subtitle and the emphasized words come from the spec. The statement table no longer gives an unsourced example about other tokenizers, and the training sentence is classified as "Source, simplified".
- **Copy correction 2026-11-30 (after v0.2.0, not part of that release):** the maintainer reordered the roadmap and LAB-003 will not compare vectors mathematically, so the last sentence of the conclusion no longer ends with "so they can be compared mathematically" / "para compará-los matematicamente". The link between counting tokens and representing texts by counts stays. The lab numbers in Sources and in the statement table were updated; nothing else in the lab changed.
- **Refinement 2026-11-30 (`/review-lab` of the roadmap change, not part of v0.2.0):** an error about the text is kept together with the submitted text and shown only while the text box holds that same text, so it no longer stays after the learner edits the text or loads a sample, and it does not appear if the text was edited before the answer arrived; it appears again if exactly the same text is restored before another run or Clear. Other errors stay until the next run or Clear, and a language switch keeps and translates every error. Copy: About part 2 says "the token IDs" / "os IDs dos tokens" instead of "these numbers" / "esses números", which could be read as the token counts. Sources and the statement table describe later labs as planned and name all the labs involved.
- **Refinement 2026-11-30 (second `/review-lab` of the roadmap change, not part of v0.2.0):** no change to the lab page, its copy or its behavior. The backend test evidence refers to a tag instead of a commit that an amend had removed from the branch; the test for the same text restored also checks that the error disappears first; the roadmap describes comparing the query with every vector without an unexplained term; and the `/prepare-release` skill lists the changelog reference rule of the development workflow.
- **Refinement 2026-11-30 (third `/review-lab` of the roadmap change, not part of v0.2.0):** documentation only; no change to the lab page, its copy, its behavior or its tests. The browser-validation note under Reproduction no longer contradicts the recorded manual validation. The other changes are in the v0.2.1 release notes and the changelog. The maintainer waived another review (see [Release decisions](../releases/v0.2.1.md#release-decisions)).
- **Development note:** on Windows, running Vitest from a shell whose path starts with a lowercase drive letter (`c:\...`) fails with "Vitest failed to find the current suite" for every test file (not only this lab's). Running from `C:\...` works. This is an environment issue, not a test failure.

### Deferred at acceptance

*(2026-11-30, maintainer decision: the lab is accepted and the low-severity findings of the seventh `/review-lab` are deferred explicitly to a later cycle.)* None of them changes the API, the tokenizer, the samples or the measured values:
- A tooltip opened by pointer hover (token not clicked) closes when the pointer leaves, even if the learner clicked inside it to select and copy the ID. The selection is kept only after the token itself was clicked or focused.
- The comment in `TokenList.tsx`, the test name "… (Safari buttons)" and the sixth refinement note describe the Safari behavior (a click on a button does not take the focus, so the token keeps it) as a fact. It was not verified in Safari; desktop Safari may move the focus away from the token anyway. The code does no harm either way.
- The contract comments in `TokenizationContracts.cs` and `types.ts` say that `value` is null when the token holds "only part of a character"; such a token can also hold whole characters (token 61138 holds a space and the first bytes of 👋), as the Limitations section already says.
- The note above the UI copy table says "regenerated … after the fifth review"; the table already holds the sixth review's text (a test keeps the table equal to the JSON files).
- The metric tooltips (Characters, Tokens) use the default Radix behavior and do not open on touch, unlike the token tooltips, which the page controls for that reason.

Not verified in a real browser or device at acceptance (covered by automated tests in jsdom only): dragging to select the ID past the tooltip edge, scrolling the results with the tooltip focused, the behavior in Safari and touch on real devices.

### Deferred after the review of 2026-11-30

*(Maintainer decision, 2026-11-30.)* Low-severity findings, all already present in v0.2.0:
- The concurrency test in `TokenizationRunnerTests.cs` compares only token IDs. It does not compare token values, which also depend on calls to the shared tokenizer (`Decode`). No thread-safety problem was found.
- No test opens the `/labs/tokenization` route through the application (`App.test.tsx`); the route itself is correct.
- In `docs/roadmap.md`, the LAB-007 note states its feasibility as a fact although it has not been assessed, and Advanced Chunking Strategies needs LAB-005 only to compare strategies by retrieval quality.
- In `docs/roadmap.md`, the statement that the relationships between labs are not mandatory technical dependencies is too broad. For example, on this path LAB-005 uses the text embeddings of LAB-003, and LAB-008 starts from a trained model, the topic of LAB-007.
- In `docs/roadmap.md`, "Token embeddings depend on the tokenizer's vocabulary" goes beyond its quote, which says only that each token is assigned an embedding. The link to the vocabulary is this project's reading, but it is not labelled as such.
- The last item of the [Localization checklist](#localization-checklist) stays open: there is no record of whether the manual evaluation covered both languages before EXP-002.

Possible accessibility problems, **not confirmed** (they need a real browser or screen reader):
- A screen reader may not announce that a successful run has finished.
- In some browsers, a long submitted text may not be scrollable with the keyboard.
- New with the error rule of 2026-11-30, not present in v0.2.0: an error about the text can appear again without a new run when the same text is restored (for example, after running with an empty text box, typing and deleting everything). A screen reader may announce it again.

Planning baseline: the accepted LAB-001 and ADRs in repository snapshot `v0.1.0` (`c98eae856a08bb4a0947569afa13ce4677f3d456`), and the maintainer's roadmap of 2026-11-29 in `docs/roadmap.md`: LAB-001 Introduction to Chunking, LAB-002 Tokenization, LAB-003 Classical Text Vectorization, LAB-004 Token Embeddings, LAB-005 Text Embeddings, LAB-006 Vector Database, LAB-007 Semantic Search, LAB-008 Language Modeling and Training, LAB-009 Language Model Inference, one lab per minor release. (The plan was first written against an earlier roadmap in which LAB-003 was Token-based Chunking.) *(Note, 2026-11-30: the roadmap was reordered after v0.2.0. The list above is the historical baseline; `docs/roadmap.md` has the current order.)*

## Prerequisites

- [LAB-001 — Introduction to Chunking](LAB-001-chunking.md): dividing text into smaller fragments; character counts as a familiar measurement.
- Basic software development knowledge. No knowledge of language model internals, embeddings, context windows, or tokenizer training is required.

## Subtitle (beginner UI copy)

- en-US: How is text split into numbered pieces before an AI model processes it?
- pt-BR: Como um texto é dividido em pedaços numerados antes de ser processado por um modelo de IA?

## About this lab (beginner UI copy)

Render as three continuous parts in `LabLayout.about`, with no visible heading, subheadings, card, or additional optional educational block. Paragraphs below are the approved-direction copy; sample-specific claims must remain consistent with verified samples. The lab compares inputs, not algorithms, so no alternatives/configuration bullet list is required.

### en-US

**Part 1 — Introduction (internal label, not rendered)**

In the previous lab, we split long texts into smaller fragments, called chunks, and measured them in characters. An AI model, however, does not work directly with letters but with numbers: any text it processes, including each chunk, is first split into much smaller units, called tokens, and each token is represented by a number.

This is because AI models perform mathematical operations. Splitting text into tokens is called **tokenization**, and the component that does it is the *tokenizer*. It uses a vocabulary, a list of text units each associated with a numerical identifier (ID), and rules that decide how the text is split and turned into a sequence of these IDs. An ID only points to an entry in the vocabulary: the number on its own does not tell what the token means or how similar it is to other tokens. What tokens mean is learned by the model during its training, a separate process covered in later labs.

A token does not necessarily correspond to a word: a word may be represented as a whole or split into several parts. Consider the words “developer”, “redeveloped” and “undeveloped”. Instead of having a separate vocabulary entry for every word, a tokenizer may represent a word by combining smaller units that already exist and reusing their IDs. This does not mean that words with the same root will always be split the same way or share tokens: segmentation (how the text is split) depends on the tokenizer's algorithm, vocabulary and rules, which do not necessarily follow the grammar or meaning of the words. In the experiment, you can check whether this tokenizer reuses any part of them.

This strategy is called *subword tokenization*, where subwords are parts of words. It can represent a wide variety of words, including words that are not in the vocabulary as a whole. Using whole words tends to require larger vocabularies, which take more memory, while using individual characters tends to produce longer sequences of tokens, which take more processing; subwords seek a balance between the two. Spaces, numbers and punctuation can also be part of tokens. There is no universal way to turn text into tokens: different AI models may use tokenizers with different algorithms, vocabularies and rules, so the same text can produce different tokens, IDs and token counts.

**Part 2 — Use in the flow (internal label, not rendered)**

Imagine the application from the previous lab, which needs to process information from a manual. Before its text fragments are processed by an AI model, they need to be converted into tokens. This also applies to text extracted from documents such as PDF or Word files, to source code and to structured data such as JSON.

In that application, tokenization happens inside the system that runs the model, before the model processes the text: the people who use the application send text, not tokens, and usually never see this step. This lab makes that step visible: a real tokenizer runs on your computer, together with the lab, and splits the text you enter into tokens, without connecting to any AI service. The number of tokens matters because AI services often charge by it and models can process only a limited number of tokens at a time. What the model does with the token IDs, and how text fragments can be stored and searched, are covered in later labs.

**Part 3 — Conclusion (internal label, not rendered)**

Press Run on the sample loaded at the start, then hover over or move the keyboard focus to each token: every occurrence of the same ID is highlighted, so you can find tokens shared by different words. Notice also that a space can be part of a token. Load the other samples (Portuguese or English, Japanese, JSON and C#), or enter your own text, and observe how the segmentation and the token count change. The way the text is written also affects the count: with this lab's tokenizer, the JSON sample written on a single line, without line breaks or spaces, produces fewer tokens than the same data indented; try it. To check whether texts with the same number of characters always produce the same number of tokens, tokenize a common word and note its token count, then tokenize a random sequence of letters with the same number of characters.

The other samples also produce different counts, but they differ in language, content and format at the same time, so they do not show which factor causes each difference. No tokenizer is best for every text: each one balances vocabulary size and sequence length in its own way, and the results depend on the tokenizer used. With only one tokenizer, this lab cannot show that balance itself, what another tokenizer would produce, or how many tokens a specific AI service would count or charge for this text. The samples are short and chosen for teaching; they do not show how every language or format behaves. This lab does not run an AI model or evaluate its ability to interpret the content.

In this lab, we split texts into tokens and counted how many times each one occurs. The next lab will show how counts like these can represent whole texts as lists of numbers, called vectors.

### pt-BR

**Part 1 — Introduction (internal label, not rendered)**

No lab anterior, dividimos textos longos em fragmentos menores, chamados chunks, e os medimos em caracteres. Um modelo de IA, porém, não trabalha diretamente com as letras, e sim com números: qualquer texto que ele processa, inclusive cada chunk, é primeiro dividido em unidades bem menores, chamadas tokens, e cada token é representado por um número.

Isso acontece porque modelos de IA realizam operações matemáticas. A divisão do texto em tokens é chamada de **tokenização**, e o componente que faz isso é o *tokenizer*. Ele utiliza um vocabulário, uma lista de unidades de texto associadas a identificadores numéricos (IDs), e regras que determinam como o texto será dividido e convertido em uma sequência desses IDs. Um ID apenas aponta para uma entrada do vocabulário: o número sozinho não indica o significado do token nem sua semelhança com outros tokens. O que os tokens significam é aprendido pelo modelo durante o seu treinamento, um processo separado, visto em labs futuros.

Um token não corresponde necessariamente a uma palavra: uma palavra pode ser representada integralmente ou dividida em várias partes. Considere as palavras “programador”, “programar” e “programação”. Em vez de possuir uma entrada exclusiva no vocabulário para cada palavra, um tokenizer pode representar uma palavra combinando unidades menores já existentes e reutilizando seus IDs. Isso não significa que palavras com a mesma raiz serão sempre divididas da mesma maneira ou compartilharão tokens: a segmentação (a forma como o texto é dividido) depende do algoritmo, do vocabulário e das regras do tokenizer, que não seguem necessariamente a gramática ou o significado das palavras. No experimento, você pode verificar se este tokenizer reaproveita alguma parte delas.

Essa estratégia é conhecida como tokenização por *subwords* (partes de palavras). Ela permite representar uma grande variedade de palavras, inclusive aquelas que não estão integralmente presentes no vocabulário. Utilizar palavras completas tende a exigir vocabulários maiores, que ocupam mais memória, enquanto utilizar caracteres individuais tende a produzir sequências mais longas de tokens, que exigem mais processamento; as subwords buscam um equilíbrio entre essas abordagens. Espaços, números e sinais de pontuação também podem fazer parte dos tokens. Não existe uma maneira universal de transformar um texto em tokens: diferentes modelos de IA podem utilizar tokenizers com algoritmos, vocabulários e regras distintos, de modo que um mesmo texto pode produzir diferentes tokens, IDs e quantidades de tokens.

**Part 2 — Use in the flow (internal label, not rendered)**

Imagine a aplicação do lab anterior, que precisa processar informações de um manual. Antes que seus fragmentos de texto sejam processados por um modelo de IA, eles precisam ser convertidos em tokens. Isso também se aplica a textos extraídos de documentos, como arquivos PDF ou Word, a código-fonte e a dados estruturados, como JSON.

Nessa aplicação, a tokenização acontece dentro do sistema que executa o modelo, antes de ele processar o texto: quem usa a aplicação envia texto, e não tokens, e normalmente nem vê essa etapa. Este lab torna essa etapa visível: um tokenizer real roda no seu computador, junto com o lab, e divide em tokens o texto que você inserir, sem se conectar a nenhum serviço de IA. A quantidade de tokens importa porque serviços de IA costumam cobrar por ela e os modelos só conseguem processar uma quantidade limitada de tokens de cada vez. O que o modelo faz com os IDs dos tokens e como os fragmentos de texto podem ser guardados e buscados serão vistos em labs futuros.

**Part 3 — Conclusion (internal label, not rendered)**

Execute o exemplo carregado no início e passe o mouse ou navegue com o teclado até cada token: todas as ocorrências do mesmo ID são destacadas, e assim você encontra tokens compartilhados por palavras diferentes. Observe também que um espaço pode fazer parte de um token. Carregue os outros exemplos (português ou inglês, japonês, JSON e C#), ou insira seu próprio texto, e observe como a segmentação e a quantidade de tokens mudam. A forma como o texto é escrito também afeta a quantidade: com o tokenizer deste lab, o exemplo JSON escrito em uma única linha, sem quebras de linha nem espaços, produz menos tokens do que os mesmos dados indentados; experimente. Para verificar se textos com a mesma quantidade de caracteres sempre produzem a mesma quantidade de tokens, tokenize uma palavra comum e anote a quantidade de tokens; depois tokenize uma sequência aleatória de letras com a mesma quantidade de caracteres.

Os outros exemplos também produzem quantidades diferentes, mas diferem ao mesmo tempo em idioma, conteúdo e formato, então não mostram qual fator causa cada diferença. Nenhum tokenizer é o melhor para todos os textos: cada um equilibra à sua maneira o tamanho do vocabulário e o comprimento das sequências, e os resultados dependem do tokenizer utilizado. Com um único tokenizer, este lab não consegue mostrar esse equilíbrio em si, o que outro tokenizer produziria, nem quantos tokens um serviço de IA específico contaria ou cobraria por este texto. Os exemplos são curtos e foram escolhidos para ensinar; eles não mostram como todos os idiomas ou formatos se comportam. Este lab não executa um modelo de IA nem avalia sua capacidade de interpretar o conteúdo.

Neste lab, dividimos textos em tokens e contamos quantas vezes cada um aparece. O próximo lab mostrará como contagens como essas podem representar textos inteiros como listas de números, chamadas vetores.

## Scope

- One real, local tokenizer, implemented with `Microsoft.ML.Tokenizers`, `TiktokenTokenizer` with fixed encoding `o200k_base`. No user-selectable tokenizer. Show the actual encoding in results.
- One Experiment card with editable text, five static sample buttons, Clear, Run, actual ordered token visualization, repeated-token highlighting, details in tooltips and two summary metrics (Characters and Tokens).
- One Under the hood card with actual backend implementation references. Reuse the existing layout and shared primitives (ADR-003).
- Teach the numerical representation motivation, vocabulary, IDs, subwords, trade-offs, variable segmentation and where tokenization happens inside the system that runs the model, made visible by running a real tokenizer locally. The lab does not present itself as a tool to prepare text or tokens for an AI service. Avoid the unexplained acronym LLM in learner-facing copy.
- Out of scope: model execution, API keys, remote services, model training, training tokenizers, algorithm internals, selectable or comparative tokenizers, word counts, run comparison, cost/latency estimates, interactive decoding, file uploads, token-based chunking, context windows, embeddings, retrieval and new infrastructure.

## Inputs and parameters

| Field | Type | Rule |
|---|---|---|
| `text` | string | Required, non-empty, valid Unicode; preserve whitespace exactly. Maximum 5,000 UTF-16 code units. |

No algorithm settings are exposed. Maximum request body: 1 MiB, consistent with LAB-001's transport limit. The smaller text cap bounds the number of rendered tokens and is a project proposal, not a tokenizer limit. Confirm with the maintainer if a material change is necessary. A whitespace-only non-empty input is valid here because whitespace is part of the lesson (intentional difference from LAB-001); empty text is invalid. No trimming, case conversion or Unicode normalization. Keep browser textarea newline behavior consistent with LAB-001; the API handles LF and CRLF as received.

### Static samples

Use ADR-005: one canonical file per sample in `datasets/tokenization/`, imported with Vite `@datasets/...` raw imports (`?raw`). Keep LF endings via `.gitattributes`, explicitly record whether a final newline exists, and test exact file/bundle equality. Do not implement a sample endpoint or duplicate sample strings in locale resources. Candidate file contents below are proposed inputs, not measured results.

| File | en-US button | pt-BR button | Candidate content / purpose |
|---|---|---|---|
| `portuguese.txt` | Portuguese | Português | `O programador utiliza uma linguagem de programação para programar um programa.` — shared subwords and accents |
| `english.txt` | English | Inglês | `A developer redeveloped the undeveloped code.` — shared subwords |
| `japanese.txt` | Japanese (日本語) | Japonês (日本語) | `トークン化とは、テキストをトークンのリストに分割する処理です。` — text not normally separated into words by spaces |
| `sample.json` | JSON | JSON | Structured data, whitespace and punctuation |
| `csharp.txt` | C# | C# | `var result = await service.ExecuteAsync();` — compound identifiers and punctuation |

Candidate JSON sample:

```json
{
  "name": "John",
  "age": 30,
  "country": "Brazil"
}
```

**Mandatory pre-implementation verification of the teaching examples:** encode each Portuguese and English candidate as a complete sentence with the chosen real tokenizer. Identify at least two distinct words in each sample that share an actual non-whitespace subword ID (a token occurring as a proper part of at least one word). Verify against actual token boundaries, including leading spaces; repeated stand-alone words, spaces or punctuation alone are not sufficient evidence. Prefer the proposed word family; adjust the sentence or use a different family if needed and align the About example with the verified sample in that locale. Record exact text, package/encoding, shared ID and observed token values/positions in implementation notes or a test. Do not hardcode or force the segmentation. If the candidate cannot be validated, resolve with the maintainer rather than claim the outcome.

Planning probe (2026-11-26, throwaway console app outside the repository, `Microsoft.ML.Tokenizers` 3.0.0 and `Microsoft.ML.Tokenizers.Data.O200kBase` 3.0.0, `TiktokenTokenizer.CreateForEncoding("o200k_base")`, no final newline). These observations guided the sample choice. They are not test evidence, and implementation must reproduce them with tests.

- Portuguese sample (78 UTF-16 units, 14 tokens): `·program` (ID 2193) appears in `·program|ador` and `·program|ar`. `·programação` (98358) and `·programa` (17957) are single tokens, which illustrates the "not always shared" caveat.
- The originally proposed English sample `A programmer uses a programming language to program a programmable device.` failed: `·programmer`, `·programming` and `·programmable` were single tokens, so it was replaced.
- English sample (replacement): `·rede|veloped` and `·unde|veloped` share `veloped` (ID 112997). `·developer` (24261) is a single token.
- A leading space is part of the token: `·program` (2193) and `program` without a space (20298, inside `reprogrammed`) have different IDs.
- Character and token counts of the final samples (endpoint run of 2026-11-26, asserted by `TokenizationRunnerTests.Samples_HaveTheRecordedLengthsAndTokenCounts`): Portuguese 78 characters / 14 tokens; English 45 / 9; Japanese 31 / 24; JSON 56 / 23; C# 42 / 8. These are observations for these five short texts with this tokenizer, not rates for a language or format.
- The Japanese sample repeats IDs (for example `ト` 5662, `ーク` 77764, `ン` 4025 occur twice), which is useful for repeated-token highlighting.

On first visit, prefill the Portuguese or English sample according to the active locale. This is an initial default only: switching locale later must not replace input or results. Every sample remains available in both locales with identical raw content. Load sample buttons fill the same textarea instantly, without a request or automatic execution. The learner presses Run. Clear empties the input and resets the experiment result/selection; do not issue a request. Reuse the existing shell's state behavior where applicable.

## Outputs and visualizations

### Layout and interaction

Use existing `LabLayout` with the subtitle and three-part About text followed by exactly two cards: Experiment and Under the hood. Inside Experiment:

1. Input panel: labelled textarea, then below it the current character count with the maximum length, Clear, Run and the sample buttons. Sample buttons are actions, not tabs. Labels and descriptions are localized; raw sample content is unchanged.
2. Results panel: reuse the LAB-001 aligned input/result presentation where practical, responsive on narrow screens. Show ordered tokens for the **last successful run**, then below the box a compact legend and the encoding identity. Each box comes right after its one-line title on both sides; help texts are below the boxes, so a long legend never leaves empty space above the other box (refinement 2026-11-27). Initial empty state prompts Run. If input changes after a run, clearly state that displayed results belong to the previous input; keep the submitted snapshot and do not imply current results apply to new text. No comparison table. Follow established loading/error patterns and suppress stale responses after Clear or a newer run.
3. Summary: exactly two metrics below the main result, with information tooltips. No additional dashboard metrics.

Only actual backend responses populate results. Tokenization is performed locally in the backend. Do not use static mocked token IDs, fabricated segments, or browser tokenizer approximations. No raw request/response JSON in the UI. All text uses the existing body size; only headings and metric values are larger.

### Token visualization and repeated-token highlighting

- Show one ordered item per encoded token. Preserve text, whitespace, punctuation, order and line breaks where possible (`pre-wrap` or equivalent). Leading spaces must remain distinguishable; visible whitespace markers may be used as a presentation aid, never as modifications of input or token values.
- At rest, every box looks the same (one neutral background, its own border so adjacent tokens stay distinguishable). Color carries no per-ID meaning, so two different IDs can never look alike. *(Refinement 2026-11-27: the maintainer found that a finite per-ID palette could make different tokens look like the same token before any hover; the per-ID colors and the "different IDs may share a color" note were removed.)*
- One token is open at a time: the one whose tooltip Radix opened (pointer hover or keyboard focus), otherwise the selected one. Its tooltip is shown and its ID is highlighted, so highlight and tooltip never disagree. On pointer hover or keyboard focus of a token, highlight **all occurrences of the same ID** in the displayed result with the highlight color plus a non-color cue (outline and underline), and fade every other box. No other IDs are highlighted by this operation. A click or tap selects a token: it gets the focus, its tooltip opens and its ID stays highlighted until the focus leaves the list or the learner presses Esc. Pointer hover is transient and clears when the pointer leaves the list. Only one tooltip is open at a time (hover wins over focus; the arrow keys take over from a resting pointer). A tap or click outside the results box and outside the tooltip clears the selection; a gesture that starts inside them (on a token, in the results box or in the tooltip) and ends outside keeps it. A tooltip hides when its token scrolls out of the results box. *(Refinement 2026-11-27, after `/review-lab`: Radix tooltips ignore touch and do not open on a focus that comes from a click, so the tooltip is controlled by the page.)* Do not move focus to the other occurrences. Highlighting is presentation only, not another tokenization run.
- Token tooltip (hover, keyboard focus, click or tap): display actual token value or honest partial-byte representation, numeric ID, 1-based position in the sequence, and number of occurrences of that ID in this run. Occurrences = count of tokens whose ID equals the inspected ID. ID remains an exact integer identifier (no localized grouping or rounding); localize display counts and positions. Use raw 0-based `index` for API data. No semantic similarity claims.
- Use the accessible token list pattern from LAB-001: one Tab stop, roving tabindex, Arrow keys, Home/End, visible focus, Tab exits. Provide an accessible name with the token number and value (the tooltip adds ID and occurrences through Radix `aria-label`, so nothing is announced twice), naming whitespace ("space, “program”") because screen readers usually skip a leading space inside quotes, and ensure highlighting does not rely on color alone. Faded boxes use gray text (`slate-500` on `slate-50`, about 4.5:1) instead of transparency, which measured 2.5:1 at 40 % opacity. Tooltip and focus behavior must work for whitespace-only items and partial-byte items. Do not force focus into new results unless the previous result held focus.

### Unicode and token boundaries

Byte-based tokenizers may produce tokens that are not independently valid Unicode strings. Do not assume each token corresponds to a disjoint UTF-16 substring, that offsets are nonoverlapping, or that concatenating individually decoded token strings recovers the input. Verify the actual behavior of `EncodeToTokens`, `EncodeToIds`, offsets and decoding for the selected package version. The backend must retain the full true ID sequence and never silently omit, merge or invent IDs for display.

For ordinary text tokens, present the exact value from the value rule in [Endpoint and proposed contract](#endpoint-and-proposed-contract). For partial-byte tokens, show the localized “Contains part of a character” label with the actual ID. Such a token can also hold whole characters: in `Hi 👋🏽`, token 61138 is a space plus the first bytes of 👋, so the label does not say “only”. No hexadecimal byte display: no public byte API was verified for it. Keep the original submitted text available as reference when exact visual reconstruction is not possible; do not treat a replacement character as the original token text. Avoid fake UTF-16 offsets or slicing surrogate pairs.

Planning probe results (same setup as the sample probe; to be reproduced by tests): `EncodeToTokens` IDs equal `EncodeToIds`, `CountTokens` equals the token count, and complete-sequence `Decode` round-tripped every probed input (both samples, Japanese, C#, `Hi 👋🏽 café café`, `  two  spaces\r\nline`). `\r\n` was one token (370); a double space split into `·` (220) followed by `·two`. Any mismatch found during implementation must be investigated and documented before acceptance.

### Metrics

| Label (en-US / pt-BR) | Formula | Tooltip (en-US) | Tooltip (pt-BR) |
|---|---|---|---|
| Characters / Caracteres | `text.Length` (.NET UTF-16 code units) of the submitted text | Length of the text as .NET and JavaScript count it. Most letters count as one; some emoji and letters written with a separate accent mark count as two or more. This is the same unit used in the previous lab. | Comprimento do texto como o .NET e o JavaScript o contam. A maioria das letras conta como uma unidade; alguns emojis e letras escritas com um acento separado contam como duas ou mais. É a mesma unidade usada no lab anterior. |
| Tokens / Tokens | `tokens.Count` for the actual complete encoded sequence | Number of units produced by this tokenizer. It depends on the text and the tokenizer's vocabulary and rules. | Quantidade de unidades produzidas por este tokenizer. Depende do texto, do vocabulário e das regras do tokenizer. |

Both metrics always apply to a valid run. No word count (whitespace-based counting is particularly misleading for Japanese), unique-token metric, ratios or cost estimates. Per-token occurrences remain in tooltips only. No previous/current run comparison.

### Required additional UI copy (en-US / pt-BR)

The shipped strings live in `src/frontend/src/i18n/locales/{en-US,pt-BR}/tokenization.json` and, for navigation and the home card, `common.json`. This table mirrors them (regenerated on 2026-11-29, after the fifth review; a frontend test compares every row with the JSON files); the title, subtitle and About text are in their own sections above. *(2026-12-01: the last row, with the shared "Real measurement" note, was removed with the note.)*

| Key | en-US | pt-BR |
|---|---|---|
| `input.label` | Input text | Texto de entrada |
| `input.length` | Characters: {{value}} · Lab maximum: {{max}} | Caracteres: {{value}} · Máximo deste lab: {{max}} |
| `input.samples` | Load sample | Carregar exemplo |
| `input.clear` | Clear | Limpar |
| `input.run` | Run | Executar |
| `input.running` | Running… | Executando… |
| `input.sampleInfo` | Sample file: {{path}}. {{guidance}} | Arquivo do exemplo: {{path}}. {{guidance}} |
| `input.guidance.portuguese` | Look for shared parts of different words. | Procure partes compartilhadas por palavras diferentes. |
| `input.guidance.english` | Look for shared parts of different words. | Procure partes compartilhadas por palavras diferentes. |
| `input.guidance.japanese` | Observe a text written without spaces between words and compare the Characters and Tokens counts. | Observe um texto escrito sem espaços entre as palavras e compare as quantidades de Caracteres e Tokens. |
| `input.guidance.json` | Try changing the formatting. | Experimente alterar a formatação. |
| `input.guidance.csharp` | Observe how names in the code, such as ExecuteAsync, and punctuation are split. | Observe como os nomes no código, como ExecuteAsync, e a pontuação são divididos. |
| `samples.portuguese` | Portuguese | Português |
| `samples.english` | English | Inglês |
| `samples.japanese` | Japanese (日本語) | Japonês (日本語) |
| `samples.json` | JSON | JSON |
| `samples.csharp` | C# | C# |
| `results.heading` | Results | Resultados |
| `results.legend` | Each box represents a token, in order. Hover over or focus a token (clicking or tapping also works) to highlight every occurrence of the same ID; the other tokens fade, and Esc clears the highlight. Press Tab to reach the tokens and the arrow keys to move between them. In the boxes, · marks a space, ↵ a line break, ␍ a carriage return and → a tab. | Cada caixa representa um token, em ordem. Passe o mouse ou navegue com o teclado até um token (clicar ou tocar também funciona) para destacar todas as ocorrências do mesmo ID; os demais tokens ficam esmaecidos, e Esc limpa o destaque. Pressione Tab para chegar aos tokens e as setas para navegar entre eles. Nas caixas, · marca um espaço, ↵ uma quebra de linha, ␍ um retorno de carro e → uma tabulação. |
| `results.identity` | Tokenizer: {{tokenizer}} · Encoding (name of the vocabulary and rules): {{encoding}} | Tokenizer: {{tokenizer}} · Encoding (nome do vocabulário e das regras): {{encoding}} |
| `results.stale` | Showing results from the last run. Run again to tokenize the edited text. | Exibindo os resultados da última execução. Execute novamente para tokenizar o texto editado. |
| `results.empty` | Run the experiment to see the tokens. | Execute o experimento para visualizar os tokens. |
| `results.errorsIntro` | The lab did not run: | O lab não foi executado: |
| `results.keptPrevious` | The results below are from your last successful run. | Os resultados abaixo são da sua última execução bem-sucedida. |
| `results.partialNote` | Some characters, such as many emoji, take several bytes in UTF-8, the format the tokenizer works with, and a token may contain only some of those bytes (sometimes together with other characters, such as a space). Such tokens cannot be displayed as text on their own; they appear as ⋯ in a box with a dashed border, and the submitted text below shows the original. | Alguns caracteres, como muitos emojis, ocupam vários bytes no formato UTF-8, com o qual o tokenizer trabalha, e um token pode conter só parte desses bytes (às vezes junto com outros caracteres, como um espaço). Esses tokens não podem ser exibidos isoladamente como texto; eles aparecem como ⋯ em uma caixa tracejada, e o texto enviado abaixo mostra o original. |
| `results.source` | Submitted text | Texto enviado |
| `results.token.label` | Token {{position}} of {{total}} | Token {{position}} de {{total}} |
| `results.token.value` | Token value | Valor do token |
| `results.token.id` | Token ID | ID do token |
| `results.token.position` | Position: {{position}} of {{total}} | Posição: {{position}} de {{total}} |
| `results.token.occurrences` | Occurrences: {{value}} | Ocorrências: {{value}} |
| `results.token.partial` | Contains part of a character | Contém parte de um caractere |
| `results.token.whitespace` | Whitespace | Espaço em branco |
| `results.token.description` | ID {{id}}, occurrences: {{occurrences}} | ID {{id}}, ocorrências: {{occurrences}} |
| `results.token.glyphs.space` | space | espaço |
| `results.token.glyphs.newline` | line break | quebra de linha |
| `results.token.glyphs.carriageReturn` | carriage return | retorno de carro |
| `results.token.glyphs.tab` | tab | tabulação |
| `results.summary.title` | Summary of this run | Resumo desta execução |
| `results.summary.explain` | What does “{{label}}” mean? | O que significa “{{label}}”? |
| `results.summary.items.characters.label` | Characters | Caracteres |
| `results.summary.items.characters.help` | Length of the text as .NET and JavaScript count it. Most letters count as one; some emoji and letters written with a separate accent mark count as two or more. This is the same unit used in the previous lab. | Comprimento do texto como o .NET e o JavaScript o contam. A maioria das letras conta como uma unidade; alguns emojis e letras escritas com um acento separado contam como duas ou mais. É a mesma unidade usada no lab anterior. |
| `results.summary.items.tokens.label` | Tokens | Tokens |
| `results.summary.items.tokens.help` | Number of units produced by this tokenizer. It depends on the text and the tokenizer's vocabulary and rules. | Quantidade de unidades produzidas por este tokenizer. Depende do texto, do vocabulário e das regras do tokenizer. |
| `underTheHood.intro` | Every token, ID and summary metric on this page comes from the backend; the page only counts the characters typed in the text box, checks the maximum length and invalid characters before sending, counts how many times each ID occurs and decides which boxes to highlight. The text is converted into tokens in TokenizationRunner.Encode, which calls EncodeToTokens on one tokenizer created with CreateForEncoding("o200k_base"); the Tokens metric is the length of that sequence. These are the files: | Todos os tokens, IDs e métricas do resumo desta página vêm do backend; a página só conta os caracteres digitados na caixa de texto, confere o tamanho máximo e caracteres inválidos antes de enviar, conta quantas vezes cada ID aparece e decide quais caixas destacar. A conversão em tokens acontece em TokenizationRunner.Encode, que chama EncodeToTokens em um único tokenizer criado com CreateForEncoding("o200k_base"); a métrica Tokens é o tamanho dessa sequência. Estes são os arquivos: |
| `underTheHood.files.runner` | Creates the tokenizer once, encodes the text, decides when a token can be shown as text and builds the metrics | Cria o tokenizer uma única vez, codifica o texto, decide quando um token pode ser exibido como texto e calcula as métricas |
| `underTheHood.files.validator` | Validation rules (required text, maximum length, valid Unicode) and error codes | Regras de validação (texto obrigatório, tamanho máximo, Unicode válido) e códigos de erro |
| `underTheHood.files.endpoint` | HTTP endpoint POST /api/labs/tokenization/run, reading the body and returning errors | Endpoint HTTP POST /api/labs/tokenization/run, que lê o corpo da requisição e devolve os erros |
| `errors.invalidRequest` | Invalid request. | Requisição inválida. |
| `errors.textRequired` | Enter text before running the experiment. | Insira um texto antes de executar o experimento. |
| `errors.textTooLong` | This lab accepts at most {{max}} characters (received {{actual}}). | Este lab aceita no máximo {{max}} caracteres (recebido: {{actual}}). |
| `errors.invalidUnicode` | The text contains an invalid character sequence. | O texto contém uma sequência de caracteres inválida. |
| `errors.tokenizationFailed` | Tokenization could not be completed. | Não foi possível concluir a tokenização. |
| `errors.networkError` | Could not reach the local API. Try again. | Não foi possível acessar a API local. Tente novamente. |
| `errors.unknownError` | Unexpected response from the API (HTTP status {{status}}). Check that the API is running. | Resposta inesperada da API (status HTTP {{status}}). Verifique se a API está em execução. |
| `common:nav.tokenization` | Tokenization | Tokenização |
| `common:home.labs.items.tokenization.title` | LAB-XXX — Tokenization | LAB-XXX — Tokenização |
| `common:home.labs.items.tokenization.description` | How text is split into numbered pieces, and how the number of pieces changes with the text. | Como um texto é dividido em pedaços numerados, e como a quantidade de pedaços muda com o texto. |
| `common:home.intro` (project description on the home page) | AI Engineering Lab is a personal learning journey into AI Engineering, shared publicly with software engineers who are also new to AI. Each lab explains one concept and lets you run, on your own inputs, code that applies it; the page shows the results and points to that code in the backend. | O AI Engineering Lab é uma jornada pessoal de aprendizado em Engenharia de IA, compartilhada publicamente com pessoas desenvolvedoras que também estão começando em IA. Cada lab explica um conceito e permite executar, com suas próprias entradas, um código que o aplica; a página mostra os resultados e indica onde esse código está no backend. |

## API and architecture

### Proposed backend design

- Existing ASP.NET Core Minimal API, .NET 10, feature slice under `src/backend/AiEngineeringLab.Api/Features/Tokenization/`. Keep tokenization algorithms in backend and UI presentation in frontend. No new project, external service, database or abstraction hierarchy.
- Add `Microsoft.ML.Tokenizers` 3.0.0 and `Microsoft.ML.Tokenizers.Data.O200kBase` 3.0.0, pinned (latest stable on NuGet, MIT license, targets `net8.0`/`netstandard2.0`; restored and run on `net10.0` in the planning probe). The vocabulary ships in the data package; confirm no runtime download in native and Docker runs. Use the explicit `TiktokenTokenizer.CreateForEncoding("o200k_base")`, not a mutable model alias. Create one instance and reuse it, as Microsoft Learn recommends; the docs do not state thread safety, so verify concurrent calls with a test. No automatic model/chat wrapper, no normalizer, no extra special tokens.
- **Special-token policy (maintainer decision 2026-11-26):** the library recognizes the encoding's special token text in the input. In the planning probe, `<|endoftext|> end` produced ID 199999 for `<|endoftext|>` and `CreateForEncoding` only allows *adding* special tokens. The lab keeps this actual behavior: such text is encoded as the library encodes it, and this is documented as a limitation and covered by a test. No new error code.
- Candidate files: `TokenizationEndpoints.cs`, `TokenizationContracts.cs`, `TokenizationRunner.cs`, `TokenizationValidator.cs` (names may be adapted by reviewers). No `ITokenizerProvider`, factory or cross-lab strategy abstraction without an actual requirement. **Reuse decision (2026-11-26):** the slice keeps its own request reading, problem-details records and keyboard navigation, mirroring `ChunkingEndpoints` and `ChunkBoxes` instead of extracting shared helpers after only two uses. Revisit extraction when implementing LAB-002, the third use. *(2026-11-30: revisited in LAB-002. Request reading, problem details and the frontend's request and error handling are now shared, without changes to this lab's behavior; keyboard navigation is not. See [Shared HTTP code](LAB-002-text-vectorization.md#shared-http-code).)*
- Frontend: `src/frontend/src/features/tokenization/` with page, API client, contracts, sample imports and small visual components as needed. Add lab entry and route to the existing shell (`src/frontend/src/app/labs.ts`), register locale namespaces and reuse `LabLayout`. Do not change LAB-001 behavior or widen Docker build contexts.

### Endpoint and proposed contract

`POST /api/labs/tokenization/run` — sole processing endpoint. Request is `{ "text": "..." }`. The API does not know about sample files. JSON field names are camelCase, matching existing conventions.

Successful response (200), shape expressed as a TypeScript contract, not sample measurements:

```ts
interface TokenizationResponse {
  tokenizer: string;          // Tokenizer and library that ran, e.g. Tiktoken (Microsoft.ML.Tokenizers 3.0.0)
  encoding: string;           // Actual fixed encoding, e.g. o200k_base
  countingUnit: 'utf16-code-unit';
  tokens: Array<{
    index: number;            // Zero-based sequence position
    id: number;               // Actual vocabulary ID
    value: string | null;     // Exact text of this token, or null for part of a character
  }>;
  metrics: {
    textLength: number;       // Submitted UTF-16 length
    tokenCount: number;       // tokens.length
  };
}
```

The client retains the exact submitted text associated with this response. Derive occurrence counts and highlighting from returned IDs in the UI (a simple per-result map is sufficient); no duplicate backend metric required. **Value rule:** `value` is the token's slice of the submitted text (from `EncodedToken.Offset`) only when `Decode([id])` equals that slice exactly; otherwise `value` is `null` and the UI renders the localized "Contains part of a character" fallback. Do not use `EncodedToken.Value` directly: in the planning probe, the two tokens of the skin-tone modifier in `👋🏽` (IDs 52622 and 121) both reported `Value = "🏽"` with the same offset, and `Decode` of each single ID returned U+FFFD. Offsets are not exposed in the API; positions are token sequence indices, not text offsets. Check `EncodeToTokens` ID sequence against `EncodeToIds` for representative inputs; use `CountTokens` and complete-sequence `Decode` as cross-checks in tests, not redundant work on every request unless justified.

### Validation and errors

Follow LAB-001 stable problem details (`application/problem+json`, `type`, `title`, `status`, `errors[]` containing `code`, optional `field`, optional `parameters`). Never display raw server exception text to learners. Proposed mapping:

| HTTP | Code | Field / parameters |
|---|---|---|
| 400 | `INVALID_REQUEST` | malformed JSON, missing body or invalid type |
| 400 | `TEXT_REQUIRED` | `text` (missing/null/empty) |
| 400 | `TEXT_TOO_LONG` | `text`, `max`, `actual` |
| 400 | `INVALID_UNICODE` | `text`, malformed Unicode if observable before encoding; malformed JSON may use `INVALID_REQUEST` |
| 413 | `INVALID_REQUEST` | body exceeds 1 MiB, consistent with LAB-001 |
| 500 | `TOKENIZATION_FAILED` | unexpected failure, generic localized message; log safely without input content |

Follow existing validation/cancellation patterns; validate bounds server-side and mirror limits in the frontend. Unknown/network errors have localized fallback. An error about the text (`field` is `text`) is shown only while the text box holds the text that was submitted; other errors stay until the next run or Clear. No silent truncation. No secrets or external network dependency at runtime.

## Acceptance criteria

1. Existing layout: one subtitle, About text in three continuous parts, Experiment and Under the hood only; same typography and responsive layout conventions as LAB-001. No extra educational diagram/card is required.
2. Both locale versions preserve the same educational intent, avoid introducing later concepts, and explicitly explain the numerical representation motivation, non-semantic IDs, optional subword sharing, trade-offs and tokenizer-specific results.
3. Five sample buttons load raw canonical static datasets; initial English/Portuguese sample follows initial locale. Each of those two samples demonstrably shares a non-whitespace subword ID across different words in the actual selected tokenizer. Test evidence exists; if needed adjust samples and About copy with review.
4. Editable text and Run invoke the local endpoint with exact content. Loading samples does not call the API. Clear, empty, loading, stale-input, validation, network-error and success states are correct and localized. An error about the text is never shown for a different text. No simulated data or implicit model calls.
5. Successful results identify the actual tokenizer/encoding, show all ordered real token IDs via per-item inspection and display the two metrics with documented units. No hidden truncation, extra global metrics or comparison history.
6. At rest all token boxes look the same (no per-ID color). Hover, focus, click or tap highlights every matching ID and only matching IDs, with a non-color cue, and fades the others with text that keeps WCAG AA contrast; the pointer leaving the list clears a hover, and Esc, the focus leaving the list or a tap or click outside the results box clears a selection. Tooltips expose actual value/fallback, ID, position and occurrences, and open on hover, keyboard focus, click and tap. Focus is preserved appropriately.
7. Unicode and whitespace cases are verified. Partial-byte tokens remain inspectable without inventing text, losing IDs or misleadingly displaying replacement characters. Full-sequence decoding and count consistency are tested. The original submitted input remains distinguishable from the editable input when necessary.
8. Locale switching changes only presentation, preserves text, selected sample (if represented), last result and errors, and does not issue a new request. Translation keys match and use localized metric counts. Raw IDs, code and samples are unchanged.
9. Backend uses bounded requests, stable errors, fixed local tokenizer and matching data. No new unnecessary architectural layer. Native and Docker runtime work without external network requests after dependencies/image are available.
10. Under the hood lists actual backend files/functions, README and lab specification reflect verified reproduction steps; relevant tests pass, commands and exit statuses recorded. LAB-001 regression checks pass. Maintainer manually evaluates both locales before independent review and experiment execution.

## Tests

Use xUnit and Vitest, existing project patterns and actual installed tokenizer. Do not fabricate expected IDs. Where a golden ID sequence is used, obtain it from a verified source or independently verified run for the exact encoding/version, record provenance and supplement with invariants.

### Backend

- Each sample: actual ordered IDs, index sequence, text length, token count; compare `EncodeToIds`, `EncodeToTokens` and `CountTokens` under identical settings. Decode complete sequence and verify input equality.
- English and Portuguese teaching samples: prove common non-whitespace subword ID across distinct words with verified boundaries; record exact evidence. Test repeated IDs and multiple occurrences without requiring any particular grammatical split beyond the validated teaching sample.
- ASCII, capitalization, punctuation, leading/trailing/consecutive spaces, whitespace-only, LF/CRLF, JSON, C#, accented characters (composed/decomposed), Japanese, emoji, combining marks and a byte-split character discovered in the chosen tokenizer. Verify round-trip, true ID count and no misleading standalone value; ensure fallback remains honest (the `👋🏽` case must yield `value: null` for the partial tokens). Literal `<|endoftext|>` input: assert the actual special-token ID, per the approved policy.
- Empty/null, malformed request, invalid Unicode where applicable, text exactly at and above max, oversize body, and endpoint success/error content type, status, codes and parameters. Verify deterministic repeated runs and concurrent calls if using a shared tokenizer instance.
- Existing LAB-001 tests remain passing.

### Frontend

- Static sample imports equal canonical dataset files including line endings, and all buttons load the correct content without a request. Initial locale selection, subsequent language switching and Clear behavior.
- Render backend-driven token order, metrics, whitespace/partial-byte fallback, identical boxes at rest, active highlight for all and only matching IDs with every other box faded, tooltips and counts, and the layout (each box right after its title, help texts below the boxes). Mocked API responses are allowed for frontend tests only, clearly not experiment evidence.
- Roving tabindex and keyboard navigation, tooltip on focus, focus restoration, pointer/touch interaction, accessible labels, error announcements, contrast/non-color cue.
- Run uses exact text, no request on locale switch or sample load. Stale-input note, Clear while loading, late response handling, error localization, empty/loading/success states. Errors about the text after an edit, a sample load, an edit during a run and the same text restored; other errors stay after an edit.
- Verify en-US/pt-BR translation parity, fallback, persisted language, localized numbers and preserved raw text/IDs/experiment state. Test desktop and narrow viewport manually.

## Limitations

- One fixed tokenizer and vocabulary; counts are not universal. The lab does not compare tokenization algorithms or vocabularies.
- Token IDs do not measure meaning, similarity, comprehension or answer quality. No model is executed.
- Counts apply to the submitted raw text, not necessarily to a complete provider request with additional formatting or control tokens. No cost or model latency conclusions.
- Text that matches a special token of the encoding (for example `<|endoftext|>`) is encoded as that special token, as the library does; the lab does not escape it. *Deliberately documented here only (maintainer decision 2026-11-27): explaining control tokens in the UI would add jargon for beginners.*
- A token marked “Contains part of a character” can also hold whole characters (for example a space before an emoji); the submitted text shown below the results is the reference.
- Touch (including iOS focus behavior), the rendered colors and responsiveness with thousands of tokens have only been tested in jsdom, not in a real browser or device. Not verified either: scrolling the results until a token leaves the box while its tooltip holds the focus (the browser may clear the selection or keep the focus on the hidden tooltip).
- Character counts are UTF-16 code units, not necessarily visible characters, consistent with LAB-001. Byte-level token boundaries can differ from character boundaries. Partial-byte fallbacks are display aids, not literal decoded text.
- Sample data is small, chosen for teaching, not representative of all languages or data formats. No claim that one language always produces more tokens.
- Repeated IDs are visible only on hover/focus (and as the occurrence count in the tooltip), not at rest. Input limit is an educational UI/resource safeguard, not a model constraint.
- The planning probe observations are not test results; the test results are recorded in "Reproduction".
- In jsdom every element has a 0x0 box, so `hideWhenDetached` marks open tooltips as detached; the accessibility test queries the announced tooltip with `{ hidden: true }` for that reason.
- The 500 `TOKENIZATION_FAILED` path has no automated test. The maintainer decided on 2026-11-29 not to add a test-only injection point to the static runner.

## Under the Hood

The card lists these implemented backend files and functions (a frontend test checks that each file exists):

- `src/backend/AiEngineeringLab.Api/Features/Tokenization/TokenizationRunner.cs` — `TokenizationRunner.Run`, `TokenizationRunner.Encode`: creates the tokenizer once, encodes the text with `EncodeToTokens`, applies the value rule and builds the metrics.
- `src/backend/AiEngineeringLab.Api/Features/Tokenization/TokenizationValidator.cs` — `TokenizationValidator.Validate`: required text, maximum length, valid Unicode.
- `src/backend/AiEngineeringLab.Api/Features/Tokenization/TokenizationEndpoints.cs` — `TokenizationEndpoints.RunAsync`: reads the body and returns problem details.

The card's introduction says, in both locales, that every token, ID and summary metric comes from the backend, that the page only counts the characters typed, checks the maximum length and invalid characters before sending, counts occurrences per ID and decides which boxes to highlight, and that the Tokens metric is the length of the sequence returned by `EncodeToTokens`.

## Sources

Checked 2026-11-26 and again 2026-11-29 (America/Sao_Paulo); every URL was accessible. Primary sources are official Microsoft documentation.

- Microsoft Learn, [Understand tokens](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/understanding-tokens). Supports vocabulary, IDs, word/character/subword methods and the trade-off "smaller tokens: smaller vocabulary, more tokens; larger tokens: larger vocabulary". It does **not** support the claim that IDs carry no meaning: it says "token ID sequences reveal the semantic relationships between tokens" and attributes those relationships to embeddings. The About sentence "the number on its own does not tell what the token means or how similar it is to other tokens" is a project educational statement: an ID is an index into the vocabulary ("assigns an ID to each unique token"). The next sentence, "what tokens mean is learned by the model during its training, a separate process covered in later labs", rests on the same page: "During training, tokenization runs as the first step. The LLM analyzes the semantic relationships between tokens, such as how commonly they're used together or whether they're used in similar contexts" (checked 2026-11-29); training is only named here ("what tokens mean" simplifies the quote); LAB-007 (training) and the planned Token Embeddings topic (currently LAB-006) are expected to cover it. The page does not mention that counts depend on language; that claim rests on the planning probe and is limited to observations.
  Also quoted (checked 2026-11-29): smaller tokens "Enables the model to handle a wider range of inputs, such as unknown words, typos, or complex syntax", "requiring fewer memory resources" and "requiring additional computational resources while processing"; "LLMs have a maximum number of tokens for input and output"; "The cost of each request depends on the number of input and output tokens"; "text can be represented as a sequence of token IDs". The page never says that models "work with numbers". Also quoted (checked 2026-11-30): "The model tokenizes the text, then calculates an overall embeddings value based on the learned embeddings of the individual tokens". It supports only the link between token IDs and LAB-003 in the table below; the page does not say how the values are combined.
- Microsoft Learn, [Use Microsoft.ML.Tokenizers for text tokenization](https://learn.microsoft.com/en-us/dotnet/ai/how-to/use-tokenizers). Supports local .NET tokenization, the packages `Microsoft.ML.Tokenizers` and `Microsoft.ML.Tokenizers.Data.O200kBase`, `CountTokens`, `EncodeToIds`, `EncodeToTokens`, `Decode`, and "cache and reuse the tokenizer instance". Its Tiktoken example uses `CreateForModel("gpt-5")` and shows repeated IDs (261 and 328 twice); that example is not a measurement of this lab's samples. It does not state thread safety.
- Microsoft Learn, [TiktokenTokenizer.CreateForEncoding](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.tokenizers.tiktokentokenizer.createforencoding?view=ml-dotnet). Supports `CreateForEncoding(string encodingName, IReadOnlyDictionary<string,int>? extraSpecialTokens = default, Normalizer? normalizer = default)`. It does not list the supported encodings; `o200k_base` comes from the data package README and the planning probe.
- Microsoft Learn, [EncodedToken Struct](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.tokenizers.encodedtoken?view=ml-dotnet). Supports `Id`, `Value` and `Offset` ("offset mapping to the original string"). The planning probe showed that `Value` is not reliable for partial-character tokens, hence the value rule.
- Microsoft Learn, [Work with chat completion models](https://learn.microsoft.com/en-us/azure/foundry/openai/how-to/chatgpt) (page updated 2026-08-24, checked 2026-11-27). Supports that the service reports token usage (sample response with `usage.prompt_tokens`) and that formatting a request as chat messages adds tokens (`tokens_per_message = 3`, `num_tokens += 3` in the counting sample). The page does not say that a local count is exact.
- Microsoft Learn, [String.Length Property](https://learn.microsoft.com/en-us/dotnet/api/system.string.length?view=net-10.0) (checked 2026-11-29): "returns the number of Char objects in this instance, not the number of Unicode characters"; "a Unicode character might be represented by more than one Char". Supports the Characters tooltip.
- Microsoft Learn, [Character encoding in .NET](https://learn.microsoft.com/en-us/dotnet/standard/base-types/character-encoding-introduction) (checked 2026-11-29): "A char instance represents a 16-bit code unit"; "surrogate pairs"; "UTF-8 requires multiple code units to represent some Unicode scalar values". Supports the Characters tooltip and the statement that some characters are stored as several bytes.
- `Microsoft.AspNetCore.Mvc.Testing` 10.0.15 XML documentation (installed package): `WebApplicationFactory<T>.UseKestrel` "Configures the factory to use Kestrel as the server". Used by the chunked-body test.
- Microsoft Learn, [TextCatalog.ProduceWordBags](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.textcatalog.producewordbags?view=ml-dotnet), [TextCatalog.FeaturizeText](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.textcatalog.featurizetext?view=ml-dotnet) and [Prepare data for building a model](https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-guides/prepare-data-ml-net) (checked 2026-11-29): "maps the column … to a vector of n-gram counts", "tokenizes text internally"; "normalized counts of n-grams and char-grams"; "text data needs to be transformed into numerical features". Support only the wording of the transition to LAB-002; this lab does not use them.
- NuGet, [Microsoft.ML.Tokenizers](https://www.nuget.org/packages/Microsoft.ML.Tokenizers) and [Microsoft.ML.Tokenizers.Data.O200kBase](https://www.nuget.org/packages/Microsoft.ML.Tokenizers.Data.O200kBase). Support latest stable 3.0.0, MIT license, `net8.0`/`netstandard2.0` targets, and the data package dependency on `Microsoft.ML.Tokenizers` (>= 3.0.0).
- Complementary primary technology source: OpenAI, [tiktoken core.py](https://github.com/openai/tiktoken/blob/main/tiktoken/core.py) (checked 2026-11-29): "BPE operates on bytes, but the regex operates on unicode"; `decode()`: "decoded bytes are not guaranteed to be valid UTF-8"; `decode_with_offsets()`: "If UTF-8 character boundaries do not line up with token boundaries...". It is the original Python library; the .NET port's matching behavior is an observation of this lab (`Hi 👋🏽`). The decode and byte/offset methods document the UTF-8 boundary problem; this supports the need for Unicode verification, not a claim that the .NET port has identical APIs or behavior.

### Statements in the UI and where they come from

Checked 2026-11-27, revised 2026-11-29; lab numbers, the transition row and the references to later labs updated 2026-11-30 (roadmap reordered, then reviewed). "Source" quotes a page listed above ("Source, simplified" when the lab shows only part of it); "observation" is something this lab's samples show with the fixed tokenizer (recorded in "Static samples" and asserted by tests), not a general law; "project statement" is an educational simplification chosen for this lab. The table covers the subtitle, the About text and the factual tooltips.

| Statement (UI text) | Kind | Evidence |
|---|---|---|
| Subtitle: text is split into numbered pieces before an AI model processes it | Source, simplified | Understand tokens: "broken into units called tokens"; "text can be represented as a sequence of token IDs". |
| Long texts were split into smaller fragments (chunks) in LAB-001; a model does not work directly with letters but with numbers: any text it processes, including each chunk, is first split into much smaller units called tokens, and each token is represented by a number | Source + project statement | Understand tokens: "text is first broken into units called tokens"; "text can be represented as a sequence of token IDs". The contrast with chunks and "does not work directly with letters" are this lab's simplification. |
| What the model does with the token IDs, and how text fragments are stored and searched, are covered in later labs | Project statement | Planned in the roadmap, not implemented: LAB-006 Token Embeddings, LAB-007 Language Modeling and Training and LAB-008 Language Model Inference (what the model does with the token IDs); LAB-003 Text Embeddings (for a whole text, Understand tokens says: "The model tokenizes the text, then calculates an overall embeddings value based on the learned embeddings of the individual tokens", checked 2026-11-30); LAB-004 Vector Search and LAB-005 Semantic Search (storage, search and relevance; LAB-004 was named Vector Database until 2026-12-08). Named only as later topics. |
| People who use an application usually never see tokenization | Project statement | Simplification: the lab shows only the token ID step; services take text and report token counts (Work with chat completion models), so the step stays hidden behind a text interface. |
| Text is split into tokens by a tokenizer, which uses a vocabulary and rules and gives each token an ID | Source, simplified | Understand tokens: "broken into units called tokens ... by a tokenizer"; "The set of unique tokens ... is known as its vocabulary"; "assigns an ID to each unique token". The "rules" are the method that decides the split (word, character or subword tokenization, listed on the same page). |
| AI models perform mathematical operations, so text must first be converted into numbers | Project statement | Simplification for beginners. The closest source text is "text can be represented as a sequence of token IDs" (Understand tokens); the page does not say that models "work with numbers". |
| An ID only points to a vocabulary entry; the number alone tells neither the token's meaning nor its similarity to other tokens | Project statement | Understand tokens attributes semantic relationships to embeddings ("Multi-valued numeric vectors, known as embeddings, represent these relationships"), a later topic; the number itself is an index ("assigns an ID to each unique token"). |
| What tokens mean is learned by the model during its training, a separate process covered in later labs | Source, simplified | Understand tokens: "During training, tokenization runs as the first step. The LLM analyzes the semantic relationships between tokens, such as how commonly they're used together or whether they're used in similar contexts" (checked 2026-11-29); "what tokens mean" simplifies "the semantic relationships between tokens". Training is only named; LAB-007 (training) and the planned Token Embeddings topic (currently LAB-006) are expected to cover it. |
| Whole words: larger vocabularies, more memory; characters: longer sequences, more processing ("tends to") | Source | Understand tokens: smaller tokens "Might allow the vocabulary size to be reduced, requiring fewer memory resources" and "A given text is broken into more tokens, requiring additional computational resources while processing"; larger tokens "Might cause an increased vocabulary size, requiring more memory resources". |
| Subwords seek a balance between the two | Source, simplified | Interpretation of the same trade-off table; the page does not use the word "balance". |
| Subword tokenization can represent words that are not whole entries in the vocabulary | Source + observation | Understand tokens: smaller tokens "Enables the model to handle a wider range of inputs, such as unknown words, typos, or complex syntax"; observation: `·program` + `ador` builds "programador" from existing entries. |
| Segmentation depends on the tokenizer's algorithm, vocabulary and rules, which do not necessarily follow grammar or meaning; words with the same root are not always split the same way | Observation + project statement (worded as "not necessarily": the lab observes one tokenizer only and does not state a rule for every tokenizer) | `·rede` / `·unde` + `veloped` (112997) do not follow the re-/develop/-ed parts, and `·developer` is one token; `·program` + `ador` / `ar` (2193) while `·programação` is one token (TokenizationRunnerTests). |
| Spaces, numbers and punctuation can be part of tokens | Observation | `·program` (2193) differs from `program` (20298); JSON sample IDs (TokenizationRunnerTests). |
| Different models may use different tokenizers, so IDs and counts differ | Source | Understand tokens (word, character and subword methods; BPE for GPT models); Use tokenizers shows different IDs for a Tiktoken and a Llama tokenizer. |
| Tokenization also applies to text from PDF or Word files, source code and JSON | Project statement | Any text sent to the model goes through the tokenizer; the lab shows it for its JSON and C# samples. Document extraction is not part of this lab. |
| Tokenization happens inside the system that runs the model, before the model processes the text; users send text, not tokens | Source, simplified | Work with chat completion models: the request carries the messages as text, and the sample response reports the tokens the service counted (`"usage": {"completion_tokens": 73, "prompt_tokens": 29, "total_tokens": 102}`). |
| This lab runs a real tokenizer on the learner's computer, without connecting to any AI service | Project statement | Architecture of this lab (local backend, vocabulary in the `Microsoft.ML.Tokenizers.Data.O200kBase` package); verified with the API container started with `--network none` (Reproduction). |
| Services often charge by the number of tokens; models process a limited number of tokens at a time | Source | Understand tokens: "The cost of each request depends on the number of input and output tokens"; "LLMs have a maximum number of tokens for input and output". |
| The way the text is written affects the count: the JSON sample on one line, without line breaks or spaces, produces fewer tokens than indented | Observation | Same data, only the formatting changes: 56 characters / 23 tokens for `datasets/tokenization/sample.json` (indented), 43 / 13 for `{"name":"John","age":30,"country":"Brazil"}` (`TokenizationRunnerTests.JsonSample_WrittenOnOneLine_ProducesFewerTokensThanIndented`). |
| The other samples produce different counts but do not isolate a cause | Observation | Recorded counts in "Static samples"; they differ in language, content and format at the same time. |
| This lab cannot show what a specific AI service would count or charge | Project statement | One fixed local tokenizer; a service may use another tokenizer and add tokens to format a request (Work with chat completion models: `tokens_per_message = 3`, `num_tokens += 3`). |
| Transition: the next lab will show how counts like the ones in this lab can represent whole texts as lists of numbers (vectors) | Project statement | A pedagogical link to LAB-002, not a technical dependency: classical vectorization usually counts words or n-grams (ProduceWordBags: "a vector of n-gram counts"; FeaturizeText: "normalized counts of n-grams and char-grams"), and ML.NET states that "text data needs to be transformed into numerical features". |
| No tokenizer is best for every text; one tokenizer cannot show the trade-off | Source + project statement | Understand tokens trade-off table; this lab uses one fixed tokenizer. |
| Characters tooltip: some emoji and letters with a separate accent mark count as two or more | Source | String.Length: "the number of Char objects ... not the number of Unicode characters"; Character encoding in .NET: "A char instance represents a 16-bit code unit", "surrogate pairs". |
| Some characters take several bytes in UTF-8, the format the tokenizer works with, and a token may contain only some of them | Source + observation | tiktoken `core.py`: "BPE operates on bytes" and "decoded bytes are not guaranteed to be valid UTF-8"; Character encoding in .NET: "UTF-8 requires multiple code units to represent some Unicode scalar values"; observation: in `Hi 👋🏽` four tokens have no standalone text, and token 61138 holds a space plus the first bytes of 👋 (TokenizationRunnerTests, planning probe). |
| Tokens tooltip: the count depends on the text and the tokenizer's vocabulary and rules | Source | Understand tokens (methods and vocabulary decide how text is split). |

**Established concepts:** numerical input representation; fixed vocabulary IDs; segmentation and subword reuse; trade-offs of vocabulary size and sequence length; tokenizer-dependent counts; possible byte boundaries within characters.

**Educational simplifications:** one tokenizer, small curated inputs, ID-level view rather than subsequent model processing, UTF-16 length as a familiar comparison, no service request wrapper or model execution. The shared word-family examples were chosen because the planning probe showed the sharing; tests must confirm it.

**Project decisions:** single Experiment and Under the hood cards, bilingual text, five static sample choices, two metrics, repeated-ID highlight, local-first backend. Approved technical choices (2026-11-26): `o200k_base` with pinned 3.0.0 packages, the contract and value rule, the 5,000-unit cap, whitespace-only acceptance, the initial-locale sample, the "Contains part of a character" fallback, keeping the library's special-token behavior, and the revised English sample. These do not establish experimental results.

## Reproduction

Verified on 2026-11-26 (Windows 11, .NET SDK 10, Node.js 24, Docker Compose v5.7.1):

| Step | Command | Result |
|---|---|---|
| Backend tests | `dotnet test src/backend/AiEngineeringLab.slnx` | 136 passed, 0 failed (LAB-001 and LAB-XXX), exit 0 |
| Frontend tests | `npm test` (in `src/frontend`, from a `C:\` path) | 181 passed in 9 files, exit 0 |
| Type check / lint | `npm run typecheck`, `npm run lint` | exit 0, no findings |
| Build | `npm run build` | exit 0; Vite warns that the main bundle is larger than 500 kB (534.68 kB) |
| Native API | `dotnet run --project src/backend/AiEngineeringLab.Api --launch-profile http`, then `POST http://127.0.0.1:5080/api/labs/tokenization/run` with each sample file | 200 with the IDs recorded in "Static samples" (for example `·program` 2193 twice in Portuguese, `veloped` 112997 twice in English); `Hi 👋🏽` returns `value: null` for its four emoji tokens; empty text returns 400 `TEXT_REQUIRED` as `application/problem+json` |
| Vite proxy | `npm run dev`, then `GET http://127.0.0.1:5173/labs/tokenization` and `POST http://127.0.0.1:5173/api/labs/tokenization/run` | 200 for both |
| Docker | `docker compose up --build -d`, then `GET http://127.0.0.1:8080/labs/tokenization` and `POST http://127.0.0.1:8080/api/labs/tokenization/run` with the Portuguese sample file; LAB-001 endpoint checked too | 200 for all; same token IDs as natively. `docker compose down` afterwards |
| No runtime network | API image started with `docker run --network none`, request sent from inside the container | 200 with the English sample's tokens: the vocabulary comes from the package, nothing is downloaded |

After the refinement of 2026-11-27 (neutral boxes, faded non-matching tokens, help texts below the boxes): `npm run typecheck`, `npm run lint` and `npm run build` exit 0; `npm test -- --maxWorkers=2` passes 180 tests in 9 files. One full run with the default worker count failed one LAB-001 language-switch test while the machine was slow (the file took 79 s); that test and its whole file passed when run again, and a later default run could not start its workers, so the suite was run with two workers. No backend change.

After the refinement of 2026-11-27 that fixed the `/review-lab` findings: `dotnet test src/backend/AiEngineeringLab.slnx` passes 146 tests; `npm test -- --maxWorkers=2` passes 188 tests in 9 files; `npm run typecheck`, `npm run lint` and `npm run build` exit 0 (bundle 537.24 kB, same Vite size warning). The 1 MiB limit for a body sent without Content-Length (chunked) was checked against the real Kestrel server: `curl -H "Transfer-Encoding: chunked" --data-binary @big.json` with a 1.1 MB body returned 413 `INVALID_REQUEST`; the in-memory test server lacks that feature, so the automated test accepts its `TEXT_TOO_LONG` answer and documents why. The 500 `TOKENIZATION_FAILED` path has no automated test (the static runner offers no way to inject a failure). Not verified in a real browser or device: touch, contrast as rendered, and responsiveness with 5,000 tokens.

After the refinement of 2026-11-29 that fixed the second `/review-lab` findings: `dotnet test src/backend/AiEngineeringLab.slnx` passes 147 tests, including the chunked 1 MiB body test now run on real Kestrel (`WebApplicationFactory.UseKestrel`), which asserts exactly 413 `INVALID_REQUEST`; `npm test -- --maxWorkers=2` passes 195 tests in 9 files; `npm run typecheck`, `npm run lint` and `npm run build` exit 0 (bundle 539.50 kB, same Vite size warning). Not verified in a real browser or device: the rendered highlight background, touch on iOS, and responsiveness with 5,000 tokens.

After the refinement of 2026-11-29 that fixed the third `/review-lab` findings: `dotnet test src/backend/AiEngineeringLab.slnx` passes 147 tests; `npm test -- --maxWorkers=2` passes 205 tests in 10 files; `npm run typecheck`, `npm run lint` and `npm run build` exit 0 (bundle 539.95 kB, same Vite size warning). The outside-tap test was checked to fail when the document click listener is removed. The Kestrel 413 test passed 20 out of 20 consecutive runs. In jsdom, tooltips are treated as detached (0x0 boxes), so two tests query or click them with that check relaxed; the rendered behavior needs a real browser.

After the refinement of 2026-11-29 that fixed the fourth `/review-lab` findings: `dotnet test src/backend/AiEngineeringLab.slnx` passes 147 tests; `npm test -- --maxWorkers=2` passes 208 tests in 10 files; `npm run typecheck`, `npm run lint` and `npm run build` exit 0 (bundle 541.09 kB, same Vite size warning). The drag test (press inside the tooltip, click outside) was checked to fail when the press-start check is removed.

After the copy refinement of 2026-11-29 (introduction p2 and home text only, no code change): `npm test -- --maxWorkers=2` passes 208 tests in 10 files; `npm run typecheck`, `npm run lint` and `npm run build` exit 0 (bundle 541.15 kB, same Vite size warning). The backend did not change and was not rerun.

After the refinement of 2026-11-29 that fixed the fifth `/review-lab` findings: `dotnet test src/backend/AiEngineeringLab.slnx` passes 150 tests (three new recorded-ID cases); `npm test -- --maxWorkers=2` ran 176 tests in 7 files, all passing, and could not start the workers of 3 files under machine load (a Vitest pool error, not a test failure); those 3 files then passed on their own (34 tests), so 210 tests in 10 files pass; `npm run typecheck`, `npm run lint` and `npm run build` exit 0 (bundle 541.42 kB, same Vite size warning). Mutation checks: with the outside-click listeners registered again only while a selection exists, the new press-from-a-token test fails; with a sentence removed from an en-US paragraph and the C# guidance changed, the About test and the UI copy table test fail.

After the refinement of 2026-11-29 that fixed the sixth `/review-lab` findings: `dotnet test src/backend/AiEngineeringLab.slnx` passes 150 tests (backend unchanged); `npm test -- --maxWorkers=2` passes 212 tests in 10 files; `npm run typecheck`, `npm run lint` and `npm run build` exit 0 (bundle 541.66 kB, same Vite size warning). Mutation checks, one at a time: blurring a focused token on every outside click makes the Safari test fail; counting a right-button press as a press inside, or not listening to `pointercancel`, makes the forgotten-press test fail. Not verified: Safari itself (no Safari available here; the test simulates a button that does not take the focus).

After the copy correction of 2026-11-30 (last sentence of the conclusion and documentation only, no code change): `npm test -- --maxWorkers=2` passes 212 tests in 10 files; `npm run typecheck`, `npm run lint` and `npm run build` exit 0 (bundle 541.59 kB, same Vite size warning). The backend did not change and was not rerun. Not checked in a real browser.

After the refinement of 2026-11-30 that fixed the `/review-lab` findings (errors about the text, About part 2 and documentation): `npm test -- --maxWorkers=2` passes 217 tests in 10 files (five new); `npm run typecheck`, `npm run lint` and `npm run build` exit 0 (bundle 541.73 kB, same Vite size warning). Mutation checks, one at a time: with the previous behavior (errors stay after an edit), the edit, sample and edit-during-a-run tests fail; with every error hidden after an edit, the test that keeps other errors fails. The backend files are identical to tag `v0.2.0`. Their tests were not rerun for this refinement; all 150 passed on 2026-11-30, in the `/review-lab` before and the one after it. Not checked in a real browser.

After the refinement of 2026-11-30 that fixed the second `/review-lab` findings (one test, documentation and the release skill; no change to the lab page): `npm test -- --maxWorkers=2` passes 217 tests in 10 files; `npm run typecheck`, `npm run lint` and `npm run build` exit 0 (bundle 541.73 kB, same Vite size warning). Mutation checks, one at a time: with the previous behavior (errors stay after an edit), four tests now fail, including the one for the same text restored; with every error hidden after an edit, the test that keeps other errors fails. The backend tests were not rerun for this refinement. Not checked in a real browser.

After the refinement of 2026-11-30 that fixed the third `/review-lab` findings (documentation only): the LAB-XXX page and translation tests (`npx vitest run src/features/tokenization/TokenizationLabPage.test.tsx src/i18n --maxWorkers=2`) pass, 113 tests in 4 files, including the comparison of this specification with the interface text. The other tests and the build were not rerun, because `src` and `datasets` did not change.

Manual validation by the maintainer (reported 2026-11-30, in a browser, in en-US and pt-BR, no problems found): the two corrected sentences; an error about the text that disappears after an edit and appears again when the same text is restored; a sample loaded after the error, followed by a successful run; a language switch with the error visible; and an edit after a connection error (API stopped), which keeps the error. The browser and its version were not recorded. This does not cover screen readers, Safari or touch on real devices.

Send requests with the body read from a UTF-8 file (`curl --data-binary @file.json`). On Windows, accented characters typed directly on a Git Bash command line can arrive in another encoding; the API then answers `INVALID_REQUEST`, as it should for malformed JSON.

Manual steps for the maintainer: open the lab in both languages, load each sample, press Run, inspect repeated tokens with the mouse and the keyboard (Tab, arrows, Home/End), edit the text and check the stale note, use Clear, rerun and switch language. **Not verified yet:** the visual result in a real browser (layout on desktop and narrow screens, colors and contrast, tooltip placement, touch interaction). Apart from the manual validation recorded above, only jsdom tests and HTTP checks were run.

Related investigation: [EXP-002 — Text Representation and Tokenization](../experiments/EXP-002-tokenization.md), executed on 2026-11-29 (America/Sao_Paulo) against the real API after the seventh `/review-lab`: `house` and `xqzpt` (5 characters each) gave 1 and 4 tokens; the Portuguese and English samples reuse IDs 2193 (`·program`) and 112997 (`veloped`) across different words.

## Localization checklist

- [x] en-US/pt-BR subtitle and About text, all labels/help, sample names, metrics/tooltips, states, errors and accessible names (a test compares the rendered About paragraphs and subtitle with this specification, in both languages).
- [x] Matching namespace keys in `src/frontend/src/i18n/locales/{en-US,pt-BR}/tokenization.json`, registered in `i18n/index.ts`; shell navigation and home translations added in `common` (checked by the translation parity tests).
- [x] Reuse common layout labels. Label/value strings instead of plural-suffixed keys.
- [x] Displayed quantities and error parameters localized (`5,000` / `5.000`); raw text, token IDs, encoding, file paths and code unchanged (tested).
- [x] Language detection, fallback, persistence and document language covered by the existing shell tests; state preservation without extra API calls tested for this lab.
- [ ] Maintainer manual evaluation in both locales and independent review completed before formal experiment.
