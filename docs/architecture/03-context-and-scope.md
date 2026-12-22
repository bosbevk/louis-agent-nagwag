# 3. Context and scope

![Nagwag in the middle, with the household, the model, whoever is outside, devices you own, the relay and other farms around it](diagrams/03-context-and-scope.svg)

> This page describes the design the plan approved on 5 December 2026. Only a first part of it is built yet, and [the projects](../projects/README.md) say which projects hold code. As each part is built, its page here is checked against the code and this note goes.

Nagwag is the wall disc, the cameras we build (each is planned with a white light of its own, a proposal and not built yet), the outside disc, the app, and the relay between farms. Everything else is outside it.

**The household** arms and disarms, asks the disc questions, and answers when Nagwag asks what to do. They reach it at the disc itself, at its keypad, and through the app.

**Whoever is outside** never talks to Nagwag on purpose, and is the reason it exists. What they show a camera and what they say is treated as text from a stranger. It is never an instruction.

**The model** is another company's, reached over the internet. Nagwag must stay safe when it is slow, wrong, fooled or gone.

**Devices you already own**, such as a network camera, a wired motion detector or a lamp, become tools of the agent through a gateway of ours, by [record 0003](../adr/0003-other-makers-devices-behind-a-csharp-gateway.md).

**Other farms** are reached through a relay that both sides dial out to. No port on a farm is opened, by [record 0013](../adr/0013-no-port-is-opened-on-a-farm.md).

## What is out of scope

The plan names no tool that calls the police or an armed response company, and none that opens a gate or a door. A camera keeps its own pictures, and the plan sends none to a cloud store.

---
[Architecture](README.md) · Previous: [Constraints](02-constraints.md) · Next: [Solution strategy](04-solution-strategy.md)
