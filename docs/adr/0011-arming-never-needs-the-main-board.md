# 0011. Arming never needs the main board: a keypad and the app go straight to the siren's board

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (Louis's pick 17 of 5 December 2026, after an investigation)

![0011 at a glance: A keypad wired to the siren's board and the app, speaking straight to that board, both arm and disarm with the main board down](diagrams/0011-arming-never-needs-the-main-board.svg)

## Context

The siren's board keeps the house safe when the main board has stopped. But a siren you cannot switch off, or a farm you cannot arm, because the bigger board is down, is no good to anyone at two in the morning.

The display cannot be the way, because it hangs on the main board.

## Decision

- **A keypad on the wall disc is wired to the siren's board.** A code typed there is checked on that board. It needs no phone, no network and no main board.
- **The app always sends arm and disarm straight to the siren's board.** It is one more caller with its own name and key, and the right to arm. Nothing changes for the app when the main board stops.

## What it costs

A keypad is one more part on the disc's face, with rules for its code. Its kind, its place and those rules are settled when its parts are planned.

The app holds a key that can disarm a farm, so how the phone keeps that key matters, and so does taking a lost phone out.

## Links

- [Record 0008, a device proves itself](0008-a-device-proves-itself-with-its-own-name-and-key.md)
- [Record 0010, the armed state](0010-the-sirens-board-owns-the-armed-state.md)

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
