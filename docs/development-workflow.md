# Development workflow

This is the single description of how a lab moves from idea to release. The slash commands are optional Claude Code skills (`.claude/skills/`); the maintainer can follow the same steps by hand (see "Without Claude Code" below). External corrections and reproductions (see [CONTRIBUTING.md](../CONTRIBUTING.md)) are evaluated by the maintainer and, when accepted, handled through `/refine-lab` or `/run-experiment`.

## Sequence

1. **`/bootstrap-project`** — plan, approve and implement the project foundation. Run only once, when the repository is initialized.
2. **`/plan-lab LAB-NNN`** — research the technical references, write the lab specification (`docs/labs/`, from `docs/templates/lab-template.md`) and get the maintainer's approval. If the maintainer already wrote a specification that is not yet approved, the skill treats it as the initial proposal: it reviews it critically (concepts, sources, gaps, compatibility with the existing code, feasibility, educational progression), reports required corrections separately from optional suggestions, and applies only the approved changes to the same document. An already approved specification is changed through `/refine-lab` instead. No source changes.
3. **`/implement-lab LAB-NNN`** — implement and test only the approved requirements.
4. **Manual evaluation by the maintainer** — functionality, usability and educational content, in both languages.
5. **`/refine-lab LAB-NNN`** — analyze the maintainer's feedback, propose adjustments, get approval and implement them.
6. **Repeat steps 4 and 5** until the maintainer accepts the lab.
7. **`/review-lab LAB-NNN`** — independent technical and educational review. Read-only.
8. **If the review finds problems**, go back to `/refine-lab LAB-NNN` and validate the affected functionality again (step 4) before reviewing again.
9. **`/run-experiment EXP-XXX`** — run a reproducible experiment on an AI Engineering concept and document the actual results (`docs/experiments/`, from `docs/templates/experiment-template.md`).
10. **`/prepare-release vX.Y.Z`** — validate the delivery and prepare release notes (`docs/releases/`, from `docs/templates/release-template.md`). When the maintainer confirms the publication, it also prepares the release commit (see [Release status](#release-status)). It never tags or publishes; after the merge, GitHub Actions publishes the release only when the maintainer approves it ([ADR-006](decisions/ADR-006.md)).

## Responsibilities

| Step | Responsible for | Not responsible for |
|---|---|---|
| `plan-lab` | Research and the initial specification, or a critical review of a maintainer-provided one | Writing source code; changing significant decisions without approval |
| `implement-lab` | Implementing the approved requirements | Changing requirements without approval |
| `refine-lab` | Adjustments based on human feedback, including review findings | Experiments; unrelated refactoring |
| `review-lab` | Independent technical and educational review | Editing files |
| `run-experiment` | Investigating hypotheses about AI Engineering concepts | UI or usability feedback (that is refinement) |
| `prepare-release` | Validating and preparing the delivery | Tagging, pushing or publishing |

Refining a lab's interface or content is **not** an experiment. Experiments investigate AI Engineering concepts with a hypothesis, a fixed dataset and recorded results.

## Release status
A release, and each lab it includes, is marked "released" in the last commit of its branch, before the merge: once the branch is merged, `main` should already describe the published state, without a later documentation fix.

1. When the maintainer confirms that `vX.Y.Z` will be published, the release commit is prepared (by `/prepare-release` or by hand). It changes documentation only, after the checks of the release notes have passed:
   - the status becomes "Released in vX.Y.Z (date)" in the README, the roadmap, each included lab specification and the release notes;
   - the changelog's `Unreleased` entries move to a new `vX.Y.Z — date` section, and `Unreleased` starts empty;
   - the release notes refer to that new changelog section, not to `Unreleased`.
2. The maintainer commits it and merges the branch into `main`. The merge starts `.github/workflows/release.yml` ([ADR-006](decisions/ADR-006.md)), which finds the new release notes and waits for the maintainer's approval in the `release` environment. After the approval it runs the CI again on the merge commit and, if it passes, creates the tag `vX.Y.Z` on that commit and the GitHub release, whose text is the release notes file. Without GitHub Actions, the maintainer creates the same tag and release by hand.
3. If the publication does not happen after all, a new commit reverts the status.

The tag is the evidence of publication. At the start of a new cycle (for example `/plan-lab`), the tags (`git tag`, `git ls-remote --tags origin`) are compared with the documented status, and any mismatch is corrected in that cycle.

## Without Claude Code
Claude Code is never required. Without it, the maintainer follows the same steps:
- write the specification, or review an existing draft critically, and approve it;
- implement with tests;
- evaluate the lab and address the feedback;
- get an independent review;
- record experiments with real results;
- run the checks in the [README](../README.md#test-and-check) before a release;
- mark the release as released in the last commit before the merge, then approve the release run in GitHub Actions, or tag the merge commit by hand (see [Release status](#release-status)).

The project rules in `CLAUDE.md` (educational UI, internationalization, technical references) apply to everyone.

## Practical notes
Start each Claude Code session at the repository root. Review changes with `git diff`. No step commits, pushes or publishes without the maintainer's explicit consent.
