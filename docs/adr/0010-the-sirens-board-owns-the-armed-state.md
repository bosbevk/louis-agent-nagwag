# 0010. The siren's board owns the armed state, for each area, with a fault state and a recovery step

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (Louis's picks 15, 19, 20 and 22 of 5 December 2026, each after an investigation of three ways)

![0010 at a glance: The siren's board is the one owner of armed and disarmed, an area at a time; a file it cannot read is a fault that counts as armed; and a fault ends only by a recovery step](diagrams/0010-the-sirens-board-owns-the-armed-state.svg)

## Context

Whether the farm is armed decides whether an event wakes the house. If that fact lived on the main board, the siren's board could not know it with the main board down. If it lived in two places, the two could disagree.

People also work in the yard while the gate still needs watching. And a file on a memory card can be damaged, by a power cut or by age.

## Decision

- **One owner.** The siren's board keeps armed and disarmed in its own file and applies the rule for when no model answers. The broker passes the state's announcements on and is not where the truth is kept. The main board and the agent ask for a change and read the state.
- **Every change goes through one piece of code, one at a time.** The state survives a restart, written so that a power cut cannot leave half a file. After each save the board announces the new state with a version number and the time. Only a caller who proved who it is and has the right may arm or disarm, and a camera never can.
- **Each area on its own.** The gate and the yard are armed and disarmed apart. The keypad arms and disarms everything at once, and the app can also pick one area. The board announces the farm as armed, partly armed or disarmed.
- **A file that cannot be read is a fault, never "disarmed".** The board announces fault, which is neither armed nor disarmed. While it lasts, the board acts as if every area is armed, by a fixed rule in code. The fault shows on the light ring, the screen and the app.
- **A fault ends by a recovery step.** While in fault, a change to one area is refused with a plain message. Someone with the right recovers the whole farm in one step, armed or disarmed, from the app or the keypad, and is shown that this ends a fault. That step writes a complete file.

## What it costs

A backup unit reads the armed state from the siren's board and never puts back a copy of its own.

A damaged file means a farm that acts armed until a person recovers it. That can wake the house when nobody armed it, which is the safe way to be wrong.

A dead siren's board takes the armed state with it. Nothing in this record brings a dead board back, and [record 0012](0012-the-sirens-board-restarts-itself-in-three-layers.md) says what is done about it.

## Links

- [The plan's picks, 15, 19, 20 and 22](../plans/nagwag-plan.md#your-picks)
- [Record 0011, arming never needs the main board](0011-arming-never-needs-the-main-board.md)
- [Record 0017](0017-the-camera-keeps-its-own-operating-state.md), the camera's own operating state apart from the farm's safety state

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
