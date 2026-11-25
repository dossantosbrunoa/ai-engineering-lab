# Contributing

Read the vision, roadmap and lab specification. Discuss scope before major changes. Keep educational code readable, write tests, document limitations and report real experiment results. No secrets or proprietary datasets. Claude Code is optional.

## Before opening a pull request
Run the checks listed in the [README](README.md#test-and-check):

```bash
dotnet test src/backend/AiEngineeringLab.slnx
cd src/frontend && npm test && npm run lint && npm run typecheck && npm run build
```

## User-facing text
Never hardcode UI text. Add every new string to both `src/frontend/src/i18n/locales/en-US/` and `src/frontend/src/i18n/locales/pt-BR/` with the same key. The translation parity test fails when a key exists in only one language.
