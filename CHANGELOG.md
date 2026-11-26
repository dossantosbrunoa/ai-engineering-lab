# Changelog

## Unreleased
This section describes the current state, not every intermediate step. The design history is in [ADR-003](docs/decisions/ADR-003.md) and in the [LAB-001 specification](docs/labs/LAB-001-chunking.md).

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
- Release preparation for v0.1.0: clean-clone builds and tests, Docker Compose build and smoke test verified on 2026-11-26 (see `docs/releases/v0.1.0.md`). Not released yet.
