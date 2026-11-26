# Contributing

Read the vision, roadmap and lab specification. Discuss scope before major changes. Keep educational code readable, write tests, document limitations and report real experiment results. No secrets or proprietary datasets. Claude Code is optional.

## Workflow
Labs follow the steps in [development workflow](docs/development-workflow.md):
1. Approved specification.
2. Implementation with tests.
3. Maintainer evaluation and refinement, repeated until accepted.
4. Independent review.
5. Experiments with real results.
6. Release.

The steps are the same with or without Claude Code.

## Technical sources
Base technical claims on verified sources: Microsoft Learn and official Microsoft documentation first, then the official documentation of the relevant technology or reputable primary research. Never invent references. Record the sources in the lab specification, and say what is a simplified educational implementation. A lab must be understandable without knowledge from later labs.

## Before opening a pull request
Run the checks listed in the [README](README.md#test-and-check):

```bash
dotnet test src/backend/AiEngineeringLab.slnx
cd src/frontend && npm test && npm run lint && npm run typecheck && npm run build
```

## User-facing text
Never hardcode UI text. Add every new string to both `src/frontend/src/i18n/locales/en-US/` and `src/frontend/src/i18n/locales/pt-BR/` with the same key. The translation parity test fails when a key exists in only one language.
