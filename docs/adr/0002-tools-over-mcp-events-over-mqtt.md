# 0002. Tools travel over MCP, events over MQTT 5, and the broker runs on the siren's board

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (Louis's picks of 5 December 2026: "MCP for tools, MQTT for events", and pick 4, MQTTnet's broker on the siren's board)

![0002 at a glance: Two kinds of traffic: the brain calls a device's tools over MCP, and a device tells what it noticed as an event over MQTT 5, through our own broker on the siren's board](diagrams/0002-tools-over-mcp-events-over-mqtt.svg)

## Context

Two different things travel between the brain and a device. The brain asks a device to do something: take a picture, aim the light, speak. And a device tells that it noticed something: movement at the gate, a camera gone quiet. The first is a question with an answer. The second arrives on its own, at any moment, and may have nobody ready to hear it.

Rev L, the design files Louis drew before this plan, named MQTT 5 for events and listed the tools by name, with no way for a tool call to travel. The framework already serves its own tools over MCP, the Model Context Protocol, and its open feature F36, which is not built yet, will let it use another machine's MCP server as a set of tools. Three ways were put to Louis: MCP for tools with MQTT for events, everything over MQTT, or an agent in every device.

## Decision

- **A tool call travels as MCP over HTTPS.** Each device of ours runs an MCP server, and the brain names it in its settings. The agent sees a device's tools like any other tools, under a prefix. A call carries a short-lived token, by [record 0007](0007-a-tool-call-carries-a-short-lived-token.md).
- **An event travels over MQTT 5.** A device publishes what it noticed to a broker. An event carries its own id and the time after which it no longer counts.
- **The broker is our own program, on the siren's board.** It is MQTTnet's broker, in C#, running on the small board inside the wall disc that also holds the siren. MQTTnet is the client on every device. The agent on the main board is one more client of the same broker. So events keep arriving, and the siren can still sound, with the main board down.
- **The broker only carries messages.** The filter, the record of events and the siren's control are a service of ours beside it, and that service is where the truth is kept.

## What it costs

Two protocols mean two things to secure, and records 0007 and 0008 each answer one. MCP has no way to find a device on a local network, so every device is named in the brain's settings and approved by a person.

Because the broker is our own program, our code can run before the broker acknowledges a message, which [record 0009](0009-an-event-is-written-down-before-it-is-answered.md) leans on. A broker bought from someone else would not allow that.

MQTTnet is two new packages, both MIT. Whether the broker fits in the 512 MB of a Raspberry Pi Zero 2 W is measured in the first step of part 4, and the plan stops there for a new pick if it does not.

## Links

- [The plan, *Two kinds of traffic, two patterns*](../plans/nagwag-plan.md#two-kinds-of-traffic-two-patterns)
- [The framework's ADR 0028, packs stay convertible to MCP](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0028-packs-stay-convertible-to-mcp.md)
- [The MCP specification](https://modelcontextprotocol.io/specification/)
- [MQTTnet](https://github.com/dotnet/MQTTnet)

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
