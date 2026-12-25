---
paths:
  - "src/backend/**/*"
---
# Backend

The backend is moving to Clean Architecture, lab by lab: for a migrated lab, "Backend architecture" in CLAUDE.md (ADR-022) has priority over the rules about feature slices below.

Use Minimal APIs and feature slices. Validate requests and bound input sizes. Use explicit algorithms, cancellation for I/O, consistent errors and unit tests. Avoid MediatR, shared layers and layers beyond the four folders of a feature. Do not add packages without justification. Follow the folder, naming and single-responsibility rules of "Backend feature layout" in CLAUDE.md (ADR-015 to ADR-019 and ADR-021) and the criteria of "Backend code quality": each feature has its own `Endpoints/`, `Application/`, `Domain/` and `Infrastructure/` folders, created only when they have files, and `Infrastructure/` has one subfolder per external resource (`Database/`, `Ollama/`, `Files/`). `Application/` holds only runners, validators and background jobs, with what they return in `Results/` and the interfaces of the external access they need in `Interfaces/` (`I` plus the class name), implemented in `Infrastructure/`. Runners are injected, `sealed`, `Scoped` classes, never static and without interface. In `Domain/`, a rule or constant is in the type of the concept it belongs to, without `Rules`, `Policy` or `Limits` classes. The tests in `Unit/Architecture/` check the layout: when one fails, fix the code, not the test.
