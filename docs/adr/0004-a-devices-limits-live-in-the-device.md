# 0004. A device's limits live in the device service, never in the model

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (From the device contract of Rev L, Louis's earlier design files. Accepted by Louis on 5 December 2026: "The model requests; the device enforces.")

![0004 at a glance: A limit on what a device may do is checked by code in the device itself, and a request past it is refused with its reason](diagrams/0004-a-devices-limits-live-in-the-device.svg)

## Context

A spotlight gets hot. A siren may only sound for so long. An eye can only turn so far. A model can be told these limits in its prompt, and it will keep them most of the time. That is not good enough for a part that can overheat or wake a neighbourhood, and a model can also be talked into things by what a camera sees.

The framework's own rule is the same idea: where code can hold a rule better than a prompt, code holds it.

## Decision

Louis, 5 December 2026: "A device must enforce its own physical and operational limits. The AI model may request an action, but the device decides whether that request is valid and safe." And: "A device must never depend on the AI remembering its safety limits."

- **Each tool checks its own limits, in the device.** How long the siren or the alarm may sound, how bright and how hot the light may run, how far the eye may turn: each is a number in the device service, checked on every call.
- **A request past a limit is refused with its reason.** The agent reads the refusal like any other tool result and can try something else.
- **A device protects itself when it is alone.** The spotlight goes dark when its link drops, and its temperature limit cuts in whoever asked.

## What it costs

A limit that should change needs a new build of the device service, not a new sentence in a prompt. That is the point: nobody changes it by accident, and no picture of a sign can.

The pretend devices must hold the same limits as the real ones, or a night that passes on a laptop proves nothing.

## Links

- [The framework's ADR 0080, a tool when it improves the prompt](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0080-a-tool-when-it-improves-the-prompt.md)
- [The plan, *The device tools and their emulators*](../plans/nagwag-plan.md#the-device-tools-and-their-emulators)

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
