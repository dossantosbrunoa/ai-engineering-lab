---
name: refine-lab
description: Refine an existing educational laboratory based on maintainer feedback, with source verification and explicit approval before edits.
argument-hint: "[lab-id] [optional feedback]"
disable-model-invocation: true
---

# Refine Laboratory

## Input

$ARGUMENTS

Use the supplied feedback and relevant feedback in the current conversation, including findings from /review-lab. If the laboratory or requested adjustment is unclear, ask for it. Do not infer approval from invocation alone.

## Phase 1 — Analyze and plan (read-only)

1. Read CLAUDE.md, relevant rules, the laboratory specification, acceptance criteria, related ADRs, and the affected implementation and translations. Inspect the working tree and preserve existing changes.
2. Classify each feedback item: bug, visual adjustment, usability, educational content, requirement, or architectural decision.
3. Identify the smallest change that addresses each item. Identify affected files, tests, documentation, and any scope or compatibility risks.
4. For new or disputed technical claims, follow CLAUDE.md "Technical research and references" and record the sources in the lab specification. Do not require external research for purely visual adjustments.
5. For educational changes, assess beginner accessibility, prerequisites, accuracy, terminology, experimental instructions, limitations, and equivalence of pt-BR and en-US. Use the educational-reviewer subagent when a substantive content review is useful. Preserve progressive disclosure and avoid teaching concepts from future labs as prerequisites.
6. Present a concise refinement plan in Portuguese with the classification, proposed changes, documentation impact, test plan, sources (when applicable), and out-of-scope items. Request explicit approval before editing any project files. Stop here until approved.

## Phase 2 — Apply approved changes

1. Update the lab specification and acceptance criteria only when requirements change; update relevant ADRs only for architectural decisions. Update shared rules or templates only for approved cross-lab principles. Keep public documentation in English and UI content bilingual. Do not create experiment records for ordinary UI feedback.
2. Implement only the approved adjustments, following CLAUDE.md "Backend feature layout", "Backend code quality" and "Backend test layout" for backend changes. Preserve unrelated features, API contracts, algorithms, and existing user changes unless explicitly approved otherwise.
3. Keep both locales consistent, including translated validation messages, locale formatting, and translation-key parity. Keep raw technical outputs and user inputs unchanged by locale switching.
4. Add or update appropriate regression tests. Run the affected tests and build using the actual project commands. Report observed results and any checks that could not be run. Never fabricate metrics, results, or verification.
5. Update relevant documentation to reflect actual behavior and any verified references or limitations.

## Final report

In Portuguese, summarize approved changes, affected files, documentation updates, actual checks and results, remaining limitations, and manual validation steps. Ask the maintainer to validate the changes. If more feedback arises, repeat the refinement cycle; otherwise recommend `/review-lab` for independent final review (or a new review, when this refinement fixed review findings). Do not automatically run a release, commit, push, or publish.
