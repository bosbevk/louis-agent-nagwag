# 0006. What Nagwag may do alone: two turns, and a verdict the sensors must back

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (Louis's pick 7 of 5 December 2026, with his addition after an outside review the same day)

![0006 at a glance: At the gate Nagwag lights, speaks and asks; over the gate it sounds the siren and wakes the house, in two turns, and only when the sensors back the model's verdict](diagrams/0006-what-nagwag-may-do-alone.svg)

## Context

An agent that may sound a siren on its own word is dangerous in both directions. Too eager, and it wakes the house for a visitor. Too easily fooled, and a sign held up to the camera talks it into anything, or out of everything.

The framework's approval policy answers one question for each tool: run, ask or refuse. It reads the tool's effect and who the chat runs as. It does not know what the camera just saw.

## Decision

- **Two levels.** A person at the gate gets light, a spoken question and a message to Louis that asks what to do. A person over the gate gets the siren, the house woken and a message at once.
- **Two turns.** In the first turn the agent can only look, and it returns a typed verdict that code checks. The second turn opens with the rule for the level that the check settled on, and only there can the agent act.
- **The sensors must back the verdict.** The rule for a person over the gate opens only when radar and thermal on that camera also show a person in the armed area. If they do not, the house is woken and Louis is asked.

## What it costs

Two turns cost a second model call for every event that needs action, and some seconds.

The verdict is a typed record, so a change to what the agent may conclude is a change to code that is reviewed.

The model's word alone never opens the strongest rule. That holds against a fooled model, and it means a failed sensor makes Nagwag ask more often.

## Links

- [The framework's ADR 0138, a call waits for a person](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0138-a-call-waits-for-a-person-bound-to-its-answer.md)
- [The plan, *What the framework gains*](../plans/nagwag-plan.md#what-the-framework-gains)

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
