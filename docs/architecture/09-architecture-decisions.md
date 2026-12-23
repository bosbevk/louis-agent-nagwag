# 9. Architecture decisions

![Twenty-one decision records in three groups: how it is built, what it may do, and what must hold](diagrams/09-architecture-decisions.svg)

> This page describes the design the plan approved on 5 December 2026. Only a first part of it is built yet, and [the projects](../projects/README.md) say which projects hold code. As each part is built, its page here is checked against the code and this note goes.

Every lasting decision has its own record in [docs/adr/](../adr/README.md), with what forced the choice, what was decided and what it costs. This page only groups them.

**How it is built.** [0001](../adr/0001-three-standing-rules.md) holds the three standing rules. [0002](../adr/0002-tools-over-mcp-events-over-mqtt.md) splits the traffic into tool calls over MCP and events over MQTT 5. [0003](../adr/0003-other-makers-devices-behind-a-csharp-gateway.md) puts another maker's device behind a gateway. [0004](../adr/0004-a-devices-limits-live-in-the-device.md) keeps a device's limits in the device. [0015](../adr/0015-the-framework-only-as-released-packages.md) takes the framework only as released packages. [0016](../adr/0016-camera-captures-are-returned-by-reference.md) has a camera's capture answer a reference to the picture, read through `resources/read`, never the picture itself. [0018](../adr/0018-raw-audio-never-leaves-the-camera-by-default.md) keeps a camera's raw sound on the camera, in bounded windows it owns, behind a physical mute. [0019](../adr/0019-one-package-list-its-sources-mapped.md) lists every package in one file and gives each one a single feed. [0020](../adr/0020-each-craft-builds-its-own-files.md) has each craft build its own files and another review them. [0021](../adr/0021-speech-is-made-on-the-main-computer.md) has speech made on the main computer and sent to whatever plays it as finished sound.

**What Nagwag may do.** [0005](../adr/0005-a-filter-in-code-then-the-agent-judges.md) puts a filter in code before the agent. [0006](../adr/0006-what-nagwag-may-do-alone.md) gives the agent two turns, and sensors that can wake the house but never keep it asleep. [0014](../adr/0014-only-the-sirens-board-switches-the-house-siren.md) says the brain orders the house siren and only the siren's board switches it. [0017](../adr/0017-the-camera-keeps-its-own-operating-state.md) gives the camera its own nine operating states, apart from the farm's safety state on the siren's board, with one policy for what a caller may ask in each and a fail-safe alarm decided per event.

**What must hold when things fail.** [0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md) and [0008](../adr/0008-a-device-proves-itself-with-its-own-name-and-key.md) say how a caller proves itself. [0009](../adr/0009-an-event-is-written-down-before-it-is-answered.md) says an event is written down before it is answered. [0010](../adr/0010-the-sirens-board-owns-the-armed-state.md) and [0011](../adr/0011-arming-never-needs-the-main-board.md) are about arming. [0012](../adr/0012-the-sirens-board-restarts-itself-in-three-layers.md) is about restarts, and [0013](../adr/0013-no-port-is-opened-on-a-farm.md) about reaching a farm from away.

Nagwag also follows the framework's own decisions, which stay in [the framework's repository](https://github.com/bosbevk/louis-agent/tree/main/src/docs/adr).

---
[Architecture](README.md) · Previous: [Crosscutting concepts](08-crosscutting-concepts.md) · Next: [Quality requirements](10-quality-requirements.md)
