# 8. Crosscutting concepts

![Five ideas every project keeps: limits in code, knowing who calls, written down first, a pretend twin, and strangers' words as data](diagrams/08-crosscutting-concepts.svg)

> This page describes the design the plan approved on 5 December 2026. Most of it isn't built yet; the lights' heat and the device's gate, below, are, and so are the drivers for a real camera and real presence sensors. As each part is built, its page here is checked against the code and this note goes.

**A limit is held in code, at the place it protects.** How long a siren may sound and how hot a light may run are numbers in the device, checked on every call. What the agent may conclude is a typed record that code checks. A prompt asks the model to behave, and code makes sure of it.

**A light's heat is held by its driver, and that part is built.** The infrared lights' driver, in
`Nagwag.Devices.Drivers`, reads the board's temperature every sampling period in a safety loop of its own and never
waits for anyone to ask. When the board passes its trip temperature while the lights may have heated it, because they
are on or haven't yet been seen cool since they were, the driver switches them off, saves the trip and counts it, and
too many trips in their window lock the lights out until a person recommissions them. When the weather alone made
the board hot, the lights are only held off, never counted. Either way they may go on again only after the board has
read below its clearing temperature for a continuous hold, and clearing never lights them. How it works is in
[the drivers' design doc](../projects/Nagwag.Devices.Drivers.md).

**What a call may do is decided at the device, by its action, and that part is built.** The device service's gate
reads what a call asks, its action, from the tool and its arguments, never from the tool's name alone: the lights' one
tool is an *on* or an *off* by its one argument, and anything it can't read is refused. It then asks one table whether
the camera's state allows that action, and then whether the parts the action needs do their job, and only then lets the
call in. A part does its job while it is ok, and the camera's module alone also while it is degraded, so a camera that
is slowed down can still be asked. The lights' *off* is let in in every state, since it can only darken. How it works is
in
[the device service's design doc](../projects/Nagwag.Devices.Service.md#18-the-gate-a-tool-only-in-a-state-that-allows-it).

**Every caller proves who it is.** A tool call carries a short-lived token from the token server in the brain ([record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md)). A device proves itself to the broker with its own name and key, and may write only as itself ([record 0008](../adr/0008-a-device-proves-itself-with-its-own-name-and-key.md)). The brain remembers each device's certificate by its fingerprint and refuses a device that shows another.

**The siren has one switch.** The brain orders the house siren, and the siren's board alone switches it and limits it. The board also starts it by itself when the brain can't judge, says "nothing", or says "an animal" that record 0006 doesn't let leave the area asleep, and neither can stop what the other started ([record 0014](../adr/0014-only-the-sirens-board-switches-the-house-siren.md)).

**What is meant is written down before it is done.** The siren's board saves each move of an event to its file before it acts, written so that a power cut cannot leave half a file. After a restart it reads what it meant to do and finishes it.

**In doubt, the safe side is taken.** No model, no verdict in time, a verdict of "nothing there" in an armed area, "an animal" without two clear pictures of every place a sensor noticed something and of the PIR's whole view while its reading can't be counted, or without the rest of record 0006's terms, a setting the board can't find or read, a board that is unsure after a power cut: each ends with the house woken. An armed state that cannot be read counts as armed.

**Every device has a pretend twin.** The same contract, the same limits and the same tests. A difference the bench shows between the two is written down. The contract tests of the presence sensor and the camera already run on the real drivers too, each over stand-in hardware. The aim mount's run on the head's driver, over two pretend motors.

**Words from outside are meant as data.** What a camera sees on a sign and what a visitor says should reach the model as something to describe and not as an instruction. No marking can promise that for words in a picture, because the model that reads the picture reads the words with it. So guards hold when the model is fooled. "Nothing there" never leaves an armed area asleep. Each picture is read in a model call of its own, so words in one picture can't steer the reading of another, and the siren's board checks every condition of the rule in its own code, what each reading says included, leaving only the looking at each picture to a model, and takes the camera's facts from the camera's own report. The board also limits how long and how often it can sound the siren for nothing. One limit stays: a sign or a disguise that fools the model on each of two pictures can leave an armed area asleep for "an animal", until a working thermal sensor sees the person ([record 0006](../adr/0006-what-nagwag-may-do-alone.md)).

**Everything is recorded.** Every tool call is written to the record with the event that caused it, and what a night cost comes from the framework's usage ledger.

---
[Architecture](README.md) · Previous: [Deployment view](07-deployment-view.md) · Next: [Architecture decisions](09-architecture-decisions.md)
