---
name: implement-lab
description: Implement only an approved laboratory.
disable-model-invocation: true
---
# implement-lab

Input: $ARGUMENTS

Responsibility: implement the approved requirements, nothing more. Check that the specification was explicitly approved first. If a requirement cannot be met as written, stop and ask; record agreed deviations as implementation notes in the spec.

Implement the backend, tests, frontend and the educational text as specified, following CLAUDE.md (educational UI, internationalization, technical references). Implement both locale resources; test key parity, language switching without losing state and localized errors. Verify end to end, update the docs, and report the actual commands, results, limitations and anything not verified. Do not commit or publish.

Report in Portuguese. End by asking the maintainer to evaluate the lab manually (functionality, usability, educational content); their feedback is handled with /refine-lab. Do not run /review-lab or experiments from this skill.
