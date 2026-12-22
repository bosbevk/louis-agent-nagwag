# Architecture

![Nagwag's architecture in twelve sections, grouped as why, what and how, and how sure](diagrams/README.svg)

How Nagwag's pieces fit together: the wall disc, the cameras, the outside disc and the app, and what travels between them. The sections follow the [arc42](https://arc42.org/overview) template, as the framework's architecture does.

> This page describes the design the plan approved on 5 December 2026. Only a first part of it is built yet, and [the projects](../projects/README.md) say which projects hold code. As each part is built, its page here is checked against the code and this note goes.

| Section | What it answers |
| --- | --- |
| [1. Introduction and goals](01-introduction-and-goals.md) | What Nagwag is for and what matters most |
| [2. Constraints](02-constraints.md) | The rules set before the design |
| [3. Context and scope](03-context-and-scope.md) | What is inside Nagwag and what is around it |
| [4. Solution strategy](04-solution-strategy.md) | The four ideas that carry the design |
| [5. Building block view](05-building-block-view.md) | The projects and the board each runs on |
| [6. Runtime view](06-runtime-view.md) | One event from start to finish, and what happens when a part is missing |
| [7. Deployment view](07-deployment-view.md) | Where each program runs |
| [8. Crosscutting concepts](08-crosscutting-concepts.md) | Ideas every project keeps |
| [9. Architecture decisions](09-architecture-decisions.md) | The decision records, grouped |
| [10. Quality requirements](10-quality-requirements.md) | What good means, with a test for each |
| [11. Risks and technical debt](11-risks-and-technical-debt.md) | What could go wrong |
| [12. Glossary](12-glossary.md) | The words Nagwag uses |
| [How the parts talk](how-the-parts-talk.md) | Who talks to whom, over what, and how each knows the other |

Every picture here is drawn from a JSON file in `diagrams/` by Nagwag's own tool, `src/Nagwag.DocDiagrams`, and is never edited by hand.

The fuller story, with the research behind it and the order of the build, is in [the plan](../plans/nagwag-plan.md) and in [how it is built](../plans/nagwag-implementation.md).

---
Related: [Decisions](../adr/README.md) · [The plan](../plans/nagwag-plan.md)
