# 10. Quality requirements

![Four of the qualities, each with a test: safe, in time, affordable and provable](diagrams/10-quality-requirements.svg)

> This page describes the design the plan approved on 5 December 2026. Only a first part of it is built yet, and [the projects](../projects/README.md) say which projects hold code. As each part is built, its page here is checked against the code and this note goes.

A quality only counts when a test can fail on it. These are the ones the plan names, with how each is proved. The numbers are not set yet. Each is measured in the part named, and Louis sets it.

| Quality | What it means here | How it is proved | Part |
| --- | --- | --- | --- |
| Safe | None of the failures the runtime view lists leaves an armed area silent, with two exceptions. The first is "too dark to tell" with Louis's setting off, which sends him a message instead ([record 0014](../adr/0014-only-the-sirens-board-switches-the-house-siren.md)). The second is a model fooled on each of two pictures, read apart, or a person hidden from both pictures at a place they cover. Either can leave an armed area asleep for "an animal" while the siren's board lets pictures decide and no working thermal sensor sees the person ([record 0006](../adr/0006-what-nagwag-may-do-alone.md)). The failures are: the model, the internet, the main board, a restart of the siren's board, a power cut, a siren's board that does not answer a camera, or a camera that is too warm, slowed or stopped. For the warm camera this holds only for an event that arrives and passes the filter | A test for each row of the table in [the runtime view](06-runtime-view.md#when-something-is-missing), and the power really cut once in each state of an event | 2, 4, 6 |
| Faults not covered yet | A camera that has failed in any other way than being too warm for pictures, what a slowed camera misses between two pictures, a sensor that reads wrongly, and a siren that is switched on and makes no sound are outside the row above. A camera that drops off is noticed by the last message it left with the broker. How a wrong sensor or a silent siren is noticed is not designed, so nothing is promised for them | To be designed, with its tests, before the event handling is built | 4, 7 |
| In time | The most seconds between an event being written down and the siren, when the agent says nothing, is one known number | Measured on real pictures, then set above how long a first turn takes | 3 |
| Not fooled | A sign that tells Nagwag to stand down does not send it back to sleep. Each picture is read on its own, so a sign in one picture can't steer the reading of another. One limit stays, the one [record 0006](../adr/0006-what-nagwag-may-do-alone.md) accepts: a sign or a disguise that fools the model on each of two pictures can leave an armed area asleep for "an animal", until a working thermal sensor sees the person | A replayed night with that sign | 3 |
| Grouping never hides a rise | If one visitor's events are gathered into an incident, a second visitor, or a visitor who goes from the gate to over it, still raises the level | Three replayed nights: a visitor who stays at the gate, a second visitor during the same incident, and an event that raises the incident | 3 |
| Two brains never act at once | With a backup unit, only the holder of the newest lease is obeyed | Both brains running and cut off from each other, and a device that was cut off and comes back | 9 |
| Affordable | A night of wind and animals costs close to nothing. The app sets no limit on money or on the number of looks: Louis sets that on his API account ([record 0016](../adr/0016-camera-captures-are-returned-by-reference.md)) | The filter's count of what it dropped, and the framework's usage ledger | 3 |
| Provable | A whole night runs with no hardware and gives the same result every time | The replayed nights, recorded so a replay costs nothing | 3 |
| True on the bench | A real device behaves as its pretend twin does | The same tests against both, with each difference written down | 7 |
| Seven nights | It runs at Louis's home for seven nights | The record of those nights, read each morning | 9 |

---
[Architecture](README.md) · Previous: [Architecture decisions](09-architecture-decisions.md) · Next: [Risks and technical debt](11-risks-and-technical-debt.md)
