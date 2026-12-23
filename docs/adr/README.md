# Decisions

Every lasting decision about Nagwag, one record each, numbered from 0001. A record says what forced a choice, what was decided, and what it costs. The shape is [Michael Nygard's](https://cognitect.com/blog/2011/11/15/documenting-architecture-decisions), with his consequences under the heading *What it costs*.

These first records were written on 5 December 2026 from the picks Louis made while the plan was written, before any code. Each one names the pick it came from, or says that it has none. Not every pick has a record: where the plan lives, when F36 is built, the phone channel, the brain's computer, the eye's travel, the brand and the earlier design pages stay in the plan's table of picks. When a part's build shows that a decision costs something this page did not see, the record is amended in that part's pull request.

Nagwag also follows many of the framework's decisions, such as test first, arguments as data and records for values. Those are not copied here. A doc in this repository always writes "the framework's ADR" before such a number, with its link, so a number is never read as one of Nagwag's own.

| Record | Decision | Status |
| --- | --- | --- |
| [0001](0001-three-standing-rules.md) | Three standing rules: C#, home-made or South African, and a pretend twin | Accepted |
| [0002](0002-tools-over-mcp-events-over-mqtt.md) | Tools travel over MCP, events over MQTT 5, and the broker runs on the siren's board | Accepted |
| [0003](0003-other-makers-devices-behind-a-csharp-gateway.md) | Our devices run one C# device service, and another maker's device sits behind a C# gateway | Accepted |
| [0004](0004-a-devices-limits-live-in-the-device.md) | A device's limits live in the device, never in the model | Accepted |
| [0005](0005-a-filter-in-code-then-the-agent-judges.md) | A filter in code, then the agent judges, and with no model every passed event wakes the house | Accepted |
| [0006](0006-what-nagwag-may-do-alone.md) | What Nagwag may do alone: two turns, and sensors that can only wake the house | Accepted |
| [0007](0007-a-tool-call-carries-a-short-lived-token.md) | A tool call carries a short-lived token from a token server in the brain | Accepted |
| [0008](0008-a-device-proves-itself-with-its-own-name-and-key.md) | A device proves itself to the broker with its own name and its own key | Accepted |
| [0009](0009-an-event-is-written-down-before-it-is-answered.md) | An event is written down before it is answered, finished after a restart, and in doubt the siren sounds again | Accepted |
| [0010](0010-the-sirens-board-owns-the-armed-state.md) | The siren's board owns the armed state, for each area, with a fault state and a recovery step | Accepted |
| [0011](0011-arming-never-needs-the-main-board.md) | Arming never needs the main board: a keypad and the app go straight to the siren's board | Accepted |
| [0012](0012-the-sirens-board-restarts-itself-in-three-layers.md) | The siren's board restarts itself in three layers | Accepted |
| [0013](0013-no-port-is-opened-on-a-farm.md) | No port is opened on a farm: the boards and the app meet at our own relay | Accepted |
| [0014](0014-only-the-sirens-board-switches-the-house-siren.md) | Only the siren's board switches the house siren | Accepted |
| [0015](0015-the-framework-only-as-released-packages.md) | Nagwag takes the framework only as released packages, and a framework fix is released there first | Accepted |
| [0016](0016-camera-captures-are-returned-by-reference.md) | Camera captures are returned by reference, not inline: a `nagwag://` reference, read through `resources/read` | Accepted |
| [0017](0017-the-camera-keeps-its-own-operating-state.md) | The camera keeps its own operating state; the siren's board keeps the farm's safety state | Accepted |
| [0018](0018-raw-audio-never-leaves-the-camera-by-default.md) | Raw audio never leaves the camera by default | Accepted |
| [0019](0019-one-package-list-its-sources-mapped.md) | One package list, its sources mapped: every package one line of `Directory.Packages.props` (the SDK's runtime and apphost packs aside), each from one named feed | Accepted |
| [0020](0020-each-craft-builds-its-own-files.md) | Each craft builds its own files: another craft reviews them, no agent commits or pushes, a guard holds each builder to its paths | Accepted |
| [0021](0021-speech-is-made-on-the-main-computer.md) | Speech is made on the main computer and sent as finished sound | Accepted |

A record with the status *Proposed* is written down to be read, and nothing follows it until Louis says yes. None is proposed today.

---
Related: [Architecture](../architecture/README.md) · [The plan](../plans/nagwag-plan.md)
