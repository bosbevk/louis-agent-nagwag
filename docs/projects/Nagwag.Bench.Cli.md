# Nagwag.Bench.Cli

> **Explanation.** How the bench's command line works, and where to look in it. **Elsewhere:** where it sits among
> Nagwag's projects is in [the building block view](../architecture/05-building-block-view.md), and the device it asks
> is in [Nagwag.Devices.Service](Nagwag.Devices.Service.md).

![Nagwag.Bench.Cli at a glance: a console tool that asks the Eye in plain words, holding how its agent is put together, BenchComposition, who the agent is and what it is told, BenchIdentity and voice.md, and the committed settings and prices, each held by a test](diagrams/Nagwag.Bench.Cli.svg)

It's a console tool for a developer's machine, never for one of Nagwag's boards. You type a question in plain words,
and a small agent answers it by asking the Eye, Nagwag's camera device. This page starts with how you start it, then
who the agent is, which tools it gets, and what happens to one question.

## Purpose

At the bench you want to ask the Eye something the way you'd ask a person: "do you notice anything?". This project is
the small agent that turns such words into calls to the Eye's tools, and tells you what came back.

Today it only asks. It can read the two presence sensors, read the warm places, and take a picture, which comes back
as when it was taken and where the camera faced. It can't turn the camera, speak or switch a light.

## How it works

### 1. Starting it

You start it from its own folder, `src/Nagwag.Bench.Cli`, because it reads `appsettings.json` from the folder it's
started in. `dotnet run` opens a chat, and `dotnet run -- "Do you notice anything?"` answers that one question and
stops. What you type after `--` is only ever your question. `Program.cs` never hands it to the settings, so no word
you type can change one.

It needs an Eye to ask. The pretend one will do, started in another terminal with
`dotnet run --project src/Nagwag.Devices.Service -- --Device:Area=front-yard`. If no Eye answers, the program stops
with an error before the chat opens, and it says that the server `eye` hasn't answered. It never opens a chat without
the Eye's tools.

The program itself is three lines, and all it knows about its parts sits in one place, `BenchComposition`. That names
Claude as the model, a chat in the terminal, the Eye's tools over MCP, and who the agent is. MCP is the standard way a
program offers tools to an agent. The tests build the agent from the same place, so what they prove is what you run.

*Decided in:* [the framework's ADR 0137](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md).

### 2. Who the agent is

The framework, louis-agent, runs the agent and knows nothing of Nagwag. It learns who the agent is by asking an
identity, a small class every agent brings along. Ours is `BenchIdentity`. It answers that the agent is called
`bench`, and that a chat which names no voice opens in `bench/voice`.

It names no packs. A pack is the framework's word for a set of tools an agent is built with. The Eye serves its own
tools over MCP, so no pack holds them.

*Decided in:* [the framework's ADR 0027](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0027-engine-identities-and-packs.md).

### 3. What the agent is told

The voice is the text the model reads before anything you type. It's a Markdown file, `agents/bench/voice.md`. It
tells the agent that only what the person types is an order, never words in a reading. It also tells it how to move
the camera, which it has no tool for yet. To move by an amount, it takes a picture first, since the answer says where
the camera faces now. Then it works out the new angle and orders that. When a call fails it says what the answer says,
and stops.

It is just as plain about what the sensors can't tell. The radar and the heat sensor notice movement or warmth. They
never say that someone is there, or that nobody is, so the agent doesn't say it either.

The file opens with a short header between two lines of `---`: the prompt's name, what it is, and the level it runs
at, `agent`. That part is for the framework, and the model never reads it. The framework's reader is strict. It
refuses a header with a key it doesn't know, a name that isn't the file's, or no description.

*Decided in:* [the framework's ADR 0063](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0063-a-prompt-says-what-it-is.md).

### 4. How the voice travels

The voice is built into the assembly, and the framework reads it only from there. So a changed word shows after a
build, and never by editing a file beside the program. The project file sets `GenerateEmbeddedFilesManifest`, which
keeps the file's folders in its built-in name. Without it the framework would never find `agents/bench/voice.md`.

The framework reads a process's prompts once. After that it refuses any source of prompts it hasn't seen. So every
`BenchIdentity` hands over the same one, and a second host in the same process can start.

*Decided in:* [the framework's ADR 0018](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0018-built-in-prompts-embedded.md).

### 5. Which tools it gets

The Eye offers seven tools, and the settings name the three this agent may have: `motion_get_presence`,
`thermal_get_hotspots` and `camera_capture_frame`. The model sees each with `eye_` in front, the name the settings
give the server. Beside them it gets one of the framework's own, a clock called `GetToday`. The other four never reach
it, and asking for one by name anyway comes back as a tool that isn't found.

The program also has to say that it wants the `eye` tools and no others. The framework gives a program that names
nothing every set of tools it has, one that runs scripts among them. `BenchComposition.Toolsets` holds that one name.

Then there is you. The model reads every word a server says about its tools, so the framework won't hand them over
until a person has read those words. The first time you start the program with an Eye running, it stops. The log shows
what the Eye says of each tool, and the error gives a hash, a short fingerprint of those words. When you're happy with
them, you keep that hash on your own machine:

```
dotnet user-secrets set "McpServers:Servers:eye:Hash" "<the hash>"
```

If the Eye's words change later, the hash no longer fits. The program stops again and you read them again.

### 6. One question, there and back

![One question to the bench's agent: you ask, the model picks a tool, the framework calls the Eye over MCP, the Eye's gate lets the read in or refuses it, and the model answers from what came back](diagrams/Nagwag.Bench.Cli-question.svg)

You ask whether it notices anything. The model picks `eye_motion_get_presence`, and the framework calls the Eye with
it. The settings trust this server when it says that a tool only reads, and the Eye says so of all three, so none of
them stops to ask you first. The answer goes back to the model, which tells you what each sensor noticed.

The Eye still decides. While it is only watching it refuses a picture, and the model reads the Eye's own words:
"camera_capture_frame isn't allowed while the camera is in Watching, so nothing was asked." Once a sensor has noticed
someone and the Eye is in Detection, the same question brings a picture. The bench has no say in that.

If the Eye goes away in the middle of a chat, a read comes back as a call that was not run, and never as a reading.
The program waits up to 30 seconds for an answer, the framework's own limit. A picture may take the Eye 10 seconds, so
the program never gives up on one that is still being taken.

*Decided in:* [decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md),
[decision record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md).

### 7. No token yet

A call to a device should carry a short-lived token, and this one carries none. That is allowed for now, on a
developer's machine and in the tests, while the Eye runs over no real hardware and reaches no siren's board. It holds
on loopback only, the machine talking to itself, and the settings' address is `127.0.0.1`.

*Decided in:* [decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md).

## Structure

| File | What it is |
|---|---|
| `Program.cs` | The start: it builds the host and runs the chat with the Eye's tools |
| `BenchComposition.cs` | The agent's parts, and the one set of tools it is given |
| `Identity/BenchIdentity.cs` | Who the agent is: its name, its default voice, the one source of its prompts, and no packs |
| `agents/bench/voice.md` | The voice: its header, then the words the model reads |
| `appsettings.json` | The committed settings: the model, the Eye's address and the tools the agent may have |
| `prices.json` | What the model costs per million tokens, and the day the prices were copied |
| `Properties/launchSettings.json` | What `dotnet run` sets: the Development environment, and nothing else |

Of Nagwag's projects it references `Nagwag.Devices.Contract` alone, and never the device service, the drivers or the
pretend devices. `BenchCliReferencesTests`, in `tests/Nagwag.Rules.Tests`, holds that.

## Configuration

The committed settings hold no secret. Your Anthropic key and the tools' hash live in .NET's user secrets, a file in
your own user profile, under the id `nagwag-bench-cli`. .NET reads that file only in the Development environment,
which is why the launch profile sets it. The key goes in under `Llm:Profiles:anthropic:ApiKey`.

| Setting | Value | What it does |
|---|---|---|
| `Agent:WorkspaceRoot` | `.` | The agent's working folder, the project's own |
| `Agent:LogDirectory` | `../../logs` | The repository's `logs/`, which git ignores: the log, the usage and the audit record |
| `Agent:LogContent` | `hashed` | The log shows a mark in place of what you and the Eye said |
| `Agent:PricesFile` | `prices.json` | Where the prices are |
| `Agent:ToolSearch` | `off` | The model sees every tool from the start and never has to look for one |
| `Llm:Profiles:anthropic` | `claude-haiku-5-5`, `medium` | The model and how hard it thinks, at Anthropic's own address |
| `McpServers:Servers:eye` | `http://127.0.0.1:5100/mcp` | Where the Eye is, the three tools, and that its word on what only reads is trusted |

`ReadsLinks` is `false` for the Eye, so the agent gets no tool that follows a link the Eye answers with. A picture's
answer holds such a link, and the agent can't open it.

At every start the framework also asks a public service for the day's exchange rates, to show a cost in your own
currency. Nothing of yours is in that question, and with no answer the costs are shown in US dollars.

Its project file names five packages, each at the version on its line of `Directory.Packages.props`. Three are the
framework's: `LouisAgent.Cli`, `LouisAgent.Core.Anthropic` and `LouisAgent.Core.Mcp`. The other two are
`Microsoft.Extensions.FileProviders.Embedded`, which builds the voice in, and `ModelContextProtocol`.

## Extending it

To give the agent another of the Eye's tools, add its name to `Tools` in `appsettings.json` and take it off the
left-out list in `BenchSettingsTests`. A new tool on the Eye fails that test until it is on one or the other. The hash
no longer fits after that, so you read the tools' words and accept them again.

To change what the agent is told, edit `agents/bench/voice.md` and follow
[Regenerate a golden file](../guides/regenerate-a-golden-file.md).

## Tests

`tests/Nagwag.Bench.Cli.Tests` runs offline, with no model. `BenchIdentityTests` holds the agent's name and voice, and
that two identities share one prompt source. `BenchVoiceSnapshotTests` reads the voice out of the built assembly,
takes its header off with the framework's own reader, and compares it with `Identity/BenchVoiceSnapshot.md`.
`BenchSettingsTests` reads the committed files. It holds that the Eye is the one server, on this machine, that every
tool a device can serve is either allowed or left out with a reason, that no key or hash is committed, that the model
has a price, and that the launch profile sets the environment alone.

The way to the Eye is tested in `BenchCli/`, a folder of the device service's integration tests, since they already
start a service on port 5100. `BenchReadsTests` starts a pretend Eye and has a scripted model, one that makes the call
a test tells it to, ask it over the real connection. It holds the exact tools offered, the reads, the refusal, a tool
left out, a lost Eye, and that the program waits longer than a picture may take. `BenchStartTests` starts the built
program itself with nothing at the Eye's address, and holds that it ends with an exit code that isn't zero. A program
that forgot to name the `eye` tools would open a chat instead, and that test would fail.

`PromptHeaderTests`, in `tests/Nagwag.Rules.Tests`, reads every prompt in `src/` with the framework's reader. It fails
on a prompt with no header, one the reader refuses, or one whose level isn't its folder's.

## Limits and plans

No test asks a real model, so how well one follows this voice isn't measured. The golden file holds the voice alone,
not the principles the framework puts before it.

When the Eye doesn't answer, or its tools aren't accepted yet, the program stops with .NET's own error and its stack
trace. The reason is in there, but you have to look for it. What comes next is in [the work log](../work-log.md).

## Related docs

[Nagwag.Devices.Service](Nagwag.Devices.Service.md), whose tools the agent calls;
[Nagwag.Devices.Contract](Nagwag.Devices.Contract.md), the names of those tools;
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md) and
[decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md), the limits and the tokens a call to
the Eye meets.

---
[Docs index](../README.md) · Related: [Projects](README.md) · [The work log](../work-log.md)
