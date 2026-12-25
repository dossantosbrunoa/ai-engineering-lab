# AI Engineering Lab

## Purpose
The maintainer's personal AI Engineering learning journey, shared publicly as a local-first interactive lab for software engineers who are new to AI Engineering. Learn, Build, Break, Measure. The learner must be able to reproduce experiments, inspect implementations and reach independent conclusions.

## Stack and scope
.NET 10 ASP.NET Core Minimal APIs with Clean Architecture (ADR-022); React, TypeScript, Vite, Tailwind CSS, shadcn/ui; xUnit and Vitest; Docker Compose and GitHub Actions. Introduce Ollama, PostgreSQL, pgvector and OpenTelemetry only when required by approved labs. No paid APIs, cloud hosting, authentication, or AI frameworks in v0.1. Claude Code is not a runtime dependency.

## Working agreement
- Communicate with the maintainer in Portuguese; source identifiers and public repository documentation in plain English. The application UI and educational content must support en-US and pt-BR.
- Assume the maintainer and learners are beginners in AI concepts, not necessarily in software engineering. Explain new terminology before using it.
- Read docs/vision.md, docs/roadmap.md and relevant lab specification/ADRs. Keep scope to the approved task. Plan before editing; ask for explicit approval for new scope or significant architecture decisions.
- Keep algorithms in the backend and UI in frontend features. Prefer readable code over unnecessary abstraction. No invented benchmark results or fake successful tests.
- Never commit, push, publish, delete user work, change global permissions or bypass approvals without explicit consent.
- The maintainer researches, designs, implements and validates every lab. External input is limited to what CONTRIBUTING.md accepts; do not implement or adapt external proposals for new labs or roadmap items without the maintainer's explicit decision.
- Use relative paths and avoid secrets in the repository. Bind local services to loopback by default.

## Backend architecture
The backend follows Clean Architecture, with one project per layer (docs/decisions/ADR-022.md, implemented on 2026-12-25). ADR-022 replaced the feature folders of ADR-016 and part of ADR-015 to ADR-021; this section has the current rules.

**Projects**
- Projects and their references: `AiEngineeringLab.Domain` (none), `AiEngineeringLab.Application` (Domain), `AiEngineeringLab.Infrastructure` (Application and Domain) and `AiEngineeringLab.Api` (Application and Domain, and Infrastructure only to register services). Namespaces follow folders. Inside each project, folders are named after a lab, a concept, a capability or an external resource, never `Services/`, `Helpers/`, `Utils/` or `Common/`.
- Labs share code through Domain or a capability of Application. Share code only when two real or confirmed users need the same behaviour; keep intentional differences.

**Domain** has the algorithms, concepts and rules, with no HTTP, SQL, file access, options, dependency injection or `LabError`. Its only packages are `Microsoft.ML.Tokenizers` and its vocabulary data.
- A rule about a concept is a member of that concept's type (`StoredCollection.Complete`), not of a separate `Rules` or `Policy` class. Algorithms that are pure functions stay `static`. Do not invent an entity for a lab that only calculates.
- A constant is in the type of the concept it belongs to, which is not always the file that reads it. A limit or option of the learner's input is in the validator, and the size limit of the request body is in the endpoints. Only constants without a single owner have their own class, such as the error codes, which are in Application.
- A small type used only as part of another one can stay in that type's file (`JudgedPassage` in `ExampleSearch.cs`).
- A type that goes to the JSON gets new rules as methods, because a new property would appear in the response.

**Application** has the use cases and validators of each lab in `UseCases/<Lab>/`, and the reusable capabilities in folders of their own (`HybridRetrieval/`, `Embeddings/`). It uses no ASP.NET Core, EF Core, Npgsql, Pgvector, `HttpClient` or file access, and has its own settings classes with only the values it uses.
- A use case (suffix `UseCase`) is an operation of a lab. It receives an `Input`, when it has one, and returns an `Outcome<Result>`, or the result alone when it cannot fail. A use case never uses another one. What several use cases of a lab need, and the operations of a capability, are classes with the suffix `Service`.
- A capability does not know the labs, and has its own error codes. A lab takes its public codes from them.
- Use cases and services are `sealed` classes without interface, never static, even when they have no dependency yet. Static classes only calculate a result from their input, such as validators.
- Every client, repository, database class and reader or holder of runtime files that Application uses has an interface next to the code that uses it, named `I` plus the class name (`PassagesRepository` → `IPassagesRepository`). It has only the members Application uses, returns data or a stable code or reason, and exposes no `LabError`, `Outcome`, `IQueryable` or database type. Any other interface needs a concrete reason, recorded in the lab's spec or an ADR.
- Each lab or capability with exclusive operations derives its own gate from `OperationGate`; nothing is locked across labs, except by the gate of a capability that they share.

**Infrastructure** implements those interfaces, and holds only access to resources outside the process: `Ollama/`, `PostgreSql/<Schema>/`, `Files/<Source>/`, and `Configuration/` with the options classes and the registrations.
- The resources do not use each other, and the code of one lab there is used only by that lab. It contains no lab rules, and uses no use case, service, `LabError` or `Outcome`.
- Each schema of the database has its own `DbContext`, data source, `<Name>Database`, `Entities/`, `Repositories/` and `Migrations/` (README has the commands), and its own migration history. `PgvectorDatabase` has what does not depend on the tables, and `DatabaseFailureClassifier` gives the neutral reason of a database failure.
- Each lab or capability has its own typed Ollama client, with its settings, instructions and time limits, over the shared HTTP code of `Ollama/`.
- A repository is named after the table it reads and writes, in PascalCase, with the suffix `Repository` (`vector_records` → `VectorRecordsRepository`). It has only the methods that are used: no generic repository and no `IQueryable`. Its methods receive simple parameters, not types of the database driver (`float[]`, not `Vector`). The SQL of a table's indexes belongs to the repository of the table that records them, or to the table's own repository when nothing records them.
- Each public top-level type has its own file, named after it. The JSON types of one external API call stay together in one file.

**Api** has, for each lab, only `<Lab>Endpoints` (routes, registration of the lab's operations, HTTP errors) and `<Lab>Contracts` in `Features/<Lab>/`, plus the shared `Http/` and the composition at its root. The request contract has `ToInput()` and the response contract has `From(result)`. Features never use each other.

**Registration:** inject dependencies through constructors, with an explicit lifetime: use cases, services and repositories with `AddScoped`, HTTP clients with `AddHttpClient<IClient, Client>`, and readers and holders that keep files in memory with `AddSingleton`. A class with an interface is registered only by it, in `InfrastructureServices`. Do not resolve services by hand (`IServiceProvider`), except in the registration itself, in the shared request handler of a lab's endpoints and in a background job, which creates its own scope.

**Checks:** the tests in `Unit/Architecture/` (`ProjectLayersTests` and `LayerServicesTests`) check the references, packages, external access, folders, isolation, interfaces and registrations. When one fails, fix the code; changing a rule or a test's exceptions needs the maintainer's approval and an ADR. When a backend file moves or is renamed, update the lab's "Under the hood" paths and symbols, their tests and the documents that link to it.

## Backend code quality
Clean Code and SOLID, as criteria that a plan, an implementation or a review can check. They complement the architecture above; the architecture tests check only the dependencies, so the others depend on review. Prefer readable code over applying a principle for its own sake.
- **Single responsibility:** the class can be described in one sentence without "and". Many constructor dependencies, or methods that use different groups of fields, are a sign to split it.
- **Open/closed:** a new strategy or method of a lab is a new class or member plus its entry in the place that selects it, without changing the algorithms of the others. Do not add extension points for cases that no approved lab needs.
- **Liskov substitution:** every implementation of an interface, including test doubles, keeps what the interface documents: the same results, the same reasons for failure and the same exceptions.
- **Interface segregation:** an interface has no member that Application does not use.
- **Dependency inversion:** Application depends on its own interfaces, and Infrastructure implements them.
- **Names** come from the lab's concepts and say what the value or method is; no abbreviations that the lab does not explain.
- **Methods** do one thing at one level of detail, and have no boolean parameter that makes them do two different things.
- **Constants** have a name and a unit when they have one. There is no commented-out or unused code, and no code for later labs.
- **Comments** say why, or explain an AI concept to the learner; they do not repeat the code.
- **Failures** are never ignored: an expected one is a result with a stable code, and an unexpected one is an exception. I/O methods are asynchronous and receive a `CancellationToken`.
- **Duplication** is removed when the copies have the same behaviour and the same reason to change. Code that is only similar stays separate, with a comment or the ADR saying what differs.

## Backend test layout
These rules apply to `src/backend/AiEngineeringLab.Tests/`. The decisions and their sources are in docs/decisions/ADR-020.md, docs/decisions/ADR-021.md and docs/decisions/ADR-022.md.
- `Integration/` has the tests that start the API (`WebApplicationFactory`) or use a real PostgreSQL, Ollama or downloaded model. `Unit/` has all the others, including HTTP clients with a fake `HttpMessageHandler` and readers of small local files.
- Inside each one, folders and namespaces follow the projects: `Domain/<Folder>/FixedSizeChunker.cs` is tested in `Unit/Domain/<Folder>/FixedSizeChunkerTests.cs`, and the same for `Unit/Application/`, `Unit/Infrastructure/` and `Api/Features/<Lab>/`, which is in both.
- Each class with behaviour has one test file, named after it with the suffix `Tests`, and one test class per file. Contracts, entities, error codes and records with only data have none. The use cases and services of new labs have unit tests with test doubles of their interfaces, which run in CI (those of LAB-003, LAB-007 and LAB-008 are covered by their endpoint tests). Repositories and the database classes need a real database, so the opt-in PostgreSQL tests cover them: a double never proves the SQL.
- A test calls the class it is named after: a validator's tests call the validator, not the use case.
- Three kinds of test cover no single class and are in `Api/Features/<Lab>/`: `<Feature>ContractTests` (the whole JSON of successful responses, compared with files of `Fixtures/`, in `Integration/`; a difference means that the public contract changed, so fix the code and not the file), `<Feature>AboutExamplesTests` (the figures' fixed examples against the lab's code, in `Unit/`) and the opt-in tests with a real resource, in `Integration/` (`<Feature>PostgresTests`, `<Feature>OllamaTests` and `TokenEmbeddingsFullModelTests`). Each opt-in class has a category: `Postgres`, `Ollama` or `Qwen3Model`.
- `Unit/Architecture/` checks the rules of "Backend architecture" in all the projects. A new lab needs no change there.
- `TestSupport/` has code shared by tests, one type per file: the opt-in attributes, `RepositoryFiles` and `ProjectSource` at its root, and the test doubles and data builders of a feature in `TestSupport/Features/<Feature>/`. A helper used by one test class stays private in it.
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

