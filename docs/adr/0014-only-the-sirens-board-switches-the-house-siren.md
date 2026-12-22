# 0014. Only the siren's board switches the house siren

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (Proposed by the investigation of 5 December 2026, and accepted by Louis that evening with "Accept it") · **Amended:** 2026-12-16, the brain orders the house siren and the board carries it out, on Louis's words "the brain must be able to sound the siren itself" and "main actor is the AI", and his pick "Brain orders, board obeys"; 2026-12-21, "too dark to tell" is one of the ways the brain says it cannot judge, with a setting (Louis, 21 December 2026, "yes to both rules and the siren setting, finish unattended"); 2026-12-22, record 0006 says what counts as the sensors showing a person while no thermal sensor works (Louis, 22 December 2026, "yes to all three, finish unattended")

![0014 at a glance: The brain orders the house siren, and the siren's board alone switches it, starts it by itself when the brain can't, and limits how long and how often it sounds](diagrams/0014-only-the-sirens-board-switches-the-house-siren.svg)

## Context

Records 0005, 0006 and 0009 each say something about one event, and none said who holds it between the camera's report and the siren. An internal review of the plan called that its largest gap. If the agent switches the siren through a tool, then a crashed program, a slow model and a dead internet each need their own way of being noticed.

## Decision

- **The siren's board owns every event until its final word.** When it writes an event down it also writes a deadline: the seconds the agent has to give its verdict.
- **The brain orders the house siren, and the board carries it out.** A verdict of "a person over the gate" is an order. After its verdict the brain may also order the siren with a tool of its own, when what it sees gets worse. Each order is a message that names its event, on a topic only the brain may write. The board never refuses one because its own sensors disagree.
- **The board also starts the siren by itself**, in an armed area: when an event passed the filter and the brain is silent at the deadline or says it cannot judge, and when the brain says "an animal" or "nothing" while the sensors show a person. What counts as the sensors showing a person while no thermal sensor works is in [record 0006](0006-what-nagwag-may-do-alone.md).
- **"Too dark to tell" is one of the ways the brain says it cannot judge, and the only one with a setting.** The board keeps the setting, on by default and on when it can't be read. With it off, the board doesn't start the siren for that answer, and Louis gets a message instead. It changes nothing else: a brain that is silent at the deadline, a model that can't be reached or a lost internet still wakes the house. Not built yet: the siren's board and this setting are N4's, and the "too dark" answer itself is N2.5's. This follows [record 0006](0006-what-nagwag-may-do-alone.md).
- **Either may start it, and neither may stop the other.** The brain has no way to silence the siren. Only a person or the board's time limit ends it.
- **A disarmed area stays silent.** The brain sends a message instead. A fault counts as armed, by [record 0010](0010-the-sirens-board-owns-the-armed-state.md).
- **The board refuses an order only by rules in its own code:** the area is not armed, the sender is not proved, the lease is old, the order has expired, the siren is resting, or the night's number of orders that no sensor backed is used up. That number never holds back a case the board starts itself. The numbers are Louis's to set.
- **Silence by the deadline means nobody could judge.** Record 0005 then applies, and the house is woken.
- **The board serves no tools.** The brain's siren tool is the brain's own, and it only sends the order. The camera's own alarm stays a tool of the agent.

## What it costs

A model that is fooled can wake the house for nothing, and the board's limits are what keep that bounded. A real order can be refused too, once the night's number is used up with no sensor behind it. In return the one who judges can act at once. One small program that can be read in an afternoon still holds the switch and the limits, and still wakes the house when the brain cannot.

The deadline is one number to set, above how long a first turn takes, which is measured when the nights are replayed.

## Links

- [The plan, *How the agent and the siren's board share one event*](../plans/nagwag-plan.md#how-the-agent-and-the-sirens-board-share-one-event)
- [Record 0005](0005-a-filter-in-code-then-the-agent-judges.md)
- [Record 0009](0009-an-event-is-written-down-before-it-is-answered.md)
- [Record 0017](0017-the-camera-keeps-its-own-operating-state.md), the camera's own operating state apart from the farm's safety state
- [Record 0006](0006-what-nagwag-may-do-alone.md), which says when "too dark to tell" counts as "cannot judge", and what counts as the sensors showing a person while no thermal sensor works

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
