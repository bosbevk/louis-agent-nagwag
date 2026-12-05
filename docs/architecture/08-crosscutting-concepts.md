# 8. Crosscutting concepts

![Five ideas every project keeps: limits in code, knowing who calls, written down first, a pretend twin, and strangers' words as data](diagrams/08-crosscutting-concepts.svg)

> This page describes the design the plan approved on 5 December 2026. None of it is built yet. As each part is built, its page here is checked against the code and this note goes.

**A limit is held in code, at the place it protects.** How long a siren may sound and how hot a light may run are numbers in the device, checked on every call. What the agent may conclude is a typed record that code checks. A prompt asks the model to behave, and code makes sure of it.

**Every caller proves who it is.** A tool call carries a short-lived token from the token server in the brain ([record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md)). A device proves itself to the broker with its own name and key, and may write only as itself ([record 0008](../adr/0008-a-device-proves-itself-with-its-own-name-and-key.md)). The brain remembers each device's certificate by its fingerprint and refuses a device that shows another.

**What is meant is written down before it is done.** The siren's board saves each move of an event to its file before it acts, written so that a power cut cannot leave half a file. After a restart it reads what it meant to do and finishes it.

**In doubt, the house is woken.** No model, no verdict in time, a verdict the sensors do not back, a file that cannot be read, a board that is unsure after a power cut: each ends with the house woken, and none with silence.

**Every device has a pretend twin.** The same contract, the same limits and the same tests. A difference the bench shows between the two is written down.

**Words from outside are data.** What a camera sees on a sign and what a visitor says reach the model as something to describe, never as an instruction. The guard that holds when the model is fooled all the same is the check against the sensors.

**Everything is recorded.** Every tool call is written to the record with the event that caused it, and what a night cost comes from the framework's usage ledger.

---
[Architecture](README.md) · Previous: [Deployment view](07-deployment-view.md) · Next: [Architecture decisions](09-architecture-decisions.md)
