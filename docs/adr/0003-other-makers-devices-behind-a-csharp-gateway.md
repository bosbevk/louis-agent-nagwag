# 0003. Our devices run one C# device service, and another maker's device sits behind a C# gateway

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (Louis's pick 3 of 5 December 2026)

![0003 at a glance: Our own camera and spotlight run the same C# device service, and a device from another maker is reached through a C# service of ours that speaks to it](diagrams/0003-other-makers-devices-behind-a-csharp-gateway.svg)

## Context

Rev L, the design files Louis drew before this plan, gave the spotlight an ESP32, a small board that is programmed in C. That would have been a second language, a second way to serve tools and a second way to prove who is calling. And farms already own cameras, detectors and lights from other makers, each with its own way of talking.

Three ways were put to Louis for the spotlight: an MCP server written in C on the ESP32, the ESP32 hidden behind the camera, or a second Raspberry Pi.

## Decision

- **Our own spotlight gets a Raspberry Pi Zero 2 WH.** It runs the same C# device service as the camera, with its own tools: aim, brightness and status. There is no ESP32 in Nagwag.
- **Another maker's device sits behind a gateway of ours.** A C# service speaks the other device's language on one side and offers plain tools and events on the other. A network camera's gateway runs in the brain, so no box of ours stands outside for it. A wired detector or lamp is joined to the outside disc, whose small computer runs the gateway.
- **The agent cannot tell the difference.** A tool is a tool, whoever made the device behind it.

## What it costs

A Raspberry Pi Zero 2 WH costs more and draws more power than an ESP32, and it takes longer to start. It buys one device service to write, test and secure.

Each kind of outside device needs its own gateway written, and each gateway is where that maker's quirks stay.

## Links

- [Record 0001, the three standing rules](0001-three-standing-rules.md)
- [Fowler, the Gateway pattern](https://martinfowler.com/eaaCatalog/gateway.html)

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
