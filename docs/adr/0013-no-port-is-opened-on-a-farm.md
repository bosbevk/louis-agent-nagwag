# 0013. No port is opened on a farm: the boards and the app meet at our own relay

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (Louis's pick 18 of 5 December 2026, after a third outside review and an investigation of three ways)

![0013 at a glance: Both boards and the app dial out to a relay of ours, so the app reaches the farm from away and no port on the farm is open](diagrams/0013-no-port-is-opened-on-a-farm.svg)

## Context

Louis has to be able to arm, disarm and answer from town. Away from the farm, the boards' home addresses mean nothing to his phone. The usual shortcut is to open a port on the farm's router, and an open port on a farm is a door that anyone on the internet can knock on.

Three ways were looked at: our own relay, a private network product, and that product first with the relay later.

## Decision

- **Both boards in the wall disc dial out to a relay and keep that line open.** The app dials the same relay, and they meet there. Nothing on the farm listens for a call from outside.
- **The relay only passes a message on.** The siren's board still checks the app's own name and key, and its right to arm. The aim is that someone who took over the relay could not arm or disarm a farm. That holds only if the app's key is never readable at the relay and a message sent twice is refused, and both are settled when the relay is planned.
- **At home the app speaks to the boards directly.** On the farm's own Wi-Fi it needs no relay.
- **Farms and phones share one path.** It is the same relay the plan uses between farms.

## What it costs

The relay is something of ours to run, in Louis's Azure. What it costs each month has not been read yet.

With the relay down, the app works only at home. The keypad and everything on the farm work as before.

By Louis's pick of 5 December on the date, the first relay is built after Nagwag is up at his home, not before.

## Links

- [Microsoft, Azure Relay](https://learn.microsoft.com/en-us/azure/azure-relay/relay-what-is-it), one product that works this way. None is chosen
- [The plan's picks, 18](../plans/nagwag-plan.md#your-picks)

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
