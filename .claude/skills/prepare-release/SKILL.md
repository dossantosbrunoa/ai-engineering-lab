---
name: prepare-release
description: Validate a delivery and prepare release materials without publishing.
disable-model-invocation: true
---
# prepare-release

Input: $ARGUMENTS

Responsibility: validate and prepare the delivery. Do not tag, commit, push or publish.

Verify clean-clone instructions, builds, tests, compose configuration, smoke test and docs. For each included lab, confirm the maintainer's acceptance, a completed /review-lab with findings resolved, verified sources, bilingual acceptance criteria and translation tests. Update the changelog and the release notes (docs/templates/release-template.md) with verified outcomes only. Report blockers.

Report in Portuguese.
