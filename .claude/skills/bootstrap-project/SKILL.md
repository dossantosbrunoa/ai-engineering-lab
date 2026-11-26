---
name: bootstrap-project
description: Initialize the approved foundation only.
disable-model-invocation: true
---
# bootstrap-project

Input: $ARGUMENTS

Read CLAUDE.md, vision, roadmap, architecture and foundation specification. Inspect existing files and SDK versions. Present plan and stop for approval before edits. Run only once, when the repository is initialized. After approval scaffold .NET 10 solution/API/xUnit, React TS Vite/Vitest, Tailwind and necessary shadcn components, CI and Dockerfiles/Compose; add home, navigation and a lab layout that follows CLAUDE.md "Mandatory educational UI". Do not implement any lab. Use npm lockfile and documented SDK requirements. Verify build, tests, compose config and local smoke test where possible. Update README with exact commands. Do not publish.

Report in Portuguese.

Include bilingual foundation and i18next/react-i18next setup, common locale files, language selector, browser detection, persistence, fallback and localization tests as specified in docs/foundation.md.
