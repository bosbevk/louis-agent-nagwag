---
paths: ["tests/**"]
---

# Tests: the how of every rule

Loaded when a file in a test project is read or edited: under `tests/`, which holds one project for each project in
`src/`, named for it with `.Tests` at the end, or `.IntegrationTests` when a test leaves its own process. Beside them
are three more: `Nagwag.Rules.Tests`, which holds the rules that read the whole repository, the shared test library
`Nagwag.Storage.Testing`, and `Nagwag.Devices.Service.FailingHost`, a test's own program. The C# rules in
`csharp.md` apply to a test too.

The framework's how-to is [Write and run tests][guide]: the commands, the shared fakes and how a test project is
added. This file holds the rules, and names the part of that guide for each. Nagwag's own golden files, and how
one is written again, are in [Regenerate a golden file](../../docs/guides/regenerate-a-golden-file.md).

## What every test is

- **Written first, and seen failing** ([the framework's ADR 0014][f0014]). The how is in
  [The loop of a step](../../docs/CLAUDE.md#the-loop-of-a-step).
- **Offline.** No network, no model and no Docker. `FakeChatClient` plays the model and `StubHandler` answers HTTP.
  They are the framework's shared fakes (*Use the shared fakes*); which framework package a test project takes is
  settled in its part, on Louis's word.
- **Platform-neutral.** Tests run on Linux too, in a cloud thread. Build a path with `Path.Combine` or forward
  slashes, never a drive letter or a backslash. A test that needs a tool the machine may lack skips itself and says
  why (*Keep tests platform-neutral*).
- **In the folder that mirrors the source**, with that folder as its namespace. A test file holds at most 400
  lines (*Where a test goes*).
- **In an integration project when it leaves its process.** A test that starts a process, binds a real socket,
  opens Mongo or needs a tool lives in the project's `.IntegrationTests` project, and its class is
  `[Category("Integration")]`. `IntegrationPlacementTests`, in `tests/Nagwag.Rules.Tests`, holds that a class is
  marked exactly when its project is an integration one, and that a class starting a process is marked: it reads
  `Process.Start`, `ProcessStartInfo` and `new Process` in the code, with comments and strings blanked first. No key
  sees a socket, Mongo or a tool, so those are checked in review.
- **No test project references another.** A test project is one that takes `Microsoft.NET.Test.Sdk`.
- **Shared test support is a library in `tests/`, never a test project.** It sets `IsTestProject` to false, holds
  no tests, ships nowhere, and no project in `src/` references it. Every test project that needs it references it,
  as three of them reference `Nagwag.Storage.Testing`, the durable write's fake. A test's own program, such as
  `Nagwag.Devices.Service.FailingHost`, which the service's integration tests start, keeps the same three rules.
  `TestProjectReferenceTests`, in `tests/Nagwag.Rules.Tests`, holds this rule and the one above, as the framework's
  `ProjectReferenceTests` does there.
- **A device tool is tested on its pretend twin first.** Its tests run against the pretend device first, then the
  real one, and the same tests run against both, on one shared contract
  ([decision record 0001](../../docs/adr/0001-three-standing-rules.md)).

## Which tests run, and when

- **While a step is built**: the tests of what the step touched, and `Nagwag.Rules.Tests` whole.
  [The loop of a step](../../docs/CLAUDE.md#the-loop-of-a-step) says how, and *Run them* has the commands.
- **Before a pull request**: `main` merged in, then the full suite of unit tests, as the loop of a step says.
- **On GitHub**, the check in `.github/workflows/ci.yml` runs on every push to a pull request and every push to
  `main`: it restores, builds and runs the unit tests, on Linux, leaving out the `Integration` category. Then it
  runs, as a step of its own, each integration project that needs nothing the runner lacks, named one by one: today
  the device service's, which starts a program built beside it and reads its exit code, and binds real loopback
  sockets. It doesn't replace the full
  suite run by hand before a pull request.

## Golden files, and the rule tests

- **What the model reads is pinned to a golden file.** A deliberate change regenerates the file, by running its
  tests with `LOUIS_UPDATE_GOLDEN=1`. In PowerShell, clear the variable after the run. Its diff is read before the
  commit: the diff is the review of the change. The commands are in Nagwag's
  [Regenerate a golden file](../../docs/guides/regenerate-a-golden-file.md).
- **A rule test that fails means the change broke a rule.** Fix the change, not the test. Never add a file to a
  ratchet list to get green (*Keep the rule tests green*).

[guide]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/guides/write-tests.md
[f0014]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0014-test-first.md
