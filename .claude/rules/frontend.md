---
paths:
  - "src/frontend/**/*"
---
# Frontend

Use TypeScript without any, feature folders, accessible labels, keyboard navigation, loading/error/empty states. Every lab must show a one-sentence subtitle right below the title (`LabLayout`'s required `subtitle` prop: the practical question in plain words, with no term that only the About text explains), then the "About this lab" text before controls, with no visible heading, no card and no optional/collapsible extra block after it: three parts of continuous text (introduction, use in the flow, conclusion) passed through `LabLayout`'s `about` prop, with no subheadings or "Questions to explore" section. The text may include figures, as CLAUDE.md describes: always visible, translated, accessible, fitting a desktop browser window (phones are not supported, ADR-011) and labelled as fixed examples. Use real text and HTML elements such as `figure`, lists and tables, not images of text. Do not add focusable elements, and never calculate a figure's values in the frontend. Check them against the backend with tests. The introduction may end with a bullet list of the alternatives the lab compares; their bold names must come from the same translation keys as the Configuration labels. After that text, `LabLayout` renders exactly two cards: Experiment (`experiment` prop: input, settings, run, results, states and, only when useful, a summary) and Under the hood (`underTheHood` prop). Show settings only when they apply to the selected option; put per-item data and metric explanations in tooltips (Radix, opening on hover and keyboard focus). Show actual results and backend code references. The units and how to read the values can be explained in the About text. Use one text size (`text-base`) for the subtitle, the About text, the text inside both cards and tooltips; only headings and highlighted metric values are larger. Do not use `text-xs`, `text-sm` or `text-lg` there.

Educational principle for results (every lab):
- **The main visualization teaches the concept.**
- **Metrics, when a lab has them, help the learner understand the trade-offs of each option.** The summary, metrics and comparison between runs are optional: use them only when they help the learner.
- **Technical details are available on demand**, in tooltips, or through the API for developers.

Do not turn a lab into a technical dashboard:
- When metrics help, show only a few compact ones.
- Show only those relevant to the selected option.
- Document their formulas in the lab spec.

When comparing runs:
- Use neutral differences.
- Never label a change as better or worse.
- Warn when the inputs differ.

The backend may return more metrics than the UI shows. Do not show request/response JSON in the UI. Keep algorithms in backend. Do not present mock data as measured. `LabLayout` labels simulations (`resultKind="simulated"`); real results have no label.

Use i18next/react-i18next for every user-facing string, including accessibility labels, error states, lessons and experiments. Maintain matching keys in en-US and pt-BR namespaces. Persist language choice and preserve experiment state when switching. Localize presentation only, never mutate raw data. Follow CLAUDE.md internationalization requirements.

Add new labs to `src/frontend/src/app/labs.ts`; the home card (one link as a whole) and the side menu entry are generated from it.
