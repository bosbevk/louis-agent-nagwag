# 6. Runtime view

![A camera's event is written down by the siren's board, filtered, judged by the agent in two turns, and the siren sounds on the agent's order](diagrams/06-runtime-view.svg)

> This page describes the design the plan approved on 5 December 2026. Almost none of it is built yet: so far the device service offers a camera's tools, its sensors', its speaker's and its lights', hands a picture over as a link, and the camera's own controller switches the lights for a dark scene, as [its page](../projects/Nagwag.Devices.Service.md) tells. As each part is built, its page here is checked against the code and this note goes.

The picture follows one event on a night when everything works. The words below follow the same path, and then the ways it can go wrong.

## The main path

A camera's own wake rule is met: by default its radar and its PIR (the heat switch, not the thermal sensor) both notice something, and a setting lets either one do. Today that setting is not built, and either one alone wakes the camera. The camera publishes an event: a few facts, no picture, its own id, and the time after which it no longer counts.

The siren's board writes the event down before it answers, so the camera's one answer means received and written down ([record 0009](../adr/0009-an-event-is-written-down-before-it-is-answered.md)). With the event it writes a deadline: how many seconds the agent has. Then the filter in code decides whether the event passes.

The agent wakes with the event as its message. In its first turn it can only look. It asks the camera for a picture and gets back a short reference, and a reading tool turns the picture into a typed record. The picture itself never enters the conversation, which keeps a night cheap. The agent returns a typed verdict.

A verdict of a person over the gate is an order to sound the siren ([record 0014](../adr/0014-only-the-sirens-board-switches-the-house-siren.md)). The siren's board checks that the area is armed and that none of its own limits is reached, and it writes down which sensors noticed something. It never refuses the order because none did ([record 0006](../adr/0006-what-nagwag-may-do-alone.md)). The board saves that it intends to sound the alarm, switches the relay, and saves that too. The agent's second turn opens with the rule for the level the board settled on, and there it lights, speaks and sends its message. When what it sees gets worse, it may order the siren there too.

The board sends the camera a final word. Until a final word arrives, the camera keeps asking, and if none comes in time it sounds its own alarm.

While a visit lasts, the camera may turn itself to keep the person in its picture, by the direction its one tracking radar gives and by its last picture, until a caller aims it or the state ends. A direction says where to look, never who is there. Once a picture has found a person, only a picture ends the visit: a quiet radar or heat sensor never does. The person is out of sight when clear pictures of the last place, of both sides and of every place the radar points to show nobody, twice, and the visit then ends as out of sight, with where and when they were last seen. Too dark, no answer or a camera that can't turn is not out of sight, so the camera holds the visit for a set time, goes back to watching and says that it doesn't know whether they left. Neither ending says nobody is there, and neither ends an alarm ([record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md)). Today the camera still ends a visit when its presence is gone, and nothing turns it towards a person or ends a visit by a picture yet. By itself it only sweeps in Watching and turns home in Recovery.

## When something is missing

| What is missing | What happens |
| --- | --- |
| The model, or the internet | The agent's host says "cannot judge", or says nothing. At the deadline the board wakes the house |
| The picture is too dark to tell, after the Eye has tried its own light and looked again, or can't | It counts as "cannot judge", and in an armed area the siren sounds, as long as the setting on the siren's board is on. With it off, Louis gets a message that the Eye couldn't see, and the siren does not sound for that answer. Only Louis turns it off, never while an area is armed and never during an event ([record 0006](../adr/0006-what-nagwag-may-do-alone.md), [record 0014](../adr/0014-only-the-sirens-board-switches-the-house-siren.md)). Not built yet |
| The camera is too warm | It takes fewer pictures, at its slowest about one every ten seconds, keeps pointing where its radar last saw the person, and tells Louis. At its limit it takes no more pictures, and that is a fault ([record 0006](../adr/0006-what-nagwag-may-do-alone.md)). A part's own protection comes first: a turning motor that is too warm to turn, or whose warmth can't be read, holds where it is until a reading shows it cool, and then turns again only for a new request. Until then the camera can't follow, and that never means that nobody is there either ([record 0004](../adr/0004-a-devices-limits-live-in-the-device.md), [record 0006](../adr/0006-what-nagwag-may-do-alone.md)). Only the pictures stop: a camera in Fault holds its head still, keeps sensing with every healthy part and keeps making events ([record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md)). Slowed or stopped, a missing picture never means that nobody is there. In an armed area, when an event arrives and passes the filter, and the brain says it cannot judge or is silent at the deadline, the board starts the siren ([record 0014](../adr/0014-only-the-sirens-board-switches-the-house-siren.md)). What is missed between two pictures, and an event that never arrives, are outside this. Not built yet: N2.10 |
| The main board | The same. The board cannot tell a dead board from a slow model, and needs no way to |
| A sensor that noticed anything, behind "a person over the gate" | The siren sounds, and the record says which sensors noticed something, if any. After a set number of orders in one night for events in which no sensor noticed anything, the board refuses the next one. Every event the filter passes has a sensor that noticed something, so that number seldom holds an order back ([record 0014](../adr/0014-only-the-sirens-board-switches-the-house-siren.md)) |
| Two clear pictures, read apart, behind "an animal" or "nothing" in an armed area | "Nothing" never leaves an armed area asleep: the board wakes the house, and the household is asked. The radar and the PIR show only that something moves, so "an animal" leaves it asleep only when all of this holds. The radar works and counts, gives a direction, noticed something and was never following as many things as it can at once. Every place it pointed to, and the PIR's whole field as fitted once the PIR noticed something or while its reading can't be counted, is in two clear pictures a few seconds apart. Every picture the camera reported taking is read alone, each reading is clear, none shows a person, and the animal shows in two. No working thermal sensor, the one in the ball, sees a person. The siren's board checks the camera's part of that in its own code, from the camera's own report and never the brain's word, and movement after the last picture is a new event. Pictures deciding is a setting on the siren's board, on once Louis's set-up writes it, and off while it is missing or can't be read. With it off, every animal a sensor notices wakes the house ([record 0006](../adr/0006-what-nagwag-may-do-alone.md), [record 0014](../adr/0014-only-the-sirens-board-switches-the-house-siren.md)). Not built yet |
| The siren's board's settings, as on a first start, after a reset or when the file is lost or damaged | Every setting that can make the board wake the house less takes the value that wakes the house, and the board says so. Pictures no longer decide "an animal", so every animal a sensor notices wakes the house, and "too dark to tell" sounds the siren in an armed area. Louis's set-up writes the settings again, never while an area is armed and never during an event. Each event keeps the values it was written down with ([record 0006](../adr/0006-what-nagwag-may-do-alone.md), [record 0014](../adr/0014-only-the-sirens-board-switches-the-house-siren.md)). Not built yet |
| Arming: the area is disarmed | The siren stays silent, and the brain sends a message instead |
| The siren's board restarts | It reads its record and finishes every event that was written down and has not expired |
| Power is cut in the moment of sounding | After the restart the siren sounds again for its bounded time, and the record says the first try is uncertain. What happens when the power stays off longer than the event's life is an open question for Louis |
| The siren's board itself | The camera hears no answer, sends again, and then sounds its own alarm |
| The household is asked and does not answer | A second clock runs out, and the board moves the incident up a level |

## When the main board stops, and a backup unit takes over

This part is proposed and not settled. It is planned in child 9.1.

A heartbeat that stops does not prove the main brain is dead. It may only be cut off, and then two brains could act at once. So the right to act as the brain is a lease that the siren's board gives out, for a short time, to one brain at a time. Each lease carries a number that only goes up. The brain that holds the lease renews it before it runs out. If it does not, the board gives the next lease, with the next number, to the backup.

Every verdict and every command carries its lease number. The siren's board and each device remember the highest number they have seen and refuse anything that carries a lower one. So a main brain that comes back from a pause is refused until it asks for a lease again. Two things are still open in the plan: the board must refuse to give a lease when it cannot trust its clock, and a device that was cut off must learn the newest number before it obeys anyone.

## Arming

Arming and disarming go straight to the siren's board, from the keypad on the disc or from the app, and never through the agent ([record 0011](../adr/0011-arming-never-needs-the-main-board.md)). The board announces each area's state as a message the broker keeps, so a camera that connects late still learns it.

---
[Architecture](README.md) · Previous: [Building block view](05-building-block-view.md) · Next: [Deployment view](07-deployment-view.md)
