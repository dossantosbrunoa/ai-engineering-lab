---
paths:
  - "src/backend/**/*"
---
# Backend

Use Minimal APIs and feature slices. Validate requests and bound input sizes. Use explicit algorithms, cancellation for I/O, consistent errors and unit tests. Avoid MediatR, shared layers and layers beyond the four folders of a feature. Do not add packages without justification. Follow the folder, naming and single-responsibility rules of "Backend feature layout" in CLAUDE.md (ADR-015, ADR-016, ADR-017, ADR-018, ADR-019): each feature has its own `Endpoints/`, `Application/`, `Domain/` and `Infrastructure/` folders, created only when they have files, and `Infrastructure/` has one subfolder per external resource (`Database/`, `Ollama/`, `Files/`). `Application/` holds only runners, validators and background jobs, with what they return in `Results/`. In `Domain/`, a rule or constant is in the type of the concept it belongs to, without `Rules`, `Policy` or `Limits` classes.
