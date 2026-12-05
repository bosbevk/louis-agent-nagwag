# 11. Risks and technical debt

![Four of the risks: the pace, the small boards, the first real night and a dead wall disc](diagrams/11-risks-and-technical-debt.svg)

> This page describes the design the plan approved on 5 December 2026. None of it is built yet. As each part is built, its page here is checked against the code and this note goes.

These are the risks the plan names. Each says how it would show early. The full list, with the ones about the market and the law, is in [the plan](../plans/nagwag-plan.md#what-can-go-wrong).

**The pace.** At one reviewed step every day, the bench demo is on 28 February 2027 and Nagwag is up at Louis's home about 12 April at the earliest. A week without steps moves both dates by a week.

**The small boards.** A C# device service beside a camera, and a broker with its record, each have to fit in 512 MB. Each is measured in the first step of its part, and the plan stops there for a new pick if it does not fit.

**The first real night.** Radar and heat sensors outdoors are what a pretend device knows least about. That is why the last part before it counts as up is seven real nights.

**The model's cost and speed.** Neither is known until real pictures are replayed. The deadline in the siren's board depends on the speed.

**The framework's own queue.** Nagwag needs the framework's MCP client, F36, which is not built. It is part 1 of the plan and is built in the framework's repository.

**A dead wall disc.** The broker runs on the siren's board. If the whole disc is dead, no event arrives anywhere, and what is left is each camera's own alarm. Covering that needs a second broker, which is a question for Louis and has no pick.

**The board's clock.** A Raspberry Pi Zero 2 W has no clock that keeps time with its power off. A small clock module with a battery is proposed and not bought.

## Debt

There is no code, so there is no debt in code. The debt today is in the docs: `docs/build.md` on the main branch still describes an earlier design with two units, and the fourteen questions under the plan's [Waiting for you](../plans/nagwag-plan.md#waiting-for-you) are open.

---
[Architecture](README.md) · Previous: [Quality requirements](10-quality-requirements.md) · Next: [Glossary](12-glossary.md)
