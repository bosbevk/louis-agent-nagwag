# 7. Deployment view

![The wall disc with its two boards, the camera and the outside disc on the home's network, and the model, the relay and a phone outside it](diagrams/07-deployment-view.svg)

> This page describes the design the plan approved on 5 December 2026. Only a first part of it is built yet, and [the projects](../projects/README.md) say which projects hold code. As each part is built, its page here is checked against the code and this note goes.

**The wall disc** hangs indoors and holds two boards. The main board is drawn as a Raspberry Pi 5 in [how it is built](../plans/nagwag-implementation.md), and by Louis's pick it is chosen for good only after the brain's memory is measured. For parts 1 to 6 the brain runs on his PC. The main board runs `Nagwag.Brain`, and has the display, the microphone and the speaker. It also runs `Nagwag.Devices.Service`, which offers those three to the agent as tools. Which of the two boards drives the light ring is open, under item 9 of the plan's *Waiting for you*. The Raspberry Pi Zero 2 W beside it runs `Nagwag.SirenBoard`, and has the siren, its relay and the keypad wired to it. The two share a box and nothing else that matters: the small board keeps working when the big one has stopped.

**A camera, Nagwag: Eye,** hangs outside. It has a Raspberry Pi Zero 2 WH inside that runs `Nagwag.Devices.Service`. Its white light is one ordinary light in its moving ball, and a strong light on top of its own body is added last as N7.10. Neither is built, and the code still has the infrared lights' driver. No separate spotlight unit hangs beside it. **The outside disc** has a Raspberry Pi Zero 2 W and runs `Nagwag.Adapter` for a wired detector or lamp. A network camera you already own needs no box, because its gateway runs in the brain.

**The home's own network** carries everything between them. A tool call is HTTPS. An event is MQTT 5 over an encrypted link. Waking the house needs this network and never the internet.

**Outside the home** are the model, which the main board calls, and the relay in Louis's Azure, which both boards dial out to. A phone away from home meets them at the relay. At home the app speaks to the boards directly.

## The backup unit

A site may have a backup unit: a camera unit built with a bigger board than the Pi Zero, hanging outside. It runs `Nagwag.Devices.Service` like any camera, and `Nagwag.Brain` as well, which stays idle until it holds the lease. It has its own name and key at the broker, signs its tokens with a key of its own, and has its own model key with a small budget for a day, so each can be taken away on its own if the unit is stolen. It is not in the picture above, because it comes after Nagwag is up at Louis's home, as child 9.1 of the plan.

The backup covers a main board or an agent that has stopped while the siren's board is alive. Whether it should also cover a dead wall disc is open, under item 5 of the plan's *Waiting for you*, because that needs a second broker.

## How a program gets onto a board

Each program that runs on a board is published for Linux on ARM64 and runs as a service under systemd, Linux's service manager. The siren's board restarts itself in three layers ([record 0012](../adr/0012-the-sirens-board-restarts-itself-in-three-layers.md)). The relay runs in Azure and the app on a phone. How a new version reaches a board that hangs on a wall is planned with part 6 and is not settled.

## Secrets

A device's key, the list of devices on the siren's board and the model's key are never in this repository. Where each is kept on its board is settled in the part that builds it.

---
[Architecture](README.md) · Previous: [Runtime view](06-runtime-view.md) · Next: [Crosscutting concepts](08-crosscutting-concepts.md)
