# Projects

One page for each C# project in `src/`: what it is for, its main path told as a story, and why each part is there.

A project's page is written in the pull request that puts the first code in the project. So far ten projects have
code. Three of them are a device's tools: the contract every device agrees on, the pretend devices, and the program that
serves a device's tools over MCP. The fourth is the drivers, which protect a device's hardware over a small port, the
fifth the durable state storage, which keeps state whole through a power cut, and the sixth the tool that draws the
docs' pictures. The seventh is the bench's command line, a small agent you ask and order the Eye through in plain words.
The eighth is the watch pack, for the agent's own tools, which so far reads how the Eye is, fetches a photo it took, can
have a model say what that photo shows, and has the start of Nagwag's voices. The ninth is the pictures library, which
cuts a place from a photo, draws boxes on a copy of one and lays a few side by side. The tenth is the spotter with the
model RF-DETR, which finds people and animals on a photo once it has made sure that its files are the ones it knows.
What each of the others is for is in [the building block view](../architecture/05-building-block-view.md).

| Project | Kind | What it is for |
|---|---|---|
| [Nagwag.Devices.Contract](Nagwag.Devices.Contract.md) | Contracts library | What every device and its callers agree on: a tool's name, a range of angles, a camera that turns, takes pictures and judges the scene's light, two sensors, a speaker and the infrared lights |
| [Nagwag.Devices.Emulators](Nagwag.Devices.Emulators.md) | Library | The pretend devices, each its real twin's contract with no hardware: today the pretend camera, presence sensor, thermal sensor and speaker, the siren's board's event flow, and the pretend hardware the drivers run over |
| [Nagwag.Devices.Drivers](Nagwag.Devices.Drivers.md) | Library | The drivers that protect a device's hardware, each written once over a small hardware port, with a table of the bought part each one runs |
| [Nagwag.Devices.Service](Nagwag.Devices.Service.md) | Program | Offers a device's tools over MCP at `/mcp`, refuses what the device mustn't do, and listens on loopback only |
| [Nagwag.Storage](Nagwag.Storage.md) | Library | Durable state storage: a file replaced so that a power cut leaves what was there before or the new content, never a mix, on Linux, with its test-only fake; and a folder closed to all but its own person, on Windows and Linux |
| [Nagwag.DocDiagrams](Nagwag.DocDiagrams.md) | Console tool | Keeps every picture in the docs what its JSON draws, and with `--check` fails on one that isn't |
| [Nagwag.Bench.Cli](Nagwag.Bench.Cli.md) | Console tool | The bench's command line: you talk to the Eye in plain words, and a small agent reads its sensors, takes a picture and opens it on your screen, has Claude say what is in it once your settings allow that, and after your yes turns the camera or says a sentence; it can't switch a light |
| [Nagwag.Packs.Watch](Nagwag.Packs.Watch.md) | Library | The agent's own tools: today one that shows a person a photo, one that also has a model say what it shows, and `ReadEyeHealth`, which says how the Eye is; one connection to the Eye and the read of its health, whole or not at all, with whether it may still be the same Eye; one new photo, taken, fetched and checked, or why there is none; what a model says some pictures show, read whole or not at all; the listening for a movement, which no program starts yet; and what a voice provider is, which makes a sentence into sound, the pretend one, Azure's and Piper's, the voice chosen for each language, with the check of its settings, and the stand-in that speaks when that one can't |
| [Nagwag.Pictures](Nagwag.Pictures.md) | Library | Cuts a place from a full-size photo, draws boxes with labels on a copy of one, makes one picture of several, and presses places of one into squares of numbers |
| [Nagwag.Spotter.RfDetr](Nagwag.Spotter.RfDetr.md) | Library | Finds people and animals on a photo with the model RF-DETR, on this computer, from files it checks first; the chat has it look at the watch's photos |

One page here is about no single project. [The Eye's parts and their drivers](the-eyes-parts.md) goes from each part you
can hold to the code that drives it, and says how far each one is.

---
[Docs index](../README.md) · Related: [The building block view](../architecture/05-building-block-view.md)
