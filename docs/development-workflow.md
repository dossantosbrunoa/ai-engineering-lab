# Development workflow

This is the single description of how a lab moves from idea to release. The slash commands are optional Claude Code skills (`.claude/skills/`); contributors without Claude Code follow the same steps by hand (see "Without Claude Code" below).

## Sequence

1. **`/bootstrap-project`** — plan, approve and implement the project foundation. Run only once, when the repository is initialized.
2. **`/plan-lab LAB-XXX`** — research the technical references, write the lab specification (`docs/labs/`, from `docs/templates/lab-template.md`) and get the maintainer's approval. No source changes.
3. **`/implement-lab LAB-XXX`** — implement and test only the approved requirements.
4. **Manual evaluation by the maintainer** — functionality, usability and educational content, in both languages.
5. **`/refine-lab LAB-XXX`** — analyze the maintainer's feedback, propose adjustments, get approval and implement them.
6. **Repeat steps 4 and 5** until the maintainer accepts the lab.
7. **`/review-lab LAB-XXX`** — independent technical and educational review. Read-only.
8. **If the review finds problems**, go back to `/refine-lab LAB-XXX` and validate the affected functionality again (step 4) before reviewing again.
9. **`/run-experiment EXP-XXX`** — run a reproducible experiment on an AI Engineering concept and document the actual results (`docs/experiments/`, from `docs/templates/experiment-template.md`).
10. **`/prepare-release vX.Y.Z`** — validate the delivery and prepare release notes (`docs/releases/`, from `docs/templates/release-template.md`). Nothing is tagged or published automatically; the maintainer decides publication.

## Responsibilities

| Step | Responsible for | Not responsible for |
|---|---|---|
| `plan-lab` | Research and the initial specification | Writing source code |
| `implement-lab` | Implementing the approved requirements | Changing requirements without approval |
| `refine-lab` | Adjustments based on human feedback, including review findings | Experiments; unrelated refactoring |
| `review-lab` | Independent technical and educational review | Editing files |
| `run-experiment` | Investigating hypotheses about AI Engineering concepts | UI or usability feedback (that is refinement) |
| `prepare-release` | Validating and preparing the delivery | Tagging, pushing or publishing |

Refining a lab's interface or content is **not** an experiment. Experiments investigate AI Engineering concepts with a hypothesis, a fixed dataset and recorded results.

## Without Claude Code
Claude Code is never required. The same steps apply to every contributor:
- write or update the specification and get it approved;
- implement with tests;
- ask the maintainer to evaluate and address their feedback;
- request an independent review;
- record experiments with real results;
- run the checks in the [README](../README.md#test-and-check) before a release.

The project rules in `CLAUDE.md` (educational UI, internationalization, technical references) apply to everyone.

## Practical notes
Start each Claude Code session at the repository root. Review changes with `git diff`. No step commits, pushes or publishes without the maintainer's explicit consent.
