# 6. Runtime view

![A camera's event is written down by the siren's board, filtered, judged by the agent in two turns, checked against the sensors, and the siren sounds](diagrams/06-runtime-view.svg)

> This page describes the design the plan approved on 5 December 2026. None of it is built yet. As each part is built, its page here is checked against the code and this note goes.

The picture follows one event on a night when everything works. The words below follow the same path, and then the ways it can go wrong.

That the agent only advises and the siren's board alone switches the house siren is [record 0014](../adr/0014-only-the-sirens-board-switches-the-house-siren.md), which is proposed and waits for Louis's yes. These pages describe the design with it, because the plan does. If he says no, the pages that lean on it change with the record.

## The main path

A camera's radar and heat sensor agree that something moved. The camera publishes an event: a few facts, no picture, its own id, and the time after which it no longer counts.

The siren's board writes the event down before it answers, so the camera's one answer means received and written down ([record 0009](../adr/0009-an-event-is-written-down-before-it-is-answered.md)). With the event it writes a deadline: how many seconds the agent has. Then the filter in code decides whether the event passes.

The agent wakes with the event as its message. In its first turn it can only look. It asks the camera for a picture and gets back a short reference, and a reading tool turns the picture into a typed record. The picture itself never enters the conversation, which keeps a night cheap. The agent returns a typed verdict.

The siren's board checks the verdict against the camera's own readings and the armed state of that area. Only when radar and thermal also show a person does the rule for a person over the gate open ([record 0006](../adr/0006-what-nagwag-may-do-alone.md)). The board saves that it intends to sound the alarm, switches the relay, and saves that too. The agent's second turn opens with the rule for the level the board settled on, and there it lights, speaks and sends its message.

The board sends the camera a final word. Until a final word arrives, the camera keeps asking, and if none comes in time it sounds its own alarm.

## When something is missing

| What is missing | What happens |
| --- | --- |
| The model, or the internet | The agent's host says "cannot judge", or says nothing. At the deadline the board wakes the house |
| The main board | The same. The board cannot tell a dead board from a slow model, and needs no way to |
| The verdict and the sensors disagree | The house is woken and the household is asked, whichever way round they disagree |
| The siren's board restarts | It reads its record and finishes every event that was written down and has not expired |
| Power is cut in the moment of sounding | After the restart the siren sounds again for its bounded time, and the record says the first try is uncertain. What happens when the power stays off longer than the event's life is an open question for Louis |
| The siren's board itself | The camera hears no answer, sends again, and then sounds its own alarm |
| The household is asked and does not answer | A second clock runs out, and the board moves the incident up a level |

## When the main board stops, and a backup unit takes over

This part is from the investigation of 5 December and is planned in part 9. It is proposed and not settled.

A heartbeat that stops does not prove the main brain is dead. It may only be cut off, and then two brains could act at once. So the right to act as the brain is a lease that the siren's board gives out, for a short time, to one brain at a time. Each lease carries a number that only goes up. The brain that holds the lease renews it before it runs out. If it does not, the board gives the next lease, with the next number, to the backup.

Every verdict and every command carries its lease number. The siren's board and each device remember the highest number they have seen and refuse anything that carries a lower one. So a main brain that comes back from a pause is refused until it asks for a lease again. Two things are still open in the plan: the board must refuse to give a lease when it cannot trust its clock, and a device that was cut off must learn the newest number before it obeys anyone.

## Arming

Arming and disarming go straight to the siren's board, from the keypad on the disc or from the app, and never through the agent ([record 0011](../adr/0011-arming-never-needs-the-main-board.md)). The board announces each area's state as a message the broker keeps, so a camera that connects late still learns it.

---
[Architecture](README.md) · Previous: [Building block view](05-building-block-view.md) · Next: [Deployment view](07-deployment-view.md)
