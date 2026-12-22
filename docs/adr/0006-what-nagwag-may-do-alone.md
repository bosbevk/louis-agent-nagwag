# 0006. What Nagwag may do alone: two turns, and sensors that can only wake the house

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (Louis's pick 7 of 5 December 2026, with his addition after an outside review the same day) · **Amended:** 2026-12-16, the sensors no longer have to back a verdict that wakes the house, only one that would leave it asleep, on Louis's words "the brain must be able to sound the siren itself" and his pick "Brain orders, board obeys"; 2026-12-21, looking includes turning the camera and its own light, "too dark to tell" is its own answer, and a change that makes the Eye notice less takes Louis's yes (Louis, 21 December 2026, "yes to all five", the record words as one set); 2026-12-21, "too dark to tell" counts as "cannot judge", and sounds the siren in an armed area unless Louis turns that setting off (Louis, 21 December 2026, "yes to both rules and the siren setting, finish unattended"); 2026-12-21, the camera itself may notice less when it is too warm (Louis, 21 December 2026, "yes add the words to both records, finish unattended"; record 0017 needed no change); 2026-12-22, while no thermal sensor works, "an animal" leaves an armed area asleep only on two clear pictures, as a setting on the siren's board, and a part's own protection comes before the warm camera's turning (Louis, 22 December 2026, "yes to all three, finish unattended")

![0006 at a glance: At the gate Nagwag lights, speaks and asks; over the gate it sounds the siren and wakes the house, in two turns, and the sensors can wake the house but never keep it asleep](diagrams/0006-what-nagwag-may-do-alone.svg)

## Context

An agent that may sound a siren on its own word is dangerous in both directions. Too eager, and it wakes the house for a visitor. Too easily fooled, and a sign held up to the camera talks it into anything, or out of everything.

The framework's approval policy answers one question for each tool: run, ask or refuse. It reads the tool's effect and who the chat runs as. It does not know what the camera just saw.

## Decision

- **Two levels.** A person at the gate gets light, a spoken question and a message to Louis that asks what to do. A person over the gate gets the siren, the house woken and a message at once.
- **Two turns.** In the first turn the agent can only look, and it returns a typed verdict that code checks. The second turn opens with the rule for the level that the check settled on, and only there can the agent act.
- **Turning the camera, and its own light in the first turn, count as looking.** The first turn may turn the camera and light the Eye's own light to see better, and it is still only looking. Not built yet: the agent's turns are not built, and today a caller may not turn the camera in Verification (N2.7 step 8) or light it in Tracking, Interaction and Alert (NCL7 step 6).
- **"Too dark to tell" is its own answer, never "nothing".** A verdict that the picture is too dark to judge is not a verdict that nobody is there. It counts as 'cannot judge', and the agent gives it only after the Eye has tried its own light and looked again, or can't. In an armed area the siren then sounds, as [record 0014](0014-only-the-sirens-board-switches-the-house-siren.md) says. That is a setting, on by default. With it off, Louis gets a message that the Eye couldn't see, never that it saw nothing. Turning it off makes Nagwag wake the house less, so only Louis does it, never while an area is armed and never during an event. Not built yet: the verdict has no such answer until N2.5, and the setting, which lives on the siren's board, is N4's.
- **A change that makes the Eye notice less takes Louis's yes.** The agent may ask for it, and it is made only on his yes, never while an area is armed and never during an event. Not built yet: settings arrive with N2.6.
- **The camera itself may notice less for one reason, also in an armed area and during an event, and no caller or AI can ask it to.** When it is too warm it takes fewer pictures, at its slowest about one every ten seconds, keeps pointing where its radar last saw the person, and tells Louis; at its limit it still stops, as a fault. That never means that nobody is there. A part's own protection, by [record 0004](0004-a-devices-limits-live-in-the-device.md), comes before this. A turning motor that is too warm to turn, or whose warmth can't be read, holds where it is, and the camera can't follow until it cools. That never means that nobody is there either. Not built yet: this is N2.10, and the turning motors come after it.
- **The sensors can wake the house, and never keep it asleep.** In an armed area, a verdict of "a person over the gate" sounds the siren whether or not radar and thermal show a person, and the record says whether they did. A verdict of "an animal" or "nothing" is accepted only when they show no person there. If they do, the house is woken and Louis is asked. While no working thermal sensor can check it, the next point says when such a verdict is accepted. How the order reaches the siren, and the few rules that can refuse it, are in [record 0014](0014-only-the-sirens-board-switches-the-house-siren.md).
- **Movement is not a person or an animal, so while no thermal sensor works, pictures decide.** The radar and the motion sensor show that something moves, never that it is a person or an animal. While no working thermal sensor can check it, "an animal" leaves the house asleep in an armed area only when the radar works and two clear pictures, a few seconds apart, each show an animal and no person, and together cover every place the radar pointed to during the event. "Nothing" never does while the radar noticed something. In every other case the house is woken. This is a setting on the siren's board, on by default and off when it can't be read. With it off, every animal the radar notices wakes the house. Only Louis changes it, never while an area is armed and never during an event. Not built yet: the verdict is N2.5's, and the setting, which lives on the siren's board, is N4's.

## What it costs

Two turns cost a second model call for every event that needs action, and some seconds.

The verdict is a typed record, so a change to what the agent may conclude is a change to code that is reviewed.

The model's word alone can open the strongest rule. A fooled model can therefore wake the house for nothing, within the board's limits, but it can never keep the house asleep while a sensor shows a person. Until a thermal sensor works, a model that is fooled twice can leave the house asleep.

## Links

- [The framework's ADR 0138, a call waits for a person](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0138-a-call-waits-for-a-person-bound-to-its-answer.md)
- [Record 0014](0014-only-the-sirens-board-switches-the-house-siren.md), which starts the siren for "cannot judge", and [record 0017](0017-the-camera-keeps-its-own-operating-state.md), the camera's own state
- [The plan, *What the framework gains*](../plans/nagwag-plan.md#what-the-framework-gains)

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
