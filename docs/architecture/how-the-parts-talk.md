# How the parts talk

![The brain asks a device over MCP, a device tells the siren's board over MQTT 5, the brain sends its verdict and its siren orders to the siren's board, and the app reaches the siren's board directly or through the relay, which passes messages on to both boards](diagrams/how-the-parts-talk.svg)

> This page describes the design the plan approved on 5 December 2026. Only a first part of it is built yet, and [the projects](../projects/README.md) say which projects hold code. As each part is built, its page here is checked against the code and this note goes.

This page says who talks to whom in Nagwag, over what, and how each side knows the other is who it says. It is Nagwag's version of the framework's [How the agents and endpoints talk](https://github.com/bosbevk/louis-agent/blob/main/src/docs/AGENT_COMMUNICATION.md).

## The big picture

Two kinds of traffic run between the brain and a device, and they are kept apart on purpose ([record 0002](../adr/0002-tools-over-mcp-events-over-mqtt.md)).

A **tool call** is a question with an answer. The brain asks, the device replies. The pattern is Request-Reply.

An **event** is told without being asked. A device says what it noticed, and whoever cares is listening. The pattern is Publish-Subscribe.

## Which way to use

| You want | Use | Why |
| --- | --- | --- |
| The agent to make a device do something, or read something from it | A tool, over MCP | It has an answer, and the agent already calls tools |
| A device to say something happened | An event, over MQTT 5 | Nobody asked, and it must arrive with the main board down |
| The agent to tell the siren's board what it concluded | A verdict message, over MQTT 5 | The board owns the event, and it must cope when no verdict comes |
| The agent to sound the house siren | An order, over MQTT 5: its verdict, or the brain's own siren tool | The board holds the switch and its limits |
| A person to arm, disarm or answer | A message from the app or the keypad to the siren's board | It must work with the main board down |
| One farm's agent to ask another's | Agent to agent, as the framework does it | It is a question with an answer |
| One farm to tell another it is alive, or ask it to watch | An event over the relay | Nobody is waiting on an answer |

## A tool call, on the wire

Each device of ours runs an MCP server over HTTP, in the SDK's stateless mode, which suits a server that never calls back. The brain names each device in its settings, and a person approves a device before the brain uses it, because MCP has no way of its own to find a server on a local network.

A call travels over HTTPS, since it carries a token and sometimes a picture. Each device makes its own certificate, and the brain keeps its fingerprint, a short value only that certificate has, from the moment the device is approved. A device that later shows another certificate is refused, with the reason. This is how SSH remembers a server it has met.

Every call carries a short-lived token from the token server in the brain ([record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md)). The device checks it before the tool runs, and then checks the request against its own limits ([record 0004](../adr/0004-a-devices-limits-live-in-the-device.md)).

A tool's name uses letters, digits, underscores and hyphens only, such as `camera_capture_frame`, because the framework refuses any other name.

## An event, on the wire

A device connects to the broker on the siren's board over an encrypted link. It checks the broker's certificate first, then sends its own name and its own key ([record 0008](../adr/0008-a-device-proves-itself-with-its-own-name-and-key.md)). The broker's code holds the device to its own topics, so a camera writes only its own events and status.

An event carries its id and the time after which it no longer counts. The board writes it down before it acknowledges it, so the acknowledgement means received and written down ([record 0009](../adr/0009-an-event-is-written-down-before-it-is-answered.md)). An event that arrives twice with the same id is answered with its current state and nothing is done again.

A device also leaves a last message with the broker, to be sent if it drops off without saying goodbye. That is how the brain learns that a camera has gone quiet.

## The messages about one event

| Message | From | To | When |
| --- | --- | --- | --- |
| The event | A device | The siren's board | Something was noticed |
| Written down, or refused | The siren's board | The device | The event is saved, or the save failed |
| The passed event | The siren's board | The agent | The filter let it through |
| The verdict, or "cannot judge" | The agent | The siren's board | Before the deadline, on a topic only the agent may write. [Record 0014](../adr/0014-only-the-sirens-board-switches-the-house-siren.md) |
| An order to sound the house siren | The agent | The siren's board | With the verdict "a person over the gate", or later when what it sees gets worse. It names the event. There is no order to silence it |
| The level | The siren's board | The agent | After the board has checked the verdict |
| The final word | The siren's board | The device | Refused, handled with no alarm, alarm sounded or missed, in pick 23's words. The plan proposes "alarm ended" for the third, which waits for Louis |
| What became of my event? | The device | The siren's board | No final word came. It uses MQTT 5's own request and answer, by the event's id |
| An area's state | The siren's board | Everyone | After each change, as a message the broker keeps |

The names of the topics are not settled. They are fixed in part 4, with the contract.

## People

The app and the keypad speak to the siren's board, never to the agent, to arm and to disarm ([record 0011](../adr/0011-arming-never-needs-the-main-board.md)). By the plan, an answer to a question Nagwag asked goes the same way. The app has its own name and key and the right to arm. Speaking to the agent, by voice at the disc or by chat in the app, goes to the brain as an ordinary session of the framework.

Away from home the app reaches both boards through the relay, which both boards dial out to ([record 0013](../adr/0013-no-port-is-opened-on-a-farm.md)). The relay only passes a message on. The siren's board still checks who sent it.

## Farm to farm

Farms meet at the same relay. Health checks and requests to watch are events. A question from one farm's agent to another's goes agent to agent, the way the framework already lets an agent on one server ask an agent on another. This is part 10 of the plan, proved first with three pretend farms.

---
[Architecture](README.md) · Previous: [Glossary](12-glossary.md) · Related: [Decisions](../adr/README.md)
