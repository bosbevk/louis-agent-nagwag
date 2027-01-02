# 5. Building block view

![The projects in the solution: the brain built on the framework, the watcher and the pack of the agent's own tools, the pack, the siren's board, the device service, which serves the pretend devices by default, the pretend devices and the adapter all on one shared contract, the drivers the pretend devices fill, on the contract and the durable state storage, the durable state storage, the relay and the drawing tool on their own, and the bench's command line on the framework, the contract, the pack of the agent's own tools and the durable state storage](diagrams/05-building-block-view.svg)

> This page describes the design the plan approved on 5 December 2026. Nine projects hold code so far: the drawing tool, `Nagwag.DocDiagrams`, the first device tool's three, `Nagwag.Devices.Contract`, `Nagwag.Devices.Emulators` and `Nagwag.Devices.Service`, the drivers, `Nagwag.Devices.Drivers`, the durable state storage, `Nagwag.Storage`, the bench's command line, `Nagwag.Bench.Cli`, the agent's own tools, `Nagwag.Packs.Watch`, and the pictures library they use, `Nagwag.Pictures`. Each has its page in [the projects](../projects/README.md). As each part is built, its row here is checked against the code, and this note goes once every project is built.

The solution `Nagwag.slnx` holds fifteen projects in `src/`, and in `tests/` a test project for each project there
that has code, with the integration tests of the device service and of the drivers and the test-only programs they
start, `Nagwag.Devices.Service.FailingHost` and `Nagwag.Devices.Drivers.ScriptedRpicamStill`. Four more are libraries
that hold no tests: `Nagwag.Storage.Testing`, the durable write's fake, `Nagwag.Testing`, the golden-file helper, the
climb to the repository's root and `DeadlineClock`, a test's clock that knows which deadlines are still kept,
`Nagwag.Bench.Testing`, the pretend Eye, the bench's chat and a pretend picture viewer, and
`Nagwag.Devices.Contract.Testing`, the camera's and presence sensor's contracts as checks a test project runs on its own
rigs.

Two more programs are started by hand. `Nagwag.Bench.AlertEye` is a pretend Eye with an alert on, so it takes a picture, a
turn and a sentence from the chat, until you press Ctrl+C. `Nagwag.Bench.Checks` plays an eval with the real model, types
lines into the real command line, has a second model judge what the agent said, has the chat's model look twice at a
folder's photos, or plays a kept run back for nothing. The last is `Nagwag.Rules.Tests`, the rules that read the whole
repository. The other six projects in `src/` are empty today, and each is filled by the part of the plan that the table
names. Their names are a proposal, settled when each part is planned.

| Project | What it is | Runs on | Part |
| --- | --- | --- | --- |
| `Nagwag.Devices.Contract` | The tools and the events every device agrees on, as C# records and names | Shared by all | 2 |
| `Nagwag.Devices.Emulators` | What stands in for the hardware, so the same tools run with none | A laptop, the checks | 2 |
| `Nagwag.Devices.Drivers` | The drivers that protect a device's hardware, each written once over a small port the pretend and the real hardware fill | A camera, the checks | 2, 7 |
| `Nagwag.Packs.Watch` | The agent's own tools. Three are built for the chat. One has the Eye take a new photo and hands it to the person's screen, and the AI reads only words about it. The other does the same, then has a model with no tools read that photo, and the AI reads that model's words, never the picture. That one works unless the person's setting keeps pictures from the AI model they chose. The third, `ReadEyeHealth`, reads the Eye's whole health anew and says how it is: what is broken first, what is pretend, and how warm the Eye's small computer is. The bench's command line uses all three, and gives the first two the screen. For the AI that is woken when a sensor notices something, the pack has two more tools: one takes a new photo and has it read, opening nothing, and one ends the turn. Under it lies a connection to an Eye, over which a photo is taken and fetched, and the Eye's health read, which the bench uses too. The pack also holds the start of its voices: what makes a sentence into one finished sound, a pretend voice, Azure's and Piper's, the voice chosen for each language, with a check of the settings that choose it, and the stand-in that speaks when that voice can't. No program uses the voices yet. Still to come is the tool that reads the night's pictures and keeps what they show | The main board, and a developer's machine as part of the bench's command line | 1.5, 1.6, 2 |
| `Nagwag.Pictures` | Cuts a place from a full-size photo, and draws boxes with labels on a copy of one. The watch pack draws its marks with it and reads a photo's size with it | Wherever the watch pack runs | 7 |
| `Nagwag.Identities.Watcher` | Who the watcher is, how it speaks, and the rules for each level | The main board | 3, 5 |
| `Nagwag.Evals` | The nights that are replayed, and what each must show | A laptop, the checks | 3 |
| `Nagwag.SirenBoard` | The broker, the filter, the event record, the armed state, the keypad and the siren | The siren's board | 4, 6, 13, 15 |
| `Nagwag.Brain` | The program that starts the framework's API host with Nagwag's identity, packs and token server | Louis's PC at first, then the main board | 2, 4 |
| `Nagwag.Relay` | Passes messages between farms, and between a farm and a phone | Louis's Azure | 6.4, 10 |
| `Nagwag.Devices.Service` | The device service: an MCP server for the device's tools, and a publisher of its events | A camera, and the wall disc's main board. A pretend device is this same service with its driver swapped: the pretend camera lives in `Nagwag.Devices.Emulators`, and the service is given it as an `ICamera` through its builder's `WithCamera`, the pretend presence and thermal sensors through `WithPresenceSensor` and `WithThermalSensor`, and the pretend speaker through `WithSpeaker`, and the infrared lights as their protecting driver over the pretend lights' hardware, through `WithInfraredLights`. The pretend ones are the default. `Composition:Camera` and `Composition:Presence` each pick the real driver from `Nagwag.Devices.Drivers` instead, which [record 0004](../adr/0004-a-devices-limits-live-in-the-device.md) allows on the Pi bench alone. `Composition:Head` picks a pretend head or none, and none makes an Eye without motors, which lists no turning tools. The real camera runs only that way | 2, 7, 13 |
| `Nagwag.Adapter` | The gateway for a wired detector or lamp | The outside disc | 14 |
| `Nagwag.Storage` | Durable state storage: a file replaced so that a power cut leaves what was there before or the new content, never a mix. It also closes a folder to the other people on a computer, as the bench's command line does for its photos | Wherever state must survive a power cut, and a developer's machine as part of the bench's command line | 1.5, 2 |
| `Nagwag.DocDiagrams` | Draws these docs' pictures from their JSON | A laptop, the checks | 0 |
| `Nagwag.Bench.Cli` | The bench's command line, a console tool: you type in plain words, and a small agent asks or orders the Eye for you. The agent reads presence and warm places, and takes a picture. Asked for a photo, it opens one on your screen, on Windows, and never gets it itself. Asked what the camera sees, it opens a new photo and tells you the words a model with no tools had for it. When a sensor notices something, a second agent wakes, looks and says what it sees. Both are on until you turn their switches off. Published, it is one program you double-click, which opens its own line to the Eye and closes it. It also says a sentence, and turns and tilts a camera that has motors, each only after your yes, every time. The program's own list says what runs without one, never the Eye. Before the first question it says which parts are pretend, and it ends the chat once the Eye no longer has the same ones, or is no longer the same kind, with motors or without. When its settings, key or Eye is missing, it says so and stops. It can't switch a light yet | A developer's machine | 1.1, 1.5 |

The app, `Nagwag.App`, is planned on .NET MAUI and has no project yet, because it needs the MAUI workload installed.

## Who may reference whom

The contract references nothing of ours, and neither does the durable state storage, `Nagwag.Storage`. The drivers, `Nagwag.Devices.Drivers`, reference the contract and the storage and nothing else of ours, and the pretend devices reference the drivers, to fill their hardware ports. A device, real or pretend, references the contract and never the brain. Today
the device service's program also references the drivers, the storage and the pretend devices, since it builds its device from them. The siren's board references the contract and nothing of the framework's agent, so that it stays a small program a person can read whole. Only the brain and the bench's command line reference the framework's agent, and only those two reference the pack. Only the brain references the identity. The pack references the contract, for the finished sound a speaker plays, the words of an Eye's health and the tools' names, and `Nagwag.Pictures`, for a photo's size and the marks on a copy of it, and nothing else of ours. `Nagwag.Pictures` references the contract alone, for a place in shares of a photo. The bench's command line references the contract, the pack, the spotter that finds people on a photo (`Nagwag.Spotter.RfDetr`) and the storage, never the service, the drivers or the pretend devices. This follows the framework's split between an engine, an identity and a pack.

## What each board holds

**The main board** runs the agent. It holds the conversation, calls the device tools, and sends its verdict on each event, and its orders for the house siren, to the siren's board.

The wall disc is itself a device. Its microphone, speaker and display are offered to the agent as tools through the same device service a camera runs, so `Nagwag.Devices.Service` runs on the main board too, beside `Nagwag.Brain`. The light ring is a tool there as well if item 9 of the plan's *Waiting for you* puts it on that board. The house siren is not among those tools: the brain has a tool of its own that sends the order to the siren's board, by record 0014. Whether the two programs are one process or two on that board is not settled, and is decided when part 13, the wall disc, is planned.

**A backup unit**, where a site has one, is a camera unit with a bigger board that also runs `Nagwag.Brain`, token server included. It is no project of its own. How it takes over is in [the runtime view](06-runtime-view.md#when-the-main-board-stops-and-a-backup-unit-takes-over).

**The siren's board** owns every event from the moment it writes it down until its final word, by [record 0014](../adr/0014-only-the-sirens-board-switches-the-house-siren.md). It serves no tools.

**A device** holds its own limits, by [record 0004](../adr/0004-a-devices-limits-live-in-the-device.md), and looks after itself when it is alone.

---
[Architecture](README.md) · Previous: [Solution strategy](04-solution-strategy.md) · Next: [Runtime view](06-runtime-view.md)
