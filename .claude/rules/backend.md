---
paths:
  - "src/backend/**/*"
---
# Backend

Use Minimal APIs and one project per layer. Follow "Backend architecture" in CLAUDE.md (ADR-022) and the criteria of "Backend code quality". Validate requests and bound input sizes. Use explicit algorithms, cancellation for I/O, consistent errors and unit tests. Avoid MediatR, generic repositories, base classes for use cases and layers beyond the four projects. Do not add packages without justification.

In short: algorithms and rules in Domain; `<Lab>UseCase`, validators, capabilities and the interfaces of external access in Application; Ollama, PostgreSQL and files in Infrastructure; endpoints and contracts in `Api/Features/<Lab>/`. Use cases do not use each other. The tests in `Unit/Architecture/` check this: when one fails, fix the code, not the test.
