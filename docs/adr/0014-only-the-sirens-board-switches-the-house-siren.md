# 0014. Only the siren's board switches the house siren

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (Proposed by the investigation of 5 December 2026, and accepted by Louis that evening with "Accept it")

![0014 at a glance: The agent sends a verdict, and the siren's board alone decides and switches the house siren, by a deadline it owns](diagrams/0014-only-the-sirens-board-switches-the-house-siren.svg)

## Context

Records 0005, 0006 and 0009 each say something about one event, and none said who holds it between the camera's report and the siren. An internal review of the plan called that its largest gap. If the agent switches the siren through a tool, then a crashed program, a slow model and a dead internet each need their own way of being noticed.

## Decision

- **The siren's board owns every event until its final word.** When it writes an event down it also writes a deadline: the seconds the agent has to give its verdict.
- **The agent sends a verdict and never switches the house siren.** The verdict is a message that names the event, on a topic only the agent may write. The board checks it against the camera's own readings and the armed state, in both directions.
- **Silence by the deadline means nobody could judge.** Record 0005 then applies, and the house is woken.
- **The board serves no tools.** The camera's own alarm stays a tool of the agent. The siren in the wall disc does not.

## What it costs

The agent loses a tool it could have had. In return one small program that can be read in an afternoon holds the one action that must not go wrong.

The deadline is one number to set, above how long a first turn takes, which is measured when the nights are replayed.

## Links

- [The plan, *How the agent and the siren's board share one event*](../plans/nagwag-plan.md#how-the-agent-and-the-sirens-board-share-one-event)
- [Record 0005](0005-a-filter-in-code-then-the-agent-judges.md)
- [Record 0009](0009-an-event-is-written-down-before-it-is-answered.md)
- [Record 0017](0017-the-camera-keeps-its-own-operating-state.md), the camera's own operating state apart from the farm's safety state

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
