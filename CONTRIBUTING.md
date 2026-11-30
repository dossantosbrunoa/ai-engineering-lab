# Contributing

AI Engineering Lab is the maintainer's personal learning journey, shared publicly. The maintainer researches, designs, implements and validates every lab, so the project does not accept implementations of new labs or roadmap items. How the maintainer develops each lab is described in the [development workflow](docs/development-workflow.md).

## Welcome
- Technical corrections, with a reliable reference.
- Bug reports, with steps to reproduce.
- Translation corrections (en-US or pt-BR).
- Independent reproductions of experiments, with your environment and actual results.
- Feedback on the labs and their explanations.

Open an issue first. Small pull requests are welcome for corrections: a typo, a translation, a bug fix with a test, or a source correction.

## Not accepted
Unsolicited implementations of new labs or future roadmap items, and large refactorings. Suggestions for new topics are welcome as issues; the maintainer decides whether and how to explore them.

## Technical sources
Base technical claims on verified sources: Microsoft Learn and official Microsoft documentation first, then the official documentation of the relevant technology or reputable primary research. Never invent references. Record the sources in the lab specification, and say what is a simplified educational implementation. A lab must be understandable without knowledge from later labs.

## Before opening a pull request
Run the checks listed in the [README](README.md#test-and-check):

```bash
dotnet test src/backend/AiEngineeringLab.slnx
cd src/frontend && npm test && npm run lint && npm run typecheck && npm run build
```

No secrets or proprietary datasets. Claude Code is optional.

## User-facing text
Never hardcode UI text. Add every new string to both `src/frontend/src/i18n/locales/en-US/` and `src/frontend/src/i18n/locales/pt-BR/` with the same key. The translation parity test fails when a key exists in only one language.
