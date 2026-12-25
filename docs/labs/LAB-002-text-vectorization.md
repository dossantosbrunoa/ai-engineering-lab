# LAB-002 — Text Vectorization

## Status

**Specification approved by the maintainer on 2026-11-30** after a `/plan-lab` critical review (sources verified, calculations and edge cases probed with a throwaway .NET program, samples replaced, API contract and interaction rules made explicit). **Implemented by `/implement-lab` on 2026-11-30.** Refined on 2026-11-30 after the maintainer's first evaluation, seven times on 2026-12-01 to improve the figures, the TF-IDF explanation, the experiment and the position of the lab in the learning path, twice more on 2026-12-01 and once on 2026-12-02 to fix the findings of three independent reviews. Until 2026-12-01, this lab was LAB-003 Classical Text Vectorization; this file uses the new lab numbers everywhere (see [Renumbering of 2026-12-01](../roadmap.md#renumbering-of-2026-12-01)). **Accepted by the maintainer on 2026-12-02**, after the findings of the third independent review were fixed. The maintainer decided that no further refinement or review round is needed. **Released in v0.3.0 (2026-12-02).** **Refined on 2026-12-07** (cross-lab educational review; About text only): see [Refinement 2026-12-07 (cross-lab review)](#refinement-2026-12-07-cross-lab-review). Validated by the maintainer on 2026-12-07, who waived a new review. **Released in v0.5.1 (2026-12-07)** ([release notes](../releases/v0.5.1.md)). Target release: `v0.3.0`; planning baseline: `v0.2.1` (commit `e929b25d9fee9da11f61935fe0498731802f0a1a`).

The wording in [Required additional UI copy](#required-additional-ui-copy-en-us--pt-br) was drafted when the approved changes were applied. **The maintainer reviewed and approved it on 2026-11-30**, together with three small About text adjustments (the start of the last N-grams sentence, the use of the same terms throughout, and the paragraph breaks). The sample results below were expectations during planning; the backend tests and the local API now confirm them. They are not experiment results. The companion [EXP-003](../experiments/EXP-003-classical-text-vectorization.md) was executed on 2026-12-02, after the lab was accepted; its actual results agree with these expectations and are recorded there. Record agreed implementation deviations here; do not silently expand scope.

### Refinement 2026-12-07 (cross-lab review)

*(Approved by the maintainer after a read-only cross-lab educational review.)* Classification: educational content. The strategies, the extraction policy, the API and the figures did not change.
- **TF and normalization.** The About text explained TF only as "the word's count in the document", and the list of simplifications did not say that the vectors are not normalized, although the TfidfTransformer page recorded under [Sources](#sources) uses `norm='l2'` by default. The second paragraph of the conclusion now says that TF is the raw count, not divided by the length of the document, and that the vectors are not normalized (their numbers are not rescaled afterwards), as some libraries do, so values from other tools may differ.
- **N-grams across sentences.** The extraction policy lets a window cross punctuation (rule 3 under [Extraction policy](#extraction-policy-simplified-educational-algorithm)), but the About text did not say so. The N-grams bullet now says that punctuation only separates words, so a sequence can cross the end of a sentence, with an example: in “the cat. The dog”, one of the size-2 sequences is “cat the” (pt-BR: “gato o” in “o gato. O cão”), with a note that letter case is ignored, which the conclusion explains later.
- Two rows were added to [Statements in the UI and where they come from](#statements-in-the-ui-and-where-they-come-from).
- **Checks (2026-12-07):** in `src/frontend`, `npx vitest run --maxWorkers=1`: 17 files, 531 tests passed (exit 0), including the tests that compare each lab's About text with this specification and the translation parity tests; `npm run lint` and `npm run build` passed. `dotnet test` (no backend change): 388 passed, 6 skipped (opt-in), 0 failed. An earlier full run was discarded because a stopped run kept writing to the same log and the two runs at once made Vitest workers fail to start. Reviewed by the educational and architecture reviewers; their confirmed findings were applied. **Not checked:** the pages in a browser, on a phone or with a screen reader; no experiment was run again.

### Refinement 2026-12-02 (third review findings) and acceptance

The third `/review-lab` (2026-12-02, commit `2bfb750`) found that every fix of the second review was correct, and found five low-severity problems and three optional suggestions. All 18 sources were opened again and support their rows; the TfidfTransformer page was again truncated, as recorded in Sources. The maintainer asked to fix the findings and to accept the lab after this round, approved the plan, decisions and acceptance text on 2026-12-02, and decided that no further refinement or review round is needed.

- **Errors in one run:** when a document had an error found by the page, the request was not sent, so a blank document in the same run was reported only on the next run. The page now also reports the blank documents in that case, with the API's code, field and index, in document order. When no other document has an error, blank documents are still left to the API. Recording the two steps as accepted was rejected because the learner would have to run twice.
- **Backend test of white space:** the validator tests now check that U+0085, U+3000 and U+2028 are blank and that 61 U+FEFF characters are too long, not blank. The page copies this list, so a change in .NET would now fail a test.
- **Slow test:** the test that checked a malformed answer and a server error in one run took more than 15 seconds twice on this computer. It is now two tests with the same checks; the limit did not change.
- **Documentation:** the Result table section now says where each explanation is; the roadmap no longer says “a whole text” for LAB-003; and one statement about n-grams says that it is about distinct terms.
- **Not done:** naming `CountDocumentsWithTerm` in Under the hood and showing the IDF number in the weight lines of the term details. They are optional and would change the page after the maintainer asked for a last round.
- **Acceptance:** recorded here, in the Localization checklist, README, roadmap and CHANGELOG.
- **Unchanged:** the API, algorithms, text, figures, samples and layout, and LAB-XXX.

Checks after the changes (run from PowerShell, with an upper-case drive letter):

| Check | Result |
|---|---|
| `npx vitest run --maxWorkers=2` | Exit 0: 392 passed in 13 of 13 test files. |
| `dotnet test src/backend/AiEngineeringLab.slnx` | Exit 0: 267 passed (2 new), with no warnings. |
| `npm run lint`, `npm run typecheck`, `npm run build` | Exit 0. The build keeps the existing warning about a JavaScript file larger than 500 kB (602.11 kB; it was 602.00 kB). |
| Headless Edge, production build and real API: the checks of the previous refinements | 1,136 of 1,136 checks passed with the scroll bar hidden, and 11 of 11 checks added by the first review passed. The frame or placeholder ended exactly where the buttons ended in all 98 measurements. |

- **Deliberate error:** removing the blank-document errors from the page's checks made three tests fail (two of `findDocumentErrors` and one of the page). The file was restored and checked byte by byte.
- **Not verified:** Docker (only backend tests changed), the figures in Edge (no figure changed), a screen reader, a physical phone, Firefox, Safari and browser zoom.

### Refinement 2026-12-01 (second review findings)

The second `/review-lab` (2026-12-01, commit `9328c4e`) found that 11 of the 12 findings of the first review were fixed and one partly. It found 12 new findings, all of low severity, and no algorithm, API or request-state bug. The 16 sources were opened again: the 14 complete pages support their rows; the two scikit-learn pages were truncated (see Sources). The maintainer asked to fix all the findings and approved the plan, text and decisions on 2026-12-01. The text in the notes below describes the previous version.

- **Blank documents:** the page decided “blank” with JavaScript's `trim()`, which does not remove U+0085 (next line), while the API uses .NET's `Char.IsWhiteSpace`, which includes it. A document of 61 U+0085 characters got `DOCUMENT_TOO_LONG` from the page, while the API would return `DOCUMENT_REQUIRED`. The page now uses the list of white-space characters on the `Char.IsWhiteSpace` page, so U+0085 is blank and U+FEFF is not, as in the API. Recording the difference as accepted was rejected because the fix is small.
- **TF-IDF caption:** zero weights are shown as “0”, so the caption now says that IDF and the weights that are not 0 have three decimal places.
- **Rounding:** the sentence moved from the start of the conclusion to the TF-IDF step, where the learner opens the details. It now says that the difference comes from multiplying a count by the IDF shown: for example, 2 × 1.288 is 2.576, while the weight shown is 2.575. The guided steps never show this difference, because the counts there are 1 or the IDF is 1; it can appear with the learner's own texts.
- **Term details:** each weight line now starts with “weight =” (“peso =”), so “IDF ≈ 2.575” is not read as the value of IDF.
- **Under the hood:** it now says “since the last successful run”, as the notes do.
- **Text embeddings:** “a whole text” became “a text”, because no source states that one vector represents a whole text. Microsoft's Understand embeddings page (Azure OpenAI) states that each embedding is a vector and a representation of the meaning of a piece of text. The contrast with token embeddings, which a later lab covers, is no longer in this text. Keeping the old text as a project inference was rejected.
- **Signs:** the rule for “=” and “≈” is the same in the figure and the details for IDF. In the figure, the weight calculations always use “=”, because they multiply the rounded IDF shown. The comment in the code and this specification now say this.
- **Documentation:** the notes about the caption, the number of sources opened, the unconfirmed TfidfTransformer sentence, large blank documents, the statement kinds, the roadmap and EXP-003 were corrected.
- **Kept:** “chunk” in en-US, because LAB-001 uses it and paragraph 3 defines it, and four paragraphs in the conclusion, because the tests and the paragraph structure would change.
- **Unchanged:** the backend, API, algorithms, samples, layout, figures (except the caption) and LAB-XXX.

Checks after the changes:

| Check | Result |
|---|---|
| `npx vitest run --maxWorkers=2`, from PowerShell | Exit 0: 390 passed in 13 of 13 test files. |
| `dotnet test src/backend/AiEngineeringLab.slnx` | Exit 0: 265 passed, with no warnings. No backend file changed. |
| `npm run lint`, `npm run typecheck`, `npm run build`, from PowerShell | Exit 0. The build keeps the existing warning about a JavaScript file larger than 500 kB (602.00 kB; it was 601.79 kB). |
| Headless Edge, production build and real API: the checks of the previous refinement | 1,136 of 1,136 checks passed, with the scroll bar hidden. The frame or placeholder ended exactly where the buttons ended in all 98 measurements, and the Experiment card has the same heights as before. |
| Headless Edge: the checks added by the first review | 11 of 11 passed in both languages. |
| Headless Edge: the figures | 253 of 253 checks passed, both with and without a visible scroll bar. In en-US, the TF-IDF figure is 26 pixels taller at 768 and 360 pixels, where its caption takes one more line; at 1280 pixels its height did not change. The experiment starts about 27 pixels lower. |
| The script that checks links and lab numbers in all the project | No problems, with 147 relative links. |

- **Deliberate errors:** failed test assertions detected all three: `trim()` instead of .NET's list of white-space characters (1 test), the old TF-IDF caption (2 tests), and the weight lines without “weight =” (4 tests). Every file was restored and checked byte by byte.
- **A problem in the checks, not in the lab:** the first test runs and builds were made from a shell whose Node.js working directory started with a lower-case drive letter (`c:\`). With it, Vite loaded some modules twice: every test file failed with “Vitest failed to find the current suite”, and the build was 643.63 kB with React included twice. The same code passed in a separate copy and from PowerShell (`C:\`), and the build there was 602.00 kB. Three cache folders under `node_modules` were moved aside while this was investigated; they were not the cause and are created again by Vite and Vitest. All the results above come from runs with an upper-case drive letter.
- **One failure after these results were recorded:** in the first run of the tests that read this file (`src/features`, `src/components`, `src/i18n`), the test `can be followed, with the expected results (interface in en-US, sample in en)` failed. Its message was not kept, so the cause is unknown. Its test file took 301 seconds, much longer than usual, while the computer had about 4 GB of free memory and a 58% processor load. The same test then passed alone, and the next run of the same 12 files passed: 374 of 374. No file changed between these runs, and no limit was changed.
- **Screenshot:** the en-US TF-IDF figure with its new caption was checked by eye.
- **Not verified:** Docker (no backend or Docker file changed; checked in the previous refinement), a screen reader, a physical phone, Firefox, Safari, browser zoom, the exact wording of one sentence of the TfidfTransformer page, and the maintainer's validation of the changes.

### Refinement 2026-12-01 (review findings)

The first `/review-lab` (2026-12-01, commit `05c520c`) used an architecture review, an educational review, the full test suites and new Edge checks. It found no algorithm, API or request-state bug. It found a wrong document text in EXP-003, missing explanations about how to read the result table and its rounding, a contradiction between two notes, steps that assumed what the page does not show, and smaller problems in the text, code comments and documentation. It could not open 13 of the 16 sources, because the page-reading tool refused them. The maintainer asked to fix all the findings and approved the plan, text and decisions on 2026-12-01. The text in the notes below describes the previous version.

- **Reading the result table:** the start of the conclusion now says that each “Doc.” column is one document's vector, and that TF-IDF weights are calculated with more decimal places than the three shown, so multiplying the values shown can give a slightly different number. It is next to the steps, where the table is used. The introduction was the other option, but it is about the figures. The TF-IDF caption now says what is rounded, instead of “the numbers”.
- **Out-of-date note:** after an edit and a failed run, it said “the last run”, while the error said “your last successful run”. It now says “the last successful run”.
- **Steps:** they say that the initial corpus is already loaded and how to restore it, and how to find the words of Document 3 (the values that are not 0 in its column).
- **Introduction:** the number 0 is described for this lab only, because other TF-IDF formulas can give zero to a word found in every document. “Weights” is explained where it first appears, and “term” is defined before “vocabulary”. The text says that other strategies exist and that some can be combined. In pt-BR, the TF-IDF name and “text vectorization” are also given in Portuguese and English. The TF-IDF disadvantage about word order now says that it comes from using single words.
- **Signs in the term details:** “=” comes before a whole number, which is exact, and “≈” before any other value, which is rounded, as for IDF in the TF-IDF figure. An explanation of “≈” was rejected because it would add text.
- **What each 1 does:** the text explains the imaginary document and the final 1, but not why the 1s in the fraction are added. The documentation now says this, instead of adding text to the page.
- **Under the hood:** it no longer mentions metrics, says that the figure values were recorded from the backend, and lists the documents with only zeros among the things the page finds itself.
- **Blank documents:** the page no longer checks the length or characters of a document that JavaScript considers blank. Only the API checks blank text, so a long blank document now gets the API's error instead of a different one from the page.
- **Response checks:** for TF-IDF, the page also checks that a weight is 0 exactly when its count is 0, and that each DF matches the counts. Without this, a broken response could show a weight in the table and a count of 0 in its details.
- **Code:** two comments that described removed limits or tests were corrected, and three names that only their own file uses are no longer exported. The open-details state stays in the page: it still handles touch and clicks outside the table. Moving it into the table was rejected because it changes nothing for the learner. The raw sample files stay in `samples.ts`, because a test compares them with the files on disk.
- **Documentation:** the Tests section points to the latest results, acceptance criterion 1 is limited to the extraction step, the notes that mentioned two tables and 480-character terms were corrected, and the statements table has corrected kinds, a new kind (project inference) and new rows. EXP-003, the LAB-001 specification, README and CHANGELOG were corrected too.
- **Sources:** all 16 pages were opened on 2026-12-01, and 15 support their whole rows; their dates were updated. Two details were added: the Azure ML page's prose says “occurrence frequency in the whole corpus”, but its formula uses `document_frequency`; and the embeddings page says that a model encodes data “into a vector”, but not that one vector represents a whole text. On the TfidfTransformer page, the formula and the “extra document” sentence were confirmed, but the sentence about terms that “will not be entirely ignored” appeared only in the tool's summary of a truncated page, so its exact wording was not confirmed.
- **Unchanged:** the backend, API, algorithms, samples, figures (except one caption), layout and LAB-XXX.

Checks after the changes:

| Check | Result |
|---|---|
| `npx vitest run --maxWorkers=2` | First full run: exit 1, 388 of 389 passed. The LAB-001 test `warns discreetly when the two runs used different texts` took 16 seconds, above its 15-second limit, with no failed assertion; LAB-001 did not change. Its two test files then passed alone (74 of 74). Second full run: exit 0, 389 passed in 13 of 13 test files. The limit was not changed. |
| `dotnet test src/backend/AiEngineeringLab.slnx` | Exit 0: 265 passed, with no warnings. No backend file changed. |
| `npm run lint`, `npm run typecheck`, `npm run build` | Exit 0. The build keeps the existing warning about a JavaScript file larger than 500 kB (601.79 kB; it was 599.98 kB). |
| Headless Edge, production build and real API: the checks of the previous refinement, with the new note and sentence about 0 | 1,136 of 1,136 checks passed, both with and without a visible scroll bar. The frame or placeholder ended exactly where the buttons ended in all 98 measurements in each mode, and the Experiment card has the same heights as before. |
| Headless Edge, production build and real API: the checks added by the review | 11 of 11 passed in both languages: no sideways page scrolling at 320 pixels and term details inside the window; no lost content with the WCAG text spacing; both notes say “last successful run” after a failed run; a focused text box is not hidden by the sticky header; and Shift+Tab after Tab from the last term goes back to it, not into its details. |
| Headless Edge, production build: the figures | 253 of 253 checks passed, both with and without a visible scroll bar. Compared with the last recorded run of these checks (fifth refinement; the figure captions did not change after it until now), the TF-IDF figure is 26 to 52 pixels taller in narrower layouts, where its new caption takes one or two more lines, and has the same height at 1280 pixels. The longer About text moves the experiment down: at 1280 pixels, it starts at about 4,090 pixels in en-US and 4,330 in pt-BR. |
| Docker: `docker compose config --quiet`, then build and start in a separate Compose project | Exit 0; 11 of 11 checks passed through the web container: the routes, the new texts in the bundle, the three strategies with the expected sample values, a long blank document (`DOCUMENT_REQUIRED`), `U+FFFE` (`INVALID_UNICODE` with its index, on Linux), and the LAB-XXX API. The project and its images were removed afterwards. |
| The script that checks links and lab numbers in all the project | No problems, with 147 relative links. It compared 57 renumbered lines instead of 60, because three changed lines of this file no longer match their text before the renumbering. |

- **Deliberate errors:** failed test assertions detected all five: “≈” before every value (6 tests), the old text of the out-of-date note (6 tests), a TF-IDF response whose weight does not match its count (1 test), one whose DF does not match the counts (1 test), and the page checking long blank documents again (2 tests). Every file was restored and checked byte by byte.
- **Screenshots:** the pt-BR TF-IDF figure with its new caption, an out-of-date result just above the limit (pt-BR), and an out-of-date result with an error (en-US) were checked by eye.
- **Not verified:** a screen reader, including how it announces the notes that appear; a physical phone; Firefox; Safari; browser zoom; the exact wording of one sentence of the TfidfTransformer page (see Sources); and the maintainer's validation of the changes.

### Refinement 2026-12-01 (less text in the experiment)

The maintainer asked to remove repeated text from the Experiment card: the heading and help text of the documents, the strategy below the heading of the result, the table captions, and the real measurement note. They also asked to align the table and the placeholder with the buttons. The plan, text and decisions were approved on 2026-12-01. The layout and text in the notes below describe the previous version.

- **Alignment:** the maintainer's request was understood as ending at the same point as the buttons, instead of at the end of the document list. The loading and error states moved below both columns. A 12-pixel margin below the buttons, which came from the invisible announcement after them, would have broken the alignment, so it was removed. No empty grid row is kept for the states, because its gap would add space below the buttons. Short tables now leave more empty space inside the frame.
- **Buttons on one line:** in pt-BR, the three buttons did not fit on one line. “Adicionar” and “Add” are shorter, and screen readers still say the full name. Keeping the full text was rejected because the frame would end with Run, on the second line.
- **Strategy:** the name repeats the selected option only while the result matches the form. After another strategy is selected, nothing else would say which one produced the table, so the note that the result is out of date shows it. It also appears when only the documents change. Removing the name in every case was rejected for this reason.
- **Captions:** the About text already explains the columns, counts and weights, but did not explain zero. It now has a short sentence about it, which is true for the three strategies. Removing that explanation without replacing it was rejected. Rounded values in the term details still have “≈”.
- **Real measurement note:** it was removed from all the labs, and only simulations have a label. A result without a label is real. Removing it only here was rejected because the two visible labs would be different. The changes to LAB-001 and LAB-XXX are in their specifications, and the shared rules are in ADR-003, Revision 2026-12-01 (second).
- **Kept:** the instructions for the term details, which are the only text that explains how to open them. They are now also the description of the table for screen readers.
- **UI copy:** each language now has 77 rows in the UI copy table instead of 79.
- **Unchanged:** the rest of the About text, the figures, the samples, the limits, the API, the algorithms and EXP-003.

Checks after the changes:

| Check | Result |
|---|---|
| `npx vitest run --maxWorkers=2` | Exit 0: 385 passed in 13 of 13 test files, in two full runs. At most two workers were used because in some earlier runs they did not start. |
| `dotnet test src/backend/AiEngineeringLab.slnx` | Exit 0: 265 passed, with no warnings. No backend file changed. |
| `npm run lint`, `npm run typecheck`, `npm run build` | Exit 0. The build keeps the existing warning about a JavaScript file larger than 500 kB (599.98 kB; it was 601.29 kB). |
| Headless Edge, production build and real API: the navigation, LAB-001 and this lab, in both languages, from 360 to 1440 pixels, and on both sides of the 832-pixel limit | 1,136 of 1,136 checks passed, both with and without a visible scroll bar. They cover the same cases as in the previous refinement, plus the buttons, the space below them, the removed text, the out-of-date note, the sentence about 0, and the names and description that the browser gives to screen readers. |
| Headless Edge, production build: the figures, as in the previous refinement | 253 of 253 checks passed, both with and without a visible scroll bar. Their heights did not change. |
| The script that checks links and lab numbers in all the project | No problems, with 145 relative links. Its first run reported false problems: one step applies the renumbering to the last commit, which now already includes it. That step now compares with the commit before the renumbering. |

Six screenshots of the final version were also checked by eye: the placeholder, TF-IDF at 1280 and 360 pixels, an out-of-date result just above the limit, and the focus on a document with an error (all in pt-BR), and six documents (en-US).

- **Alignment:** in all 98 measurements with the columns side by side, in each mode, the frame or placeholder ended exactly where the buttons ended (a difference of 0 pixels). The three buttons were on one line in every case, and 21 pixels (the card's padding and border) were below the last element. The smallest table frame measured for an out-of-date result just above the 832-pixel limit was 230 pixels high (before, 172).
- **Height:** with TF-IDF and three documents in pt-BR, the Experiment card went from 768 to 572 pixels at 1280 pixels wide, from 1,171 to 929 at 1024, and from 1,545 to 1,107 at 360.
- **Empty space:** with TF-IDF and three documents at 1280 pixels, the draft measured a frame of 384 pixels in which the table uses 263. The rest of the frame is empty.
- **Deliberate errors:** failed test assertions and a short version of the Edge checks detected all five: a frame that does not end with the buttons (48 pixels above them), a caption, the strategy outside the note, an Add button without its full name, and the label on real results. Before the errors, the short version passed 121 of 121 checks. Every file was restored and checked byte by byte, and the final build has the same file names as before.
- **Not verified:** a screen reader (only the names and the description that the browser exposes were checked), a physical phone, Firefox, Safari, browser zoom, Docker after this refinement (no Docker file changed), and the maintainer's validation of the changes.

### Refinement 2026-12-01 (simpler experiment and renumbered labs)

The maintainer asked for text boxes that match the size of the letters, a fixed-height scrolling list for the documents, a table that ends where that list ends, a placeholder before the first run, a symbol to remove a document, and the title “Text Vectorization” in both languages. They also asked to remove the submitted documents and everything below the inputs and result, because the summary, metrics and comparison added little value. Finally, they asked to hide the Tokenization lab as LAB-XXX, renumber the labs, and add a learning link from the end of LAB-001 to this lab. The plan, text and decisions were approved on 2026-12-01. The layout, results and text in the notes below describe the previous version. The renumbering is in the [roadmap](../roadmap.md#renumbering-of-2026-12-01), and the changes to LAB-001 and LAB-XXX are in their specifications.

- **Text boxes:** each one is as tall as one line of text. The limit stays at 60 characters, so longer text scrolls sideways. About 29 characters fit on desktop and 27 on a 360-pixel phone; the samples have at most 26. A limit of about 27 characters, and a box that grows with the text, were rejected: the first leaves room for only a few words, and the second does not have a fixed size.
- **Document list:** 254 pixels fit exactly three documents. “×” was chosen instead of “−”, which can look like a button to collapse a section.
- **Alignment:** the frame of the table, not its last row, ends where the document list ends. Anything that could make the right column taller than the left one is somewhere else: errors and loading are next to the buttons, and the notes about documents without terms are inside the frame. The errors of the documents also appear below their text boxes, which can be outside the visible part of the list. The list of errors next to the buttons includes every document number.
- **Removed:** the submitted documents, the summary, the metrics, the comparison, the previous result, and the code, text and tests that only they used. Each language now has 79 rows in the UI copy table instead of 105. The API did not change: it still returns the metrics, because the TF-IDF details and EXP-003 use them.
- **Consequences:** after the texts are edited, the page says that the result is from the last run, but no longer shows the texts used in it. The About conclusion asked learners to compare the result with the previous one, so it now asks them to write down the weights of Document 3. The optional steps in the interface of EXP-003 changed too.
- **Title:** “Text Vectorization” in both languages is an exception to the rule of translating the interface, approved by the maintainer. The subtitle and all the other text are still translated.
- **Shared rules:** the summary, metrics and comparison are now optional for all labs (see ADR-003, Revision 2026-12-01). An exception only for this lab was rejected.
- **Unchanged:** the rest of the About text, the figures, the samples, the limits, the API, the algorithms and the protocol of EXP-003.

Checks after the changes:

| Check | Result |
|---|---|
| `npx vitest run` | Exit 0: 380 passed in 13 of 13 test files, in one full run. They include the LAB-XXX tests, with the same behavior checks. |
| `dotnet test src/backend/AiEngineeringLab.slnx` | Exit 0: 265 passed, with no warnings. Only comments changed in the backend. |
| `npm run lint`, `npm run typecheck`, `npm run build` | Exit 0. The build keeps the existing warning about a JavaScript file larger than 500 kB (601.29 kB; it was 608.48 kB). |
| Real API | `POST /api/labs/tokenization/run` with `house` returned 200 and the ID 9983, as in EXP-002. |
| Headless Edge, production build and real API: the menu, home page, address of the hidden lab and new LAB-001 text, in both languages; and the experiment in both languages, from 360 to 1440 pixels, and on both sides of the 832-pixel limit | 892 of 892 checks passed, both with and without a visible scroll bar. They covered one, three, four and six documents with every strategy, loading, errors, out-of-date results, documents without terms, empty vocabularies, the About steps in both languages, keyboard order, language changes, 180 terms and a 60-character term. Term details were tested with the mouse, the keyboard and a simulated tap. |
| Headless Edge, production build: the figures, as in the previous refinement | 253 of 253 checks passed, both with and without a visible scroll bar. Their heights did not change. |
| A script that checks all the project documentation and code | No problems: 143 relative links and their headings, 104 lab numbers followed by a lab name, and 60 renumbered lines compared with the table. The script also detected six simulated errors (in memory only): a broken link, a missing heading, a wrong name, a number that was not updated, the old placeholder, and an old number in code. |

Eight screenshots of the final layout were checked by eye: the home page, the placeholder, TF-IDF on desktop and on a 360-pixel phone, a result just above the limit, and errors (all in pt-BR); six documents (en-US); and the focus on a document with an error (pt-BR). The last one was taken after the correction below; the others were viewed just before it. That correction changes only how the list scrolls.

- **Alignment:** in all 98 measurements with the columns side by side, in each mode, the frame or placeholder ended exactly where the document list ended (a difference of 0 pixels). These include the narrowest side-by-side layout with out-of-date results, errors, loading, documents without terms and empty vocabularies. In that layout, the smallest table frame measured for an out-of-date result was 172 pixels high: enough for the header and about three rows. The columns are side by side from windows of 1152 pixels, or 1167 with a 15-pixel scroll bar.
- **Height:** with TF-IDF and three documents in pt-BR, the Experiment card went from 994 to 768 pixels at 1280 pixels wide, from 1,471 to 1,171 at 1024, and from 2,057 to 1,545 at 360. The plan had estimated 752 and 1,529 pixels at 1280 and 360, from a draft.
- **About steps:** with the real API, in both languages, the weights of Document 3 went from 1.000, 1.000 and 1.693 to 1.223, 1.223 and 1.511 (in order of size, not of terms), as expected. The automated tests also check each term and weight, with both samples and in both languages.
- **Document number cut off:** the first Edge checks found a real problem. With Shift+Tab, a text box could receive the focus while its number was cut off above it, because the browser does not scroll when the text box itself is visible. A first correction with CSS scroll snap passed every check, but a screenshot showed that the number of Document 5 was still cut off when the documents had errors, which those checks did not cover. The page now scrolls the whole document into view when its text box receives the focus. The new checks try every text box from every sixth pixel of scrolling, with and without errors: all 828 combinations per language pass in both modes. Without the correction, the Edge checks fail again.
- **Problems in the test scripts:** the first complete Edge run stopped because the script waited for a new element, but React reuses the same paragraph for two empty vocabularies in a row. The script now waits for the API response. A test written for this refinement also failed, because it clicked a term and then moved the mouse to another one above it. In Edge, the previous commit and the new version behave the same way: the details of the clicked term cover the terms above it, so the mouse reaches the details instead. When the mouse moves to a term below, its details open. The test now uses the focus for the first term.
- **Timeout:** in the first run of the vectorization and translation tests, the en-US About text test went over its 15-second limit, with no assertion error. It passed in every later run, without changes to the page or to that test. A slow computer is the likely cause, but this was not confirmed. The limit was not changed. Two other tests failed in that run: the one described above, and one that still had the old menu name.
- **Workers that did not start:** after these results were recorded, 11 of the 12 test files in `src/app`, `src/features` and `src/i18n` did not start, because Vitest said that its workers did not respond in time. Only 6 tests ran, so that run does not count. The cause is unknown. With at most two workers (`--maxWorkers=2`) and no other change, all 374 tests in the 12 files passed.
- **Deliberate errors:** failed test assertions detected all six: a misaligned table, a document list without a fixed height, the hidden lab in the menu, an active route for the hidden lab, a LAB-001 text different from its specification, and no correction for the document number. Edge checks, run for all of them except the LAB-001 text, also detected all five. The misaligned table ended 230 pixels above the list. Every file was restored and checked byte by byte, and the final build has the same file names as before.
- **Not verified:** a screen reader, a physical phone, Firefox, Safari, browser zoom, Docker after this refinement (no Docker file changed), and the maintainer's validation of the changes.

### Refinement 2026-12-01 (compact experiment)

The maintainer said the TF-IDF box was right, except that the documents should also be centered vertically. In the experiment, the large text boxes made the page less compact. They asked for fewer characters per document, fixed-size text boxes one below the other, and all the inputs on the left to leave space for the result on the right. They also asked to keep the summary and comparison areas as they are for now, but to look for repeated text in the experiment. The plan, text and decisions were approved on 2026-12-01. The limits, layout and text in the notes below describe the previous version.

- **Figures:** the documents are centered vertically below their title, in all three figures. The two titles stay on the same line.
- **Limit:** each document now has at most 60 characters instead of 500. The limit was chosen in a draft with 390 passages from the pt-BR About text, by counting the passages that would need scrolling inside the box:

  | Option | Desktop | Phone (360 pixels) |
  |---|---|---|
  | **60 characters, two lines (three on a phone)** | 3 of 390 | 0 of 390 |
  | 80 characters, three lines | 0 of 390 | 17 of 390 |
  | 100 characters, three lines | 176 of 390 | Not measured |

  Sixty characters is the most compact option. The samples have at most 26 characters, so the About steps and EXP-003 do not change. The API now rejects documents with 61 to 500 characters, which it accepted before. Its route, response format, error codes and algorithms do not change.
- **Layout:** the inputs are on the left and the current result is on the right, when there is enough space. The summary and comparison keep their structure and the full width, as in LAB-001. Putting Run just below the strategy was rejected because it would come before the documents. With Run at the end, the order on the page is the order of the steps, but with six documents Run is much lower.
- **Column headers:** “Doc. 1” saves space. In the draft at 1280 pixels, the table needed no horizontal scrolling with six documents and the tested Portuguese text. With “Document 1”, N-grams needed it from four documents. Longer terms can still need it.
- **Repeated text:** the character limit appeared in the help and again next to every text box. The Size help repeated its label. The caption repeated how to read the table, which the About text already explains. The comparison repeated that no strategy is always best. These repetitions were removed, the rounding note is now part of the TF-IDF caption, and the instructions and two comparison notes are shorter. For TF-IDF, two paragraphs remain above the table instead of four. The note about term order is not a repetition, but it is a secondary detail, so it moved to the term details without changes. Each language now has 105 rows in the UI copy table instead of 106.
- **Kept:** the real measurement note (shared by all labs), the sample file path (for reproduction), the note about metrics that count different things, the notes about out-of-date results and documents without terms, the metric tooltips, and errors both next to the text box and in the list of errors (for accessibility).
- **Unchanged:** the About text, the samples, the summary metrics, the structure of the summary and comparison, the algorithms, EXP-003, LAB-001, LAB-XXX and the shared parts of the page.

Checks after the changes:

| Check | Result |
|---|---|
| `npx vitest run` | Exit 0: 378 passed in 13 of 13 test files, in one full run |
| `dotnet test src/backend/AiEngineeringLab.slnx` | Exit 0: 265 passed, with no warnings |
| `npm run lint`, `npm run typecheck`, `npm run build` | Exit 0. The build keeps the existing warning about a JavaScript file larger than 500 kB (608.48 kB). |
| Real API | A 60-character document returned 200. A 61-character document returned 400 with `DOCUMENT_TOO_LONG`, `max` 60 and `actual` 61. |
| Headless Edge, production build and real API: the experiment in both languages at 1440, 1280, 1024, 768, 640 and 360 pixels, and on both sides of the 832-pixel limit | 537 of 537 checks passed, both with and without a visible scroll bar. They covered one, three and six documents with every strategy, errors, out-of-date and previous results, language changes, keyboard order, the 180-term case and a 60-character term. Term details were tested with the mouse, the keyboard and a simulated tap. |
| Headless Edge, production build: the figures, as in the previous refinement, plus vertical centering | 253 of 253 checks passed, both with and without a visible scroll bar. Eight screenshots were also checked by eye: six of the experiment (pt-BR TF-IDF at 1280 and 360 pixels, pt-BR with six documents, pt-BR with an error, en-US with the previous result open, and en-US at 1024 pixels), and the pt-BR N-grams and TF-IDF figures on desktop. |

- **Layout:** the columns are side by side from exactly 832 pixels of content. Without a scroll bar, the layout changes between windows of 1151 and 1152 pixels; with a 15-pixel scroll bar, between 1166 and 1167. At 1280 pixels, the table needed no horizontal scrolling with six documents in either language, with the tested text and every strategy. Just above the limit, N-grams of size 3 needed none with three documents.
- **Height:** with TF-IDF and three documents in pt-BR, the Experiment card went from 1,382 to 994 pixels at 1280 pixels wide, from 1,705 to 1,471 at 1024, and from 2,614 to 2,057 at 360. With six documents at 1280 pixels, the inputs are 1,010 pixels high and the tested result is 409, so there is empty space below the table. The height of the figures did not change.
- **Problem in the first Edge checks:** in the first run, 6 of 480 checks failed, all about term details. The script caused them: without focus emulation, `focus()` in a headless page does not send focus events, and the script waited only 120 ms before checking the result of a key. The script now emulates focus and waits up to 2 seconds for the expected details. The page did not change, and all 480 checks passed.
- **Speed:** in that run, moving to another term with 180 terms and both tables open had a median of 216 ms. An earlier measurement with 1,500 terms had a median of 91 ms, so this version was compared with the last commit, using the same data and method. The versions were measured alternately, with 60 moves each. The medians were 275 ms for this version and 272 ms for the last commit, and 252 ms for this version without the CSS container. Single moves took from 171 to 1,244 ms. This comparison shows no slowdown from this refinement. The earlier measurement used a different method and cannot be compared directly. These are measurements from one computer, not performance guarantees.
- **Deliberate errors:** failed test assertions detected all four: a different limit in the page and the API, a text box that can be resized, the result outside the second column, and figure documents that are not centered vertically. The Edge checks also detected the last three. With the result outside its column, they first failed only 2 of 480 checks, neither about its position, because they measured the column and not the table. They now measure the table too. With the same error, 59 of 537 checks failed, and the first failures showed the table outside its column. Every file was restored and checked byte by byte. The 537 checks above ran after that.
- **Not verified:** a screen reader, a physical phone, Firefox, Safari, browser zoom, Docker after this refinement (no Docker file changed), and the maintainer's validation of the changes.

### Refinement 2026-12-01 (divided card, formulas in the text)

The maintainer said the figures were close to the goal and asked for centered text in the documents and vectors, and a box that divides the card in half without changing the label, the caption, the vector sizes or the alignment of other elements. They also asked to explain the TF-IDF formula in the text, outside the card. The card should have only calculation examples, with the meaning of each value on its own line. The plan, text and decisions were approved on 2026-12-01. The layout and formula positions in the notes below describe the previous version.

- **Box:** a bordered box inside the card has two equal halves. The other option was a division from edge to edge of the card, which gave 8 more pixels on each side but looked less like a box. The vectors keep their fixed widths. For two equal halves that fit the widest table, the figure's content must be at least 832 pixels wide, so the halves are side by side only in wide windows.
- **Centered content:** the terms are centered, but the letters A, B and C stay aligned in a column. Centering each whole row was rejected because the letters would not be aligned.
- **Narrow figures:** the widest table had only 10 pixels to spare on a phone, the same space that the box's borders and padding use. There, the box extends 6 pixels farther on each side inside the card.
- **Formulas:** they are now in the text, with an explanation of each symbol and of why each 1 is added. After an educational review, the text gives IDF and DF the same names as the term details and says that this is the formula used in this lab. It also calls the extra document imaginary and explains why the final 1 keeps the weight from being 0. The text does not mention division by zero, because it cannot happen in this lab.
- **Examples:** TF and DF have different values in each example. Keeping the meanings in both makes each calculation complete. One shared list was rejected because it would separate the values from their meanings. Each language now has 16 figure strings, not counting captions.
- **Unchanged:** the example data, figure captions, advantages and disadvantages, the Bag of Words and N-grams descriptions, the experiment, the API, the algorithms and the shared rules.

Checks after the changes:

| Check | Result |
|---|---|
| `npx vitest run` | Exit 0: 375 passed in 13 of 13 test files, in one full run |
| `dotnet test src/backend` | Exit 0: 265 passed, with no warnings. No backend file changed. |
| `npm run lint`, `npm run typecheck`, `npm run build` | Exit 0. The build keeps the existing warning about a JavaScript file larger than 500 kB (609.36 kB). |
| Headless Edge, production build: figures and formulas in both languages at 1280, 1024, 900, 768, 640 and 360 pixels, and on both sides of the 832-pixel limit | 237 of 237 checks passed, both with and without a visible scroll bar, and again after the deliberate errors were removed. Nine screenshots were also checked by eye: the TF-IDF text with its figure on desktop in both languages and at 360 pixels in pt-BR; pt-BR N-grams on desktop, at the limit and at 360 pixels; pt-BR TF-IDF at 360 pixels; en-US Bag of Words on desktop; and en-US TF-IDF at 1024 pixels. After the corrections below, five were checked again: the three of the TF-IDF text, and pt-BR N-grams on desktop and at 360 pixels. |

- **Layout:** in every case checked, the halves are equal, the line is within 1 pixel of the middle, and all the vectors keep their exact widths. The layout changes exactly between 831 and 832 pixels of content. Without a scroll bar, this is between windows of 1205 and 1206 pixels; with a 15-pixel scroll bar, between 1220 and 1221. The widest table (pt-BR N-grams) has at least 7 pixels on each side in half of the box just above the limit, and 10 pixels at 360 pixels.
- **Narrower windows:** at 1024 pixels, the halves are one below the other in all three figures. Before, some of them were side by side.
- **Two problems found in the first screenshots, although all 237 checks had passed:** A, B and C are not equally wide, so the terms in each row started at slightly different positions, and the check allowed a 0.5-pixel difference. The letters now have a fixed width, and the difference is 0. On a phone, the letters in the pt-BR N-grams figure were only about 4 pixels from the box's border. They are now 12 pixels away. The checks are now stricter and cover both cases.
- **Height:** in pt-BR, the TF-IDF figure grew from 594 to 651 pixels at 1280 pixels wide, and from 1,108 to 1,160 at 360 pixels. The text is also longer. In pt-BR, the first text box now starts about 4,100 pixels from the top at 1280 pixels wide (before, about 3,700), and about 8,200 at 360 pixels (before, about 7,600).
- **Phone:** at 360 pixels, the meaning of DF takes two lines in both languages.
- **Deliberate errors:** failed test assertions detected all four: swapping total and DF in the text's formula, using a wrong DF in the examples, making the halves unequal, and misaligning the letters. The Edge checks also detected both layout errors (halves of 458 and 382 pixels, and letters up to 17.6 pixels out of line). Every file was restored and checked byte by byte.
- **Workers that did not start:** in the first run of the vectorization and translation tests, none of the 6 test files started, so no test ran. Vitest reported that its workers did not respond in time. The cause is unknown. Run again with the same files, all 204 tests in the 6 files passed. The time limits were not changed.
- **Run interrupted by standby:** after these results were recorded, the same 6 files were run again. 201 tests passed, and 3 went over their 15-second limit: `does not count a hidden size as a change`, `explains every weight with the values of the response (en-US)` and `opens with the keyboard, closes with Esc and opens again with Enter`. None is about the figures, and no assertion failed. The run took 50 minutes. The Windows event log shows that the computer went into standby during the run and stayed there for most of it. This is the likely cause of the failures, but it was not confirmed. Once the computer was active again, all 204 tests in the 6 files passed in 51 seconds, with no code change.
- **Not verified:** a screen reader, a physical phone, Firefox, Safari, browser zoom, Docker after this refinement (no Docker file changed), and the maintainer's validation of the changes. The Edge checks of the experiment were not repeated, because its code did not change; its automated tests passed.

### Refinement 2026-12-01 (fixed vector widths, centered)

The maintainer pointed out that the previous change only made the vector columns wider. They asked for a fixed width, and for the documents and the vectors to move closer to the center. The plan and its decisions were approved on 2026-12-01. The spacing and vector widths in the notes below describe the previous layout; the formulas did not change.

- **Width:** when the figure is wide, every vector is 72 pixels wide in all three figures, and the table does not stretch. The other option was 64 pixels. N-grams in pt-BR sets the limit: 80 pixels would leave only about 12 pixels on each side. When the figure is narrow, vectors are 44 pixels wide for counts and 54 for weights, because wider ones do not fit on a phone.
- **How the width is set:** it is set on the content of each vector cell, not on the cell, because browsers can treat a cell's width as a suggestion. Content (64 pixels), padding (4) and borders (4) add up to 72.
- **Position:** the documents and the table are centered together, 72 pixels apart. Dividing the free space equally between the sides and the middle was rejected because the gap would be different in each figure (65 to 114 pixels in the draft).
- **Unchanged:** text, translations, formulas, example data, the experiment, the API, the algorithms and the shared rules.

Checks after the changes:

| Check | Result |
|---|---|
| `npm test -- --maxWorkers=2` | Exit 0: 375 passed, in one full run |
| `dotnet test src/backend/AiEngineeringLab.slnx` | Exit 0: 265 passed, with no warnings. No backend file changed. |
| `npm run lint`, `npm run typecheck`, `npm run build` | Exit 0. The build keeps the existing warning about a JavaScript file larger than 500 kB (607.20 kB). |
| Headless Edge, production build: figures in both languages at 1280, 1024, 900, 768, 640 and 360 pixels | 135 of 135 checks passed, both with and without a visible scroll bar. Five pt-BR screenshots were also checked by eye: the three figures on desktop, Bag of Words at 768 pixels and N-grams at 360 pixels. |

- **Layout:** every vector has its exact fixed width. Wherever the documents and the table are side by side, they are 72 pixels apart with equal space on both sides. At 1280 pixels in pt-BR, each side has 100.5 pixels for Bag of Words, 26.9 for N-grams and 74.5 for TF-IDF. Wherever the table is below, each part is centered. At 360 pixels, the smallest spare space for a table is 10 pixels in total (pt-BR N-grams).
- **Table below the documents more often:** because the gap is now 72 pixels, at 1024 pixels the table moves below the documents for Bag of Words in pt-BR and N-grams in en-US. At 900 pixels, it does so for Bag of Words in pt-BR, and for N-grams and TF-IDF in en-US.
- **Screenshot problem:** one 768-pixel screenshot was shifted, although all the checks passed. The scroll bar was probably removed while the screenshot was taken, which changed the page width. With the scroll bar hidden from the start, the screenshot was correct and all the checks passed again.
- **Deliberate errors:** the tests detected both: making the table stretch again, and using a different vector width in one figure. Every file was restored.
- **Slow test:** in the first run of the page tests, `keeps both results when a later run fails, even with a malformed answer` took 17.7 seconds, above its 15-second limit. It is not about the figures. It then passed three times on its own (1.7 to 4.0 seconds), when its whole file was run again, and in the full run. A slow machine is the likely cause, but this was not confirmed. The limit was not changed.
- **Not verified:** a screen reader, a physical phone, Firefox, Safari, browser zoom, Docker after this refinement (no Docker file changed), and the maintainer's validation of the changes. The Edge checks of the experiment were not repeated, because its code did not change; its automated tests passed.

### Refinement 2026-12-01 (figure spacing and TF-IDF formulas)

The maintainer found too much empty space in the middle of the figures and vectors that were too narrow, and asked for a formula showing how the TF-IDF vector is filled in. The plan, text and decisions were approved on 2026-12-01. The notes about the simpler figures, below, describe the previous layout.

- **Space:** the gap between the documents and the table is 48 pixels, and the table uses the remaining space. Each figure's three vectors are wide and equal. Fixed 88-pixel vectors were rejected because about 200 pixels would remain empty in the middle of the Bag of Words figure. An early draft only moved the empty space into the table, so checks now also measure the space between the terms and the vectors.
- **Column widths:** the columns do not use percentages, because browsers can calculate them differently in automatic tables. The term and IDF columns fit their content, and the content of every vector column has the same minimum width.
- **Figure width:** larger spaces depend on the width of the figure, not of the screen. When they depended on the screen, the pt-BR N-grams table went 20.5 pixels past the figure's content at 768 pixels, where the side menu makes the figure narrow.
- **Formulas:** general formulas and worked examples follow the calculation from each count to its weight. MathML shows real fractions and needs no package, but React's types do not include it, so `src/mathml.d.ts` declares the few elements used. One-line text formulas were rejected because they are harder to read. Showing only the general formulas was rejected because learners would have to do the calculations themselves.
- **Text:** the TF-IDF caption no longer repeats the calculations. It also no longer mentions the term details in the experiment; the lab's conclusion still does. Each language now has 15 figure strings, not counting captions.
- **Unchanged:** the example data, the Bag of Words and N-grams captions, the strategy descriptions, advantages and disadvantages, the experiment, the API, the algorithms and the shared rules.

Checks after the changes:

| Check | Result |
|---|---|
| `npm test -- --maxWorkers=2` | Exit 0: 375 passed (2 new), in one full run |
| `dotnet test src/backend/AiEngineeringLab.slnx` | Exit 0: 265 passed, with no warnings. No backend file changed. |
| `npm run lint`, `npm run typecheck`, `npm run build` | Exit 0. The build keeps the existing warning about a JavaScript file larger than 500 kB (607.16 kB). |
| Headless Edge, production build: figures in both languages at 1280, 1024, 900, 768, 640 and 360 pixels | 101 of 101 checks passed. Five screenshots were also checked by eye: the three pt-BR figures on desktop, pt-BR N-grams at 768 pixels and en-US TF-IDF at 360 pixels. |

- **Layout:** at 1280 pixels, there are 48 pixels between the documents and the table. At every width, the three vectors in each figure have the same width and reach the right edge, with 24 pixels or less between the last column of text and the vectors. In pt-BR at 1280 pixels, each vector is 147 pixels wide for Bag of Words, 98 for N-grams and 130 for TF-IDF. At 360 pixels, the smallest spare space is 35 pixels for the tables (pt-BR TF-IDF) and 94 for the formulas.
- **Problems found by the checks:** the first run, at three widths, passed 51 of 53 checks. The pt-BR N-grams table did not fit at 768 pixels, which the container query fixed. Also, the check that the table lines up with its title could not fail. It was corrected and then passed. Three widths were added to the checks.
- **Formulas:** the numbers in the fractions are 16 pixels in Edge, and the numerator is above the denominator. With the displayed formulas, the test reproduces the recorded IDF of every word and its weight in every document, to 10 decimal places, in both languages.
- **Height:** the pt-BR TF-IDF figure grew from 368 to 594 pixels at 1280 pixels wide, and from 714 to 1,108 at 360 pixels. In pt-BR, the first text box now starts about 3,700 pixels from the top at 1280 pixels wide (it was about 3,400), and about 7,600 at 360 pixels (it was about 7,200).
- **Deliberate errors:** the tests detected all three: `2 + DF` in the formula, a wrong final weight, and the formulas in every figure. Every file was restored.
- **Not verified:** how screen readers read the formulas, a physical phone, Firefox, Safari, browser zoom, Docker after this refinement (no Docker file changed), and the maintainer's validation of the changes. Other devices can use a different font for the formulas. The Edge checks of the experiment were not repeated, because its code did not change; its automated tests passed.

### Refinement 2026-12-01 (simpler figures)

The maintainer found the figures too busy: documents were shown twice, there was too much text, and the wording was confusing. The plan, text and decisions were approved on 2026-12-01. The notes of 2026-11-30 below describe the earlier figures.

- **Documents:** each one appears once, already split into terms. The numbered steps and repeated headings were removed.
- **Vectors:** the table is on the right. It keeps one vector per column, as in the result table. Showing each vector next to its document was rejected: each position would still need its term, the six N-grams terms would be cramped on a phone, and the result table would be read differently.
- **IDF:** a column without a border replaces the separate IDF table. The document counts and the `=`/`≈` signs were removed. The caption explains why the two IDF values differ and says that the numbers are rounded; the experiment's term details show the IDF calculation.
- **Text:** the label, captions and the sentence before the figures were rewritten. Each language now has nine figure strings instead of 15, not counting captions. The N-grams caption no longer says that the strategy does not understand who chases whom, or that the number of positions depends on the texts. The disadvantages still say that the vocabulary can increase, and the conclusion still says that the vectors do not record meaning.
- **Unchanged:** the strategy descriptions, advantages and disadvantages, example data, experiment, API, algorithms and shared rules.

Checks after the changes:

| Check | Result |
|---|---|
| `npm test -- --maxWorkers=2` | Exit 0: 373 passed, in one full run |
| `dotnet test src/backend/AiEngineeringLab.slnx` | Exit 0: 265 passed, with no warnings. No backend file changed. |
| `npm run lint`, `npm run typecheck`, `npm run build` | Exit 0. The build keeps the existing warning about a JavaScript file larger than 500 kB (604.09 kB). |
| Headless Edge, production build: figures in both languages at 1280, 768 and 360 pixels | 33 of 33 checks passed. Five screenshots were also checked by eye: the three pt-BR figures on desktop, pt-BR TF-IDF at 360 pixels and en-US N-grams at 768 pixels. |

- **Layout:** the last vector is within 4 pixels of the right edge of the figure's content. The documents and vectors are side by side at 1280 pixels; at 768 and 360 pixels, the table is below the documents. At 360 pixels, the TF-IDF table has 31 pixels to spare in pt-BR and 49 in en-US. On desktop, the TF-IDF figure is 368 pixels high instead of 660. In pt-BR, the first text box now starts about 3,400 pixels from the top at 1280 pixels wide (it was about 3,800), and about 7,200 at 360 pixels (it was about 8,000).
- **Deliberate errors:** the tests detected all four: showing the full document text again, giving IDF a vector border, removing the document names used by screen readers, and changing a caption. Every file was restored.
- **Not verified:** a screen reader, a physical phone, Firefox, Safari, browser zoom, Docker after this refinement (no Docker file changed), and the maintainer's validation of the changes. The Edge checks of the experiment were not repeated, because its code did not change; its automated tests passed.

### Refinement 2026-11-30 (maintainer feedback)

The maintainer evaluated the lab and approved this plan, its text and its decisions on 2026-11-30. The API, the algorithms, the samples, the result table and EXP-003 did not change.

- **Introduction:** no longer starts from the previous lab. It explains why texts need to become numbers, the goal of the lab and what the learner should be able to do. Part 2 was rewritten so it does not repeat the introduction, and it says which step this lab covers.
- **Strategies:** each description was rewritten. An example figure replaces each written example, and advantages and disadvantages are listed separately. The figures use HTML and CSS instead of image files, so their text can be translated, read by screen readers, used on a phone and tested. See [Example figures](#example-figures).
- **Conclusion:** says what this lab leaves open (meaning; and how to compare, store and search vectors) and what the next lab covers (text embeddings). It does not present text embeddings as the next step for this lab's vectors, because they do not depend on classical vectorization. It also does not promise which lab introduces vector similarity. "Document 3" became "Document 3 in the experiment", because the figures use letters.
- **Shared rules:** any lab can now include figures in the About text, but none has to. `CLAUDE.md`, ADR-003, the frontend rule and the lab template say this. They also ask the introduction to explain the motivation and goal, and let the conclusion say what is missing and what comes next.
- **Kept:** the Extracted terms tooltip still says that terms are not the tokens from the previous lab, because it prevents confusion between words and tokens. LAB-XXX still ends with "counts like these"; changing it is outside this refinement.

Checks after the changes:

| Check | Result |
|---|---|
| `dotnet test src/backend/AiEngineeringLab.slnx` | Exit 0: 265 passed (3 new), with no build warnings |
| `npm test -- --maxWorkers=2`, run twice | Exit 0 both times: 373 passed (4 new; 149 for this lab) |
| `npm run lint`, `npm run typecheck`, `npm run build` | Exit 0. The build keeps the existing warning about a JavaScript file larger than 500 kB (606.13 kB). |
| Headless Edge, production build: figures in both languages at 1280, 768 and 360 pixels | 13 of 13 checks passed. Screenshots of some figures, on desktop and phone, were also checked by eye. |
| Headless Edge, production build with the local API: experiment | 31 of 32 checks passed (see below) |

- **Figure errors:** five errors were added one at a time, and the tests detected all of them: a wrong weight, a wrong term, a changed caption, always showing `≈` before IDF, and always showing the English figures. The backend and frontend tests each detected the first two. Every file was restored.
- **Slow moves between terms:** with 1,500 terms, six documents and both tables open, one Edge check measured a median of 337 ms, above its 200 ms limit. The new build and the previous one were then measured alternately, three times each. Individual moves took 72–407 ms in the new build and 111–742 ms in the previous one. Style and layout counts were almost the same, and CPU load was 45% after the comparison. This gives no evidence that the figures made moves slower; machine load is the likely cause. The limit was not changed.
- **One intermittent test failure:** while the last figure error was present, `uses the body text size inside both cards` also failed once. Its error was not recorded, so the cause is unknown. That figure error does not affect its English page. The test then passed eight times in a row, three of them with the same error present, and in both full runs.
- **Not verified:** a screen reader, a physical phone, Firefox, Safari, browser zoom, Docker after this refinement (no Docker file changed), and the maintainer's validation of the changes. Figures make the page longer. In pt-BR, the first text box starts about 3,800 pixels from the top at 1280 pixels wide and about 8,000 at 360 pixels.

### Implementation notes (2026-11-30)

There are no deviations from the approved requirements or text. These are small decisions within the approved scope:

- **Shared HTTP code:** extracted first, as a separate step. The backend has `Http/LabRequestReader.cs` and `Http/LabProblems.cs`; the frontend has `src/lib/labApi.ts`. All 150 backend and 217 frontend tests passed both before and after the extraction. Only one import line in `ChunkingUseCaseTests` changed. The LAB-001 and LAB-XXX Under the hood text still says that the endpoints read the body and return errors. They still do, through the shared code, so that text did not change. The maintainer can review this choice.
- **Long terms:** a term's button is at most 10rem wide (16rem on wider screens) and 10rem high (about six lines). Longer terms scroll inside the button, and the details also show the whole term. Without this height limit, the details of a 480-character term appeared off the screen. These limits are on the button because browsers ignore `max-width` on table cells. A scrolling element inside the button would add another Tab stop in Edge. *(2026-12-01: this was written when the limit was 500 characters. With 60, a term takes at most about four lines, so the height limit no longer applies in practice; it was kept.)*
- **Term details:** they line up with the start of the term, stay inside the window and scroll when there is not enough space. Both tables share one open-details state, so only one term's details can be open at a time. *(2026-12-01: since the seventh refinement, there is only one table. The state stays in the page because it also handles touch and clicks outside the table.)*
- **Names:** a term button is named only by its term, because it is also the header that screen readers use for each value in the row. "Details of …" is the title of the details, which are the button's description.
- **Table borders:** cells, not rows, have borders, because browsers ignore row borders with separate borders. Separate borders keep the sticky header's border in place.
- **Test data:** `testFixtures.json` contains requests and responses recorded from the real local API. Only tests import it.
- **Invisible characters:** source code writes them as visible escapes or builds them from their numbers, so editors cannot hide or remove them.

### Verification (2026-11-30)

Environment: Windows 11, .NET SDK 10.0.402 (the planning probe reported runtime 10.0.13), Node.js 24.22.1 and Edge 158. Docker 29.9.3 and Docker Compose 5.7.1 were used for the Docker checks.

| Check | Result |
|---|---|
| `dotnet test src/backend/AiEngineeringLab.slnx` | Exit 0: 262 passed, including 112 new tests, with no build warnings |
| `npm run lint`, `npm run typecheck`, `npm run build` | Exit 0. The build keeps the existing warning about a JavaScript file larger than 500 kB (590.36 kB). |
| `npm test -- --maxWorkers=2` (369 tests, including 145 for this lab) | First run: exit 1, 368 passed and 1 LAB-001 test exceeded its time limit (see below). The next two runs: exit 0, 369 passed in each. |
| `docker compose config --quiet`, then build and start in a separate Compose project | Exit 0; 13 of 13 checks passed. The project was removed afterwards. |
| Headless Edge, production build with the local API | 32 of 32 checks passed |

- **Timeout in LAB-001 tests:** the first full frontend run failed one LAB-001 test because it took longer than 15 seconds. That test passed three times when its file ran alone (0.6–1.6 s). The original v0.2.1 code also exceeded the same limit in a different test in that file, in one of three runs. This points to an existing timing problem on this machine, not to the shared code. The limit was not changed.
- **Deliberate faults:** nine faults were added one at a time, and the final tests detected all of them. In the backend, these faults removed the `U+FFFE` check, removed the second NFC normalization, checked every document after `TOO_MANY_DOCUMENTS`, and used cultural sorting. In the frontend, they ignored aborts, linked errors to positions instead of texts, skipped focus after a result, did not close details after an outside click, and compared only the number of documents. The outside-click fault was not detected at first, so a test was added. Every changed file was restored.
- **Docker:** the API ran on Ubuntu 24.04. For `U+FFFE`, it returned 400 `INVALID_UNICODE` with the document index for all three strategies. Its results matched the 12 responses recorded on Windows, with a tolerance of `1e-10`. nginx returned an HTML 413 page, not the API error format, for a body larger than 1 MiB. LAB-001, LAB-XXX and their shared error format also worked.
- **Edge:** the checks covered all About steps with the English sample; hover, keyboard, click and simulated touch; position and text size of the details; sticky header; focus; the 1,500-term case with both tables open; and a 360-pixel-wide pt-BR page with a 480-character term. They found no console errors or warnings. The first version had two problems that jsdom cannot detect: long terms did not wrap, and their details did not fit on a narrow screen. Both were fixed. An early check of the long-term details passed although they were off the screen; after it was corrected, it led to the height limit above.
- **Largest result:** with 1,500 terms and six documents in both open tables, moving to another term had a median time of 91 ms (maximum 123 ms, 11 moves). Other measurements took from 0.5 to 4.2 s to show the result. These are measurements from one computer with a production build, not performance guarantees. An earlier measurement of about 9 ms for moving was discarded because the details had not opened.

**Not verified:** a physical touch device, a screen reader, Firefox or Safari, and the maintainer's manual evaluation in both languages. Scrolling inside a long term's button was checked only in Edge. If another browser does not scroll it, the details still show the whole term.

## Prerequisites

- LAB-001 — Introduction to Chunking is the previous lab, and its conclusion leads to this one. It is not required: a text does not have to be split before it is represented as a vector. This lab does not mention LAB-001 in its introduction, because the maintainer removed that link.
- No knowledge of tokens, embeddings, vector similarity, neural networks or retrieval is required. Here, a document is one input text, which can be a chunk of a longer file. LAB-XXX Tokenization is hidden and is not a prerequisite. This lab extracts words instead of using that lab's `o200k_base` tokenizer or its IDs.

The roadmap places this lab at the end of **Text Processing Foundations**, followed by LAB-003 Text Embeddings, LAB-004 Vector Search and LAB-005 Semantic Search. LAB-006 Token Embeddings belongs to the later Language Model Foundations group. These are teaching groups, not application modules. *(2026-12-08: the groups were replaced by thematic modules, and this lab now belongs to Module 01 — Information Retrieval; see the [roadmap](../roadmap.md#modules). The sentences above record the grouping of 2026-11-30. Also on 2026-12-08, LAB-005 changed from Semantic Search to Hybrid Search, which is expected to bring back the lexical representations of this lab; see the [roadmap](../roadmap.md#scope-revision-of-lab-005-on-2026-12-08).)*

## Subtitle (beginner UI copy)

- en-US: How can texts be represented as lists of numbers based on the words they contain?
- pt-BR: Como podemos representar textos por meio de listas de números com base nas palavras que eles contêm?

## About this lab (beginner UI copy)

The part labels below are documentation only. Render the three parts through `LabLayout.about`, with no visible heading or additional explanatory section. Each blank-line-separated block is one paragraph: the introduction has four paragraphs and a three-item list, the use in the flow has one paragraph, and the conclusion has four. Text between backticks is rendered as `<code>` at body size (through `Trans`), without the backticks.

Each list item starts with the strategy name in bold, from the same translation key as the Configuration control, followed by a colon and the description (`**Name**: text`). These names are the only bold text. For TF-IDF, its formulas and their explanation come next: each `[Formula]` line is a centered formula on its own line, and the `[Text]` line is a paragraph. The text writes fractions with `/`, and the page shows them as real fractions. The remaining lines below each item are, in this order: the example figure (see [Example figures](#example-figures)), with the `[Figure]` text as its caption, then the advantages and the disadvantages. `[Formula]`, `[Text]` and `[Figure]` are not rendered; `Advantages:` and `Disadvantages:` are, in normal weight.

### en-US

**Part 1 — Introduction (internal label, not rendered)**

Suppose you have hundreds of texts and want a program to group the most similar ones or find those with the information you need. Many algorithms used for these tasks do not work directly with text: they need numbers, and the same quantity of numbers for each text, whether it is short or long. So we first turn each text into a list of numbers, called a vector. This process is called text vectorization.

In this lab, we will create these vectors with three strategies based on classical techniques. They count words or sequences of words; one of them also turns the counts into weights, numbers that also depend on how many texts contain each word. None of them requires running an AI model. Other strategies exist, and some can be combined. The goal is to understand how a text becomes numbers and what information each strategy keeps or loses. By the end, you should be able to explain where each number in a vector comes from and recognize the advantages and disadvantages of each strategy.

Each text is called a document, even when it is only a chunk of a longer file, and a collection of documents is called a corpus. A term is a word or a sequence of consecutive words, depending on the strategy. On every run, we create a vocabulary with the distinct terms found in the corpus. Each position in the vector corresponds to one term in the vocabulary, and the number in that position is either that term's count in the document or a weight calculated from it. In this lab, the number 0 means that the term does not appear in the document. In the same run, all vectors have the same positions.

The figures below use the same three short documents, A, B and C, which are different from the experiment's initial texts. Each figure shows the documents already split into terms and the resulting vectors. In the table, each row is a term, and each column with a border, read from top to bottom, is one document's vector:

- **Bag of Words**: counts how many times each word appears in each document. Imagine putting the words in a bag: you know which words are there and how many times each one appears, but not their order.
  - [Figure] A and B have the same words, in the same quantities. So their vectors are equal, even though the words are in a different order. In C, “cat” appears twice and has a value of 2.
  - Advantages: it is simple, and each number is easy to check.
  - Disadvantages: it loses word order and counts every occurrence in the same way, even for words found in every document.
- **N-grams**: in this lab, counts sequences of consecutive words, called n-grams, instead of single words. N is the number of words in each sequence, set in Size (2 or 3), and each new sequence starts one word after the previous one. Punctuation only separates words, so a sequence can cross the end of a sentence: in “the cat. The dog”, one of the sequences of size 2 is “cat the” (letter case is ignored). The figure uses size 2.
  - [Figure] A and B have the same words, but form different sequences. So their vectors are different. In this example, each vector has 6 positions instead of the 4 in Bag of Words.
  - Advantages: it keeps part of the word order.
  - Disadvantages: it can increase the vocabulary and, with it, the length of the vectors; it does not directly record relationships between words that do not appear together in the same sequence; and a document with fewer words than Size gets only zeros.
- **TF-IDF**: starts with word counts, but also considers how many documents contain each word. The name is short for Term Frequency–Inverse Document Frequency. In this lab, we use single words, but TF-IDF can also be applied to n-grams. First, for each word, we calculate a number called IDF (inverse document frequency), which is larger when fewer documents contain the word. This is the formula used in this lab:
  - [Formula] IDF = ln((1 + total) / (1 + DF)) + 1
  - [Text] In this formula, total is the number of documents in the corpus, DF (document frequency) is the number of documents that contain the word, and ln is the natural logarithm. The 1 added to the top and bottom of the fraction works like one imaginary extra document that contains each word in the vocabulary once. For a word found in every document, the fraction is 1, and ln(1) is 0. The 1 added at the end makes this word's IDF 1 instead of 0, so its weight is not 0. Then, we multiply the word's count in the document (TF) by its IDF. The result is the word's weight in that document:
  - [Formula] weight = TF × IDF
  - [Figure] The IDF of “sees” is higher because the word is in only one document, while “cat” is in all three. Even so, “cat” has the highest weight in C because it appears twice. IDF is not part of the vector, and A and B still have equal vectors. IDF and the weights that are not 0 are shown with three decimal places, rounded when needed.
  - Advantages: it gives more weight per occurrence to words found in fewer documents, which can help highlight what makes one text different from the others.
  - Disadvantages: because this lab uses single words, it also loses word order; a document's weights can change when other documents in the corpus change, even if its own text stays the same; and a higher weight does not necessarily mean that the word is more important to the meaning.

**Part 2 — Use in the flow (internal label, not rendered)**

Imagine an application that needs to organize passages from a manual. First, it extracts the text from PDF or Word files and, if needed, splits it into chunks. It can then turn each chunk into a vector: this is the step you will see in this lab. The vectors can then be used for other tasks, such as grouping similar passages. Here, we work directly with short, editable texts, without extracting text from files, grouping texts or searching them. Storing vectors and finding information will be covered in later labs.

**Part 3 — Conclusion (internal label, not rendered)**

In the result table, as in the figures, each row is a term, and each “Doc.” column is one document's vector. The initial corpus is already loaded; to restore it, choose its language next to Load sample. Run Bag of Words and compare the columns for Documents 1 and 2: the vectors are equal because the texts have the same words in the same quantities. Then select N-grams with size 2 and run again without changing the texts: now the vectors are different because some word sequences are different. Next, run TF-IDF. In the Doc. 3 column, find the values that are not 0 and open the details of their terms to see how each count becomes a weight. IDF and the weights are calculated with more decimal places than the three shown, so multiplying a count by the IDF shown can give a number slightly different from the weight shown. Write down the weights of Document 3, because the next run will replace this result. Finally, add a document containing only `sleeps` (English sample) or `dorme` (Portuguese sample), run again and compare the new weights with the ones you wrote down: the text of Document 3 did not change, but its weights did.

No strategy is universally best, and these examples do not measure search quality. These are simplified implementations: they ignore letter case, form words only from letters (including accents) and digits, split at punctuation (“e-mail” becomes “e” and “mail”), and do not remove common words or combine forms of the same word. There are also other TF-IDF formulas: in the one used here, a word found in every document keeps its count as its weight; in others, it can get zero. Here, TF is the raw count of the word in the document, not divided by the length of the document, and the vectors are not normalized: their numbers are not rescaled afterwards, as some libraries do, so values from other tools may differ.

By the end of this lab, you will have a numerical representation of each text, but two important questions remain. The first is meaning: these vectors record counts or weights of terms, but not what the terms mean. For example, “cat” and “feline” can have related meanings, but they are different words, and none of the three strategies directly relates one to the other. The second is how to use the vectors: in this lab, we look at their values, but we do not calculate how similar two vectors are, store them or use them to find texts. Future labs will show how to do this with vectors that represent texts, but not necessarily with the ones from this lab.

In the next lab, we will look at the question of meaning. We will see how AI models can represent a text with another type of vector, called a text embedding, which aims to reflect the text's meaning. This type of vector is generated by a model, not calculated with the three strategies in this lab. It is another way to represent texts: it neither adds meaning to the vectors created here nor depends on them.

### pt-BR

**Part 1 — Introduction (internal label, not rendered)**

Suponha que você tenha centenas de textos e queira que um programa agrupe os mais parecidos ou encontre os que contêm a informação de que você precisa. Muitos algoritmos usados nessas tarefas não trabalham diretamente com texto: eles precisam de números, e da mesma quantidade de números para cada texto, seja ele curto ou longo. Por isso, primeiro transformamos cada texto em uma lista de números, chamada vetor. Esse processo é chamado de vetorização de texto (em inglês, text vectorization).

Neste lab, criaremos esses vetores com três estratégias baseadas em técnicas clássicas. Elas contam palavras ou sequências de palavras; uma delas também transforma as contagens em pesos, números que também dependem de quantos textos contêm cada palavra. Nenhuma exige a execução de um modelo de IA. Existem outras estratégias, e algumas podem ser combinadas. O objetivo é entender como um texto se transforma em números e quais informações cada estratégia preserva ou perde. Ao final, você deverá conseguir explicar de onde vem cada número de um vetor e reconhecer as vantagens e desvantagens de cada estratégia.

Cada texto é chamado de documento, mesmo quando é apenas um fragmento de um arquivo maior, e uma coleção de documentos é chamada de corpus. Um termo é uma palavra ou uma sequência de palavras consecutivas, conforme a estratégia. A cada execução, criamos um vocabulário com os termos distintos encontrados no corpus. Cada posição do vetor corresponde a um termo do vocabulário, e o número nessa posição é a contagem desse termo no documento ou um peso calculado a partir dela. Neste lab, o número 0 significa que o termo não aparece no documento. Em uma mesma execução, todos os vetores têm as mesmas posições.

As figuras abaixo usam os mesmos três documentos curtos, A, B e C, diferentes dos textos iniciais do experimento. Cada figura mostra os documentos já divididos em termos e os vetores resultantes. Na tabela, cada linha é um termo, e cada coluna com borda, lida de cima para baixo, é o vetor de um documento:

- **Bag of Words**: conta quantas vezes cada palavra aparece em cada documento. O nome significa “saco de palavras”. Imagine colocar as palavras em um saco: você sabe quais estão lá e quantas vezes cada uma aparece, mas não a ordem delas.
  - [Figure] A e B têm as mesmas palavras, nas mesmas quantidades. Por isso, seus vetores são iguais, mesmo com as palavras em outra ordem. Em C, “gato” aparece duas vezes e tem valor 2.
  - Vantagens: é simples, e cada número é fácil de conferir.
  - Desvantagens: perde a ordem das palavras e conta todas as ocorrências da mesma forma, até as de palavras presentes em todos os documentos.
- **N-grams**: neste lab, conta sequências de palavras consecutivas, chamadas n-grams, em vez de palavras isoladas. N é a quantidade de palavras de cada sequência, definida em Tamanho (2 ou 3), e cada nova sequência começa uma palavra depois da anterior. A pontuação só separa palavras, então uma sequência pode atravessar o fim de uma frase: em “o gato. O cão”, uma das sequências de tamanho 2 é “gato o” (maiúsculas e minúsculas são ignoradas). A figura usa tamanho 2.
  - [Figure] A e B têm as mesmas palavras, mas formam sequências diferentes. Por isso, seus vetores são diferentes. Neste exemplo, cada vetor tem 6 posições, em vez das 4 do Bag of Words.
  - Vantagens: preserva parte da ordem das palavras.
  - Desvantagens: pode aumentar o vocabulário e, com isso, o comprimento dos vetores; não registra diretamente relações entre palavras que não aparecem juntas na mesma sequência; e um documento com menos palavras do que o Tamanho recebe apenas zeros.
- **TF-IDF**: parte da contagem de palavras, mas também considera em quantos documentos cada uma aparece. O nome vem do inglês Term Frequency–Inverse Document Frequency (frequência do termo–frequência inversa nos documentos). Neste lab, usamos palavras individuais, mas o TF-IDF também pode ser aplicado a n-grams. Primeiro, calculamos para cada palavra um número chamado IDF (frequência inversa nos documentos), que é maior quando menos documentos contêm a palavra. Esta é a fórmula usada neste lab:
  - [Formula] IDF = ln((1 + total) / (1 + DF)) + 1
  - [Text] Nessa fórmula, total é a quantidade de documentos do corpus, DF (frequência nos documentos) é a quantidade de documentos que contêm a palavra e ln é o logaritmo natural. O 1 somado em cima e embaixo da fração funciona como um documento extra imaginário que contém cada palavra do vocabulário uma vez. Para uma palavra presente em todos os documentos, a fração é 1, e ln(1) é 0. O 1 somado no final faz com que o IDF dessa palavra seja 1, e não 0; por isso, seu peso não é 0. Depois, multiplicamos a contagem da palavra no documento (TF) pelo IDF dela. O resultado é o peso da palavra naquele documento:
  - [Formula] peso = TF × IDF
  - [Figure] O IDF de “vê” é maior porque a palavra está em apenas um documento, enquanto “gato” está nos três. Mesmo assim, “gato” tem o maior peso em C, porque aparece duas vezes. O IDF não faz parte do vetor, e A e B continuam com vetores iguais. O IDF e os pesos diferentes de 0 aparecem com três casas decimais, arredondados quando necessário.
  - Vantagens: dá mais peso por ocorrência às palavras presentes em menos documentos, o que pode ajudar a destacar o que diferencia um texto dos outros.
  - Desvantagens: como este lab usa palavras individuais, também perde a ordem das palavras; os pesos de um documento podem mudar quando outros documentos do corpus mudam, mesmo que o texto dele continue igual; e um peso maior não significa necessariamente que a palavra seja mais importante para o significado.

**Part 2 — Use in the flow (internal label, not rendered)**

Imagine uma aplicação que precisa organizar trechos de um manual. Primeiro, ela extrai os textos de arquivos PDF ou Word e, se necessário, os divide em fragmentos. Depois, pode transformar cada fragmento em um vetor: esta é a etapa que você verá neste lab. Os vetores podem então ser usados em outras tarefas, como agrupar trechos parecidos. Aqui, trabalhamos diretamente com textos curtos e editáveis, sem extrair texto de arquivos, agrupar textos ou fazer buscas. O armazenamento de vetores e a busca por informações serão vistos em labs futuros.

**Part 3 — Conclusion (internal label, not rendered)**

Na tabela do resultado, assim como nas figuras, cada linha é um termo, e cada coluna “Doc.” é o vetor de um documento. O corpus inicial já está carregado; para restaurá-lo, escolha o idioma dele ao lado de Carregar exemplo. Execute Bag of Words e compare as colunas dos Documentos 1 e 2: os vetores são iguais, porque os textos têm as mesmas palavras, nas mesmas quantidades. Depois, selecione N-grams com tamanho 2 e execute novamente sem alterar os textos: agora os vetores são diferentes, porque algumas sequências de palavras são diferentes. Em seguida, execute TF-IDF. Na coluna Doc. 3, encontre os valores diferentes de 0 e abra os detalhes dos termos correspondentes para ver como cada contagem se torna um peso. O IDF e os pesos são calculados com mais casas decimais do que as três exibidas; por isso, multiplicar uma contagem pelo IDF exibido pode dar um número um pouco diferente do peso exibido. Anote os pesos do Documento 3, porque a próxima execução substituirá esse resultado. Por fim, adicione um documento apenas com `dorme` (exemplo em português) ou `sleeps` (exemplo em inglês), execute novamente e compare os novos pesos com os que você anotou: o texto do Documento 3 não mudou, mas seus pesos mudaram.

Nenhuma estratégia é a melhor para todos os casos, e esses exemplos não medem a qualidade de uma busca. Estas são implementações simplificadas: ignoram maiúsculas e minúsculas, formam palavras apenas com letras (incluindo acentos) e dígitos, separam pela pontuação (“e-mail” vira “e” e “mail”) e não removem palavras comuns nem unem formas da mesma palavra. Também existem outras fórmulas de TF-IDF: na usada aqui, uma palavra presente em todos os documentos mantém sua contagem como peso; em outras, pode receber zero. Aqui, o TF é a contagem bruta da palavra no documento, sem dividir pelo tamanho do documento, e os vetores não são normalizados: seus números não são reescalados depois, como algumas bibliotecas fazem; por isso, valores de outras ferramentas podem ser diferentes.

Ao final deste lab, você terá uma representação numérica de cada texto, mas duas questões importantes continuam em aberto. A primeira é o significado: estes vetores registram contagens ou pesos de termos, mas não o que os termos significam. Por exemplo, “gato” e “felino” podem ter significados próximos, mas são palavras diferentes, e nenhuma das três estratégias relaciona diretamente uma à outra. A segunda é como usar os vetores: neste lab, observamos seus valores, mas não calculamos o quanto dois vetores são parecidos, não os armazenamos e não os usamos para encontrar textos. Labs futuros mostrarão como fazer isso com vetores que representam textos, mas não necessariamente com os deste lab.

No próximo lab, abordaremos a questão do significado. Veremos como modelos de IA podem representar um texto por meio de outro tipo de vetor, chamado embedding de texto, que busca refletir o significado do texto. Esse tipo de vetor é gerado por um modelo, e não calculado com as três estratégias deste lab. É outra forma de representar textos: não acrescenta significado aos vetores criados aqui nem depende deles.

## Scope

- Three explicit strategies: `bagOfWords` (word unigram counts), `ngrams` (exact-length consecutive word sequence counts) and `tfidf` (word unigram counts weighted by TF-IDF). These are teaching choices, not mutually exclusive or exhaustive techniques. N-grams and weighting can be combined in other implementations.
- Editable small corpus; two language-specific samples with the same structure; one strategy run at a time; one vocabulary/value table with the result of the last successful run. The page has no summary, metrics or comparison between runs.
- Local, deterministic C# implementation in a new feature slice. No trained model, external service, new package or database. Do not introduce ML.NET or reuse the LAB-XXX tokenizer.
- Before the LAB-002 slice, a separate behavior-preserving step extracts only the repeated HTTP code (see [Shared HTTP code](#shared-http-code)).
- Out of scope: character n-grams, skip-grams, mixed n-gram sizes, binary counts, stemming, lemmatization, stop-word removal, feature hashing, configurable preprocessing, normalization of vector magnitudes, sparse/dense terminology and storage, vector similarity/distance (including cosine), ranking, search, embeddings, benchmarks, file extraction/upload, request/response JSON display or download, persistent run history, vocabulary limits or pagination, and new navigation infrastructure. No LAB-003 implementation.

In learner-facing text, use only **document**, **term** and **strategy** for these concepts. A term is a word (Bag of Words and TF-IDF) or a sequence of consecutive words (N-grams). Do not show "feature" or "preset".

## Inputs and parameters

| Field | Type | Rule |
|---|---|---|
| `documents` | array of strings | 1–6 documents, ordered. Each is non-null and not empty or whitespace-only. Duplicates are allowed. The submitted text is preserved. |
| Each document | string | At most 60 UTF-16 code units; well-formed UTF-16 without `U+FFFE`. The limits are teaching safeguards, not algorithm limits. |
| `strategy` | string | Required: exactly `bagOfWords`, `ngrams` or `tfidf`. |
| `ngramSize` | nullable integer | Required for `ngrams`: 2 or 3. Ignored for the other strategies, and returned as `null`. |

The default strategy is Bag of Words. Size starts at 2, is shown only for N-grams, and keeps its value when hidden. It is a choice between 2 and 3, not a free number field, so the page needs no decimal-number error. Size 1 is not offered because Bag of Words already counts single words. The page sends `ngramSize: null` for the other strategies. The maximum request body is 1 MiB, as in the existing endpoints. The page checks some input before sending, but the API is authoritative. Submitted text is never truncated.

### Extraction policy (simplified educational algorithm)

1. For each document, normalize a working copy to Unicode NFC, apply invariant lowercase, then normalize it to NFC again. Never change the stored input. The second normalization is necessary: in the planning probe, `J` + U+030C matched `ǰ` (U+01F0) only after it. Accents are retained.
2. A word starts with a Unicode letter or decimal digit (categories L or Nd) and continues with letters, decimal digits or combining marks (L, Nd or M). Every other character is a separator, including a combining mark with no letter or digit before it. Iterate over Unicode scalar values (`Rune`), not individual surrogate halves. There is no stemming and no filtering of common words. Examples: `GATO, gato!` gives `gato`, `gato`; `café` and `cafe` remain distinct; `e-mail` gives `e`, `mail`; `don't` gives `don`, `t`; `3.14` gives `3`, `14`. This is not a universal linguistic tokenizer.
3. In Bag of Words and TF-IDF, each word occurrence is one term occurrence. For N-grams, slide a window of exactly `ngramSize` words, one word at a time, within each document, and join its words with one ASCII space. Do not pad, mix lengths or cross document boundaries. Punctuation is only a separator, so windows can cross it. For `a b a b`, the size-2 terms are `a b`, `b a`, `a b`. A document with fewer words than the size contributes no terms.
4. Build one vocabulary from the distinct terms of the whole corpus, sorted with `StringComparer.Ordinal` and indexed from zero. Every document in the run uses this vocabulary. Rebuild it on every run. Neither the culture nor the UI language changes the algorithm, and the page does not sort the terms again. Input with only punctuation is valid. A document without terms gets a vector of zeros, or an empty vector if the vocabulary is empty. An empty vocabulary is a successful result that the page explains, not an error.
5. Count the occurrences of each term in each document. Counts are non-negative integers. For TF-IDF, use this fixed formula (natural logarithm, raw term counts, no normalization of vector magnitudes):

```text
TF(t,d) = count of t in document d
DF(t)   = number of documents containing t at least once
N       = number of submitted documents (including duplicates and documents without terms)
IDF(t)  = ln((1 + N) / (1 + DF(t))) + 1
weight(t,d) = TF(t,d) * IDF(t)
```

A missing term has weight zero. A term present in every document has IDF 1, not 0. Because DF is never greater than N, IDF is always at least 1, so every nonzero weight is at least its count. Repetitions within one document increase TF, not DF. A corpus with one document is valid, and its TF-IDF weights equal its counts. Keep full double precision in the backend; rounding is only for display. Do not present this as the only TF-IDF formula or as the default of a particular library.

### Canonical static samples

Following ADR-005, use `datasets/vectorization/english.json` and `datasets/vectorization/portuguese.json`. Each is a UTF-8 (no BOM) JSON array of strings with LF line endings, one final LF and exactly the content below. Import them with Vite (`@datasets/vectorization/...json?raw`). Parse the result as `unknown` and check that it is a `string[]`; do not use `any`. Do not add a sample endpoint, copy the sample text into translations, or change the Docker build contexts. Sample names are translated; sample data is not. This rule is about the experiment samples; the [example figures](#example-figures) use the page language.

`datasets/vectorization/portuguese.json` (85 bytes, SHA-256 `c0758f837bdefcb9c2993a09c0cb12919ffe55fe9d1aa84136299ea23e089855`):

```json
[
  "o gato persegue o cachorro",
  "o cachorro persegue o gato",
  "o gato dorme"
]
```

`datasets/vectorization/english.json` (79 bytes, SHA-256 `3793f17fe065f9808d034c64d6d4d8716cbea8044980744850930fcbfe164cd4`):

```json
[
  "the cat chases the dog",
  "the dog chases the cat",
  "the cat sleeps"
]
```

The sizes and hashes were calculated from these contents during planning. The files match them, and a backend test checks this.

In Documents 1 and 2, only the word order shows who chases whom. `o`/`the` is a common word present in every document, which helps to explain TF-IDF. In Document 3, each word appears once, so its TF-IDF weights differ only because of IDF.

The initial corpus is Portuguese for pt-BR and English for en-US, as in LAB-XXX. Both sample buttons are available in both languages. Switching language never reloads or translates the corpus. Loading a sample replaces only the editable corpus; it keeps the strategy, size and last successful result, and does not call the API. Nothing runs automatically. Use `aria-pressed` on a sample button when the whole editable array matches that sample, and show that sample's file path, as in LAB-XXX.

## Outputs and visualizations

Use the existing `LabLayout` with `resultKind="measured"`, exactly one Experiment card and one Under the hood card. The results are real, so the card has no label: only simulations have one. Do not add strategy tabs or a separate experiment page. Inside the Experiment card, the inputs are in a 320-pixel (20rem) column on the left: strategy, Size (only for N-grams) and documents. Below them, Add, Clear and Run are on one line in both languages. The result is on the right and ends at the same point as these buttons. Before the first successful run, a dashed frame in the same place says that the result will appear there. The loading and error states are below both columns and use the full width, so they do not change this alignment. When they are not shown, only the normal margin of the card is below the buttons. When the card's content is narrower than 832 pixels (52rem, a CSS container query), everything is in one column: the inputs, the buttons, the loading and error states, and then the result. The order in the page's code is the same in both layouts. Spacing can be adjusted during manual evaluation. All text uses the body size, except headings; override the default smaller text of `TooltipContent` with `text-base`.

### Example figures

The About text shows one figure inside each strategy's list item. The figures explain the strategies; they are not results of the experiment.

- **Content:** every figure uses the same three documents in the page language, labelled A, B and C so they are not confused with the experiment's numbered documents: `cat chases dog`, `dog chases cat` and `cat sees cat` in en-US, and `gato persegue cachorro`, `cachorro persegue gato` and `gato vê gato` in pt-BR. The N-grams figure uses size 2. Each figure has a label, the **Documents** and **Vectors** titles, and a short caption. Documents appear once, already split into their terms, with no separate full text. There are no numbered steps. Only the TF-IDF figure has other titles, for its calculation examples.
- **Layout:** a bordered box inside the card has two equal halves, divided by a line exactly in the middle. The documents are in the center of the left half, and the table is in the center of the right half. The Documents and Vectors titles are on the same line, and the documents are also centered vertically in the space below their title. When the figure's content is narrower than 832 pixels (52rem), the halves are one below the other, divided by a horizontal line. This limit is the same for all the figures, and lets the widest table (pt-BR N-grams) fit in half of the box without narrower vectors. Inside the box, the titles, the terms of each document, and the Term column are centered. The letters A, B and C stay aligned with each other, and so do the table columns. The label and the caption stay outside the box, aligned to the left. In narrow figures, the box extends 6 pixels farther on each side inside the card, so every table fits. The table does not stretch. The term and IDF columns are only as wide as they need to be. When the figure's content is at least 512 pixels (32rem) wide, every vector in all three figures is 72 pixels wide. When it is narrower, vectors are 44 pixels wide for counts and 54 for weights, which have more digits. Rows are taller and spaces are larger only when the figure itself is wide (a CSS container query), because the side menu can make the figure narrow even on a wide screen.
- **Formulas (TF-IDF only):** the general formulas, `IDF = ln((1 + total) / (1 + DF)) + 1` and `weight = TF × IDF`, are in the text before the figure, outside the card. Each one is centered on its own line. The text explains total, DF, ln, TF and what each 1 does. The formulas use `total`, not `N`, because `N` is the sequence size in N-grams. They have no example values, so they do not need the fixed example label.
- **Calculation examples (TF-IDF only):** the box has another row with a title and two equal halves, one for each word that Document C contains (`cat` and `sees`; `gato` and `vê`). Each example lists TF, DF and total, with each value and its meaning on its own line. Then it shows the IDF and weight calculations. The meanings are in both examples, so each calculation is complete. Each example is centered in its half, but its lines stay aligned to the left. The figure does not show the general formulas. TF, DF, total, IDF and the weights come from `aboutExamples.json`. `=` is shown before an IDF of exactly 1, and `≈` before other IDF values, which are rounded. The weight calculations use the rounded values shown, so they use `=`.
- **MathML:** the formulas in the text and in the examples use MathML, with real fractions and no library. A frontend test applies the general formulas displayed in the text to every word and document, in both languages, and compares the results with the unrounded IDF and weights.
- **Fixed examples:** a visible label on each figure says that it is a fixed example, not an experiment result. Its values do not change with the experiment's texts. Switching language changes the figures, but never the experiment's documents, settings or results.
- **Values:** `aboutExamples.json`, in the frontend feature folder, is the only source of the displayed terms and values. Its requests and responses were recorded from the real local API. The API does not return each document's ordered terms, so the file stores them separately. A backend test runs `VectorizationUseCase` on every example and checks these terms and the whole response. The page only formats the values; it never calculates terms, counts, IDF or weights. Counts are integers, nonzero weights and IDF values have three decimals, and zero weights are `0`, in the page language. The TF-IDF caption says that IDF and the weights that are not 0 have three decimal places, rounded when needed.
- **Vectors:** use the same orientation as the result table, with one row per term and one column per document. For TF-IDF only, an IDF column comes between the terms and the vectors, without a border, because IDF is not part of any vector; the caption says this too. A visible border surrounds each vector, and another surrounds each term, because n-gram terms contain spaces. Equal vectors, zeros and term boundaries never depend only on color.
- **Accessibility:** use real text at the body size, `<figure>` and `<figcaption>`, lists for documents, terms and calculation examples, a description list (`dl`) for the values in each example, a real table with row and column headers, and MathML for the formulas. Each figure and table has a unique accessible name. The visible letters A, B and C are read as “Document A”, “Document B” and “Document C” (translated). Do not use `role="img"` or duplicate the content in an alternative text. The reading order matches the visual order. The figures have no focusable elements, so they add no Tab stops. Figures and formulas fit on a 360-pixel-wide screen without horizontal scrolling. MathML is available across browsers, but this does not guarantee how each screen reader reads it or which font each device uses.

### Input and configuration

- **Documents:** show the two sample buttons, numbered text boxes, Add, one Remove button per document, and Clear. There is no visible heading or help text. Only screen readers get the name of the group, “Documents”, and the full name of the Add button, “Add document”. Keep one to six text boxes. Adding creates an empty text box. Clear leaves one empty text box and keeps the strategy, size and last successful result. The text boxes are one below the other, in a list with a fixed height (254 pixels) that shows exactly three documents. With more documents, the list scrolls. When a text box receives the focus, its whole document is scrolled into view: its number, text box and errors. The browser alone only shows the text box. Each text box is as tall as one line of text and cannot be resized. Longer text scrolls sideways inside the box. Line breaks are kept, but only one line is visible at a time. The document's number, its length and limit (for example `26/60`) and its Remove button, shown as “×”, are on one line above the box. Screen readers say the length and limit as a sentence. At six documents, Add is disabled; with one document, its “×” is disabled. Link each text box to its length and error messages. Do not use `maxLength`, so pasted text is never cut silently; Run reports text above the limit.
- **Stable rows:** give each text box a stable local ID for React keys and focus. Do not send these IDs to the API or use them to compare runs.
- **Focus:** Add focuses the new text box. Remove focuses the text box that takes the removed position, or the previous one if there is none after it. Clear and the sample buttons keep focus. Add at six documents, Remove at one document, and Run during a request use `aria-disabled` and do nothing when activated, so they do not lose focus. Announce additions and removals politely, and include the document number in the accessible name of each “×” button.
- **Configuration:** show the three strategies with the same names as in the About list, under the Strategy label. Show Size (2 or 3) only for N-grams. It needs no help text, because its label says what the number means. Only Run starts a request.

### Requests, errors and focus after a result

- A run stores the exact request it sent. The displayed strategy, size and result always come from that run, not from the current form. Each successful run replaces the previous one. Do not save results in `localStorage` or share them between labs.
- Only one request can run at a time. Starting a request clears the previous errors. Clear and leaving the page abort the current request and keep the last successful result. Clear also removes errors. Edits, sample loading, and adding or removing documents do not abort it: the response is still valid for the documents that were sent, and is marked as out of date. Switching language neither aborts nor changes a request.
- After every `await`, check `signal.aborted` before changing the page. An abort while reading the response body can otherwise look like an unknown error.
- Before sending, check every document for its length, lone surrogates and `U+FFFE`. Show all the errors found together, with the API's codes, fields and parameters, and do not send the request. The page reports blank text only when another document has an error, because the request is not sent then; otherwise only the API reports it. The page does not check the length or characters of a document that is blank by .NET's definition (the white-space characters listed for `Char.IsWhiteSpace`, which `String.IsNullOrWhiteSpace` uses): the API checks first whether a document is blank, and a long blank document would otherwise get a different error from the page. JavaScript's `trim()` uses a different list (for example, it removes U+FEFF but not U+0085), so the page does not use it for this. Errors that only the API finds can therefore appear on the next run.
- Store each failure with its submitted request. Show a document error only while the text at that index (`documents[index]`) still equals the submitted text. Show errors about the number of documents, the strategy or the size only while that value is unchanged. Other errors remain until the next Run or Clear. An error must never point to a different text.
- A failed request, failed check or malformed response never changes the last successful result. Show the localized error and, if there is a result, a note that it comes from the last successful run. The initial, loading, unavailable API, invalid response and empty vocabulary states must be distinct. Use the existing `LabStates` where appropriate.
- Mark the result as out of date, and show the strategy that produced it (plus Size for N-grams), when the form would send different documents or a different strategy, or a different size when N-grams is selected. A hidden size does not count.
- If keyboard focus is on a row that a new result replaces, move focus to the first row of the same table. If that table has no rows, focus its region. Otherwise, do not move focus. Failed runs do not move focus.

### Result table

- Show the heading, a short note about how to open the term details, and one semantic HTML table. Do not show the strategy below the heading or a caption. While the result matches the form, the selected options show the strategy. When it does not, the note that the result is out of date shows the strategy, plus Size for N-grams. The About introduction explains that the numbers are counts or weights and what zero means. The start of the conclusion explains that each “Doc.” column is one document's vector. Its TF-IDF step explains that IDF and the weights are calculated with more decimal places than the three shown, so a count times the IDF shown can differ slightly from the weight shown. Each row is a vocabulary term, in the order returned by the API. Each column is a document. Column headers show “Doc. 1” to save space, and screen readers say “Document 1”. The note about the details is the table's description for screen readers.
- Show counts as integers. Show nonzero weights with exactly three decimals and zero weights as `0`, both in the selected locale. Rounding affects only the display: for example, 2 × 1.287682… appears as 2.575, although 2 × 1.288 is 2.576. In the term details, “=” comes before an IDF or weight that is a whole number, which is exact, and “≈” before any other value, which is rounded. The TF-IDF figure uses the same rule for IDF; its weight calculations always use “=”, because they multiply the rounded IDF shown. Emphasize nonzero values neutrally; do not suggest that a higher value is better or rely only on color.
- If the vocabulary is empty, show an explanation instead of an empty table, but keep the region. Use one message for words and another for N-grams. When only some documents have no terms, show a note for each of them. Show every term; do not truncate, limit or paginate the vocabulary.
- The table is inside a bordered frame. When the columns are side by side, the frame ends exactly where the Add, Clear and Run buttons end. A short table leaves empty space at the bottom of the frame, and a long one scrolls inside it. To keep this alignment, the notes about documents without terms are inside the frame, below the table, and the loading and error states are below both columns. When the columns are stacked, the frame has a maximum height instead. The frame scrolls vertically and horizontally, with a sticky header. Wrap long terms. On narrow screens, the page itself must not scroll horizontally.
- The maximum is 180 terms and 1,080 values per table: six documents of 59 characters, each with 30 different one-character words. The API needs no pagination or sparse format.
- Do not show the submitted documents: they are in the form, next to the result. If the learner changes them after a run, the note that the result is out of date appears, but the submitted documents are not shown again.

### Term details

- Each term name is a button that opens its details tooltip. The tooltip opens on hover, keyboard focus, click and tap. Control it in the page, because default Radix tooltips do not open on touch. Only one can be open at a time. Esc, moving the focus away, or tapping outside closes it; when the pointer leaves, a tooltip opened by hover also closes. Do not copy LAB-XXX's ID highlighting.
- **Counts:** show the term's position, starting at 1, the vocabulary size, and a note about the order of the terms, which decides the position.
- **TF-IDF (all required):** show the same position and note; DF out of N; IDF, its formula with the actual numbers, and an explanation of IDF and ln; and, for every document, the TF × IDF calculation and the displayed weight. All values come from that run's response. The page does not calculate IDF or weights.
- **Keyboard:** all the term buttons in one table share one Tab stop. Up and Down move between terms, and Home and End go to the first and last term. The scroll region is a separate, named Tab stop; when it has focus, the keys scroll it normally. Arrow keys on a term button do not also scroll the page.

### Metrics returned by the API

The page does not show summary metrics or compare runs. The API still returns these three metrics for every strategy. The page checks them with the rest of the response. The TF-IDF details use `documentCount`, and EXP-003 uses all three.

| API field | Formula |
|---|---|
| `documentCount` | Number of submitted documents |
| `vocabularySize` | Number of distinct terms in all documents; also the length of every vector |
| `termCount` | Sum of term occurrences in all documents, including repetitions. For TF-IDF, it uses the counts before weighting, not the sum of weights. |

`termCount` is not the LAB-XXX token count.

### Expected sample results

These values were first calculated with the planning probe. `VectorizationUseCaseTests` now checks them against the implementation.

Portuguese sample (terms in ordinal order; weights rounded to six decimals):

| Term | BoW D1 | BoW D2 | BoW D3 | DF | IDF | TF-IDF D1 | TF-IDF D2 | TF-IDF D3 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| cachorro | 1 | 1 | 0 | 2 | 1.287682 | 1.287682 | 1.287682 | 0 |
| dorme | 0 | 0 | 1 | 1 | 1.693147 | 0 | 0 | 1.693147 |
| gato | 1 | 1 | 1 | 3 | 1 | 1 | 1 | 1 |
| o | 2 | 2 | 1 | 3 | 1 | 2 | 2 | 1 |
| persegue | 1 | 1 | 0 | 2 | 1.287682 | 1.287682 | 1.287682 | 0 |

| Term (size 2) | D1 | D2 | D3 |
|---|---:|---:|---:|
| cachorro persegue | 0 | 1 | 0 |
| gato dorme | 0 | 0 | 1 |
| gato persegue | 1 | 0 | 0 |
| o cachorro | 1 | 1 | 0 |
| o gato | 1 | 1 | 1 |
| persegue o | 1 | 1 | 0 |

The English sample has the same structure, but its terms are in a different order:

| Term | BoW D1 | BoW D2 | BoW D3 | DF | IDF |
|---|---:|---:|---:|---:|---:|
| cat | 1 | 1 | 1 | 3 | 1 |
| chases | 1 | 1 | 0 | 2 | 1.287682 |
| dog | 1 | 1 | 0 | 2 | 1.287682 |
| sleeps | 0 | 0 | 1 | 1 | 1.693147 |
| the | 2 | 2 | 1 | 3 | 1 |

| Term (size 2) | D1 | D2 | D3 |
|---|---:|---:|---:|
| cat chases | 1 | 0 | 0 |
| cat sleeps | 0 | 0 | 1 |
| chases the | 1 | 1 | 0 |
| dog chases | 0 | 1 | 0 |
| the cat | 1 | 1 | 1 |
| the dog | 1 | 1 | 0 |

| Sample (either language) | Documents | Vocabulary size | Extracted terms |
|---|---:|---:|---:|
| Bag of Words or TF-IDF | 3 | 5 | 13 |
| N-grams, size 2 | 3 | 6 | 10 |
| N-grams, size 3 | 3 | 7 | 7 |
| Bag of Words or TF-IDF, with `dorme`/`sleeps` as Document 4 | 4 | 5 | 14 |

- Documents 1 and 2 have the same Bag of Words and TF-IDF vectors. With N-grams of size 2, they differ in two rows.
- In Document 3, each word has a count of 1. `o`/`the` and `gato`/`cat` have a weight of 1, and `dorme`/`sleeps` has a weight of about 1.693. In Documents 1 and 2, `o`/`the` has the largest weight (2), although its IDF is the lowest, because it appears twice. This is why the About text points to Document 3.
- With `dorme`/`sleeps` as Document 4, the weights of Document 3 change from 1 to about 1.223 (`o`/`the` and `gato`/`cat`) and from about 1.693 to about 1.511 (`dorme`/`sleeps`). This is the comparison at the end of the About steps.
- With `dorme`/`sleeps` as Document 4, the vocabulary and the counts for Documents 1–3 do not change. IDF becomes about 1.223144 for `o`/`the` and `gato`/`cat`, and about 1.510826 for the other three terms. Some weights increase, and the `dorme`/`sleeps` weight in Document 3 decreases.

### Required additional UI copy (en-US / pt-BR)

These strings belong in `src/frontend/src/i18n/locales/{en-US,pt-BR}/vectorization.json`. Keys with the `common:` prefix belong in `common.json`. The subtitle and About text are in their own sections above. Numbers passed to `{{value}}`-style placeholders are already formatted for the locale. For document errors, the page converts the zero-based `index` parameter to a one-based `number`. A frontend test must check every row against the JSON files, and every `vectorization` string except the subtitle and About text against this table.

| Key | en-US | pt-BR |
|---|---|---|
| `title` | LAB-002 — Text Vectorization | LAB-002 — Text Vectorization |
| `figure.label` | Fixed {{strategy}} example — not an experiment result | Exemplo fixo de {{strategy}} — não é um resultado do experimento |
| `figure.documents` | Documents | Documentos |
| `figure.vectors` | Vectors | Vetores |
| `figure.document` | Document {{letter}} | Documento {{letter}} |
| `figure.headers.term` | Term | Termo |
| `figure.headers.idf` | IDF | IDF |
| `figure.vectorsTable` | Example vectors: {{strategy}} | Vetores de exemplo: {{strategy}} |
| `figure.formula.title` | Calculation examples | Exemplos de cálculo |
| `figure.formula.example` | “{{term}}” in {{letter}} | “{{term}}” em {{letter}} |
| `figure.formula.weight` | weight | peso |
| `figure.formula.total` | total | total |
| `figure.formula.tfMeaning` | count in the document | contagem no documento |
| `figure.formula.dfMeaning` | documents that contain the word | documentos que contêm a palavra |
| `figure.formula.totalMeaning` | documents in the corpus | documentos do corpus |
| `figure.advantages` | Advantages: | Vantagens: |
| `figure.disadvantages` | Disadvantages: | Desvantagens: |
| `input.heading` | Documents | Documentos |
| `input.documentLabel` | Document {{number}} | Documento {{number}} |
| `input.length` | {{value}} of {{max}} characters | {{value}} de {{max}} caracteres |
| `input.add` | Add | Adicionar |
| `input.addLabel` | Add document | Adicionar documento |
| `input.added` | Document {{number}} added. Total: {{total}}. | Documento {{number}} adicionado. Total: {{total}}. |
| `input.removeLabel` | Remove document {{number}} | Remover documento {{number}} |
| `input.removed` | Document {{number}} removed. Total: {{total}}. | Documento {{number}} removido. Total: {{total}}. |
| `input.samples` | Load sample | Carregar exemplo |
| `input.sampleInfo` | Sample file: {{path}} | Arquivo do exemplo: {{path}} |
| `input.clear` | Clear | Limpar |
| `input.run` | Run | Executar |
| `input.running` | Running… | Executando… |
| `samples.portuguese` | Portuguese | Português |
| `samples.english` | English | Inglês |
| `config.strategy.legend` | Strategy | Estratégia |
| `config.strategy.options.bagOfWords.label` | Bag of Words | Bag of Words |
| `config.strategy.options.ngrams.label` | N-grams | N-grams |
| `config.strategy.options.tfidf.label` | TF-IDF | TF-IDF |
| `config.size.label` | Size (words per sequence) | Tamanho (palavras por sequência) |
| `results.empty` | The result will appear here. Choose a strategy and select Run to see the vectors. | O resultado aparecerá aqui. Escolha uma estratégia e selecione Executar para ver os vetores. |
| `results.errorsIntro` | The lab did not run: | O lab não foi executado: |
| `results.keptPrevious` | The result shown is from your last successful run. | O resultado exibido é da sua última execução bem-sucedida. |
| `results.stale` | This result is from the last successful run: {{run}}. Run again to use your changes. | Este resultado é da última execução bem-sucedida: {{run}}. Execute novamente para usar suas alterações. |
| `results.runLabel.ngrams` | {{strategy}} (size {{size}}) | {{strategy}} (tamanho {{size}}) |
| `results.title` | Result | Resultado |
| `results.region` | Result table | Tabela do resultado |
| `results.table.term` | Term | Termo |
| `results.table.document` | Doc. {{number}} | Doc. {{number}} |
| `results.table.order` | Terms are sorted by character code, so accented letters can come after z. | Os termos são ordenados pelo código dos caracteres; por isso, letras acentuadas podem aparecer depois do z. |
| `results.table.instructions` | Hover over a term, or click or tap it, to see its details. On the keyboard, use Tab, the up and down arrow keys, Home and End; Esc closes the details. | Passe o mouse sobre um termo, clique ou toque nele para ver os detalhes. No teclado, use Tab, as setas para cima e para baixo, Home e End; Esc fecha os detalhes. |
| `results.emptyVocabulary.words` | No words were found in these documents, so the vocabulary and all vectors are empty. This lab forms words only from letters and digits. | Nenhuma palavra foi encontrada nestes documentos; por isso, o vocabulário e todos os vetores estão vazios. Este lab forma palavras apenas com letras e dígitos. |
| `results.emptyVocabulary.ngrams` | No document has at least {{size}} words, so there are no sequences to count, and the vocabulary and all vectors are empty. | Nenhum documento tem pelo menos {{size}} palavras; por isso, não há sequências para contar, e o vocabulário e todos os vetores estão vazios. |
| `results.noTerms` | Document {{number}} has no terms with this strategy, so all the values in its vector are 0. | O documento {{number}} não tem termos com esta estratégia; por isso, todos os valores do seu vetor são 0. |
| `results.detail.label` | Details of “{{term}}” | Detalhes de “{{term}}” |
| `results.detail.position` | Position in the vector: {{position}} of {{total}} | Posição no vetor: {{position}} de {{total}} |
| `results.detail.df` | Document frequency (DF), the number of documents that contain this term: {{df}} of {{total}} | Frequência nos documentos (DF), a quantidade de documentos que contêm este termo: {{df}} de {{total}} |
| `results.detail.idf` | Inverse document frequency (IDF), larger when fewer documents contain the term: ln((1 + {{total}}) ÷ (1 + {{df}})) + 1 {{sign}} {{idf}}. ln is the natural logarithm. | Frequência inversa nos documentos (IDF), maior quando menos documentos contêm o termo: ln((1 + {{total}}) ÷ (1 + {{df}})) + 1 {{sign}} {{idf}}. ln é o logaritmo natural. |
| `results.detail.weight` | Document {{number}}: weight = count (TF) {{tf}} × IDF {{sign}} {{weight}} | Documento {{number}}: peso = contagem (TF) {{tf}} × IDF {{sign}} {{weight}} |
| `results.detail.zeroWeight` | Document {{number}}: weight = count (TF) 0 × IDF = 0 | Documento {{number}}: peso = contagem (TF) 0 × IDF = 0 |
| `underTheHood.intro` | Every vocabulary, vector, count and weight in the experiment result comes from the backend, and the values in the figures of the introduction were recorded from it. The page only counts the characters you type, checks the length and invalid characters before sending, checks the response, finds the documents whose vector has only zeros, formats numbers and checks whether you changed anything since the last successful run. TextVectorizer.ExtractWords finds the words, BuildTerms creates the terms, BuildVocabulary builds the vocabulary, CountTerms counts the terms, and CalculateIdf and CalculateWeights apply TF-IDF. These are the files: | Todos os vocabulários, vetores, contagens e pesos do resultado do experimento vêm do backend, e os valores das figuras da introdução foram gravados a partir dele. A página só conta os caracteres que você digita, confere o tamanho e os caracteres inválidos antes de enviar, confere a resposta, identifica os documentos cujo vetor só tem zeros, formata os números e verifica se você alterou algo desde a última execução bem-sucedida. TextVectorizer.ExtractWords encontra as palavras, BuildTerms cria os termos, BuildVocabulary monta o vocabulário, CountTerms conta os termos, e CalculateIdf e CalculateWeights aplicam o TF-IDF. Estes são os arquivos: |
| `underTheHood.files.vectorizer` | Extracts words, creates terms, builds the vocabulary, counts the terms and calculates the TF-IDF weights | Extrai as palavras, cria os termos, monta o vocabulário, conta os termos e calcula os pesos TF-IDF |
| `underTheHood.files.runner` | Validates the request, runs the steps of the selected strategy and builds the response | Valida a requisição, executa as etapas da estratégia escolhida e monta a resposta |
| `underTheHood.files.validator` | Validation rules, limits and error codes | Regras de validação, limites e códigos de erro |
| `underTheHood.files.endpoint` | HTTP endpoint POST /api/labs/vectorization/run, which receives the request and returns the result or errors | Endpoint HTTP POST /api/labs/vectorization/run, que recebe a requisição e devolve o resultado ou os erros |
| `errors.invalidRequest` | Invalid request. | Requisição inválida. |
| `errors.documentsRequired` | Add at least one document. | Adicione pelo menos um documento. |
| `errors.tooManyDocuments` | This lab accepts at most {{max}} documents (received {{actual}}). | Este lab aceita no máximo {{max}} documentos (recebidos: {{actual}}). |
| `errors.documentRequired` | Document {{number}}: enter some text. Spaces or line breaks alone are not enough. | Documento {{number}}: insira algum texto. Apenas espaços ou quebras de linha não bastam. |
| `errors.documentTooLong` | Document {{number}}: this lab accepts at most {{max}} characters (received {{actual}}). | Documento {{number}}: este lab aceita no máximo {{max}} caracteres (recebidos: {{actual}}). |
| `errors.invalidUnicode` | Document {{number}}: the text contains an invalid character or character sequence. | Documento {{number}}: o texto contém um caractere ou uma sequência de caracteres inválida. |
| `errors.strategyRequired` | Choose a strategy. | Escolha uma estratégia. |
| `errors.strategyUnsupported` | Unknown strategy "{{actual}}". Supported strategies: {{supported}}. | Estratégia desconhecida "{{actual}}". Estratégias suportadas: {{supported}}. |
| `errors.ngramSizeRequired` | Choose a size for N-grams. | Escolha um tamanho para N-grams. |
| `errors.ngramSizeOutOfRange` | Size must be between {{min}} and {{max}} (received {{actual}}). | O tamanho deve estar entre {{min}} e {{max}} (recebido: {{actual}}). |
| `errors.vectorizationFailed` | Vectorization could not be completed. | Não foi possível concluir a vetorização. |
| `errors.networkError` | Could not reach the local API. Try again. | Não foi possível acessar a API local. Tente novamente. |
| `errors.unknownError` | Unexpected response from the API (HTTP status {{status}}). Check that the API is running. | Resposta inesperada da API (status HTTP {{status}}). Verifique se a API está em execução. |
| `common:nav.vectorization` | Text Vectorization | Text Vectorization |
| `common:home.labs.items.vectorization.title` | LAB-002 — Text Vectorization | LAB-002 — Text Vectorization |
| `common:home.labs.items.vectorization.description` | Three ways to represent texts as lists of numbers based on their words, and what changes with each one. | Três formas de representar textos como listas de números com base em suas palavras, e o que muda em cada uma. |

## API and architecture

Use `POST /api/labs/vectorization/run` and the frontend route `/labs/vectorization`. Follow local-first and vertical slices (ADR-001/002), educational transparency (ADR-003), bilingual UI (ADR-004) and static samples (ADR-005). The backend handles extraction, counting, vocabulary, weighting and metrics. The frontend handles rendering, the last successful run, response checks, out-of-date notes and formatting. Do not add dependencies, strategy interfaces, factories, a generic lab runner, or shared comparison or table frameworks. One feature must not import from another.

### Shared HTTP code

LAB-XXX postponed the decision about repeated request code until this lab, its third use. **Decision (maintainer, 2026-11-30):** extract only the repeated HTTP code, in a separate step before the LAB-002 slice.

- **Backend** (`src/backend/AiEngineeringLab.Api/Http/`): reading a JSON body with the 1 MiB limit and the existing 400/413 handling, plus the error and problem-details records and the response that uses them.
- **Frontend** (`src/frontend/src/lib/`): sending a JSON POST, reading problem-details errors, and the existing `NETWORK_ERROR` and `UNKNOWN_ERROR` handling. Each feature keeps its own error codes, messages and response checks.
- Each endpoint keeps its route, problem titles, limits and algorithm. LAB-XXX keeps its separate 500 response and safe log; do not add a new 500 response to LAB-001.
- This step must not change the behavior, API contracts or educational content of LAB-001 and LAB-XXX. Their existing tests must pass without changes to their expected results before work on the slice starts. Only test imports may change if a helper moves. Record the commands and results.
- Update the comment in `TokenizationEndpoints.cs` that says the code is duplicated because this is only its second use. If the extraction makes any LAB-001 or LAB-XXX Under the hood text inaccurate, ask the maintainer before changing it in the two languages and its specification.
- Do not extract well-formed Unicode checks, metric labels, keyboard navigation, run comparison or number formatting. Copy the required patterns into the new feature.

### Request and response

Request example (illustrative):

```json
{"documents":["o gato dorme","o cachorro dorme"],"strategy":"tfidf","ngramSize":null}
```

Successful response (200), as a TypeScript contract, not sample measurements:

```ts
interface VectorizationResponse {
  strategy: 'bagOfWords' | 'ngrams' | 'tfidf';
  ngramSize: 2 | 3 | null;                     // null unless strategy is ngrams
  vocabulary: string[];                        // Ordinal order; the index is the vector position, from 0
  vectors: number[][];                         // One per submitted document, in order; counts or TF-IDF weights
  termCounts: number[][] | null;               // Same shape as vectors; only for tfidf
  documentFrequencies: number[] | null;        // Aligned with vocabulary; only for tfidf
  inverseDocumentFrequencies: number[] | null; // Aligned with vocabulary; only for tfidf
  metrics: {
    documentCount: number;
    vocabularySize: number;
    termCount: number;
  };
}
```

Every property is always present. Values that do not apply are explicitly `null`, as in the existing APIs. JSON names use camelCase, and numbers are not rounded. If the vocabulary is empty, each document has an empty vector, and `vocabularySize` and `termCount` are zero. For TF-IDF, each document also has an empty `termCounts` array, and the DF and IDF arrays are empty. The response does not repeat the documents because the page keeps the submitted request.

The page checks the following. If any check fails, it shows `UNKNOWN_ERROR` and keeps the last successful result. These checks only verify the response; the page does not extract terms or calculate weights.

- `strategy` and `ngramSize` match the request; every required property has the expected type; and TF-IDF properties are arrays only for `tfidf`, and `null` otherwise.
- Vocabulary terms are unique strings. There is one vector per submitted document, each as long as the vocabulary. The TF-IDF arrays have the expected lengths.
- All numbers are finite and non-negative. Counts and metrics are integers. Each DF is an integer from 1 to the number of documents, and each IDF is at least 1.
- For TF-IDF, a weight is 0 exactly when its count is 0, and each DF equals the number of documents in which that term's count is not 0.
- `documentCount` matches the request, `vocabularySize` matches the vocabulary, and `termCount` matches the sum of the counts (`termCounts` for TF-IDF, `vectors` otherwise).

### Validation and errors

Error responses use the existing `application/problem+json` shape: `type`, `title`, `status` and `errors[]`, with `code`, `field` and `parameters` (`null` when not used). Validation stops only where stated below. Otherwise, it returns all independent errors in this order:

1. A body larger than 1 MiB returns 413, with one `INVALID_REQUEST` error.
2. Unreadable JSON, a wrong type or a `null` root returns 400, with one `INVALID_REQUEST` error.
3. `documents` that is missing, `null` or empty returns `DOCUMENTS_REQUIRED`. More than six documents return `TOO_MANY_DOCUMENTS`. In both cases, skip the document checks, but continue with strategy and size. This prevents a request with many invalid items from producing a very large error response: a 1,000,015-byte body can contain 200,000 `null` items.
4. Otherwise, return at most one error per document, checked in this order: required, length, Unicode.
5. Check the strategy.
6. Check `ngramSize` only when the strategy is `ngrams`.

There can be at most seven errors: six document errors and one strategy or size error. Validate before building the vocabulary or vectors.

| HTTP | Code | Field and parameters |
|---|---|---|
| 400 | `INVALID_REQUEST` | Malformed JSON, wrong type, missing body or `null` root; no field |
| 400 | `DOCUMENTS_REQUIRED` | `documents` |
| 400 | `TOO_MANY_DOCUMENTS` | `documents`; `max`, `actual` |
| 400 | `DOCUMENT_REQUIRED` | `documents[1]`; `index`; `null`, empty or whitespace-only |
| 400 | `DOCUMENT_TOO_LONG` | `documents[1]`; `index`, `max`, `actual` (UTF-16 code units) |
| 400 | `INVALID_UNICODE` | `documents[1]`; `index`; lone surrogate or `U+FFFE` |
| 400 | `STRATEGY_REQUIRED` | `strategy`; missing, `null`, empty or whitespace-only |
| 400 | `STRATEGY_UNSUPPORTED` | `strategy`; `actual`, `supported` |
| 400 | `NGRAM_SIZE_REQUIRED` | `ngramSize`; missing or `null` with `ngrams` |
| 400 | `NGRAM_SIZE_OUT_OF_RANGE` | `ngramSize`; `min: 2`, `max: 3`, `actual` |
| 413 | `INVALID_REQUEST` | Body above 1 MiB, when the API returns the response; no field |
| 500 | `VECTORIZATION_FAILED` | Unexpected failure; no field |

`documents[1]` is an example for the second document. The number in `field` and the `index` parameter both start at zero. The page uses `parameters.index`, shows it as Document 2, and uses it to find the matching text box. `NETWORK_ERROR` and `UNKNOWN_ERROR` are produced only by the frontend. It shows only localized messages, not server titles.

**JSON numbers.** Keep the existing JSON settings. They accept `"2"` as 2; do not change them globally for this lab. These are the results with `ngrams`:

| `ngramSize` | Result |
|---|---|
| `2`, `3` or `"2"` | Accepted |
| `"two"`, `2.0`, `2.5`, `2e0`, `true` or an integer too large for `int` | `INVALID_REQUEST`, no field |
| Missing or `null` | `NGRAM_SIZE_REQUIRED` |
| `1` or `4` | `NGRAM_SIZE_OUT_OF_RANGE` |

Other strategies ignore valid integers, including those outside the range, and return `ngramSize: null`. A value that cannot be read still returns `INVALID_REQUEST`, because JSON is read before the strategy is checked.

**Unicode.** System.Text.Json rejects a lone surrogate before validation, so the API returns `INVALID_REQUEST` without a document index. The page checks first so it can identify the document. The validator also rejects lone surrogates, for direct calls. `U+FFFE` is valid UTF-16, and JSON accepts it. In the planning probe on Windows with .NET 10.0.13, however, `String.Normalize` threw `ArgumentException`. The validator rejects it explicitly, so the result does not depend on the operating system. Both Windows and the Linux container returned `INVALID_UNICODE` during implementation; `String.Normalize` itself was not tested on Linux.

**413 responses.** The API's 413 response uses `INVALID_REQUEST`. A proxy such as nginx can reject a large body before it reaches the API. In Docker, nginx returned a 413 HTML page for a body above 1 MiB. A response without the API error format appears as `UNKNOWN_ERROR` with its HTTP status. The page's length check normally prevents this, but it does not check blank documents, so a blank text larger than 1 MiB is sent and can get this response.

**Unexpected failures.** Keep `VECTORIZATION_FAILED` for consistency with LAB-XXX. No valid input is known to cause it, so there is no automated test for it. Log only the number of documents and their total length, never their text. Use the existing server problem type.

### Integration points

- Create `VectorizationContracts.cs`, `VectorizationEndpoints.cs`, `VectorizationValidator.cs` and `VectorizationUseCase.cs` in `src/backend/AiEngineeringLab.Api/Features/Vectorization/`, and matching xUnit tests in `src/backend/AiEngineeringLab.Tests/Features/Vectorization/`. Register the endpoint in `Program.cs`. `VectorizationUseCase` has named methods for extraction, terms, vocabulary, counts and TF-IDF (see [Under the Hood](#under-the-hood)). Pass request cancellation to I/O.
- `src/frontend/src/features/vectorization/` contains the page, typed API client, response checks, sample imports, formatting and result components. Reuse `LabLayout`, `LabStates`, `Button` and Radix tooltips. Use the LAB-XXX page for the request, cancellation, client-check and touch patterns, and the LAB-001 page for row navigation. Their feature-specific components are examples, not imports.
- Add the ID to `LabEntry`, and add an entry with a path and an icon in `src/frontend/src/app/labs.ts`. Add the page in `src/frontend/src/app/App.tsx`, which creates the route. Add `vectorization.json` in both languages, and register it in both `src/frontend/src/i18n/index.ts` and `i18next.d.ts`. Add the `common` navigation and home strings. Use camelCase translation keys, without underscores. Do not use `{{count}}`, which i18next reserves for plurals.
- After implementation, update the architecture documentation, README, changelog and lab status as required. The existing local commands and Docker services do not change.

## Acceptance criteria

1. The shared HTTP code is extracted first as specified. In that step, the existing LAB-001 and LAB-XXX tests pass without changes to their expected results, and their behavior, API contracts and educational content do not change. Later changes to those labs, approved by the maintainer, are recorded in their specifications.
2. Both samples load from their dataset files with the exact specified bytes. The first language selects the initial sample; changing language does not reload it. Loading, adding, removing, clearing and editing never start a run. There are always one to six documents, and Size appears only for N-grams. The page and the API use the same limit of 60 characters per document.
3. The local backend follows the extraction and weighting rules and returns deterministic results. Every vector has one position per vocabulary term, including zeros. N-grams use the exact size and never cross document boundaries.
4. With each sample, in either interface language, every step in the About conclusion can be followed and has the result described in [Expected sample results](#expected-sample-results). The TF-IDF details explain all weights in Document 3. In the final step, its text is the same, but the weights of its three words are different from the ones the learner wrote down.
5. The table connects every value with its term and submitted document, and the About text explains vectors, counts, weights and zeros, and how to read the result table, including its rounding. The term details explain the order, and show “=” before whole numbers and “≈” before rounded values. The strategy of the result appears only in the note that the result is out of date. The page shows no heading or help text for the documents, no caption, and no measurement label. Weights, zeros, empty vocabularies and documents without terms follow the display rules. No vocabulary term is hidden. The page shows no submitted documents, summary, metrics, comparison between runs, previous result, similarity results or JSON.
6. Term details contain all required information and open on hover, keyboard focus, click and tap. The table has one Tab stop for its terms and another for its scroll region, with the specified keyboard behavior.
7. The API always returns the specified properties, including explicit `null` values. The page rejects every invalid response described above and keeps the last successful result.
8. Validation uses the specified order, codes, fields and parameters, returns at most seven errors, and handles JSON numbers as specified. `U+FFFE` returns `INVALID_UNICODE` with its document index on Windows and Linux, not a 500 response. The page detects length, lone-surrogate and `U+FFFE` errors in all documents before sending, except in documents that are blank by .NET's definition. It reports those blank documents only together with these errors, and otherwise leaves them to the API.
9. Request cancellation, edits during a request, errors, and stored and out-of-date results behave as specified. An aborted response does not change the page. An error never points to another document's text.
10. Adding, removing, disabled controls and new results follow the focus and announcement rules.
11. Each successful run replaces the result. Failed runs, invalid responses, Clear, edits and language changes keep it. If the form changes after a run, the page says that the result is out of date.
12. The title, subtitle, About text (including the figure captions, advantages and disadvantages) and reviewed UI copy exactly match this specification in both languages. The About list, its figures and the controls use the same strategy names. Switching language preserves the documents, settings, errors, result and any active request, and does not start a request.
13. The page follows ADR-003, with exactly two cards and the required text size. The Experiment card follows the layout described in [Outputs and visualizations](#outputs-and-visualizations), with one-line text boxes in a document list that shows three documents and scrolls. When the columns are side by side, the result frame, or the placeholder, ends exactly where the Add, Clear and Run buttons end, in every state. These buttons are on one line. When there is not enough space, the result goes below the inputs. Both interface languages are usable with a keyboard, on a narrow screen and by touch. The 180-term case remains usable. Under the hood lists only real backend files and symbols.
14. The title is “Text Vectorization” in both languages, as the maintainer decided. The introduction explains the motivation and goal without relying on an earlier lab. Every strategy has its own description, figure, advantages and disadvantages. The conclusion says what is missing and what the next lab covers, without presenting text embeddings as a step that uses this lab's vectors.
15. Every figure follows [Example figures](#example-figures), in both languages, from 360 to 1280 pixels wide: each document appears once, already split into terms, the vectors have the fixed widths in **Layout**, the box has two equal halves with centered content as described there, and IDF appears only for TF-IDF, outside the vector borders. The text explains the TF-IDF formulas outside the card, and the displayed formulas give the recorded IDF and weights. Only the TF-IDF card shows calculation examples, with each value's meaning on its own line. A backend test confirms that every displayed term and value matches the implementation. Changing language changes the figures, but not the experiment.
16. There are no new packages, external services or cloud calls. The full backend and frontend checks, native run and Docker build pass, and their actual results are recorded. Before release, the maintainer evaluates both languages and accepts the lab, and the independent review checks the sources. EXP-003 runs only after that review; expected values are never presented as measurements.

## Tests

Each refinement records its own checks in [Status](#status); the latest are in [Refinement 2026-12-01 (second review findings)](#refinement-2026-12-01-second-review-findings), and the first ones are in [Verification](#verification-2026-11-30). The planning probe is not an automated test.

### Backend

- **Shared HTTP step:** run the full LAB-001 and LAB-XXX suites before and after the extraction, without changing their expected results.
- **Extraction:** letter case, accents, single letters, digits, combining marks (including one with no letter or digit before it), supplementary letters, punctuation, LF/CRLF, `e-mail`, `don't`, and `3.14`. Check that `J` + U+030C matches `ǰ`, common words remain, word forms stay separate, input is preserved, and results do not depend on the process culture.
- **Counts and n-grams:** exact Bag of Words, size-2 and size-3 results for both samples, including order and zeros. Also test repeated n-grams, short documents, document boundaries, duplicate documents, document order, a mix of documents with and without terms, and an empty vocabulary for every strategy. Test the 180-term case.
- **TF-IDF:** compare independently calculated weights with an absolute tolerance of `1e-10`. Check that repetition changes TF but not DF, a term in every document has IDF 1, absent terms have weight 0, and one document's weights equal its counts. Add `dorme` or `sleeps` to the matching sample and check that the vocabulary and the counts for Documents 1–3 stay the same, some weights increase, and the added word's weight in Document 3 decreases. Check array alignment, finite values and all metrics.
- **Example figures:** run `VectorizationUseCase` on every example in `aboutExamples.json`. Check the documents, ordered terms, vocabulary, vectors, counts, DF, IDF and metrics in both languages, with an absolute tolerance of `1e-10` for weights and IDF.
- **Validation:** `documents` that is missing, `null`, empty or the wrong type; `null`, non-string, blank, 60-character and 61-character items; six and seven documents; every validation step and error field; combined errors up to seven; and no document errors with seven or more items, including the 200,000-`null` case. Test missing and unknown strategies and every JSON number case, including unused sizes.
- **Unicode:** a lone surrogate returns `INVALID_REQUEST` over HTTP and `INVALID_UNICODE` from the validator. `U+FFFE` returns `INVALID_UNICODE` with its index in both cases. Run the HTTP test on Windows and Linux.
- **HTTP:** route, successful response, exact `null` properties, malformed JSON, `null` root, missing body and the problem-details shape. Test the 413 limit with a declared length and with a streamed body above 1 MiB on real Kestrel; the in-memory test server does not enforce the streamed limit.

### Frontend

- **About steps:** follow every step of the conclusion, with both samples and in both languages, and compare the results with [Expected sample results](#expected-sample-results).
- **Copy:** check the title, subtitle, full About text (including paragraphs, list, bold and code), and every UI copy row in both languages. Check the UI copy in both directions, the strategy labels, translation parity and Under the hood file paths.
- **Example figures:** in both languages, check every displayed term, count, weight and IDF, including locale formatting, and that the full document text is not shown. Check the captions, advantages, disadvantages, label, titles, accessible names, headers, order and semantic structure, and that the figures have no focusable elements. IDF appears only for TF-IDF and has no vector border. Check the fixed vector widths, that the table does not stretch, that the halves are equal, that the documents and terms are centered while their letters stay aligned, and that the documents are also centered vertically. Check the formulas in the text; the calculation examples, with each value and its meaning on its own line; the `=`/`≈` signs and the MathML structure. Check that they appear only for TF-IDF, and that the card does not show the general formulas. Compare the TF, DF and total of each example with the recorded values. Apply the general formulas displayed in the text to every word and document, and compare them with the unrounded IDF and weights. Only the strategy names are bold. Changing language changes the figures but keeps the experiment's documents, and sends no request.
- **Samples and route:** compare the raw imports with the files on disk and check the parsed arrays. Check the initial sample, selected-sample state and file path. Open `/labs/vectorization` through `App`, and check its home card and menu entry.
- **Requests and responses:** check each strategy's exact request and that other interactions send no request. Check that a long blank document is sent to the API without a page error, with .NET's definition of blank (U+0085 is blank; U+FEFF is not), and that blank documents are reported together with the other document errors when the page does not send the request. Test each malformed-response rule, including a TF-IDF weight that does not match its count and a DF that does not match the counts, network and unknown errors, a proxy 413 without the API format, and Clear or leaving the page during a request. Include an abort while reading the response. Edit, add, remove and load a sample during a request, and check that the result is marked as out of date. Also check that errors clear when a run starts.
- **Document errors:** client checks in multiple documents, API errors, one-based document numbers, and associated text boxes. Check the errors after editing, restoring, removing, using duplicate text and loading a sample. Check that count, strategy and size errors disappear only when their values change, and that the other errors remain until Run or Clear.
- **Documents and focus:** the length and limit of each document, visible and as a sentence; the same limits in the page and in the C# code; add and remove first, middle and last documents; the limits of one and six; stable row identity; focus; announcements; accessible names; and controls with `aria-disabled`. Check focus on replaced result rows, empty replacements and failed runs.
- **Results:** every table value, note, integer, weight and zero in both locales, and all required TF-IDF details. Check the short column headers and their full names for screen readers, the term order in the details, and the placeholder before the first result, including while loading and after an error. Check an empty vocabulary for words and N-grams, documents without terms, and that a new result replaces the last one. Check that the strategy of the result appears only in the out-of-date note, for the three strategies and in both languages, and that this note agrees with the error note after a failed run. Check “=” and “≈” in the term details in both languages. Check that the document heading and help text, the strategy below the heading, captions, measurement label, submitted documents, summary, metrics, comparison and previous result do not appear, and that the group, table and Add button keep their names for screen readers.
- **Term details:** hover, keyboard focus, click, tap, Esc, leaving the term, one open tooltip, one Tab stop for terms, Up/Down/Home/End, and the region name.
- **Languages:** fallback, saved choice, number formatting, error values and accessible names. Change language during a request, with errors and with a result, and check that all data remains unchanged with no new request.
- **Layout:** exactly two cards, required text size, no raw JSON and no similarity results. Inside the Experiment card, check the order in the page's code; which grid cell has the settings, documents, buttons, states and result; the fixed-height document list; the one-line text boxes; the “×” buttons and their names; and that the frame and the placeholder fill their cell. jsdom has no layout, so a browser checks the sizes and positions.

### Commands and manual checks

- Run `dotnet test src/backend/AiEngineeringLab.slnx`. In `src/frontend`, run `npm test`, `npm run lint`, `npm run typecheck` and `npm run build`. Follow the README for the native run, Docker Compose build and Docker smoke test. Include the `U+FFFE` request in Docker. Record the actual commands, exit status and failures, and any manual checks that were not done.
- In both languages, try every About step, including the sample in the other language. Check keyboard, touch, a narrow screen, screen-reader names and announcements, long terms, and table scrolling. Test 180 terms and six documents.

## Limitations

- This is a transparent teaching implementation, not a complete description of vectorization or a replacement for production libraries. Other extraction rules, n-gram settings, TF-IDF formulas or normalization can produce different vectors. For example, some libraries combine several n-gram lengths, use another IDF formula or normalize vector magnitudes.
- The vocabulary depends on the submitted corpus. The same position can represent different terms in different runs. Equal vectors do not prove equal meanings, and different vectors do not prove different meanings. N-grams keep only local order and can produce a larger or smaller vocabulary, depending on the input. TF-IDF is a statistical weight and does not necessarily show importance to meaning.
- The samples are short and were created to show known properties. They do not measure representativeness, relevance, search quality or performance. The lab does not read files, search, compare vectors mathematically or run a model.
- Word extraction is simplified and is not suitable for every language. It splits contractions, decimal numbers and text such as `C#`, which becomes `c`. Text without spaces between words can become one term: in the planning probe, `猫が犬を追いかける` did. Invariant lowercase also does not handle every language's casing rules. In the same probe, `İ` was not lowercased, and `ΟΔΟΣ` and `οδος` became different terms (`οδοσ` and `οδος`).
- Ordinal sorting does not follow each language's alphabetical order, so `água` comes after `zebra`. The page explains this.
- `U+FFFE` is rejected because `String.Normalize` failed with it in the Windows planning probe, although other text tools may accept it. Simulated touch was checked only in Edge; a physical touch device and a screen reader have not been checked.
- No known valid input causes `VECTORIZATION_FAILED`, so it has no automated test.

## Under the Hood

The running page lists only backend files and symbols, with the bilingual descriptions from the UI copy table. It does not list frontend code or show request/response JSON. These are the implemented names, and a frontend test checks that they exist. If a name changes, update this section, the UI copy and its tests together, and record the change in Status.

| File (under `src/backend/`) | Symbols |
|---|---|
| `AiEngineeringLab.Domain/Vectorization/TextVectorizer.cs` | `TextVectorizer.ExtractWords`, `BuildTerms`, `BuildVocabulary`, `CountTerms`, `CalculateIdf`, `CalculateWeights` |
| `AiEngineeringLab.Application/UseCases/Vectorization/VectorizationUseCase.cs` | `VectorizationUseCase.Run` |
| `AiEngineeringLab.Application/UseCases/Vectorization/VectorizationValidator.cs` | `VectorizationValidator.Validate` |
| `AiEngineeringLab.Api/Features/Vectorization/VectorizationEndpoints.cs` | `VectorizationEndpoints.RunAsync` |

## Sources

All pages were first consulted on 2026-11-30 or 2026-12-01. During the refinement on 2026-11-30, the ML.NET data preparation and Understand tokens pages were added, and the scikit-learn text section, the embeddings page and the vector search overview were checked again. On 2026-12-01, during the refinement that fixed the first review's findings, every page was opened again and checked against its row. Only the sentence of the TfidfTransformer page about terms that "will not be entirely ignored" could not be read exactly (see its row). Microsoft documentation is listed first; scikit-learn's official documentation adds details about the concepts and formula. These sources support the concepts listed below. They do not prescribe this lab's C# code or the roadmap order.

| Source | URL | Date checked | Supports and limits |
|---|---|---|---|
| Microsoft Learn — Data transformations (ML.NET) | https://learn.microsoft.com/en-us/dotnet/machine-learning/resources/transforms | 2026-12-01 | N-grams as consecutive word sequences, and vectors of their counts. |
| Microsoft Learn — Prepare data for building a model (ML.NET) | https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-guides/prepare-data-ml-net | 2026-12-01 | Text data "needs to be transformed into numerical features before using it to build a machine learning model". This is about machine learning; it does not cover every way to search text. |
| Microsoft Learn — TextCatalog.ProduceWordBags | https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.textcatalog.producewordbags?view=ml-dotnet | 2026-12-01 | "a vector of n-gram counts". `useAllLengths` chooses "all n-gram lengths up to `ngramLength` or only `ngramLength`". It supports an exact-length option; the signature's default is `true`, unlike this lab. |
| Microsoft Learn — TextFeaturizingEstimator | https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.transforms.text.textfeaturizingestimator?view=ml-dotnet | 2026-12-01 | "turns a collection of text documents into numerical feature vectors", with as many features as the vocabulary size. It mentions n-grams and lists "TF, IDF or TF-IDF", but does not define these weights. |
| Microsoft Learn — NgramExtractingEstimator.WeightingCriteria | https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.transforms.text.ngramextractingestimator.weightingcriteria?view=ml-dotnet | 2026-12-01 | Definitions of TF, IDF and TF-IDF. TF-IDF is "The product of the term frequency and the inverse document frequency." It does not define this lab's exact IDF formula. |
| Microsoft Learn — Extract N-Gram Features from Text | https://learn.microsoft.com/en-us/azure/machine-learning/component-reference/extract-n-gram-features-from-text?view=azureml-api-2 | 2026-12-01 | A vocabulary built from the data, and TF-IDF for n-grams. It differs from this lab in two ways: n-gram size is a *maximum* (3 includes sizes 1, 2 and 3), and IDF is `log of corpus_size / document_frequency`, without smoothing, which gives 0 to a term in every document. Its prose says “divided by its occurrence frequency in the whole corpus”, which could be read as total occurrences, but the formula uses document frequency. This is a conceptual source; the lab does not use Azure. |
| Microsoft Learn — Math.Log | https://learn.microsoft.com/en-us/dotnet/api/system.math.log?view=net-10.0 | 2026-12-01 | `Math.Log(Double)`, used by `CalculateIdf`, "Returns the natural (base `e`) logarithm of a specified number." |
| MDN — MathML `<mfrac>` | https://developer.mozilla.org/en-US/docs/Web/MathML/Reference/Element/mfrac | 2026-12-01 | `<mfrac>` "is used to display fractions" and has been available "across browsers since January 2023"; "Some parts of this feature may have varying levels of support." It says nothing about how screen readers read formulas. This supports the implementation, not the TF-IDF formula. |
| Microsoft Learn — String.Normalize | https://learn.microsoft.com/en-us/dotnet/api/system.string.normalize?view=net-10.0 | 2026-12-01 | NFC by default, and `ArgumentException` for invalid Unicode. The page does not name `U+FFFE`; that result comes from the planning probe. |
| Microsoft Learn — String.ToLowerInvariant | https://learn.microsoft.com/en-us/dotnet/api/system.string.tolowerinvariant?view=net-10.0 | 2026-12-01 | Lowercasing that does not depend on the current culture. |
| Microsoft Learn — Character encoding in .NET | https://learn.microsoft.com/en-us/dotnet/standard/base-types/character-encoding-introduction | 2026-12-01 | UTF-16 code units, surrogate pairs, and `Rune` as a Unicode scalar value. |
| Microsoft Learn — How embeddings extend your AI model's reach | https://learn.microsoft.com/en-us/dotnet/ai/conceptual/embeddings | 2026-12-01 | "You generate embeddings for your raw data by using an AI embedding model", which encodes data "into a vector (a long array of numbers)", and "Embeddings are the way LLMs capture semantic meaning." Used only to introduce LAB-003. It does not compare embeddings with word matching. |
| Microsoft Learn — Understand embeddings in Azure OpenAI | https://learn.microsoft.com/en-us/azure/ai-foundry/openai/concepts/understand-embeddings | 2026-12-01 | "Each embedding is a vector of floating-point numbers, such that the distance between two embeddings in the vector space is correlated with semantic similarity between two inputs in the original format", and "The embedding is an information dense representation of the semantic meaning of a piece of text." It does not say that one vector represents a whole text. Used only for the sentence about the next lab. The lab does not use Azure. |
| Microsoft Learn — Char.IsWhiteSpace | https://learn.microsoft.com/en-us/dotnet/api/system.char.iswhitespace?view=net-10.0 | 2026-12-01 | The white-space characters: the SpaceSeparator category (U+0020, U+00A0, U+1680, U+2000–U+200A, U+202F, U+205F, U+3000), U+2028, U+2029, U+0009–U+000D and U+0085. The String.IsNullOrWhiteSpace page (same date) says that it "interprets any character that returns a value of `true` when it is passed to the Char.IsWhiteSpace method as a white-space character". The page uses this list to leave blank documents to the API. |
| Microsoft Learn — Understand tokens | https://learn.microsoft.com/en-us/dotnet/ai/conceptual/understanding-tokens | 2026-12-01 | For a text with several tokens, the model "calculates an overall embeddings value based on the learned embeddings of the individual tokens". It does not say that this is a single vector, how the values are combined, or anything about classical vectorization. |
| Microsoft Learn — Vector search overview | https://learn.microsoft.com/en-us/azure/search/vector-search-overview | 2026-12-01 | Gives "dog" and "canine" as "conceptually similar but linguistically distinct." It supports only that different words can have related meanings. It does not say that classical vectors fail to relate them. The lab does not use Azure. |
| scikit-learn — Feature extraction, text section | https://scikit-learn.org/stable/modules/feature_extraction.html#text-feature-extraction | 2026-12-01 | Corpus, vocabulary, document vectors and Bag of Words; loss of word order; some local order with n-grams; grouping and document classification; and TF-IDF's origin in information retrieval. Most algorithms "expect numerical feature vectors with a fixed size rather than the raw text documents with variable length". Very frequent terms "would shadow the frequencies of rarer yet more interesting terms". Its "much bigger" vocabulary combines 1-grams and 2-grams, unlike this lab. It does not mention synonyms. |
| scikit-learn — TfidfTransformer | https://scikit-learn.org/stable/modules/generated/sklearn.feature_extraction.text.TfidfTransformer.html | 2026-12-01 | `idf(t) = log [ (1 + n) / (1 + df(t)) ] + 1` with `smooth_idf=True`, and `tf-idf(t, d) = tf(t, d) * idf(t)`. The 1 in the fraction is added "as if an extra document was seen containing every term in the collection exactly once, which prevents zero divisions". The effect of the final 1 is that terms that occur in all documents "will not be entirely ignored" (on 2026-12-01, this sentence appeared only in the reading tool's summary of the truncated page, so its exact wording was not confirmed; the formula, the product and the "extra document" sentence were). Checked on 2026-11-30 and not again: raw TF with `sublinear_tf=False`; the default is `norm='l2'`, while this lab's weights correspond to `norm=None`. Used only for the formula and the reasons for adding 1: there is no Python dependency, and word extraction is different. |

### Statements in the UI and where they come from

"Source" means that a page above supports the statement. "Deduction" follows from the formula or algorithm. "Expectation" was calculated in the planning probe or recorded from the real local API; backend tests now check it against the implementation. "Project statement" is a teaching choice or describes this lab. "Project inference" is the project's reading of the sources: they point to it, but do not state it directly.

| Statement | Kind | Basis |
|---|---|---|
| Many algorithms used to group texts or find information need numbers, with the same quantity for each text, instead of working directly with text | Source (machine learning), simplified + project inference (search) | scikit-learn: "most of them expect numerical feature vectors with a fixed size rather than the raw text documents with variable length", about machine learning algorithms; it also covers grouping. ML.NET: text "needs to be transformed into numerical features" to build a machine learning model. For finding information, scikit-learn says only that TF-IDF was first a term weighting scheme for information retrieval, not that search algorithms need the same quantity of numbers for each text. "Many" does not mean all: some searches work directly with words. |
| The three strategies are based on classical techniques; other strategies exist, and some can be combined | Source, simplified + project statement | ML.NET Data transformations lists other text transforms, such as hashed n-gram counts and n-grams of characters ("char-grams"). Extract N-Gram Features applies TF-IDF to n-grams. "Classical" is this lab's word for techniques that count terms without a trained model. |
| Weights are numbers that also depend on how many texts contain each word | Source + deduction | The IDF formula (TfidfTransformer) uses DF, the number of documents that contain the word. |
| The lab's goal and what the learner should be able to do | Project statement | This describes the learning goal, not a measured result. |
| Texts can be represented as vectors using a vocabulary, with one position per term | Source, simplified | ML.NET: vectors with as many features as the vocabulary size. scikit-learn: one row per document and one column per word or other text unit. |
| The definitions of document, corpus, term and text vectorization | Source, simplified + project statement | scikit-learn uses a corpus of documents and describes turning them into vectors. Using "document" for any input text, and "term" for a word or sequence, is this lab's choice. |
| The vocabulary is rebuilt on every run, and all vectors in a run have the same positions | Project statement + deduction | This describes the implementation and what follows from it. |
| Every term and value in the example figures, and the comparisons and calculations in their captions | Expectation | Recorded from the real local API, except for each document's ordered terms. A backend test checks them all. The captions describe these values. |
| Imagining words in a bag | Project statement | An analogy for losing word order. The pt-BR text translates the name; neither language makes a claim about its origin. |
| Bag of Words counts words and loses their order | Source | scikit-learn: it ignores the relative position of words. |
| Bag of Words is easy to inspect | Project statement | This describes the visible integer counts in this lab. |
| Bag of Words counts every occurrence in the same way, even for words found in every document | Deduction | Each occurrence adds 1 to the count, whatever the number of documents that contain the word. |
| N-grams count consecutive words and keep some local order | Source | ML.NET describes sequences of consecutive words. scikit-learn says that 2-grams preserve some local ordering information. |
| This lab uses exact sizes, and a document that is too short gets only zeros | Source + deduction | `ProduceWordBags` supports only the selected length. The zeros follow from this lab's algorithm. If the whole vocabulary is empty, its vectors are empty instead, as the page explains. |
| N-grams can increase the vocabulary and miss relationships outside their sequences | Expectation + deduction | Each sample's vocabulary goes from 5 distinct words to 6 distinct size-2 sequences. The missed relationships follow from the fixed window. The scikit-learn example mixes n-gram sizes, so it is not evidence for this lab's increase. |
| TF-IDF multiplies TF by IDF and can also use n-grams | Source | `WeightingCriteria` and Extract N-Gram Features. |
| TF-IDF is short for Term Frequency–Inverse Document Frequency | Source | `WeightingCriteria` names "Term Frequency" and "Inverse Document Frequency", and defines TF-IDF as their product. The pt-BR translation of the name is this lab's. |
| TF-IDF can help highlight what makes one text different from the others | Source, simplified | scikit-learn: very frequent terms "would shadow the frequencies of rarer yet more interesting terms"; re-weighting counts addresses this. "Can help" does not promise a better result. |
| IDF is larger when fewer documents contain a term, so each occurrence has more weight | Source + deduction | This follows from the TfidfTransformer formula for a fixed number of documents. Bag of Words counts each occurrence as 1. |
| With single words, as in this lab, TF-IDF ignores word order; it depends on the corpus and does not necessarily reflect meaning | Deduction + project statement | Here it uses single-word counts, the number of documents and document frequencies, not word order or meaning. With n-grams, it would keep part of the order. |
| Numerical representations can help group texts or find information | Source, simplified | scikit-learn describes grouping similar documents and TF-IDF's origin in information retrieval. This lab does neither. |
| Text can come from PDF or Word files and be split if needed; the lab uses short, editable texts | Project statement | The application example continues LAB-001. File extraction is outside this lab. |
| Classical vectorization in this lab does not require running an AI model | Project statement | The local C# code only extracts words, counts and calculates weights. This does not describe every possible implementation. |
| Later labs cover storing and using numerical representations of texts | Project statement | Planned in the roadmap for LAB-004 and LAB-005. This does not promise that they will use this lab's vectors. |
| The About steps show equal and different vectors for Documents 1 and 2, and how another document changes the weights of Document 3 | Expectation | See [Expected sample results](#expected-sample-results). |
| Case, words, punctuation, common words and word forms follow simplified rules | Project statement | This lab's extraction policy. The .NET pages support only the operations it uses. |
| Punctuation only separates words, so an n-gram can cross the end of a sentence (“cat the” in “the cat. The dog”) | Deduction + implementation | Rule 3 of the extraction policy: windows slide over the words of a document, and punctuation is only a separator. Added 2026-12-07. |
| TF is the raw count, not divided by the document's length; the vectors are not normalized, as some libraries do, so values from other tools may differ | Implementation + source | `CalculateWeights` multiplies the count by the IDF, and nothing rescales the vectors. TfidfTransformer uses `norm='l2'` by default (recorded under Sources, checked 2026-11-30). Added 2026-12-07. |
| Other TF-IDF formulas exist. A word in every document keeps its count here but can get zero with another formula | Source + deduction | In the TfidfTransformer formula used here, DF = N gives IDF 1. In the Azure ML formula, it gives log(1) = 0. |
| No strategy is always best, and the samples do not measure search quality | Project statement | This is a limit of the lab's small teaching samples; the lab does not search or compare the quality of the strategies. |
| Different words can have related meanings, and none of the three strategies directly relates one to the other | Source (first part) + deduction (second part) | The vector search page gives "dog" and "canine" as an example. "cat"/"feline" and "gato"/"felino" are this lab's own examples. The strategies use only exact words, sequences and their counts. No source above states this limitation for synonyms. |
| This lab does not calculate how similar two vectors are, store vectors or use them to find texts. Future labs cover this, but not necessarily with these vectors | Project statement | Vector similarity is outside this lab, and the roadmap has not decided which lab introduces it. Vector storage and search are covered by LAB-004 Vector Search, and the relevance of the passages found is planned for LAB-005 (updated 2026-12-08). |
| The next lab covers text embeddings: vectors generated by an AI model that aim to reflect meaning | Source, simplified + project statement | How embeddings extend your AI model's reach supports vectors, generation by a model and meaning. The roadmap plans them for LAB-003. |
| A text embedding represents a text with a vector | Source | Understand embeddings (Azure OpenAI): "Each embedding is a vector of floating-point numbers" and "an information dense representation of the semantic meaning of a piece of text". How embeddings extend your AI model's reach: an embedding model encodes data "into a vector (a long array of numbers)". No source here says that one vector represents a whole text, so the UI does not say "whole". |
| Text embeddings neither add meaning to this lab's vectors nor depend on them | Project inference | Project reading, as in the roadmap. The embeddings pages describe embeddings generated by a model and do not mention classical vectorization. |
| The IDF and weight formulas in the TF-IDF text, and the meanings of TF, DF and total | Source, simplified + project statement | TfidfTransformer (checked 2026-12-01): the smoothed IDF, with the number of documents and the document frequency, and TF multiplied by IDF. Raw TF with `sublinear_tf=False` was checked on 2026-11-30. `WeightingCriteria`: TF-IDF is the product of TF and IDF. Using `total` instead of `n` is this lab's choice. |
| The 1 in the fraction works like one imaginary extra document that contains each word once | Source, simplified | TfidfTransformer: "as if an extra document was seen containing every term in the collection exactly once". "Imaginary" makes clear that it is not one of the documents in `total`. The source also mentions zero divisions. The text does not, because they cannot happen here: every word in the vocabulary is in at least one document. |
| For a word in every document, the fraction is 1, ln(1) is 0, and the final 1 makes its IDF 1 instead of 0, so its weight is not 0 | Deduction + source | The values come from the formula: if DF = total, the fraction is 1. The word's count in every document is at least 1, so its weight is not 0. TfidfTransformer says only that such terms "will not be entirely ignored" (exact wording not confirmed on 2026-12-01; according to the reading tool's summary, the sentence follows the formula without smoothing, whose final 1 has the same effect; see Sources). |
| ln is the natural logarithm | Source + implementation | `Math.Log` returns the natural logarithm, and `CalculateIdf` uses it. The TfidfTransformer page writes `log` without naming its base. |
| The IDF and weight calculations in the TF-IDF figure | Expectation | They use recorded values that a backend test checks. A frontend test applies the displayed formulas to all the recorded words. |
| TF-IDF uses the number of documents, and the term details show DF, IDF, TF and the weight | Source + project statement | TfidfTransformer supports the formula. Showing its values in the details is this lab's choice. |
| Terms are in ordinal order, and in the term details “=” marks whole numbers, which are exact, and “≈” other values, which are rounded | Project statement | These are implementation choices. |
| In this lab, the number 0 means that the term does not appear in the document | Deduction | For counts, it follows from counting. For TF-IDF, IDF is always at least 1 here, so a weight is 0 only when its count is 0. Other formulas can give 0 to a word found in every document, so the sentence says “in this lab”. |
| In the result table, each “Doc.” column is one document's vector; IDF and the weights are calculated with more decimal places than the three shown, so a count times the IDF shown can differ slightly from the weight shown; in the figure, IDF and the weights that are not 0 have three decimal places | Project statement + deduction | This describes the implementation: the backend keeps full double precision, and the page shows three decimal places and “0” for zero. The difference follows from rounding IDF: 2 × 1.287682… = 2.575, but 2 × 1.288 = 2.576. |
| The Under the hood text: what the backend builds, what the page does itself, and that the figure values were recorded from the backend | Project statement | This describes the implementation. Tests check the listed files and symbols, and a backend test checks every figure value. |
| The empty-result messages | Deduction + project statement | They describe the actual vectors, vocabulary and inputs. |

**Established concepts:** corpus-based vocabularies, term counts, word n-grams, TF-IDF, and the loss of word order when only words are counted.

**Simplified educational implementation:** fixed Unicode word extraction, exact-length word n-grams, raw TF with smoothed IDF, and no normalization of vector magnitudes.

**Project decisions:** three strategies, samples and input limits, the table and term details, no summary or comparison between runs, shared HTTP code, no similarity calculation, and roadmap order. Tests check the sample results against the implementation. This lab does not claim to measure search quality or semantic understanding.

## Localization checklist

- [x] Maintainer review of the UI copy table before `/implement-lab` (2026-11-30).
- [x] en-US and pt-BR title, subtitle, three-part About text with its figures, and every row in the UI copy table, including visible text, states, errors, tooltips, announcements and accessible names.
- [x] Configuration label keys reused in the About list (Bag of Words, N-grams and TF-IDF in both languages).
- [x] Matching keys and placeholders, resource and type registration, common navigation and home entries, fallback and saved language choice.
- [x] Locale-aware numbers and weights. Raw documents, vocabulary, strategy IDs, API values, code and source paths remain unchanged.
- [x] Switching language keeps the documents, strategy, size, unsent edits, active request, errors and result. It does not load a sample or call the API.
- [x] Automated and manual checks completed in both languages. Automated checks pass, and the maintainer accepted the lab on 2026-12-02 after three independent reviews.
