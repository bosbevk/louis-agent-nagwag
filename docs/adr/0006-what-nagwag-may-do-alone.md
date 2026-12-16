# 0006. What Nagwag may do alone: two turns, and sensors that can only wake the house

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (Louis's pick 7 of 5 December 2026, with his addition after an outside review the same day) · **Amended:** 2026-12-16, the sensors no longer have to back a verdict that wakes the house, only one that would leave it asleep, on Louis's words "the brain must be able to sound the siren itself" and his pick "Brain orders, board obeys"

![0006 at a glance: At the gate Nagwag lights, speaks and asks; over the gate it sounds the siren and wakes the house, in two turns, and the sensors can wake the house but never keep it asleep](diagrams/0006-what-nagwag-may-do-alone.svg)

## Context

An agent that may sound a siren on its own word is dangerous in both directions. Too eager, and it wakes the house for a visitor. Too easily fooled, and a sign held up to the camera talks it into anything, or out of everything.

The framework's approval policy answers one question for each tool: run, ask or refuse. It reads the tool's effect and who the chat runs as. It does not know what the camera just saw.

## Decision

- **Two levels.** A person at the gate gets light, a spoken question and a message to Louis that asks what to do. A person over the gate gets the siren, the house woken and a message at once.
- **Two turns.** In the first turn the agent can only look, and it returns a typed verdict that code checks. The second turn opens with the rule for the level that the check settled on, and only there can the agent act.
- **The sensors can wake the house, and never keep it asleep.** In an armed area, a verdict of "a person over the gate" sounds the siren whether or not radar and thermal show a person, and the record says whether they did. A verdict of "an animal" or "nothing" is accepted only when they show no person there. If they do, the house is woken and Louis is asked. How the order reaches the siren, and the few rules that can refuse it, are in [record 0014](0014-only-the-sirens-board-switches-the-house-siren.md).

## What it costs

Two turns cost a second model call for every event that needs action, and some seconds.

The verdict is a typed record, so a change to what the agent may conclude is a change to code that is reviewed.

The model's word alone can open the strongest rule. A fooled model can therefore wake the house for nothing, within the board's limits, but it can never keep the house asleep while a sensor shows a person.

## Links

- [The framework's ADR 0138, a call waits for a person](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0138-a-call-waits-for-a-person-bound-to-its-answer.md)
- [The plan, *What the framework gains*](../plans/nagwag-plan.md#what-the-framework-gains)

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
