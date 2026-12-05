# 7. Deployment view

![The wall disc with its two boards, the camera, the light and the outside disc on the home's network, and the model, the relay and a phone outside it](diagrams/07-deployment-view.svg)

> This page describes the design the plan approved on 5 December 2026. None of it is built yet. As each part is built, its page here is checked against the code and this note goes.

**The wall disc** hangs indoors and holds two boards. The Raspberry Pi 5 runs `Nagwag.Brain`, and has the display, the microphone, the speaker and the light ring. The Raspberry Pi Zero 2 W beside it runs `Nagwag.SirenBoard`, and has the siren, its relay and the keypad wired to it. The two share a box and nothing else that matters: the small board keeps working when the big one has stopped.

**A camera, Nagwag: Eye,** and **the light, Nagwag: Ray,** hang outside. Each has a Raspberry Pi Zero 2 WH inside that runs `Nagwag.Devices.Service`. **The outside disc** has the same small board and runs `Nagwag.Adapter` for a wired detector or lamp. A network camera you already own needs no box, because its gateway runs in the brain.

**The home's own network** carries everything between them. A tool call is HTTPS. An event is MQTT 5 over an encrypted link. Waking the house needs this network and never the internet.

**Outside the home** are the model, which the main board calls, and the relay in Louis's Azure, which both boards dial out to. A phone away from home meets them at the relay. At home the app speaks to the boards directly.

## How a program gets onto a board

Each program is published for Linux on ARM64 and runs as a service under Linux's service manager, which restarts it in three layers ([record 0012](../adr/0012-the-sirens-board-restarts-itself-in-three-layers.md)). How a new version reaches a board that hangs on a wall is planned with part 6 and is not settled.

## Secrets

A device's key, the list of devices on the siren's board and the model's key are never in this repository. Where each is kept on its board is settled in the part that builds it.

---
[Architecture](README.md) · Previous: [Runtime view](06-runtime-view.md) · Next: [Crosscutting concepts](08-crosscutting-concepts.md)
