---
paths: ["src/Nagwag.{Brain,SirenBoard,Devices.Service,Relay,Adapter}/**"]
---

# Programs: the how of every rule

Loaded when a file of one of Nagwag's five programs is read or edited: `Nagwag.Brain`, `Nagwag.SirenBoard`,
`Nagwag.Devices.Service`, `Nagwag.Relay` and `Nagwag.Adapter`, each in its folder under `src/`. It loads for every
file in those folders, `appsettings.json` and the launch profiles too, not only the C#; a `.cs` file loads
`csharp.md` as well. The five are named by hand, so [repo-map.md](repo-map.md) says that a step that adds, removes
or renames a program changes these paths in the same commit.

The rules come in this order: a program's own texts, and running a program from Rider.

A change in these programs that can sound a siren, switch a relay or disarm goes in only after its boundary
review, as the hard stop in [docs/CLAUDE.md](../../docs/CLAUDE.md#hard-stops) says.

## Each program's own texts

- **A program keeps its own texts in its project's `Messages/` folder, one folder for each area**, such as
  `Messages/Gate/`, each enum named for its area with its `Holes/` beside it. The framework's core can't know them.
  An enum whose words a model reads, a tool's answer or refusal, ends `ToolMessage`, as `CameraToolMessage` and
  `GateToolMessage` do, so `prompts.md` loads for it and the golden finds it. Any other, a log line or an
  exception's words, ends `Message`, as `LightsMessage` and `GateLogMessage` do. That differs on purpose from the
  framework core guide's `{Area}LogMessage` and `{Area}ErrorMessage`, since only the `ToolMessage` ending is read by
  anything here.
- **Every member has a `[Description]` template, and its braces are well-formed named holes.**
  `MessageEnumsTests`, in `tests/Nagwag.Rules.Tests/Messages/`, holds that for every enum in a namespace with a
  `Messages` segment, in each project that uses the framework's messages, and fails an enum with a text, or named
  for one, that sits outside such a folder, since the check would never see it there.
- The message rule itself is in the framework's core guide, under [Messages and logging][messages]. Programs
  staying thin is under its [Project layout][layout].

## Running a program from Rider

- **A program's `appsettings.json` names every setting at its default**, so there is one place to see them all. Louis,
  2026-12-26: "our settings lives in appsettings, even ones we do not set there it stays there for me to have one place
  to see", and "all settings except secrets". So a setting given by `eye.env`, the environment or the command line has
  its key there too. It stands at its default, or empty where it has none. A secret has no key in that file, not even
  an empty one.
  A new setting goes in with its own commit. `appsettings.Development.json` holds
  only what a local run changes, as paths relative to the project folder, such as `"Agent": { "LogDirectory":
  "../../logs" }`. The development file is git-ignored, and each developer makes it. A setting the container is given
  goes in it too, so a debug run sees what the container sees ([the framework's ADR 0139][f0139]).
  `AppSettingsTests`, in `tests/Nagwag.Rules.Tests/Programs/`,
  holds the first half for each program that has the file. It finds the program's options types by their `Section`
  constant and walks every setting they take, so a setting the file leaves out fails, and so does a key no setting
  takes, a read-only property's name too, which the binder accepts and drops. It binds each section with unknown
  keys refused and compares the result with the type's own defaults. Every section of the file is an options type's
  or .NET's `Logging`, and every `BindConfiguration` names a type's `Section`, never a literal. It opens
  `appsettings.json` by name, so the development file is never read.
- **A setting of ours that is null, or that nothing takes, stops the start**, naming its key; a new options type joins the list in
  `OwnSettings`, unless a decision record says what its setting does when it can't be read. Today that is the device
  service's, in `Hosting/Composition/OwnSettings.cs`.
- **A program's console log drops lines when its queue is full**, so a log nobody reads never holds its work up. It is
  set in code after the settings, with `PostConfigure`, so no setting can undo it: one can shorten the queue, never
  lengthen it. Today that is the device service's, in
  `Hosting/DeviceHostBuilder.cs`. `FullLogTests` holds that no setting changes it, and `LogNobodyReadsTests`, an
  integration test, that the running program still answers, and still stops when asked. Dropping needs .NET's queue:
  after one failed write, each line is written by the thread that logs it, and can hold it. So on the Pi a log isn't
  sent straight to a file with `>`, where a full card could fail a write.
- **A run that fails ends the program too, though nobody reads its errors.** .NET writes an exception nobody catches
  straight to the error output, and waits while that is full. So the program catches it once its own stop is over and
  its parts are let go, gives its last words two seconds, and ends with code 1. Today that is the device service's, in
  `Hosting/DeviceRun.cs`, and `LogNobodyReadsTests` holds it. A failure on a thread outside the run isn't caught.
- **A launch profile holds only the environment's name**, `ASPNETCORE_ENVIRONMENT` for a web host, a project on
  `Microsoft.NET.Sdk.Web`, and `DOTNET_ENVIRONMENT` for any other, so the development file is read, and a setting
  that differs between two profiles, such as the MCP server's transport ([the framework's ADR 0139][f0139]). Beside
  the environment's name and the settings that differ between profiles, a profile holds only `commandName`
  `Project`, so it runs the program itself, and the file holds only `$schema` and `profiles`. Each key is given
  once, and `profiles`, each profile and its `environmentVariables` are objects. Everything else is refused.
  `commandLineArgs` and `applicationUrl` reach configuration. `workingDirectory` moves the folder the program starts
  in, since Visual Studio, and `dotnet run` under an `Executable` profile, start the program there, and the program
  reads its settings from the folder it starts in. No prefix is skipped: a prefixed setting such as
  `ASPNETCORE_Device__Area` is host configuration, which ranks below `appsettings.json`, so it is either overridden
  or a stray. `LaunchProfileTests`, in `tests/Nagwag.Rules.Tests/Programs/`, holds it for each program with a
  `Properties/launchSettings.json`, read past its comments and trailing commas as the SDK reads it, and with every
  key matched in its exact case, as the SDK matches them, the environment's name alone ignoring case, as
  configuration reads it. A variable's key, its `__` read as `:`, is a setting the program's `appsettings.json`
  names, and its value is a string that differs between two profiles, a profile without it counting as different.
  Each failure names the program, the profile, or the file for a key beside the profiles, and the key.
- **A local run's secrets are the developer's user secrets**, never in a file of the repository, so
  `appsettings.json` has no key for one. The store's id is settled in the part that builds the first program.
- **A program that holds a key never prints another's error for settings it can't read**, since that error can quote the
  rest of the file, or the value itself, a key among them. This holds from the step that gives a program its first key
  or its user secrets store, and that step brings the guard with its test. The program stops with words of its own that
  name the file or the setting and say how to mend it, never what stands there, as `BenchHost` and its
  `DamagedSettingsException`, in `src/Nagwag.Bench.Cli/Starting/`, do. `Nagwag.Devices.Service` holds no key and has no
  store, so it has no guard yet.
- **No device's key is ever in a file of the repository** ([decision record 0008][n0008]).

[messages]: https://github.com/bosbevk/louis-agent/blob/main/src/engine/LouisAgent.Core/CLAUDE.md#messages-and-logging
[layout]: https://github.com/bosbevk/louis-agent/blob/main/src/engine/LouisAgent.Core/CLAUDE.md#project-layout
[f0139]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md
[n0008]: ../../docs/adr/0008-a-device-proves-itself-with-its-own-name-and-key.md
