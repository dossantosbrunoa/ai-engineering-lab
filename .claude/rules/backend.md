---
paths:
  - "src/backend/**/*"
---
# Backend

Use Minimal APIs and feature slices. Validate requests and bound input sizes. Use explicit algorithms, cancellation for I/O, consistent errors and unit tests. Avoid MediatR and unnecessary layers. Do not add packages without justification. Follow the folder, naming and single-responsibility rules of "Backend feature layout" in CLAUDE.md (ADR-015): access to databases, external APIs and runtime files lives in the feature's own `Infrastructure/` folder.
