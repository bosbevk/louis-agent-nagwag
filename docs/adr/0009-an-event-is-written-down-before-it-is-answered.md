# 0009. An event is written down before it is answered, finished after a restart, and in doubt the siren sounds again

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (Louis's picks 21, 23 and 24 of 5 December 2026, after a fourth and a fifth outside review and an investigation of each)

![0009 at a glance: The siren's board saves an event before it answers the camera, finishes every saved event after a restart, and sounds again when a power cut leaves it unsure](diagrams/0009-an-event-is-written-down-before-it-is-answered.svg)

## Context

A camera sends an event and gets an acknowledgement. By the MQTT standard that only says the message arrived at the broker. It says nothing about whether anyone wrote it down or acted on it. A board can crash in between, and then the camera believes the house knows when it does not.

The worst moment is the one where the siren is about to sound. A file and a relay cannot be changed in one step, so after a power cut in that moment the board cannot know whether the siren ran.

## Decision

- **The board saves first, then answers.** MQTTnet's broker waits for our own code before it acknowledges, so our code writes the event down first. The one answer a camera gets means received and written down. If the save fails, the camera gets a refusal.
- **A camera that hears nothing sends again, and then looks after itself.** It sends the event again with the same event id, and after its tries it sounds its own alarm.
- **The board finishes what it wrote down.** After a restart it reads its record and finishes every event that was written down and still waiting, unless the event has expired, in which case it is recorded as missed.
- **The camera waits for a final word.** After "written down" it still expects one more message on its event: refused by the filter, handled with no alarm, alarm sounded, or missed. If none comes in time, it sounds its own alarm.
- **After a power cut in the moment of sounding, the siren sounds again.** If the event has not expired, the siren runs for its bounded time, and the record says the first try is uncertain.

## What it costs

One event can sound the siren twice, in that one case. An alarm is never missed because of it.

All of this holds only while the broker is our own program, which [record 0002](0002-tools-over-mcp-events-over-mqtt.md) made it.

How long a camera waits has to be measured, because the agent needs some seconds to judge.

The test for the power cut pulls the real plug. A pretend power cut does not prove a file on a real memory card.

## Links

- [The MQTT 5 standard, sections 4.3.2 and 4.4](https://docs.oasis-open.org/mqtt/mqtt/v5.0/mqtt-v5.0.html)
- [The Idempotent Receiver, Enterprise Integration Patterns](https://www.enterpriseintegrationpatterns.com/IdempotentReceiver.html)
- [The plan, *One event, start to finish*](../plans/nagwag-plan.md#one-event-start-to-finish)

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
