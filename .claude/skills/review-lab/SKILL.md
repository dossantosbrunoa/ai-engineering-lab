---
name: review-lab
description: Independent technical and educational review of a laboratory.
disable-model-invocation: true
---
# review-lab

Input: $ARGUMENTS

Responsibility: an independent, read-only review after the maintainer has accepted the lab through refinement. Do not edit files.

Use the architecture-reviewer and educational-reviewer agents where available. Inspect the diff, spec, tests and UI. Check bilingual coverage, translation parity, accessibility, fallback and state preservation, and conformance with CLAUDE.md (backend feature layout, backend code quality, backend test layout, educational UI, technical references). Run the architecture tests (`--filter FullyQualifiedName~Tests.Unit.Architecture`) and report any change to them or to their exceptions that no ADR records. Verify that the sources recorded in the spec are accessible and actually support the claims, that simplified implementations are labelled as such, and that the lab needs no knowledge from later labs.

The labs target desktop browsers ([ADR-011](../../../docs/decisions/ADR-011.md)): do not report phone or narrow-screen layout findings, and tell the reviewer agents so. Accessibility findings (keyboard, names, descriptions, colour) still apply.

Report in Portuguese with severity, file references and actionable findings. If there are findings, recommend /refine-lab to fix them and a new manual validation of the affected functionality before the next review.
