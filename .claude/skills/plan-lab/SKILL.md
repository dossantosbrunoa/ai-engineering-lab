---
name: plan-lab
description: Research and specify a laboratory without implementing it.
disable-model-invocation: true
---
# plan-lab

Input: $ARGUMENTS

Responsibility: research and the initial specification only. No source changes.

1. Read CLAUDE.md, docs/vision.md, docs/roadmap.md, related ADRs and existing code.
2. Research the lab's concepts following CLAUDE.md "Technical research and references" (Microsoft Learn first). Record the sources actually consulted. Distinguish established concepts, simplified educational implementations and project decisions. Check that the lab does not require knowledge from later labs.
3. Create or update the specification in docs/labs/ from docs/templates/lab-template.md:
   - problem, scope and prerequisites;
   - the subtitle (one plain-language question, with no term the About text has not explained yet) and the "About this lab" text, in en-US and pt-BR, following CLAUDE.md;
   - inputs, outputs, API with stable error codes, UI;
   - metrics with their formulas, limitations, tests and bilingual acceptance criteria;
   - translation namespaces and sources.
4. Present the plan in Portuguese and stop for the maintainer's approval.

Next step after approval: /implement-lab.
