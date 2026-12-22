# 2. Constraints

![Three standing rules, the framework's rules and the limits of small boards](diagrams/02-constraints.svg)

> This page describes the design the plan approved on 5 December 2026. Only a first part of it is built yet, and [the projects](../projects/README.md) say which projects hold code. As each part is built, its page here is checked against the code and this note goes.

Three rules stood before the design did, and [record 0001](../adr/0001-three-standing-rules.md) holds them: all the code we write is C#, every part is printed at home or bought in South Africa, and every device tool has a pretend twin.

**The framework.** Nagwag is an app on louis-agent, so it follows the framework's own decisions: the agent is an identity, what it can do is a pack, a host is composed through one builder, and nothing is backward compatible before a sale. Nagwag's docs write "the framework's ADR" before such a number, with a link.

**The boards.** The brain's board is planned as a Raspberry Pi 5, and is chosen for good after its memory is measured. A camera, the outside disc and the siren's board are each a Raspberry Pi Zero 2 W, with 512 MB of memory. Whether a C# device service fits beside a camera in that, and whether the broker fits on the siren's board, is measured in the first step of the part that builds each. The plan stops there for a new pick if it does not fit.

**The law.** South Africa's rules on security services, radio equipment, cameras and microphones reach what Nagwag may do and say. What was read is in [the plan](../plans/nagwag-plan.md#the-market-and-the-rules). It is not legal advice, and a lawyer's reading is still owed.

**Money.** Nothing is bought without Louis's yes, and a run that calls a paid model is asked for first.

---
[Architecture](README.md) · Previous: [Introduction and goals](01-introduction-and-goals.md) · Next: [Context and scope](03-context-and-scope.md)
