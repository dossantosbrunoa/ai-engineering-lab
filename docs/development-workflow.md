# Workflow
1. `/bootstrap-project` — plan and approve foundation, then build and verify.
2. `/plan-lab LAB-001` — review proposed spec and approve.
3. `/implement-lab LAB-001` — implement and test.
4. `/review-lab LAB-001` — review technical and educational quality.
5. Manually inspect UI, then `/run-experiment EXP-001`.
6. `/prepare-release v0.1.0` — verify; maintainer decides publication.

Start each new Claude session at repository root. Use git diff to review changes. Do not require Claude Code for contributors.
