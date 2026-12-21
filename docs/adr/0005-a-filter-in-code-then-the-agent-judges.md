# 0005. A filter in code, then the agent judges, and with no model every passed event wakes the house

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (Louis's picks 5 and 6 of 5 December 2026) · **Amended:** 2026-12-21, the filter uses the camera's own wake rule (Louis, 21 December 2026, "yes to all five", the record words as one set); 2026-12-21, a run of lone sightings finds a sensor that has died quiet (Louis, 21 December 2026, "yes add the sentence to 0005")

![0005 at a glance: Code filters every event first, the agent judges each one that passes, and while no model can be reached every event that passes wakes the house](diagrams/0005-a-filter-in-code-then-the-agent-judges.svg)

## Context

A camera notices a great deal at night: a cat, a branch, rain on the radar. Asking a model about every one of them costs money and time, and most need no judgement at all. But a rule in code cannot tell a man waiting at the gate from a man climbing over it.

And the model is on the internet. A farm's internet goes down, and someone who means harm can make it go down.

## Decision

- **A filter in code runs first.** It reads the sensors' own numbers and passes an event when that camera's wake rule is met, as the next line says. Whether an area's armed state is part of the filter or of the rule after it is open, under item 14 of the plan's *Waiting for you*. It runs on the siren's board, with no model.
- **The filter uses that camera's own wake rule.** A camera's wake rule says which of its sensors must notice before an event passes: both of them, or either. Louis, 21 December 2026: "RADAR and PIR is for waking up the agent"; "on both but it must be configurable". The default is both. A sensor that can't be trusted is left out of the rule, as [record 0017](0017-the-camera-keeps-its-own-operating-state.md) treats a sensor it can't see. A lone sighting, one sensor noticing while the other, which counts, stays quiet within the rule's window, is written down. A lone sighting proves nothing about who is there. A run of them is how a sensor that has died quiet is found, and that sensor is then left out until the two agree again. Not built yet: today either sensor alone wakes the camera, so the default is either until the wake rule becomes a setting (N2.6) and its default changes (N2.6.1), and a PIR or a radar that dies quiet still reads as healthy.
- **The agent judges every event that passes.** Nothing that passed the filter is dropped without the agent looking.
- **With no model, every passed event wakes the house.** While the model cannot be reached, the siren's board treats a passed event as one nobody could judge, and wakes the house. In doubt, the house is woken.

## What it costs

With the internet gone the house is woken more often than the agent would wake it. How much more is measured when the nights are replayed.

The filter must never be the clever part. Whatever it drops is never seen by the agent, so each morning's read of what it refused is how a miss is found.

[Record 0014](0014-only-the-sirens-board-switches-the-house-siren.md) adds a deadline, so that an agent that does not answer in time counts the same as a model that cannot be reached. It also lists when the board wakes the house while the brain is awake.

## What is proposed against it

The plan's section *One visitor is one incident* proposes to gather the events of one visitor in one area into an incident. The agent would be woken once when the incident opens, and again only when a new event shows more than the incident has seen. That is cheaper, and it is a different rule from "the agent judges every event that passes". It came from an investigation and not from a pick, so it is not part of this record. Until Louis says yes to it, every passed event is judged. If he does, this record is amended to say that grouping may stop a repeat and never a rise in level, with the three replayed nights that prove it.

## Links

- [The plan, *With the internet gone*](../plans/nagwag-plan.md#with-the-internet-gone)
- [Record 0006, what Nagwag may do alone](0006-what-nagwag-may-do-alone.md)

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
