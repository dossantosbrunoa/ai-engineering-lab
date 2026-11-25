---
paths:
  - "src/backend/**/*Tests*/**/*"
  - "src/frontend/**/*test*"
  - "src/frontend/**/*spec*"
---
# Testing

Test edge cases and invalid inputs. Assert meaningful outputs, not implementation details. Report actual test commands, exit status and failures. Do not silently skip failed tests.

Frontend tests must verify both languages, matching translation keys, fallback, language selection persistence and preservation of experiment input/results on language change. Check translated educational text and validation messages.
