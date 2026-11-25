---
name: prepare-release
description: Prepare release materials without publishing.
disable-model-invocation: true
---
# prepare-release

Input: $ARGUMENTS

Verify clean-clone instructions, builds, tests, compose configuration, smoke test and docs. Update changelog and release checklist with verified outcomes only. Report blockers. Do not tag, commit, push or publish.

Report in Portuguese.

Verify bilingual acceptance criteria and translation tests before marking the release ready.
