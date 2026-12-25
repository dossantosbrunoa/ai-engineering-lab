---
paths:
  - "src/backend/**/*Tests*/**/*"
  - "src/frontend/**/*test*"
  - "src/frontend/**/*spec*"
---
# Testing

Test edge cases and invalid inputs. Assert meaningful outputs, not implementation details. Report actual test commands, exit status and failures. Do not silently skip failed tests.

Backend tests follow "Backend test layout" in CLAUDE.md (ADR-020, ADR-021, ADR-022): `Unit/` and `Integration/` with the folders of the projects, one test file per class with the suffix `Tests`, shared code in `TestSupport/` and data files in `Fixtures/`. The use cases and services of new labs have unit tests with test doubles of their interfaces; the SQL is tested only with a real PostgreSQL.

Frontend tests must verify both languages, matching translation keys, fallback, language selection persistence and preservation of experiment input/results on language change. Check translated educational text and validation messages.
