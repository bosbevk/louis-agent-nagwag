# 0003. Our devices run one C# device service, and another maker's device sits behind a C# gateway

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (Louis's pick 3 of 5 December 2026) · **Amended:** 2026-12-21, the spotlight is dropped (Louis, 21 December 2026, "yes to all five", the record words as one set)

![0003 at a glance: Our own camera runs a C# device service, and a device from another maker is reached through a C# service of ours that speaks to it](diagrams/0003-other-makers-devices-behind-a-csharp-gateway.svg)

## Context

Rev L, the design files Louis drew before this plan, gave the spotlight an ESP32, a small board that is programmed in C. That would have been a second language, a second way to serve tools and a second way to prove who is calling. And farms already own cameras, detectors and lights from other makers, each with its own way of talking.

Three ways were put to Louis for the spotlight: an MCP server written in C on the ESP32, the ESP32 hidden behind the camera, or a second Raspberry Pi.

## Decision

- **Our own devices run one C# device service, and the camera is the first.** There is no ESP32 in Nagwag. Until 2026-12-21 this line gave our own spotlight a Raspberry Pi Zero 2 WH that ran the same service, with its own tools: aim, brightness and status. The spotlight is dropped, and the Eye's own white LEDs are its only light, so no device of ours runs on a spotlight any more. The history above stays as written.
- **Another maker's device sits behind a gateway of ours.** A C# service speaks the other device's language on one side and offers plain tools and events on the other. A network camera's gateway runs in the brain, so no box of ours stands outside for it. A wired detector or lamp is joined to the outside disc, whose small computer runs the gateway.
- **The agent cannot tell the difference.** A tool is a tool, whoever made the device behind it.

## What it costs

A Raspberry Pi costs more and draws more power than an ESP32, and it takes longer to start. It buys one device service to write, test and secure.

Each kind of outside device needs its own gateway written, and each gateway is where that maker's quirks stay.

## Links

- [Record 0001, the three standing rules](0001-three-standing-rules.md)
- [Fowler, the Gateway pattern](https://martinfowler.com/eaaCatalog/gateway.html)

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
