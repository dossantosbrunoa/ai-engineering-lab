# Changelog

Each section summarizes the state a release delivered, not every intermediate step. The design history is in [ADR-003](docs/decisions/ADR-003.md) and in the [LAB-001 specification](docs/labs/LAB-001-chunking.md).

## Unreleased

Nothing yet.

## v0.2.0 — 2026-11-30

LAB-002 Tokenization. Tag `v0.2.0`, created by the maintainer on the merge commit ([release notes](docs/releases/v0.2.0.md)).

- Project positioning (2026-11-29): a personal AI Engineering learning journey shared publicly, not a community-developed platform. README, CONTRIBUTING (welcome: corrections, bug reports, translation fixes, reproductions, feedback; not accepted: unsolicited new labs or roadmap items), CLAUDE.md, vision, development workflow and the home page text updated; the license stays pending.
- Roadmap replaced on 2026-11-29: LAB-003 Classical Text Vectorization, LAB-004 Token Embeddings, LAB-005 Text Embeddings, LAB-006 Vector Database, LAB-007 Semantic Search, LAB-008 Language Modeling and Training, LAB-009 Language Model Inference; Token-based Chunking moved to possible future topics.
- LAB-002 Tokenization (accepted by the maintainer on 2026-11-30, after seven reviews; the seventh review's five low-severity findings are deferred, see the specification, "Deferred at acceptance"):
  - `POST /api/labs/tokenization/run` encodes the text with one local tokenizer, `Microsoft.ML.Tokenizers` 3.0.0 with `TiktokenTokenizer.CreateForEncoding("o200k_base")` (vocabulary from the `Microsoft.ML.Tokenizers.Data.O200kBase` 3.0.0 package, no runtime download). It returns the ordered token IDs, each token's text (null for tokens that hold only part of a character) and two metrics (characters, tokens). Stable error codes: `INVALID_REQUEST`, `TEXT_REQUIRED`, `TEXT_TOO_LONG` (5,000 UTF-16 units), `INVALID_UNICODE`, `TOKENIZATION_FAILED`.
  - Five static samples in `datasets/tokenization/` (Portuguese, English, Japanese, JSON, C#); the first sample follows the initial language.
  - Lab page: tokens as boxes in order, all alike at rest (no per-ID colors, so different tokens never look the same); hover or keyboard focus highlights every occurrence of the same ID (color, outline and underline) and fades the others; each text box sits right below its title, with help texts below the boxes; token value, ID, position and occurrences in tooltips; stale-result note and the submitted text when the input changes; single Tab stop with arrow-key navigation.
  - Tests: backend (real tokenizer: samples, shared subwords, whitespace, Unicode, partial-character tokens, special-token text, concurrency, validation, endpoint) and frontend (both languages, spec text verbatim, highlighting, keyboard, errors, language switch).
  - Refinement after the first review (2026-11-27): token details open on click and tap (tooltips controlled by the page, Esc clears a selection); faded tokens keep WCAG AA contrast; whitespace is named for screen readers; text above 5,000 characters is rejected before a request; About text sourced or worded as observations, with a statement-to-source table in the specification; stronger concurrency, recorded-ID, streaming-limit and response-validation tests.
  - Refinement after the second review (2026-11-29): highlight and tooltip always show the same token; a tap outside the list ends a selection; the highlight background is applied; tokens are announced once; invalid characters are rejected before a request; inconsistent API answers are rejected; About text explains why the token count matters, adds a single-factor format observation and says what one tokenizer cannot show; the chunked-body limit is tested on real Kestrel.
  - About part 2 rewritten (2026-11-29): tokenization is described as an internal step of an AI application that this lab makes visible with a local tokenizer, not as a tool to prepare text for an AI service.
  - Refinement after the third review (2026-11-29): scrolling the results keeps a selected token; the tooltip can be clicked to copy the ID; About part 2 says tokenization happens in the system that runs the model, and the try-it observation and its caveat moved to the conclusion, which also says what a specific AI service would count is not shown.
  - Aligned with the roadmap of 2026-11-29 (LAB-003 Classical Text Vectorization): the introduction separates chunks from tokens, the token limit no longer promises a lab, and the conclusion leads to representing texts as vectors of counts.
  - Introduction and transition reworded (2026-11-29): the model works with numbers, "tokens" is introduced once, and the conclusion says what the next lab will show.
  - Refinement after the fourth review (2026-11-29): dragging out of the tooltip keeps the selection, Esc in the tooltip returns the focus to the token, the tokenizer line names Tiktoken, the conclusion has three paragraphs, part 2 names the steps covered by later labs, and the home text names the project. Afterwards, the introduction says that what tokens mean is learned in a separate process, and the home text says that learners experiment with the code that actually runs.
  - Refinement after the fifth review (2026-11-29): a press that starts on a token and ends outside the results box keeps the selection; the introduction no longer states a segmentation rule for every tokenizer and names training as where meaning is learned; the C# guidance, the length hint and the TEXT_TOO_LONG message were reworded; recorded IDs for every sample and the full emoji sequence are tested; the spec's About text and UI copy table are compared with the JSON files in full.
  - Refinement after the sixth review (2026-11-29): a click outside takes the focus from a token only while a token is open (after Esc, a click that does not take the focus leaves it on the token; not verified in Safari); a right-click or a cancelled gesture no longer counts as a press inside; the UI copy table, subtitle and emphasis are compared with the spec in full.
- Shared UI copy (2026-11-29): the "Real measurement" note at the top of every Experiment card (LAB-001 and LAB-002) reads "computed from your input by this lab's code, not illustrative values (see Under the hood)" instead of "computed by the actual implementation" (recorded in both lab specifications); the home text says that each lab lets learners run, on their own inputs, code that applies the concept.
- EXP-002 Text Representation and Tokenization executed on 2026-11-29 against the real LAB-002 API (`o200k_base`, Microsoft.ML.Tokenizers 3.0.0): `house` and `xqzpt`, both 5 characters, gave 1 and 4 tokens; the Portuguese and English samples reuse one subword ID each across two different words (2193 `·program`, 112997 `veloped`), while other words with the same root are single tokens. Requests, raw responses, the script and the findings are in `docs/experiments/`.
- Release preparation for v0.2.0 (2026-11-29/30): clean-clone builds and tests (backend 150, frontend 212), Docker Compose build and smoke test verified on commit `cb972c3` (see `docs/releases/v0.2.0.md`). LAB-002 accepted on 2026-11-30 with five low-severity findings deferred; no blocker remained.

## v0.1.0 — 2026-11-26

Foundation and LAB-001 Introduction to Chunking. Tag `v0.1.0` on commit `c98eae8` ([release notes](docs/releases/v0.1.0.md)).

- Initial planning and Claude Code configuration.
- Foundation: ASP.NET Core Minimal API with `GET /api/health`, xUnit tests, React/TypeScript/Vite frontend with Tailwind CSS and shadcn/ui, home page, navigation and shared lab layout with the mandatory educational sections.
- Bilingual UI (en-US, pt-BR) with i18next: browser detection, English fallback, saved language choice, `<html lang>` updates and translation parity tests.
- Dockerfiles, Docker Compose (loopback only) and GitHub Actions CI.
- App shell: collapsible side menu, slate/indigo color palette. The home page shows an introduction and the list of labs, each card one link as a whole. Labs have no status badges in the UI; the project status is tracked in the README, the roadmap and the lab specifications.
- Lab page structure, the same for every lab (ADR-003):
  - title, then a one-sentence subtitle with the practical question in plain words (`LabLayout` requires it);
  - "About this lab": continuous text of at most three parts (introduction, use in the flow, conclusion), with no visible heading and no card, and no optional block after it;
  - an "Experiment" card with every element of the experiment, and an "Under the hood" card that lists backend files only;
  - one text size for the subtitle, the About text, the card contents and the tooltips;
  - no request/response JSON in the UI and no "Questions to explore" section.
- LAB-001 Introduction to Chunking (accepted by the maintainer on 2026-11-26):
  - `POST /api/labs/chunking/run` with fixed-size (with overlap), paragraph and sentence strategies, metrics and stable error codes. The sample text is bundled from `datasets/` (ADR-005); `.gitattributes` keeps datasets at LF line endings.
  - Introductory scope: three simplified strategies (characters, not tokens; blank-line and punctuation rules), stated in the UI; references checked on Microsoft Learn and mapped statement by statement in the specification.
  - Lab page: the text on the left and the chunks as colored boxes on the right, with overlap highlights; per-chunk data and metric explanations in tooltips that also open on keyboard focus; chunk size and overlap shown only for the fixed-size strategy; compact summary cards (4 metrics, plus 3 for fixed size); a neutral comparison with the previous run; "Under the hood" says that every result comes from the backend and names the two small calculations the page does itself (text volume increase and the comparison differences).
  - Errors: every API error code localized; separate `TOO_MANY_CHUNKS` messages for fixed size and for paragraphs/sentences; decimals and text that is not a number are rejected next to their field before any request; the browser's own form validation does not hide the API's validation errors.
  - Accessibility: the chunk list is a single Tab stop with arrow-key navigation that starts on the first chunk after every run (if a chunk box has the focus when a result arrives, the focus moves to the first new chunk); the Run button keeps the keyboard focus during a run (`aria-disabled` instead of `disabled`); chunks are numbered from 1 in the UI.
  - Tests: backend (validation, algorithms, Unicode, the sample's paragraph and sentence totals, the combining-accent limitation of `midWordCuts`) and frontend (both languages, translation parity, state preservation on language switch, keyboard behavior, text size).
- EXP-001 Overlap executed on 2026-11-26 against the real API (fixed size 80, overlap 0 / 10 / 20, sample text): raw responses, the script and the findings are in `docs/experiments/`.
- Release preparation for v0.1.0: clean-clone builds and tests, Docker Compose build and smoke test verified on 2026-11-26 (see `docs/releases/v0.1.0.md`).
