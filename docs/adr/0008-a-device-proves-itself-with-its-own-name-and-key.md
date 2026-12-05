# 0008. A device proves itself to the broker with its own name and its own key

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (Louis's pick 14 of 5 December 2026, after a second outside review and an investigation of three ways)

![0008 at a glance: Every device has its own name and its own long random key, the siren's board checks it alone, and what a device may write follows from who it proved to be](diagrams/0008-a-device-proves-itself-with-its-own-name-and-key.svg)

## Context

An event can wake a house. So a made-up event, or one camera writing as another, has to be impossible for anything that is not that camera. And the check has to work when the main board is down, because that is exactly when the siren's board is on its own.

Three ways were looked at: a name and key for each device, a certificate for each device, and the tokens of record 0007.

## Decision

- **Each device has its own name and its own long random key.** There is never one password for the farm.
- **It sends them over an encrypted link, after checking the broker's certificate.** So nobody on the Wi-Fi reads the key, and a device is not fooled by a false broker.
- **The siren's board checks the key itself.** It needs neither the main board nor the token server.
- **The board keeps a check value of each key where that is practical, not the key.** The list of devices stays out of the repository.
- **What a device may write and read follows from who it proved to be.** A camera writes its own events and status. It can neither write as another camera nor command the siren.
- **There is a way to enrol a device, to take one out and to give one a new key.**
- **The check sits behind one small interface.** A certificate for every device can take its place later without touching the rest.

## What it costs

A key on a device can be stolen with the device. Taking a device out must therefore be quick, and a stolen device can only ever write as itself.

Keys have to be handed to each device when it is enrolled, which is a step for a person.

Certificates would be stronger and are heavier to run on a farm. The interface keeps that door open.

## Links

- [The framework's ADR 0003, provider strategies](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0003-provider-strategies.md)
- [The plan's picks, 14](../plans/nagwag-plan.md#your-picks)

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
