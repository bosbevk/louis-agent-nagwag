# 0005. A filter in code, then the agent judges, and with no model every passed event wakes the house

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (Louis's picks 5 and 6 of 5 December 2026)

![0005 at a glance: Code filters every event first, the agent judges each one that passes, and while no model can be reached every event that passes wakes the house](diagrams/0005-a-filter-in-code-then-the-agent-judges.svg)

## Context

A camera notices a great deal at night: a cat, a branch, rain on the radar. Asking a model about every one of them costs money and time, and most need no judgement at all. But a rule in code cannot tell a man waiting at the gate from a man climbing over it.

And the model is on the internet. A farm's internet goes down, and someone who means harm can make it go down.

## Decision

- **A filter in code runs first.** It reads the sensors' own numbers and drops what cannot be a person in an armed area. It runs on the siren's board, with no model.
- **The agent judges every event that passes.** Nothing that passed the filter is dropped without the agent looking.
- **With no model, every passed event wakes the house.** While the model cannot be reached, or cannot answer in time, the siren's board treats a passed event as one nobody could judge, and wakes the house. In doubt, the house is woken.

## What it costs

With the internet gone the house is woken more often than the agent would wake it. How much more is measured when the nights are replayed.

The filter must never be the clever part. Whatever it drops is never seen by the agent, so each morning's read of what it refused is how a miss is found.

## Links

- [The plan, *With the internet gone*](../plans/nagwag-plan.md#with-the-internet-gone)
- [Record 0006, what Nagwag may do alone](0006-what-nagwag-may-do-alone.md)

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
