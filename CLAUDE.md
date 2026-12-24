# AI Engineering Lab

## Purpose
The maintainer's personal AI Engineering learning journey, shared publicly as a local-first interactive lab for software engineers who are new to AI Engineering. Learn, Build, Break, Measure. The learner must be able to reproduce experiments, inspect implementations and reach independent conclusions.

## Stack and scope
.NET 10 ASP.NET Core Minimal APIs, feature-oriented Vertical Slice Architecture; React, TypeScript, Vite, Tailwind CSS, shadcn/ui; xUnit and Vitest; Docker Compose and GitHub Actions. Introduce Ollama, PostgreSQL, pgvector and OpenTelemetry only when required by approved labs. No paid APIs, cloud hosting, authentication, or AI frameworks in v0.1. Claude Code is not a runtime dependency.

## Working agreement
- Communicate with the maintainer in Portuguese; source identifiers and public repository documentation in plain English. The application UI and educational content must support en-US and pt-BR.
- Assume the maintainer and learners are beginners in AI concepts, not necessarily in software engineering. Explain new terminology before using it.
- Read docs/vision.md, docs/roadmap.md and relevant lab specification/ADRs. Keep scope to the approved task. Plan before editing; ask for explicit approval for new scope or significant architecture decisions.
- Keep algorithms in backend feature slices and UI in frontend features. Prefer readable code over unnecessary abstraction. No invented benchmark results or fake successful tests.
- Never commit, push, publish, delete user work, change global permissions or bypass approvals without explicit consent.
- The maintainer researches, designs, implements and validates every lab. External input is limited to what CONTRIBUTING.md accepts; do not implement or adapt external proposals for new labs or roadmap items without the maintainer's explicit decision.
- Use relative paths and avoid secrets in the repository. Bind local services to loopback by default.

## Backend feature layout
These rules apply to every backend feature slice (`src/backend/AiEngineeringLab.Api/Features/<Feature>/`) and are extended here as new standards are approved. The decisions and their sources are in docs/decisions/ADR-016.md (folders and dependencies), docs/decisions/ADR-015.md (infrastructure and single responsibility), docs/decisions/ADR-017.md (subfolders of `Infrastructure/`), docs/decisions/ADR-018.md (classes in `Application/`) and docs/decisions/ADR-019.md (concepts and constants in `Domain/`). Every feature follows them.
- Features never import each other, and there is no shared layer folder or project.
- A feature has up to four folders, and each one exists only when it has files. No file stays at the root of the feature. Namespaces follow folders (`AiEngineeringLab.Api.Features.<Feature>.Domain`).
  - `Endpoints/`: routes, the feature's service registration, translation of results into HTTP responses, the request and response contracts, and the concurrency gate (`OperationGate`).
  - `Application/`: classes that orchestrate a request or a background job, validators and mapping to contracts. A class that coordinates the steps of an operation, whoever calls it, has the suffix `Runner`: `<Feature>Runner` for the lab's main operations, and the operation's subject for the others (`SeedRunner`, `StatusRunner`, `IndexRunner`, `CollectionRunner`). A runner may use another one, without cycles. Its only subfolder is `Results/`: what these classes return, and the errors they build.
  - `Domain/`: the algorithms and rules the lab teaches, the types they use, and the lab's strategies, methods, limits and error codes. The rules below apply to every lab since 2026-12-23.
    - A rule about a concept is a member of that concept's type (`StoredCollection.Complete`), not of a separate `Rules` or `Policy` class. Algorithms that are pure functions stay `static`. Do not invent an entity for a lab that only calculates.
    - A constant is in the type of the concept it belongs to, which is not always the file that reads it (the reasons for an invalid corpus are in `Corpus`, not in `CorpusReader`). A limit or option of the learner's input, used by the validator, is in the validator, and the size limit of the request body is in the endpoints. Only constants without a single owner, such as the error codes, have their own class.
    - A small type used only as part of another one can stay in that type's file (`JudgedPassage` in `ExampleSearch.cs`).
    - A type that goes to the JSON gets new rules as methods, because a new property would appear in the response.
  - `Infrastructure/`: access to resources outside the process (a database, an external HTTP API, files read at runtime) and the feature's options class.
- Dependencies: `Domain/` uses no other folder and no HTTP, SQL, file access, options or `LabError`. `Infrastructure/` uses only `Domain/`. `Application/` uses `Domain/`, `Infrastructure/` and the contracts in `Endpoints/`. `Endpoints/` uses `Application/` and `Domain/`, and `Infrastructure/` only to register services and translate its errors. A type that `Domain/` or `Infrastructure/` needs is in `Domain/`, not in the contracts. EF Core entities stay in `Infrastructure/`. No test checks these rules (ADR-020), so check them when a file is added or moved.
- `Infrastructure/` holds only classes whose responsibility is that access: the `DbContext` and its entities, EF Core migrations, the data source, `<Feature>Database` for operations on the database as a whole (reachability, migrations, installed extensions), the translation of database errors, one typed HTTP client per external API, readers of runtime files and database repositories.
- `Infrastructure/` has one subfolder per external resource, created only when it has files. Only the options class stays at its root. The subfolders do not use each other; each may use the options class and `Domain/`.
  - `Database/`: the `DbContext`, the data source, `<Feature>Database`, the database errors and readers of PostgreSQL's own output, with `Entities/` (whole table rows), `ReadModels/` (the output of a query that is not a whole row: some of the columns, or computed values; suffix `ReadModel`; when a `Domain/` type already has exactly that data, the repository returns it instead), `Repositories/` (only repositories) and `Migrations/` (created with `--output-dir Features/<Feature>/Infrastructure/Database/Migrations`).
  - `Ollama/`: the typed HTTP client and Ollama's JSON types, with `Results/`. Another external API gets its own subfolder.
  - `Files/`: readers of runtime files, their exceptions and what keeps the loaded files, with `Results/`.
  - `Results/` holds what a client or reader returns to `Application/`: the data, or a stable code or reason that says why there is none; suffix `Result`. A read model holds only data, because a database failure is an exception.
- In `Infrastructure/`, each public top-level type has its own file, named after it. The JSON types of one external API call stay together in one file.
- Single responsibility: each class has one reason to change. Classes in `Infrastructure/` contain no lab rules (accepted values, limits and the stable reasons sent to the page are in `Domain/`, with the exceptions listed under `Domain/` above); classes in `Application/` and `Domain/` contain no SQL and no HTTP calls.
- A database repository is named after the table it reads and writes, in PascalCase, with the suffix `Repository` (`vector_records` → `VectorRecordsRepository`). It is a concrete class with only the methods its feature uses: no generic repository and no `IQueryable` in its methods. Its methods receive simple parameters, not an input class made for them nor types of the database driver (`float[]`, not `Vector`). The SQL of a table's indexes belongs to the repository of the table that records them, or to the table's own repository when nothing records them.
- Register every class in the feature's service registration with an explicit lifetime and inject dependencies through constructors. Add an interface only for a concrete reason (two real implementations, or a test substitution that cannot be made through `HttpMessageHandler`, a real database or a .NET abstraction such as `TimeProvider`) and record the reason.
- When a backend file moves or is renamed, update the lab's "Under the hood" paths and symbols, their tests and the documents that link to it.

## Backend test layout
These rules apply to `src/backend/AiEngineeringLab.Tests/`. The decision and its sources are in docs/decisions/ADR-020.md.
- `Integration/` has the tests that start the API (`WebApplicationFactory`) or use a real PostgreSQL, Ollama or downloaded model. `Unit/` has all the others, including HTTP clients with a fake `HttpMessageHandler` and readers of small local files.
- Inside each one, folders and namespaces follow the API: `Features/<Feature>/Domain/FixedSizeChunker.cs` is tested in `Unit/Features/<Feature>/Domain/FixedSizeChunkerTests.cs`.
- Each class with behaviour has one test file, named after it with the suffix `Tests`, and one test class per file. Contracts, entities, error codes and records with only data have none. Classes that need a database are covered by the flow tests; do not add interfaces only to test them alone.
- A test calls the class it is named after: a validator's tests call the validator, not the runner.
- Two kinds of test cover no single class and stay at the root of the feature's folder: `<Feature>AboutExamplesTests` (the figures' fixed examples against the lab's code, in `Unit/`) and the opt-in tests with a real resource, in `Integration/` (`<Feature>PostgresTests`, `<Feature>OllamaTests` and `TokenEmbeddingsFullModelTests`). Each opt-in class has a category: `Postgres`, `Ollama` or `Qwen3Model`.
- `TestSupport/` has code shared by tests, one type per file: the opt-in attributes and `RepositoryFiles` at its root, and the test doubles and data builders of a feature in `TestSupport/Features/<Feature>/`. A helper used by one test class stays private in it.
- `Fixtures/<Feature>/` has only data files, and is shared by unit and integration tests.

## Mandatory educational UI
Right below the lab title, every lab shows a **subtitle**: one sentence with the practical question the lab answers, in plain words. It comes before any explanation, so it must not use terms that only the introductory text explains. Then comes a visible introductory text, **About this lab** (pt-BR: "Sobre este lab"), before the controls. It has **no visible heading and is not inside a card** (it keeps "About this lab" only as its accessible name). It is one continuous text of **at most three parts, with no subheadings**. It may include simple figures, but does not have to. Figures are always visible, use real, translated text at the body size, are accessible and fit a desktop browser window (phones are not supported, ADR-011). Each one has a visible label saying that it is a fixed example, not a result of the learner's input. Any results it shows must match the lab's code, and tests must check this. The three parts are:
1. Introduction: why the lab is useful, its goal and what the concept is, in simple words. Where the lab compares alternatives, list them as bullet points with the name in bold (the same name used by the Configuration controls) and their advantages and disadvantages, simply and directly. Settings that belong to one alternative (for example overlap, which only applies to fixed-size chunking) are explained inside that alternative's bullet, never as alternatives of their own. A figure about one alternative also goes inside its bullet.
2. Where it is used in the flow of an AI application, explained with a concrete example (for instance, an application that answers questions about a long manual). Say which sources it applies to (such as PDF or Word files) and which later steps, such as storage or retrieval, are covered by later labs instead of explaining them in advance.
3. Conclusion: the trade-off (no configuration is universally best), what to try in this lab, and what the lab cannot prove. When useful, it also says what is still missing and what the next lab covers, without presenting the next topic as depending on this one unless it does.

Do not hide this text only in README or tooltips, and do not add optional or collapsible extra explanations after it. Then show exactly two cards: **Experiment** (pt-BR: "Experimento"), with every element of the experiment (input, settings, run button, results, loading/error/empty states and, only when they help the learner, a summary, metrics or a comparison between runs), and **Under the hood**, with references to the actual backend code only. The text inside both cards lines up with the body text. The subtitle, the introductory text, all text inside both cards and the tooltips use one size, the body size; only headings and highlighted metric values are larger. Show settings only when they apply to the selected option (for example chunk size and overlap only for fixed-size chunking). Prefer a visual result over repeating the same data in several views, and put secondary details (per-item data, metric explanations) in tooltips that also open on keyboard focus. Do not show request/response JSON in the UI and do not add "Questions to explore" sections. Clearly distinguish real measurements from simulations: every simulation has a visible label, and a result without a label is real. Results must show actual inputs, intermediate artifacts when relevant, units and limitations. The inputs can be the ones in the form; if they change after a run, a note that the result is out of date is enough. The units and how to read the values can be explained in the introductory text. Never imply that one configuration is universally optimal.

## Workflow
Follow the sequence in docs/development-workflow.md (the single source for it): /bootstrap-project (once), /plan-lab, /implement-lab, manual evaluation by the maintainer, /refine-lab (repeated until the maintainer accepts the lab), /review-lab (findings go back to /refine-lab), /run-experiment, /prepare-release. Each skill keeps to its own responsibility; the detailed steps live in `.claude/skills/`. Claude Code stays optional: the same steps can be followed by hand.

A lab is done when it has approved acceptance criteria, passing relevant tests, working bilingual interactive UI, translation parity and language-switch tests, accessible beginner explanations, verified sources, reproduction steps, updated documentation, the maintainer's acceptance and a completed review. Record unverified steps explicitly. Keep the actual build/run/test commands in README up to date.

## Internationalization (mandatory from v0.1)
- Use i18next and react-i18next with en-US and pt-BR resources, organized by common and lab namespaces under src/frontend/src/i18n/locales/.
- On first access detect browser language (Portuguese variants map to pt-BR; English variants to en-US; unsupported languages fall back to en-US). Persist explicit selection in localStorage and provide a visible language selector. Switch without reload or loss of experiment state.
- Translate all user-facing labels, navigation, accessibility labels, educational sections, experiments and validation/error messages. Never hardcode UI copy. Keep translation keys in parity and update the document lang attribute.
- Format display numbers and dates using the selected locale. Preserve raw input, code, SQL, JSON, identifiers and measured values. Backend errors should expose stable codes and parameters for frontend localization.
- Test both locales, persistence, fallback, translation parity and state preservation. English public repository documentation remains the default; include both languages for UI copy in lab specs.

## Laboratory refinement
After a lab is implemented, the maintainer evaluates its functionality, usability and educational content manually, and /refine-lab processes that feedback (plan, explicit approval, implementation, manual validation), repeating until the maintainer accepts the lab. /refine-lab also fixes /review-lab findings. The detailed refinement steps live only in `.claude/skills/refine-lab/SKILL.md`.

Do not confuse refinement with experiments: experiments (/run-experiment) investigate AI Engineering concepts with a hypothesis and recorded results, not UI, usability or content feedback.

## Technical research and references
These rules apply to every skill, agent and change to the repository:
- Prioritize Microsoft Learn and official Microsoft documentation as primary technical sources.
- When they are insufficient, use the official documentation of the relevant technology or reputable primary research.
- Verify that each source actually supports the statement it is cited for. Never invent references or quotes, and never imply that a source was consulted when it was not.
- Record the sources actually consulted (title, URL, what each one supports, date checked) in the lab specification.
- Distinguish established concepts from simplified educational implementations and from project decisions.
- Do not present partial or non-exhaustive classifications as universal or complete.
- Explain known limitations and trade-offs.
- Every lab must be understandable without knowledge from later labs. Name later concepts only to say they will be covered later.

