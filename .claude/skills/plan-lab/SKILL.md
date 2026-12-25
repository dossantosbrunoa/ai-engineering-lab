---
name: plan-lab
description: Research and specify a laboratory, or critically review a maintainer-provided specification, without implementing it.
disable-model-invocation: true
---
# plan-lab

Input: $ARGUMENTS

Responsibility: research and the initial specification, or a critical review of a specification the maintainer prepared. No source changes.

## Choose the mode

Look in docs/labs/ for the specification of the requested lab (by ID or name):
- **No specification:** follow "New specification" below.
- **A specification that is not yet approved** (its Status does not record the maintainer's approval): follow "Review of an existing specification" below.
- **An approved or implemented specification:** stop and recommend /refine-lab; this skill does not reopen approved labs.

## New specification

1. Read CLAUDE.md, docs/vision.md, docs/roadmap.md, related ADRs and existing code.
2. Research the lab's concepts following CLAUDE.md "Technical research and references" (Microsoft Learn first). Record the sources actually consulted. Distinguish established concepts, simplified educational implementations and project decisions. Check that the lab does not require knowledge from later labs.
3. Create or update the specification in docs/labs/ from docs/templates/lab-template.md:
   - problem, scope and prerequisites;
   - the subtitle (one plain-language question, with no term the About text has not explained yet) and the "About this lab" text, in en-US and pt-BR, following CLAUDE.md;
   - inputs, outputs, API with stable error codes, UI;
   - the backend design, following CLAUDE.md "Backend architecture" and "Backend code quality": the classes of each project with their responsibility, the capabilities it reuses, the interfaces for external access and the lifetime of each registered class;
   - metrics with their formulas, limitations, tests and bilingual acceptance criteria;
   - translation namespaces and sources.
4. Present the plan in Portuguese and stop for the maintainer's approval.

## Review of an existing specification

Treat the specification as the initial planning proposal, not as technically unquestionable. A decision is not correct just because the maintainer discussed it before.

### Phase 1 — Critical review (read-only)

1. Read CLAUDE.md, docs/vision.md, docs/roadmap.md, related ADRs, the template, the specification and the existing code.
2. Review the specification critically:
   - accuracy of the technical concepts;
   - references: check that each one is accessible and supports its claim, following CLAUDE.md "Technical research and references" (Microsoft Learn first);
   - inconsistencies, gaps and contradictory requirements, including what /implement-lab needs from the template and CLAUDE.md (educational UI, internationalization, acceptance criteria, tests);
   - compatibility with the existing architecture and code, and opportunities to reuse components;
   - the backend design against CLAUDE.md "Backend architecture" and "Backend code quality": projects, use cases, capabilities, interfaces and dependencies;
   - unnecessary dependencies or abstractions;
   - edge cases, technical risks and limitations;
   - feasibility of the proposed experiments;
   - educational progression: beginner clarity, no knowledge from later labs, simplified implementations labelled as such.
3. Use the architecture-reviewer and educational-reviewer agents when their specialties are relevant, without changing their responsibilities. They cannot browse: verify yourself any claim they flag as unsourced.
4. Present the assessment in Portuguese, separating **Required corrections** from **Optional suggestions**. For each finding give: the decision or requirement assessed, the problem, the technical or educational justification, the recommended change, the impact on the implementation, and references when applicable. Add one short line on what was checked and found correct. Propose changes to educational content; do not rewrite it or change significant decisions on your own. Unresolved points stay in this assessment, not in the specification.
5. Stop and wait for the maintainer's explicit approval.

### Phase 2 — Apply approved changes

1. Apply only the approved changes to the existing specification (and ADRs only for approved architectural decisions). Do not create a duplicate document or new sections outside the template.
2. Record the sources actually consulted, with the date checked, in the specification's Sources section.
3. Update the Status with the approval date and one sentence about the review.
4. Do not modify production code. Report the updated files in Portuguese.

Next step after approval: /implement-lab.
