---
paths: ["tests/**"]
---

# Tests: the how of every rule

Loaded when a file in a test project is read or edited: under `tests/`, which holds one project for each project in
`src/`, named for it with `.Tests` at the end, or `.IntegrationTests` for a test that starts a process or binds a real
socket. Beside them are seven more: `Nagwag.Rules.Tests`, which holds the rules that read the whole repository, three
shared test libraries, `Nagwag.Storage.Testing`, `Nagwag.Testing` and `Nagwag.Bench.Testing`, and three programs of the
tests' own, `Nagwag.Devices.Service.FailingHost`, `Nagwag.Devices.Drivers.ScriptedRpicamStill`, the stand-in for the
camera's still utility, and `Nagwag.Bench.Checks`, which a person starts to play one eval or all of them with the real
model, or to type 25 lines into the real command line. The C# rules in `csharp.md` apply to a test too.

The framework's how-to is [Write and run tests][guide]: the commands, the shared fakes and how a test project is
added. This file holds the rules, and names the part of that guide for each. Nagwag's own golden files, and how
one is written again, are in [Regenerate a golden file](../../docs/guides/regenerate-a-golden-file.md).

## What every test is

- **Written first, and seen failing** ([the framework's ADR 0014][f0014]). The how is in
  [The loop of a step](../../docs/CLAUDE.md#the-loop-of-a-step).
- **A constraint is built fresh for each assert**, never one local shared by two.
- **Offline.** No network, no model and no Docker. `FakeChatClient` plays the model and `StubHandler` answers HTTP.
  They are the framework's shared fakes (*Use the shared fakes*); which framework package a test project takes is
  settled in its part, on Louis's word.
- **Platform-neutral.** Tests run on Linux too, in a cloud thread. Build a path with `Path.Combine` or forward
  slashes, never a drive letter or a backslash. A test that needs a tool the machine may lack skips itself and says
  why (*Keep tests platform-neutral*).
- **In the folder that mirrors the source**, with that folder as its namespace. A test file holds at most 400
  lines (*Where a test goes*).
- **In an integration project when it reaches past its process.** A test that starts a process, binds a real socket,
  opens Mongo or needs a tool lives in the project's `.IntegrationTests` project, its class `[Category("Integration")]`.
  `IntegrationPlacementTests`, in `tests/Nagwag.Rules.Tests`, reads every attribute's category from its syntax tree, so
  a name in a string or a comment never counts: `Category` by any spelling, an attribute named `Integration`, and a
  `Category = "..."` argument on any attribute. A value that isn't one plain literal is named as unreadable. In a unit
  project it names an Integration category anywhere (a class with or without a test, a method, a nested class, the
  assembly) and any `SetCategory` call, since NUnit carries a class's category to the tests nested in it and derived
  from it and CI's unit run leaves Integration out. In an integration project each test class carries the mark, as does
  a class that starts a process (`Process.Start`, `ProcessStartInfo`, `new Process`). No key sees a socket, Mongo or a
  tool, so those are checked in review.
- **No test project references another.** A test project is one that takes `Microsoft.NET.Test.Sdk`.
- **Shared test support is a library in `tests/`, never a test project.** It sets `IsTestProject` to false, holds no
  tests, ships nowhere, and no project in `src/` references it. Every test project that needs it references it, as
  three reference `Nagwag.Storage.Testing`, the durable write's fake. A test's own program, such as
  `Nagwag.Devices.Service.FailingHost` (the service's integration tests start it) or
  `Nagwag.Devices.Drivers.ScriptedRpicamStill` (the drivers' do), keeps those three rules. `TestProjectReferenceTests`,
  in `tests/Nagwag.Rules.Tests`, holds this and the rule above, as the framework's `ProjectReferenceTests` does there.
- **A support library may be a friend of a `src/` project**, as `Nagwag.Storage.Testing` and `Nagwag.Bench.Testing`
  are, and the compiler keeps the project's internal types out of the library's public signatures. A `WallsTests` holds
  the friends of the storage and of the device service to an exact list; none does for the bench's command line.
- **A device tool is tested on its pretend twin first.** Its tests run against the pretend device first, then the
  real one, and the same tests run against both, on one shared contract
  ([decision record 0001](../../docs/adr/0001-three-standing-rules.md)).
- **A blocking fake in a timed loop blocks the thread that moves the clock.** `PeriodicTimer` runs the loop on the
  thread that fires the timer, under `FakeTimeProvider` the one calling `Advance`, so a fake that blocks in the loop
  blocks that `Advance`. Run it inside `Task.Run`; a second `Advance` from another thread still moves time and returns.
- **A test judges a jump of the clock by the clock's time**, since one `Advance` over many periods gives a
  `PeriodicTimer` loop only a few passes. A test that moves a fake clock waits for the code's whole round to end.
- **A fake that holds a call holds it far longer than any wait in the test**, so nothing passes because the hold ran
  out. A fake of a chip also does what the sheet says of a call at the wrong moment, or it hides that fault.
- **A test helper that waits uses `ConfigureAwait(false)` on every await**, held by a test with a counting
  `SynchronizationContext`, since `Assert.ThrowsAsync` blocks its caller's thread.
- **Nothing hangs the run.** A shared contract test bounds each call it awaits in real time, and a planted mistake
  that would hang is swapped for one with the same effect that ends, which the report says.
- **A test of a child process's output writes more than one pipe's worth** (64 KiB), or a defect that reads only
  after the child exits stays hidden.
- **A watch judges the time that passed with its last known input before it takes the new one.** A test that
  crosses a bound says what the last input was.
- **A log line written a moment after its act is waited for itself**, up to a bound, never read straight after.
- **A test that asserts a line is absent first waits for the work that would write it to end**, on that work's own
  task, and its wait changes nothing the work reads.
- **Where the right outcome is that nothing ends**, such as a call still held, a short real wait is allowed, and the
  test says what would have ended.
- **A test that reads what a change of state does waits for that effect**, since the state is set first.
- **A wait too short for the test's clock is tested on the real one**, with "at least" asserted for every repeat and
  "at most" only for the middle one of many. A wait that happens once in a test gets many fresh tries.
- **A test that must hold a message's words writes them out.** `MessageText.Format` on the same member only proves
  which message came and with what holes.
- **A test of a program that reads user secrets points `APPDATA` at a temporary folder**, as `PersonsSettings` does,
  so a person's own are never read.
- **A setting's variable has two forms**, `A__B` and `A:B`. A test or program that forces one on a child removes both.
  It matches them in any case.
- **Setting `LOCALAPPDATA` on a child moves nothing on Windows**, since .NET's local-data folder ignores it. User
  secrets do read `APPDATA`.
- **A test that kills a process it didn't start** waits with `WaitForExit(timeout)` before it deletes that process's
  files, since `WaitForExitAsync` can return before Windows lets go of them.

## Which tests run, and when

- **While a step is built**: the tests of what the step touched, and `Nagwag.Rules.Tests` whole.
  [The loop of a step](../../docs/CLAUDE.md#the-loop-of-a-step) says how, and *Run them* has the commands.
- **Before a pull request**: `main` merged in, then the full suite of unit tests, as the loop of a step says.
- **An aborted run still prints `Passed!`**: look for `Test Run Aborted`, or compare the count with the last one.
- **On GitHub**, the check in `.github/workflows/ci.yml` runs on every push to a pull request and to `main`: it
  restores, builds and runs the unit tests on Linux without the `Integration` category. Before the restore it fails
  when git tracks a file under a folder named `bin` or `obj`, in any case. Then it runs each integration project that
  needs nothing the runner lacks, one step each: today the device service's, which starts a program built beside it,
  reads its exit code and binds real loopback sockets, and the drivers', which start the still utility's stand-in as a
  real child and see it killed and gone. It doesn't replace the full suite run by hand before a pull request.

## What is still checked by hand

`Nagwag.Rules.Tests` holds every rule a test can read today, and each rules file names the test beside its rule.
What is left needs judgement, so no test can hold it, and every review checks it by hand against this list. A step
that brings a test for one takes it off the list in the same commit.

- No message text inline, and the ask-the-type shapes (`csharp.md`).
- The message texts of `Nagwag.Bench.Checks` and `Nagwag.Bench.Testing`, and that each one's holes fit its template:
  `MessageEnumsTests` reads only `src/`.
- Summaries a person could have written (`csharp-summaries.md`).
- A doc's facts (`/check-a-doc`), and a finished part's write-up.
- Each row of [the Eye's parts page](../../docs/projects/the-eyes-parts.md) is right for its part:
  `EyesPartsPageTests` only checks that the names are there.
- Prompt headers, until Nagwag's first prompt brings their test (`prompts.md`).
- A limits object made, or a limit copied out, in a shape `LimitsAreGivenTests` doesn't read: a `new()` in an
  accessor's body, a method's return or an argument, a `using` alias, a part whose name ends in `Limits`, and a
  limit copied into a field through a port, such as `hardware.Limits.StaleAge` (`csharp.md`).
- The uses the cycle check can't read (`csharp.md`): a type reached through `var`, a name written from an enclosing
  namespace (`Loop.RunningTime` inside a sibling namespace), and a `global using` of a Nagwag namespace.
- A hardware library's type used in a file that never names the library, which `HardwareLibrariesTests` can't read,
  since it reads names: one reached through `var`, or through a member of an adapter's own type.
- A guarded string built from pieces, which `GuardedStringsTests` can't read, since it reads one token's text:
  `$"{"rpicam"}-still"`, a sysfs path built from pieces (`Path.Combine`, `+`), or a name joined at run time.
- A motor's pulse or a heartbeat's edge made by reflection, which `PulseWritersTests` can't see, since it reads names.
- A child process started outside an adapter's folder: no test finds a `Process` or `ProcessStartInfo` in the drivers
  outside `Camera/Hardware/Rpicam/`.
- A real driver or lights hardware inside `Nagwag.Devices.Emulators`, which `DriverPlacementTests` takes for pretend.
- An agent's tools and its preloaded skills match the work its file names, and its Bash runs under the guard for its
  kind (`.claude/README.md`).
- No unit test starts a real camera or presence composition over the board's own hardware: `Composition:Camera` or
  `Composition:Presence` set to `Real` is run over it only on the Pi bench. The unit tests run the real drivers over the
  pretend camera hardware, lines and radar port.
- Each `Nagwag.slnx` entry is added by the writer of its file: a project, hook or CI file by the software engineer,
  a doc, skill, rule or agent file by the technical writer.
- A change under `.claude/hooks/` or `.claude/agents/`, or to a `.claude/settings*.json`, carries Louis's own word,
  never an owner's pick, since each changes what the guards enforce (rule 10 of `docs/CLAUDE.md`).
- A bench run's evidence (`/test-on-the-bench`): the run really happened and its observed values are true; a still
  carries no stranger's face; the repository's visibility suits what is committed (Louis, 2026-12-21: public is
  fine); and each verdict follows from its numbers.

## Golden files, and the rule tests

- **What the model reads is pinned to a golden file.** A deliberate change regenerates the file, by running its
  tests with `LOUIS_UPDATE_GOLDEN=1`. In PowerShell, clear the variable after the run. Its diff is read before the
  commit: the diff is the review of the change. The commands are in Nagwag's
  [Regenerate a golden file](../../docs/guides/regenerate-a-golden-file.md).
- **A rule test that fails means the change broke a rule.** Fix the change, not the test. Never add a file to a
  ratchet list to get green (*Keep the rule tests green*).
- **One list of packages.** `PackagesTests`, in `tests/Nagwag.Rules.Tests`, holds `Directory.Packages.props` as the one
  list of every package Nagwag takes, each from the feed `nuget.config` maps it to
  ([decision record 0019](../../docs/adr/0019-one-package-list-its-sources-mapped.md)). A new line on the list restores
  cleanly, so no test sees whether Louis said yes to it: a review that sees the list gain a line looks for his yes in
  the plan. What the test holds is that the list can't be gone around from inside the repository. It fixes which build
  files may exist and what each may hold, and in `nuget.config` each feed's exact address and the framework feed's
  sign-in, since NuGet hands a sign-in to a feed by its name and an address could be a folder. So each build file holds
  only the elements, items and properties Nagwag's own files use, each item with only its own attributes, which leaves
  no target, no file brought in and no library referenced by its path. No build file carries a condition, and the list
  has no line whose package or version reads a property. A `<Using>` in a build file brings in only `NUnit.Framework`,
  which `BuildFileAllowListTests` holds. Every project reference points at a project the test's own walk finds in
  `src/` or `tests/`, and `SolutionListsEveryProjectTests` holds every project `Nagwag.slnx` lists to the same, since a
  restore of the solution reads each one. Every project is a C# one, never a `.vbproj`, `.fsproj` or `.sqlproj`, and
  none has a `.csproj.user` file. A project under `hardware/`, a tool for a printed part, may also set
  `ServerGarbageCollection`, `Optimize` and `UseWPF`, since none of them steers a restore. No binary is committed, and
  no `global.json` exists until a plan brings one. The walk skips `bin` and `obj` as build output, so a file tracked
  there, which MSBuild imports from `obj`, is refused by CI's own step before the restore. Some ways stay outside the
  repository, and so outside the test: the machine's and the user's own NuGet settings, whose sources and mappings the
  two `<clear />`s in `nuget.config` remove, the command line, environment variables, a `Directory.Build.rsp` in a
  folder above the repository, and a package already in the machine's cache, which a restore takes without asking its
  feed.
- **The hardware libraries stay in their adapters,** so the rest of the drivers reaches a board only through a small
  port. Each is named only in its adapter's folder under `src/Nagwag.Devices.Drivers/` and that folder's mirror in
  `tests/Nagwag.Devices.Drivers.Tests`: `System.Device.Gpio` in `Presence/Hardware/Gpio/`, `System.IO.Ports` in
  `Presence/Hardware/Serial/`, `System.Device.I2c` in `Adc/I2c/`, and `System.Device.Pwm` in `Motors/Hardware/Pwm/`.
  `System.Device.Spi`, and what sits straight in `System.Device`, are named nowhere. No file has an alias of a namespace
  above a library, such as `System` or `System.IO`, or a `global using` of a library. Only the drivers' project takes
  the `System.Device.Gpio` or `System.IO.Ports` package. `HardwareLibrariesTests`, in `tests/Nagwag.Rules.Tests`, holds
  all of this. For the code it reads every dotted name that starts at `System` from a file's tokens, so a name in a
  comment or a string never counts. For the packages it reads every `PackageReference` in each build file the package
  walk allows, in any case and in a list written with semicolons too.
- **A string that reaches an outside tool or the kernel stays in its adapter.** `rpicam-`, the start of the camera
  utilities' names, is written only in `Camera/Hardware/Rpicam/`, its unit mirror and its mirror in
  `tests/Nagwag.Devices.Drivers.IntegrationTests`. The kernel's path for the pulses, `/sys/class/pwm`, is written only
  in `Motors/Hardware/Pwm/` and its mirror, and the path for the 1-Wire probes, `/sys/bus/w1`, only in
  `Motors/Hardware/OneWire/` and its mirror. `GuardedStringsTests` holds these, in a table where each string has its
  own folders. It reads the text of every string token, all literals, raw and UTF-8 ones too, and an
  interpolation's text, so a comment or a name never counts.
- **A part's driver lives where the device can tell it is real.** The device knows a real driver by its project, so any
  type in `src/` that takes one of the contract's parts lives in the drivers or the pretend devices, only an interface
  may live in the contract too, and every `ILightsHardware` lives in the pretend devices. `DriverPlacementTests`, in
  `tests/Nagwag.Rules.Tests`, holds both over the compiled types. A part is each interface of the contract that extends
  `IReportsHealth`, worked out and never listed.
- **The head's motors stay with its loop.** In `src/` only a file in the drivers' `Motors/Loop/` calls the pulse port
  or the heartbeat's, so it alone keeps pulses and edges. `PulseWritersTests` holds it.
- **The bench's command line reaches the device service only through the contract.** Of our projects it references
  that one alone, straight or through another (`BenchCliReferencesTests`). A build file embeds only a Markdown file
  inside its project, and only `Nagwag.Bench.Cli` names a user secrets store (`BuildFileAllowListTests`).

[guide]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/guides/write-tests.md
[f0014]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0014-test-first.md
