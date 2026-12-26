---
paths: ["tests/**"]
---

# Tests: the how of every rule

Loaded when a file under `tests/` is read or edited. It holds one project for each project in `src/`, named for it with
`.Tests` at the end, or `.IntegrationTests` for a test that starts a process or binds a real socket. Beside them are nine
more: `Nagwag.Rules.Tests`, which holds the rules that read the whole repository, four shared test libraries,
`Nagwag.Storage.Testing`, `Nagwag.Testing`, `Nagwag.Bench.Testing` and `Nagwag.Devices.Contract.Testing`, and four programs
of the tests' own: `Nagwag.Devices.Service.FailingHost`, `Nagwag.Devices.Drivers.ScriptedRpicamStill`, the stand-in for the
camera's still utility and for Piper, `Nagwag.Bench.AlertEye`, a pretend Eye with an alert on that a person starts to order
it from the chat, and `Nagwag.Bench.Checks`, which a person starts to play evals with the real model, have a judge mark what
was said, type 25 lines into the real command line, or play a kept run back for nothing. `csharp.md` holds here too.

The framework's how-to is [Write and run tests][guide]: the commands, the shared fakes and how a test project is
added. This file holds the rules, and names the part of that guide for each. Nagwag's own golden files, and how
one is written again, are in [Regenerate a golden file](../../docs/guides/regenerate-a-golden-file.md).

## What every test is

- **Written first, and seen failing** ([the framework's ADR 0014][f0014]). The how is in
  [The loop of a step](../../docs/CLAUDE.md#the-loop-of-a-step).
- **A constraint is built fresh for each assert**, never one local shared by two.
- **A character that doesn't show is looked for with an ordinal search**, such as `IndexOfAny`. NUnit's `Does.Contain` on
  text compares by culture, so it "finds" one, such as a right-to-left mark, in any text.
- **Offline.** No network, no model and no Docker. `FakeChatClient` plays the model and `StubHandler` answers HTTP.
  They are the framework's shared fakes (*Use the shared fakes*); which framework package a test project takes is
  settled in its part, on Louis's word.
- **Platform-neutral.** Tests run on Linux too, in a cloud thread. Build a path with `Path.Combine` or forward
  slashes, never a drive letter or a backslash. A test that needs a tool the machine may lack skips itself and says
  why (*Keep tests platform-neutral*). A test that stages a failed read also asserts that the read was refused, since
  .NET names the same fault differently on each system.
- **In the folder that mirrors the source**, its namespace too, and at most 400 lines a file (*Where a test goes*).
- **In an integration project when it reaches past its process.** A test that starts a process, binds a real socket,
  opens Mongo or needs a tool lives in the project's `.IntegrationTests` project, and its class is
  `[Category("Integration")]`. `IntegrationPlacementTests`, in `tests/Nagwag.Rules.Tests`, reads every attribute's
  category from its syntax tree, so a name in a string or a comment never counts: `Category` by any spelling, an
  attribute named `Integration`, and a `Category = "..."` argument on any attribute. A value that isn't one plain
  literal is named as unreadable. In a unit project it names an Integration category anywhere, on a class whether or
  not it holds a test, a method, a nested class or the assembly, and any `SetCategory` call, since NUnit carries a
  class's category to the tests nested in it and derived from it and CI's unit run leaves Integration out. In an
  integration project each test class carries the mark, and so does a class that starts a process (`Process.Start`,
  `ProcessStartInfo`, `new Process`). No key sees a socket, Mongo or a tool, so those are checked in review. `Bench`,
  the category of a case that may drive a real part, stands only in an integration project, on a class that is
  `Integration` too, never on a whole assembly. The same test holds it.
- **The drivers' integration tests are also a program**, with NUnit's own runner: the bench runner, which
  [this how-to](../../hardware/eye/guides/run-the-bench-runner.md) starts on the Pi. `UsageReports` switches Microsoft's
  usage reports off in it, which `TheBuiltRunner_SendsNoUsageReports` holds. The built runner's `--list-tests` takes no
  notice of `--filter`. A run exits 8, "zero tests ran", both when every picked test is Ignored and when the filter
  finds nothing, so read `total:`.
- **No test in an integration project has `[Retry]`, and a `[Repeat]` there gives only its count.** `[Retry]` drops a
  failed assert once a later try passes, and a `[Repeat]` told not to stop drops a thrown failure. A plain `[Repeat(n)]`
  stops at the first round that isn't a pass. `BenchRepeatTests`, in `tests/Nagwag.Rules.Tests`, holds it.
- **A test that jumps the time of day uses its clock's `Jump`, never `AdjustTime`,** which moves the steady time too.
- **A set-up fixture's failed teardown fails nothing.** A `[OneTimeTearDown]` that throws in NUnit's `[SetUpFixture]` is
  printed, and the run still says `Passed` and exits 0. A `[OneTimeSetUp]` that throws there fails every test under it.
- **No test project references another.** A test project is one that takes `Microsoft.NET.Test.Sdk`.
- **Shared test support is a library in `tests/`, never a test project.** It sets `IsTestProject` to false, holds no
  tests, ships nowhere, and no project in `src/` references it. Every test project that needs it references it, as three
  of them reference `Nagwag.Storage.Testing`, the durable write's fake. A test's own program, such as
  `Nagwag.Devices.Service.FailingHost`, which the service's integration tests start, or `ScriptedRpicamStill`, which the
  drivers' and the device service's integration tests start, keeps the same three rules. `TestProjectReferenceTests`, in
  `tests/Nagwag.Rules.Tests`, holds this rule and the one above, as the framework's `ProjectReferenceTests` does there.
- **A support library may be a friend of a `src/` project**, as `Nagwag.Storage.Testing` and `Nagwag.Bench.Testing`
  are, and the compiler keeps the project's internal types out of the library's public signatures. A `WallsTests` holds
  the friends of the storage and of the device service to an exact list; none does for the bench's command line.
- **A device tool is tested on its pretend twin first.** Its tests run against the pretend device first, then the
  real one, and the same tests run against both, on one shared contract
  ([decision record 0001](../../docs/adr/0001-three-standing-rules.md)).
- **A blocking fake in a timed loop blocks the thread that moves the clock.** `PeriodicTimer` runs the loop's
  continuation on the thread that fires the timer, and under `FakeTimeProvider` that is the thread calling `Advance`.
  So a fake that blocks inside the loop blocks that `Advance`. Run it inside `Task.Run`; a second `Advance` from
  another thread still moves time and returns.
- **A test judges a jump of the clock by the clock's time**, since one `Advance` over many periods gives a
  `PeriodicTimer` loop only a few passes. A test that moves a fake clock waits for the code's whole round to end.
- **A fake that holds a call holds it far longer than any wait in the test**, so nothing passes because the hold ran
  out. A fake of a chip also does what the sheet says of a call at the wrong moment, or it hides that fault. After a
  test lets a held call go, it waits for a sign that comes after the last thing the code does with it, never for a fixed
  time.
- **A test helper that waits uses `ConfigureAwait(false)` on every await**, held by a test with a counting
  `SynchronizationContext`, since `Assert.ThrowsAsync` blocks its caller's thread.
- **Nothing hangs the run.** A shared contract test bounds each call it awaits in real time, and a planted mistake
  that would hang is swapped for one with the same effect that ends, which the report says.
- **A test of a child process's output writes more than one pipe's worth** (64 KiB), or a defect that reads only
  after the child exits stays hidden.
- **A watch judges the time that passed with its last known input before it takes the new one.** A test that
  crosses a bound says what the last input was.
- **A log line written after the act is waited for itself, with a bound.** A test that reads a line the code writes
  a moment after the act it triggers waits for that line, up to a bound, and never reads the log straight after.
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
  so a person's own are never read. A test that starts the bench's command line points `LOCALAPPDATA` at one too, since
  the program reads that variable itself for its photos. .NET's own local-data folder ignores it on Windows.
- **A setting's variable has two forms**, `A__B` and `A:B`, in any case. Whoever forces one on a child removes both.
- **A test that kills a process it didn't start** waits with `WaitForExit(timeout)` before it deletes that process's
  files, since `WaitForExitAsync` can return before Windows lets go of them.

## Which tests run, and when

- **While a step is built**: the tests of what the step touched, and `Nagwag.Rules.Tests` whole.
  [The loop of a step](../../docs/CLAUDE.md#the-loop-of-a-step) says how, and *Run them* has the commands.
- **Before a pull request**: `main` merged in, then the full suite of unit tests, as the loop of a step says.
- **An aborted run still prints `Passed!`**: look for `Test Run Aborted`, or compare the count with the last one.
- **On GitHub**, the check in `.github/workflows/ci.yml` runs on every push to a pull request and every push to
  `main`: it restores, builds and runs the unit tests, on Linux, leaving out the `Integration` category. Before the
  restore it fails when git tracks a file under a folder named `bin` or `obj`, in any case. Then it
  runs, as a step of its own, each integration project that needs nothing the runner lacks, named one by one: today
  the device service's, which starts a program built beside it and reads its exit code, and binds real loopback
  sockets, and the drivers', which start the still utility's stand-in as a real child and see it killed and gone, and
  their own built program, leaving out `Bench`. It doesn't replace the full suite run by hand before a pull request.

## What is still checked by hand

No test can hold every rule. The rules left to judgement, which every review checks by hand, are the list in
[tests-by-hand.md](tests-by-hand.md).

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
  cleanly, so no test can see whether Louis said yes to it: a review that sees the list gain a line looks for his yes in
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
  `ServerGarbageCollection`, `Optimize` and `UseWPF`, since none of them steers a restore. Only an integration test
  project under `tests/` may set `EnableNUnitRunner`, which `BuildFileAllowListTests` holds. No binary is committed, and
  no `global.json` exists until a plan brings one. The walk skips `bin` and `obj` as build output, so a file tracked
  there, which MSBuild imports from `obj`, is refused by CI's own step before the restore. Some ways stay outside the
  repository, and so outside the test: the machine's and the user's own NuGet settings, whose sources and mappings the
  two `<clear />`s in `nuget.config` remove, the command line, environment variables, a `Directory.Build.rsp` in a
  folder above the repository, and a package already in the machine's cache, which a restore takes without asking its
  feed.
- **The hardware libraries stay in their adapters,** so the rest of the drivers reaches a board only through a small
  port. Each is named only in its adapter's folder under `src/Nagwag.Devices.Drivers/` and that folder's mirror in
  `tests/Nagwag.Devices.Drivers.Tests`: `System.Device.Gpio` in `Gpio/`, `System.IO.Ports` in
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
  `Motors/Hardware/OneWire/` and its mirror, and the kernel's list of the board's hardware, `/proc/device-tree`,
  only in `Board/Hardware/Proc/` and its mirror. `GuardedStringsTests` holds these, in a table where each string has
  its own folders. It reads the text of every string token, all literals, raw and UTF-8 ones too, and an
  interpolation's text, so a comment or a name never counts.
- **A part's driver lives where the device can tell it is real.** The device knows a real driver by its project, so any
  type in `src/` that takes one of the contract's parts lives in the drivers or the pretend devices, only an interface
  may live in the contract too, and every `ILightsHardware` lives in the pretend devices. `DriverPlacementTests`, in
  `tests/Nagwag.Rules.Tests`, holds both over the compiled types. A part is each interface of the contract that extends
  `IReportsHealth`, worked out and never listed.
- **The head's motors stay with its loop.** In `src/` only a file in the drivers' `Motors/Loop/` calls the pulse port or
  the heartbeat's, so it alone keeps pulses and edges. Beneath the port, only `GpioHeartbeatLine` takes an output pin
  and only `GpioLines` names a `GpioController`; a new output adds its file to that test. `PulseWritersTests` holds it.
- **The bench gate's list is held to decision record 0004** by `BenchGateProofTests`: a part joining by the fifth
  exception, the ReSpeaker HAT, names two Passed bench runs, the speaker one, and every other exception covers only its
  own part.
- **What the bench cases share is walled in.** `RunnerReachTests` keeps the drivers' integration tests' `Bench/` from
  naming a driver, the service, a hardware library, a process, a native call or reflection, and that project from
  any `global using`. It has one door: a file straight in `Bench/BoardMark/` may name the board's reader, by its three
  `using` lines. The same test holds that the runner's gate asks `MarkedBoard`.
- **A real bench rig runs only through `BenchCase.ForTheRun`,** which asks the gate and always stops it. `RealRigTests`
  finds the drivers' integration tests' real rigs by their bases, never a list, and names any other way to build, keep
  or run one. A pretend rig outside `Bench/` has a name that starts `Staged`. Past a rig's own file, only the test
  `ARealRigThatWasOnlyBuilt_CanBeStopped` may build a real one, calling no `…Async` but `StopAsync` and `AssertItEndsAsync`.
- **The bench's command line only calls the device service.** Of our projects it reaches the contract, the watch pack and
  `Nagwag.Storage` alone (`BenchCliReferencesTests`), and holds no pack of its own (`PackPlacementTests`). A build file
  embeds only a Markdown file in its project, and only the bench names a user secrets store (`BuildFileAllowListTests`).
- **No `Nagwag.Devices.*` project in `src/` reaches the voices**, in `Nagwag.Packs.Watch`, straight or through another
  (`DevicesStayOffTheVoicesTests`, for [record 0021](../../docs/adr/0021-speech-is-made-on-the-main-computer.md)).

[guide]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/guides/write-tests.md
[f0014]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0014-test-first.md
