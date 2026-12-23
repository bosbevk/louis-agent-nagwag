# 11. Risks and technical debt

![Four of the risks: the pace, the small boards, the first real night and a dead wall disc](diagrams/11-risks-and-technical-debt.svg)

> This page describes the design the plan approved on 5 December 2026. Only a first part of it is built yet, and [the projects](../projects/README.md) say which projects hold code. As each part is built, its page here is checked against the code and this note goes.

These are the risks the plan names. Each says how it would show early. The full list, with the ones about the market and the law, is in [the plan](../plans/nagwag-plan.md#what-can-go-wrong).

**The pace.** At one reviewed step every day, the bench demo is on 28 February 2027 and the seven nights at Louis's home end about 12 April at the earliest. Both dates are estimates from counting steps.

**The small boards.** A C# device service beside a camera, and a broker with its record, each have to fit in 512 MB. Each is measured in the first step of its part, and the plan stops there for a new pick if it does not fit.

**The first real night.** Radar and heat sensors outdoors are what a pretend device knows least about. That is why the last part before it counts as up is seven real nights.

**The model's cost and speed.** Neither is known until real pictures are replayed. The deadline in the siren's board depends on the speed.

**The framework's own queue.** Nagwag needs the framework's MCP client, F36. It is part 1 of the plan and is built in the framework's repository, where it now exists as the package `LouisAgent.Core.Mcp`. `Nagwag.Bench.Cli` takes that package, and no code of Nagwag's uses it yet.

**Faults nobody has designed for.** The safety promise covers the failures the runtime view lists. It does not cover a sensor that reads wrongly or a siren that switches on and stays silent, because nothing in the design notices either yet. The promise is kept that narrow until it does.

**A dead wall disc.** The broker runs on the siren's board. If the whole disc is dead, no event arrives anywhere, and what is left is each camera's own alarm. Covering that needs a second broker, which is a question for Louis and has no pick.

**The board's clock.** A Raspberry Pi Zero 2 W has no clock that keeps time with its power off. A small clock module with a battery is proposed and not bought. What the board does when that clock's battery is flat or its time is plainly wrong is not designed yet, and is Louis's to pick under items 11 and 13 of the plan's *Waiting for you*. One way would be to treat the time as untrusted, finish a saved alarm and give out no lease.

**A decided alarm and a long power cut.** Three times are not yet kept apart in the plan: how long an unhandled event counts, how long the agent has, and how long the board may still finish an alarm it had already saved. Until they are, a power cut longer than an event's life could leave a decided alarm unsounded. It waits for Louis under the plan's item 11.

**Two brains.** A backup unit can act as the brain, so a cut link must never give two brains at once. The lease in [the runtime view](06-runtime-view.md#when-the-main-board-stops-and-a-backup-unit-takes-over) is the guard, and it is not built or tested.

## Debt

Some of the debt is in the docs. `docs/build.md` still describes an earlier design with two units, and says at its top that it is superseded. The questions the plan lists under [Waiting for you](../plans/nagwag-plan.md#waiting-for-you) were not taken as picks.

---
[Architecture](README.md) · Previous: [Quality requirements](10-quality-requirements.md) · Next: [Glossary](12-glossary.md)
