# 4. Solution strategy

![Four ideas: devices are tools, events wake the agent, a small board holds the siren, and pretend devices come first](diagrams/04-solution-strategy.svg)

> This page describes the design the plan approved on 5 December 2026. Only a first part of it is built yet, and [the projects](../projects/README.md) say which projects hold code. As each part is built, its page here is checked against the code and this note goes.

Four ideas carry the design. Each one answers a goal from the first page.

**A device is a set of tools.** A camera and an adapter are each a small server. The agent calls their tools the way it calls any tool: take a picture, turn the camera, speak. They travel over MCP, the protocol the framework already speaks. So adding a device adds no new kind of code to the agent.

**An event wakes the agent, and code looks first.** A device says what it noticed as a small message over MQTT 5. A filter in code passes an event when the camera's own wake rule is met, so a windy night costs almost nothing. The agent judges every event that passes. The plan also proposes to gather one visitor's events into one incident, so the agent is woken once and again only when an event shows more. That would narrow record 0005, it is not accepted, and it waits for Louis's yes. [Record 0002](../adr/0002-tools-over-mcp-events-over-mqtt.md) and [record 0005](../adr/0005-a-filter-in-code-then-the-agent-judges.md) hold this.

**A small second board holds what must not fail.** Inside the wall disc, beside the main board, sits a Raspberry Pi Zero 2 W with the siren. It runs the broker, the filter, the record of every event, the armed state and the keypad. The agent orders the siren, and this board carries the order out and limits how long and how often it sounds. If the agent says nothing in time, the board wakes the house by itself. This is why the first goal holds with the internet gone, and with the main board gone too.

**Pretend devices come first.** Each tool a real device offers is also offered by a pretend one on the same contract. Whole nights are replayed against the pretend devices, and the agent's rules are proved there before a sensor is bought.

## In what order

The plan builds it in fifteen parts: the way of working, the framework's MCP client, the device contract and its pretend devices, the watcher and its replayed nights, then the event path, the rules and waking the house, with the real camera on the bench beside them in February, and the rest after the seven nights at Louis's home. The order and its dates are in [the plan](../plans/nagwag-plan.md#the-parts-in-order).

---
[Architecture](README.md) · Previous: [Context and scope](03-context-and-scope.md) · Next: [Building block view](05-building-block-view.md)
