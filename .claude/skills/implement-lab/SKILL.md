---
name: implement-lab
description: Implement only an approved laboratory.
disable-model-invocation: true
---
# implement-lab

Input: $ARGUMENTS

Responsibility: implement the approved requirements, nothing more. Check that the specification was explicitly approved first. If a requirement cannot be met as written, stop and ask; record agreed deviations as implementation notes in the spec.

Implement the backend, tests, frontend and the educational text as specified, following CLAUDE.md (backend feature layout, backend code quality, backend test layout, educational UI, internationalization, technical references). Implement both locale resources; test key parity, language switching without losing state and localized errors. Before the end, run the architecture tests (`dotnet test src/backend/AiEngineeringLab.slnx --filter FullyQualifiedName~Tests.Unit.Architecture`) and compare each new backend class with "Backend code quality". When an architecture test fails, fix the code: do not change the test or add an exception without the maintainer's approval. Verify end to end, update the docs, and report the actual commands, results, limitations and anything not verified. Do not commit or publish.

Report in Portuguese. End by asking the maintainer to evaluate the lab manually (functionality, usability, educational content); their feedback is handled with /refine-lab. Do not run /review-lab or experiments from this skill.
