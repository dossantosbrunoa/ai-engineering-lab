---
name: prepare-release
description: Validate a delivery and prepare release materials without publishing.
disable-model-invocation: true
---
# prepare-release

Input: $ARGUMENTS

Responsibility: validate and prepare the delivery. Do not tag, commit, push or publish.

Verify clean-clone instructions, builds, tests, compose configuration, smoke test and docs. For each included lab, confirm the maintainer's acceptance, a completed /review-lab with findings resolved, verified sources, bilingual acceptance criteria and translation tests. Update the changelog and the release notes (docs/templates/release-template.md) with verified outcomes only. Report blockers.

Release commit: only when the maintainer confirms that the release will be published, and no blocker remains, prepare the documentation changes of the release commit described in docs/development-workflow.md ("Release status"): mark the release and each included lab as "Released in vX.Y.Z (date)" in the README, the roadmap, the lab specifications and the release notes, move the changelog's Unreleased entries to a `vX.Y.Z — date` section, and make the release notes refer to that section, not to `Unreleased`. Leave committing and merging to the maintainer. After the merge, `.github/workflows/release.yml` creates the tag and the GitHub release only when the maintainer approves the run (docs/decisions/ADR-006.md); the release notes file is the release text, so it must start with `# vX.Y.Z — <title>`.

Before preparing a release, compare the git tags (`git tag`, `git ls-remote --tags origin`) with the documented release status and report any mismatch.

Report in Portuguese.
