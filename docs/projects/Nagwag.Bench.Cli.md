# Nagwag.Bench.Cli

> **Explanation.** What the bench's command line holds today, and where to look in it. **Elsewhere:** where it sits
> among Nagwag's projects is in [the building block view](../architecture/05-building-block-view.md), and the device
> it is for is in [Nagwag.Devices.Service](Nagwag.Devices.Service.md).

![Nagwag.Bench.Cli at a glance: a console tool with no program yet, holding who its agent is, BenchIdentity, and what the agent is told, voice.md, with the voice's words and its header each held by a test](diagrams/Nagwag.Bench.Cli.svg)

It's a console tool for a developer's machine, never for one of Nagwag's boards. It has no program yet, so there is
nothing to run. Today it holds who its agent is, and what that agent is told.

## Purpose

At the bench you want to order the Eye, Nagwag's camera device, in plain words: "is anyone there?", or "move 10
degrees left". This project is for the small agent that turns such words into calls to the Eye's tools.

An agent here is two things: a name the framework knows it by, and a voice. The voice is the text the model reads
before anything you type. Both are here. What would start them is not: there is no `Program.cs`, no settings and no
connection to the Eye.

## How it works

### 1. Who the agent is

The framework, louis-agent, runs the agent and knows nothing of Nagwag. It learns who the agent is by asking an
identity, a small class every agent brings along. Ours is `BenchIdentity`. It answers that the agent is called
`bench`, and that a chat which names no voice opens in `bench/voice`.

It names no packs. A pack is the framework's word for a set of tools an agent is built with. The Eye serves its own
tools over MCP, the standard way a program offers tools to an agent, so no pack holds them.

*Decided in:* [the framework's ADR 0027](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0027-engine-identities-and-packs.md).

### 2. What the agent is told

The voice is a Markdown file, `agents/bench/voice.md`. It tells the agent that only what the person types is an
order, never words in a reading. To move by an amount, it takes a picture first, since the answer says where the
camera faces now. Then it works out the new angle and orders that. When a call fails it says what the answer says,
and stops.

It is just as plain about what the sensors can't tell. The radar and the heat sensor notice movement or warmth. They
never say that someone is there, or that nobody is, so the agent doesn't say it either.

The file opens with a short header between two lines of `---`: the prompt's name, what it is, and the level it runs
at, `agent`. That part is for the framework, and the model never reads it. The framework's reader is strict. It
refuses a header with a key it doesn't know, a name that isn't the file's, or no description.

*Decided in:* [the framework's ADR 0063](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0063-a-prompt-says-what-it-is.md).

### 3. How the voice travels

The voice is built into the assembly, and the framework reads it only from there. So a changed word shows after a
build, and never by editing a file beside the program. The project file sets `GenerateEmbeddedFilesManifest`, which
keeps the file's folders in its built-in name. Without it the framework would never find `agents/bench/voice.md`.

The framework reads a process's prompts once. After that it refuses any source of prompts it hasn't seen. So every
`BenchIdentity` hands over the same one, and a second host in the same process can start.

*Decided in:* [the framework's ADR 0018](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0018-built-in-prompts-embedded.md).

## Structure

| File | What it is |
|---|---|
| `Identity/BenchIdentity.cs` | Who the agent is: its name, its default voice, the one source of its prompts, and no packs |
| `agents/bench/voice.md` | The voice: its header, then the words the model reads |

Of Nagwag's projects it references `Nagwag.Devices.Contract` alone, and never the device service, the drivers or the
pretend devices. `BenchCliReferencesTests`, in `tests/Nagwag.Rules.Tests`, holds that.

## Configuration

It has no settings. Its project file names five packages, each at the version on its line of
`Directory.Packages.props`. Three are the framework's: `LouisAgent.Cli`, `LouisAgent.Core.Anthropic` and
`LouisAgent.Core.Mcp`. The other two are `Microsoft.Extensions.FileProviders.Embedded`, which builds the voice in, and
`ModelContextProtocol`.

## Extending it

To change what the agent is told, edit `agents/bench/voice.md` and write its golden file again on purpose, as
[Regenerate a golden file](../guides/regenerate-a-golden-file.md) says, but with `tests/Nagwag.Bench.Cli.Tests` as the
project and `BenchVoiceSnapshotTests` as the filter. The golden's diff is the review of the change.

## Tests

`tests/Nagwag.Bench.Cli.Tests` runs offline, with no model. `BenchIdentityTests` holds the agent's name and voice, and
that two identities share one prompt source. `BenchVoiceSnapshotTests` reads the voice out of the built assembly,
takes its header off with the framework's own reader, and compares it with `Identity/BenchVoiceSnapshot.md`.

`PromptHeaderTests`, in `tests/Nagwag.Rules.Tests`, reads every prompt in `src/` with that same reader. It fails on a
prompt with no header, one the reader refuses, or one whose level isn't its folder's.

## Limits and plans

Nothing here can be started, so no model has read this voice through it, and how well a model follows it isn't
measured. The golden file holds the voice alone, not the principles the framework puts before it. What comes next is
in [the work log](../work-log.md).

## Related docs

[Nagwag.Devices.Service](Nagwag.Devices.Service.md), whose tools the voice is written for;
[Nagwag.Devices.Contract](Nagwag.Devices.Contract.md), the names of those tools;
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md) and
[decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md), the limits and the tokens a call to
the Eye meets.

---
[Docs index](../README.md) · Related: [Projects](README.md) · [The work log](../work-log.md)
