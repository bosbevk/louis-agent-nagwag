# N2: the device tools and their pretend devices

> Historical reference. Read and update the [current plan](https://github.com/bosbevk/louis-planning/blob/main/nagwag/docs/N2-the-device-tools-and-their-pretend-devices-c8d4c18f.md) in the private planning repository.

6 December 2026. Approved by Louis on 6 December 2026: "approved". It is part 2 of [the plan](nagwag-plan.md), and a parent of five children, each with its own plan, branch, pull request, done-when and write-up. N2.1 is built, and N2.2 is cut in two, N2.2.1 and N2.2.2. N2.2.1 was reopened on 6 December as the complete camera unit, a parent of seven children, with PR 29 its first partial delivery; you approved its plan on 7 December. Each other child's is written when it starts, from the code as it stands that day.

![N2 at a glance](diagrams/N2-the-device-tools.svg)

## Context

Part 0 is done: on 6 December N0.4 closed, and Nagwag has its own way of working, fifteen skills and its own drawing tool. Part 2 is the first part with product code in it. The plan says what it is for: "A device is one service with two sets of drivers behind the same tools: the real ones, and pretend ones. The brain cannot tell which it is talking to, and that is the point." Its done-when in the parts table is "An agent with the pretend camera and the pretend spotlight named can capture a frame and aim the light. A request past a limit is refused with its reason. The tests run on Linux in the checks." After N0.4 merged you said "merged nxt", and this plan was drafted in this thread on Opus 5.5 at high effort, with Nagwag's own `plan-a-feature`.

Part 2 holds far more than ten steps. The plan's contract has eighteen tools on two servers, and part 2 also owns the device's certificate, its check of the token, a camera's picture handed over as a reference, how long pictures of people are kept, each sensor's reach and the halo's states. So on 6 December you picked five children, the night's tools first.

### What was looked up

The plan's *The device tools and their emulators*, its parts table, its *Taken from the investigations* table and picks 3, 13 and 14, read on `main` at `e90104f`. The framework's MCP server, `LouisAgent.Mcp`, and its tests' `InMemoryMcp`, which joins a real MCP server and a real client with two in-memory pipes, read on louis-agent's `main` at `d4f13bd`. The framework's `ToolEffectAttribute`, which is MCP's four hints. The MCP C# SDK's own package, 2.2.0 when this plan was drafted and 2.4.1 once N2.1 moved to it, for `McpServerTool.Create` with `McpServerToolCreateOptions` (its `Name`, `Title` and four hints), `WithHttpTransport`, `MapMcp` and `CallToolResult.IsError`. The current versions on nuget.org that day. GitHub's docs on reading a package from another repository in a workflow.

### Not confirmed

- **The agent-level proof waits on part 1.** "An agent with the pretend camera named" needs the framework's MCP client, F36, which is not built. So part 2's own children prove each tool with a test that is an MCP client, and the agent-level done-when is met when part 1 lands. N2 closes then, not before.
- **The token check waits on part 1's pick.** Pick 13 puts the token server in the brain, as a new package put to you when part 1 is planned. N2.4 starts after that pick.

## Design

### The five children

| Child | What it builds | Starts |
| --- | --- | --- |
| [N2.1](../learning/N2.1-the-first-tool.md) The contract and the first tool | Nagwag's first test projects and its check on GitHub, the contract's first names and limits, the pretend camera, and `camera_set_pan` served over MCP, refused past its limit | Now |
| N2.2 The night's tools, in two children | The tools part 3's first two nights call, cut in two (your pick of 6 December, under *Approved during the build*) | After N2.1 |
| [N2.2.1](N2.2.1-the-complete-camera.md) The complete camera unit | Rev L's whole camera: its fifteen tools, its nine operating states, each part's health, the mute and its own alarm, each with its pretend twin, in seven children. Its first partial delivery, PR 29, [the camera's night tools](../learning/N2.2.1-the-cameras-night-tools.md), built `camera_capture_frame` as a `nagwag://` resource link read through `resources/read`, `motion_get_presence`, `thermal_get_hotspots` and `audio_speak` | Reopened 6 December; its plan approved 7 December |
| N2.2.2 The pretend spotlight | `spotlight_aim_at`, `spotlight_set_brightness` and `spotlight_get_status`, with the pretend spotlight that keeps a position, takes time to travel and warms up; a device of its own, never part of the camera's tools | Beside N2.2.1, once N2.2.1.1 has settled the health contract they share |
| N2.3 The rest | Each sensor's reach as its maker gives it, and the halo's states as one enum; the ten camera tools it held moved to N2.2.1, and `spotlight_get_status` to N2.2.2 | After N2.2, beside part 3 |
| N2.4 Who may call | HTTPS with the device's own certificate, the device's check of the brain's short-lived token (pick 13), and its address opened past loopback | After part 1's token-server pick, before part 7 |
| N2.5 The picture | The reading tool in `Nagwag.Packs.Watch` that reads a frame's reference into a typed record, and pictures of people deleted after a set number of days | After N2.2 |

N2.2 is cut so that part 3 can start the moment it is done: the cat and the man at the gate need a frame, the radar, the heat sensor, the light and a spoken question, and nothing else.

### What holds every child

Every tool is built the way N2.1 builds the first. Its name is in the contract's enum, and its limit is checked in the device service's own code before a driver is asked, whatever the caller sends (decision record 0004). Its pretend twin's test comes first (decision record 0001). It declares MCP's four hints, so the brain's policy can say run, ask or refuse. Its description and its parameters' say what a model must know to call it, and a refusal is an MCP tool error,
marked `isError`, never a plain answer. A tool that moves something takes one move at a time and refuses the next while it moves, with `isError`, and a cancelled move stops the driver where it reached (your pick of 6 December, "Refuse it while turning"). Its name keeps the framework's rule, at most 64 letters, digits, `_` or
`-`. It is reached only through the MCP SDK at 2.4.1 (your pick of 6 December, under *Approved during the build*), and the framework only as released packages (decision record 0015).

Until N2.4, a device service listens on the loopback address only, written in its code and guarded against an
endpoint given in its configuration, and serves only pretend drivers, because decision record 0007 says every call to a device carries a token the device checks, and that check
is N2.4's. So part 7's real camera starts only after N2.4, and N2.4 is what opens the address, behind HTTPS and the
token.

No child reaches the house siren, a relay or the armed state: only the siren's board switches the siren (decision record 0014). But a device tool is a boundary, so each child's pull request has its boundary review beside its code review. A tool heard by everyone, the camera's own alarm in N2.2.1.6, says so in its plan.

## Steps

The children, in the order above. Each child's steps are in its own plan.

### Which model does which work

| Work | Model and effort | Why |
| --- | --- | --- |
| This plan, each child's plan and their reviews | Opus 5.5, high | Your pick for planning and plan reviews |
| A step that holds a limit, a refusal, a certificate or a token | Opus 5.5, high | Your pick of 5 December for a step that holds a safety rule |
| Every other step | Opus 5.5, medium | Your table for a build |
| Each child's code review and boundary review | Opus 5.5, high | Your picks |

## Verification

**Done when:** the eighteen tools of the plan's contract each have a pretend twin and pass their tests on Linux in Nagwag's check on GitHub; a call past a limit is refused with its reason and the pretend device is not moved; a device answers only over HTTPS and only to a call with a valid token; and, once part 1 lands, an agent with the pretend camera and the pretend spotlight named captures a frame and aims the light, and a call past a limit through that agent comes back to the model as a failed tool result, not as text. Each child has its write-up, and the work log moves N2 to its done table.

## Concepts

Tools and how an agent acts on the world, the goal's skills on tools and on safety and security: a tool's limit lives in the device, never in the prompt, so a model that asks for too much is refused by code. And testing with fakes: a pretend device is Fowler's fake, a working object that takes a shortcut, so every tool is proved before any hardware is bought.

## Waiting for you

Nothing waits. You approved this plan and N2.1's on 6 December 2026.

## Your answers

- **How part 2 is cut: "Five children, the night's tools first"** (6 December 2026).
- **Which test packages: "The framework's pins"** (6 December 2026): NUnit 4.3.2, NUnit3TestAdapter 5.0.0, Microsoft.NET.Test.Sdk 17.14.0, NUnit.Analyzers 4.7.0, as every test project of the framework's uses them.
- **Which MCP C# SDK: "The framework's 2.2.0"** (6 December 2026): `ModelContextProtocol` and `ModelContextProtocol.AspNetCore` at 2.2.0, as `LouisAgent.Mcp` uses them. Changed to 2.4.1 during N2.1, under *Approved during the build*.
- **Your second review of PR 21** (6 December 2026, 8.8 of 10): a guard refuses an endpoint past loopback given in configuration; a device's driver is asynchronous with a cancellation token; the agent-level proof includes a refused call.
- **Your review of PR 21** (6 December 2026, 8.0 of 10): every tool keeps the framework's 64-character name rule, has its two descriptions and refuses with an MCP tool error, and, of three ways to guard a device before N2.4, the one you recommended: loopback only and pretend drivers only until N2.4.

## Approved during the build

- **6 December 2026, during N2.1, by your pick:** the MCP C# SDK is `ModelContextProtocol` and
  `ModelContextProtocol.AspNetCore` at **2.4.1**, not 2.2.0, for every child from N2.1 on. N2.1's test of a cancelled
  pan showed that the 2.2.0 client stopped its own wait but never sent MCP's cancellation message, so the device never
  heard it; 2.4.0 fixed that, and 2.4.1 is what N2.1 shipped. So *What holds every child*'s "2.2.0" now reads 2.4.1,
  and no child goes back below it. The framework's `LouisAgent.Mcp` is still on 2.2.0; Nagwag reaches the SDK
  directly, not through a framework package, so record 0015 is kept.
- **6 December 2026, after N2.1 merged, on your merge review of PR 24:** N2.1's boundary review, which never ran,
  runs on `main` as it stands before N2.2 starts, and its findings are resolved like a code review's.
- **6 December 2026, how N2.2 is cut: "Two: the camera, then the spotlight"**, your pick, since N2.2 came to about
  thirteen steps: N2.2.1, the camera's four night tools (the picture by reference, presence, hotspots and speech),
  and N2.2.2, the pretend spotlight (aim, brightness, travel and warm-up). Each has its own plan, branch, pull
  request and write-up. The boundary review found four things, and they are fixed first, as NFX1.
- **6 December 2026, how a picture travels: "MCP's resource link"**, your pick, with your three conditions: the URI
  is `nagwag://camera/{deviceId}/frames/{captureId}`, a scheme of its own and never `https`, so it is read only
  through `resources/read`; N2.4's token check guards `resources/read` as well as `tools/call`, with tests for a
  read with no token, an expired one, one for another device, and a valid one, since the URI names a picture and
  grants nothing; and each capture has its own opaque, unchanging id and a bounded life that follows Nagwag's
  rule for keeping pictures, never a `latest` that a second capture could replace. The reader fetches the URI it
  was handed, not from `resources/list`.
- **6 December 2026, on your review of PR 27:** this plan's own text is brought in line with the two changes above:
  *What holds every child*, its research and its sources now say 2.4.1, and the children's table shows N2.2 as its
  two children, with N2.2.1's plan linked.
- **6 December 2026, your corrective review of N2.2.1:** "N2.2.1 is not complete. PR #29 implemented a subset of
  the planned camera tools, but the intended deliverable is the complete physical camera module shown in the Rev L
  designs", and "Do not quietly defer missing camera hardware to N2.3 or another future part." This supersedes the
  scope of the pick "Two: the camera, then the spotlight" above, which sent the other ten camera tools to N2.3; that
  entry stands as what was decided that day. N2.2.1 is reopened as the complete camera unit, a parent of seven
  children, with PR 29 its first partial delivery under its own name, and its plan,
  [N2.2.1-the-complete-camera.md](N2.2.1-the-complete-camera.md), waits for your approval. N2.3 keeps each sensor's
  reach and the halo's states, `spotlight_get_status` moves to N2.2.2, and the spotlight stays its own device. On your
  word the same day, "now bring this plan aligned with all the other plans", this plan's opening line, its children's
  table, its picture and *What holds every child* are brought in line.
- **7 December 2026, N2.2.1's plan approved:** "N2.2.1 plan: Approve with one required amendment", the board's
  Fault announcement stamped as assumed armed for the camera's event, and records
  [0017](../adr/0017-the-camera-keeps-its-own-operating-state.md) and
  [0018](../adr/0018-raw-audio-never-leaves-the-camera-by-default.md) accepted. The camera's own alarm, built in
  N2.2.1.6, follows 0017.

## Sources

- [The plan](nagwag-plan.md): *The device tools and their emulators*, the parts table, *Taken from the investigations*, picks 3, 13 and 14, on `main` at `e90104f`, read on 6 December 2026
- The framework at `d4f13bd`: `src/hosts/LouisAgent.Mcp` (`LouisAgent.Mcp.csproj`, `Tools/EngineToolSync.cs`), `src/tests/hosts/LouisAgent.Mcp.Tests/InMemoryMcp.cs`, `src/engine/LouisAgent.Abstractions/Tools/ToolEffectAttribute.cs`, and the test projects' package versions, read on 6 December 2026
- The MCP C# SDK 2.2.0's and 2.4.1's packages on nuget.org and their XML docs, read on 6 December 2026
- nuget.org's version lists for NUnit, NUnit3TestAdapter, Microsoft.NET.Test.Sdk, NUnit.Analyzers and ModelContextProtocol, read on 6 December 2026
- Martin Fowler, [Mocks Aren't Stubs](https://martinfowler.com/articles/mocksArentStubs.html), for the fake

---
[The plan](nagwag-plan.md) · [The work log](../work-log.md)
