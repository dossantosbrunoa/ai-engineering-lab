# AI Engineering Lab

## Purpose
Open-source, local-first interactive learning platform for software engineers who are new to AI Engineering. Learn, Build, Break, Measure. The learner must be able to reproduce experiments, inspect implementations and reach independent conclusions.

## Stack and scope
.NET 10 ASP.NET Core Minimal APIs, feature-oriented Vertical Slice Architecture; React, TypeScript, Vite, Tailwind CSS, shadcn/ui; xUnit and Vitest; Docker Compose and GitHub Actions. Introduce Ollama, PostgreSQL, pgvector and OpenTelemetry only when required by approved labs. No paid APIs, cloud hosting, authentication, or AI frameworks in v0.1. Claude Code is not a runtime dependency.

## Working agreement
- Communicate with the maintainer in Portuguese; source identifiers and public repository documentation in plain English. The application UI and educational content must support en-US and pt-BR.
- Assume the maintainer and learners are beginners in AI concepts, not necessarily in software engineering. Explain new terminology before using it.
- Read docs/vision.md, docs/roadmap.md and relevant lab specification/ADRs. Keep scope to the approved task. Plan before editing; ask for explicit approval for new scope or significant architecture decisions.
- Keep algorithms in backend feature slices and UI in frontend features. Prefer readable code over unnecessary abstraction. No invented benchmark results or fake successful tests.
- Never commit, push, publish, delete user work, change global permissions or bypass approvals without explicit consent.
- Use relative paths and avoid secrets in the repository. Bind local services to loopback by default.

## Mandatory educational UI
Every lab has a visible, short **What you will learn** section explaining the concept in everyday language, why it matters, and a small example; a separate **The experiment** section explains the question, what to change, what to observe, and what the experiment cannot prove. Do not hide these explanations only in README or tooltips. Put them before controls; keep advanced explanations optional. Then show Input, Configuration, Processing/Results, Under the Hood (actual code references), and Questions to explore. Clearly distinguish real measurements from simulations. Results must show actual inputs, intermediate artifacts when relevant, units and limitations. Never imply that one configuration is universally optimal.

## Workflow
Use /bootstrap-project, /plan-lab, /implement-lab, /review-lab, /run-experiment, and /prepare-release. A lab must have approved acceptance criteria, passing relevant tests, working bilingual interactive UI, translation parity and language-switch tests, accessible beginner explanations, reproduction steps and updated documentation. Record unverified steps explicitly. Read docs/development-workflow.md for sequence. Update actual build/run/test commands in README after bootstrap.

## Internationalization (mandatory from v0.1)
- Use i18next and react-i18next with en-US and pt-BR resources, organized by common and lab namespaces under src/frontend/src/i18n/locales/.
- On first access detect browser language (Portuguese variants map to pt-BR; English variants to en-US; unsupported languages fall back to en-US). Persist explicit selection in localStorage and provide a visible language selector. Switch without reload or loss of experiment state.
- Translate all user-facing labels, navigation, accessibility labels, educational sections, experiments, validation/error messages and reflection questions. Never hardcode UI copy. Keep translation keys in parity and update the document lang attribute.
- Format display numbers and dates using the selected locale. Preserve raw input, code, SQL, JSON, identifiers and measured values. Backend errors should expose stable codes and parameters for frontend localization.
- Test both locales, persistence, fallback, translation parity and state preservation. English public repository documentation remains the default; include both languages for UI copy in lab specs.
