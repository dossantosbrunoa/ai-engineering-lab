# Lab template

## Status

Pending.

## Prerequisites

Concepts and earlier labs the learner needs. The lab must not require knowledge from later labs (CLAUDE.md "Technical research and references").

Pending.

## Subtitle (beginner UI copy)

One sentence right below the lab title: the practical question the lab answers, in plain words. It comes before the About text, so it must not use terms that only the About text explains.

- en-US: Pending.
- pt-BR: Pending.

## About this lab (beginner UI copy)

Introductory text ("About this lab" / "Sobre este lab", used only as the accessible name): right below the subtitle, no visible heading, no card, continuous text in three parts, no subheadings, no optional extra block. It may include figures; CLAUDE.md lists their requirements. For each figure, describe its content, the source of its values and the tests that check them.

1. Introduction: why the lab is useful, its goal and what the concept is; then, if the lab compares alternatives, one bullet per alternative with its name in bold (same as the Configuration label) and its pros and cons. Settings of one alternative, and any figure about it, go inside its bullet.
2. Use in the flow: a concrete example of where it happens in an AI application, which sources it applies to, and which later steps are covered by later labs.
3. Conclusion: trade-off, what to try in the lab, what the lab cannot prove; when useful, what is still missing and what the next lab covers, without suggesting a dependency that does not exist.

- en-US: Pending.
- pt-BR: Pending.

## Scope

Pending.

## Inputs and parameters

Pending.

## Outputs and visualizations

One **Experiment** card with every element of the experiment (input, settings shown only when they apply, run button, results, states). The summary, metrics and comparison between runs are optional: include them only when they help the learner. Only simulations have a label. The About text can explain the units and how to read the values. Prefer one visual result over several views of the same data; per-item data and explanations go in tooltips. All text (subtitle, About text, both cards, tooltips) uses the body size; only headings and highlighted metric values are larger.

Educational principle:
- the main visualization teaches the concept;
- any metrics help to understand the trade-offs of each option;
- technical details are available on demand.

Avoid a technical dashboard:
- if there are metrics, list the few shown, which options each applies to, and its formula;
- give a plain-language explanation of each metric for its tooltip;
- any comparison between runs uses neutral differences (never "better/worse") and warns when the inputs differ.

Pending.

## API and architecture

Pending. Include:

- the endpoints, with their requests, responses and stable error codes;
- the backend classes, following "Backend architecture" in `CLAUDE.md` ([ADR-022](../decisions/ADR-022.md)), and the existing capabilities that the lab uses:

| Project and folder | Class | Responsibility (one sentence) | Interface | Lifetime |
|---|---|---|---|---|
| Domain, `<Concept>/` | | | — | static or data |
| Application, `UseCases/<Lab>/` | `<Operation>UseCase` | | none | Scoped |
| Infrastructure, `<Resource>/` | | | `I<Class>`, in Application | |
| Api, `Features/<Lab>/` | `<Lab>Endpoints`, `<Lab>Contracts` | | — | static or data |

- a concrete reason for any other interface, new package or exception to the rules.

## Acceptance criteria

Pending.

## Tests

Pending.

## Limitations

Pending.

## Under the Hood

Backend files and functions that implement the algorithm (no frontend files, no request/response JSON in the UI).

Pending.

## Sources

Sources actually consulted, following CLAUDE.md "Technical research and references" (Microsoft Learn first). For each: title, URL, date checked and what it supports. Also say which parts of the lab are established concepts, which are simplified educational implementations and which are project decisions.

Pending.

## Localization checklist
- Both languages include labels, the subtitle and About text, the experiment and errors.
- Matching translation keys; locale-aware display; raw data unchanged.
- Language switch, persistence and state preservation verified.
