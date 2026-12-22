# 12. Glossary

![The product's names: Orbi the wall disc and Eye the camera](diagrams/12-glossary.svg)

> This page describes the design the plan approved on 5 December 2026. Only a first part of it is built yet, and [the projects](../projects/README.md) say which projects hold code. As each part is built, its page here is checked against the code and this note goes.

| Word | What it means |
| --- | --- |
| Nagwag | The product: a night watcher |
| Nagwag: Orbi, the wall disc | The round disc on a wall indoors that holds the main board and the siren's board |
| The brain | The agent and its host, on the main board. Earlier designs called it the Farm Brain and the site gateway |
| The main board | The bigger board in the wall disc, planned as a Raspberry Pi 5 |
| The siren's board | The Raspberry Pi Zero 2 W in the wall disc with the siren, the broker and the armed state |
| Nagwag: Eye | Our own camera. Its moving ball holds the camera, one normal white light and, fitted last, the thermal sensor, all looking the same way. The tracking radar, the PIR, the Pi, the microphones and the speaker sit in the fixed box. The radar, the LD2450, wakes the Eye and points it. A strong light on top of its body is added last as N7.10. The drivers for the camera and the PIR are in the code. Not built: the ball with its light and thermal sensor, the fixed box with the LD2450, the microphones and the speaker, and the top light. There is no separate spotlight unit. Today's radar driver is for the LD2410C |
| The PIR, the heat sensor | The Eye's motion sensor in the fixed box. It feels warmth move across its view, so it says only that something moves, never what it is, and someone standing still reads as nothing. The code calls it the heat sensor (`HeatSensorWatch`, `HeatReading`), and so does record 0017. It is never the thermal sensor |
| The thermal sensor | The heat camera fitted last in the Eye's ball, looking where the camera looks, which sees a warm person in full darkness. Record 0006 counts only this one as a working thermal sensor, never the PIR. The Eye's electronics parts list calls it the heat sensor. Not built yet |
| The outside disc | The adapter that makes a wired detector or lamp you own a tool of the agent |
| A device service | The C# program in a device that offers its tools and publishes its events |
| A pretend device, an emulator | A program that offers a device's tools with no hardware |
| A fingerprint | A short value that only one certificate has, kept so a changed certificate is noticed |
| A tool | Something the agent can ask a device to do, with an answer |
| An event | Something a device tells without being asked, with an id and an expiry |
| The broker | The program that passes events on. Ours is MQTTnet, on the siren's board |
| MCP | The Model Context Protocol, the way a tool call travels |
| MQTT 5 | The messaging standard an event travels over |
| A verdict | The typed record the agent returns after its first turn: what it concluded, and the level |
| A level | How serious an event is: a person at the gate, or a person over the gate |
| The wake rule | A camera's own setting for what wakes it: its radar and its PIR both notice (the default), or either. Today either wakes it |
| Out of sight | One way a visit ends, once a picture has found a person: clear pictures of the last place, both sides and every place the radar points to show nobody, twice. A quiet sensor never ends it. Not built yet |
| An area | A named part of the property, such as the gate or the yard, armed and disarmed on its own |
| Armed, disarmed, fault | The state of an area. A fault means the state could not be read, and counts as armed |
| The final word | The last message a camera gets about its event. Pick 23 lists them as refused, handled with no alarm, alarm sounded or missed. The plan proposes "alarm ended" for the third, which waits for Louis |
| An incident | The events of one visitor in one area, gathered so the agent is woken once. Proposed, and not accepted yet, because it narrows record 0005 |
| The relay | Our small server on the internet where farms and phones meet, so no port is opened |
| The bench | Louis's desk, where a real device is tried against its pretend twin |

---
[Architecture](README.md) · Previous: [Risks and technical debt](11-risks-and-technical-debt.md) · Next: [How the parts talk](how-the-parts-talk.md)
