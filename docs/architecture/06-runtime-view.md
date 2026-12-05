# 6. Runtime view

![A camera's event is written down by the siren's board, filtered, judged by the agent in two turns, checked against the sensors, and the siren sounds](diagrams/06-runtime-view.svg)

> This page describes the design the plan approved on 5 December 2026. None of it is built yet. As each part is built, its page here is checked against the code and this note goes.

The picture follows one event on a night when everything works. The words below follow the same path, and then the ways it can go wrong.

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
| Power is cut in the moment of sounding | After the restart the siren sounds again for its bounded time, and the record says the first try is uncertain |
| The siren's board itself | The camera hears no answer, sends again, and then sounds its own alarm |
| The household is asked and does not answer | A second clock runs out, and the board moves the incident up a level |

## Arming

Arming and disarming go straight to the siren's board, from the keypad on the disc or from the app, and never through the agent ([record 0011](../adr/0011-arming-never-needs-the-main-board.md)). The board announces each area's state as a message the broker keeps, so a camera that connects late still learns it.

---
[Architecture](README.md) · Previous: [Building block view](05-building-block-view.md) · Next: [Deployment view](07-deployment-view.md)
