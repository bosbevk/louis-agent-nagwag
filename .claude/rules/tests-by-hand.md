---
paths: ["tests/**"]
---

# Tests: what is still checked by hand

The list behind [the tests' rules](tests.md#what-is-still-checked-by-hand). It loads with them, on a file under
`tests/`.

`Nagwag.Rules.Tests` holds every rule a test can read today, and each rules file names the test beside its rule.
What is left needs judgement, so no test can hold it, and every review checks it by hand against this list. A step
that brings a test for one takes it off the list in the same commit.

- No message text inline, and the ask-the-type shapes (`csharp.md`).
- A record a strict reader fills has no public property it works out itself (`csharp.md`).
- The message texts of `Nagwag.Bench.Checks`, `Nagwag.Bench.Testing` and `Nagwag.Bench.AlertEye`, and that each one's
  holes fit its template: `MessageEnumsTests` reads only `src/`.
- The own message of the framework's `JudgeFailedException` is never shown or kept, since it repeats what the model's
  side wrote (`LiveJudge`).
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
  outside `Camera/Hardware/Rpicam/`, in the watch pack outside `ProcessPiperChild`, or in the bench's command line outside
  `WindowsPhotoViewer`. Those three are the only places in them that start one.
- A real driver, or real lights hardware, written inside `Nagwag.Devices.Emulators`, which `DriverPlacementTests`
  takes for a pretend one.
- An agent's tools and its preloaded skills match the work its file names, and its Bash runs under the guard for its
  kind (`.claude/README.md`).
- No unit test starts a real camera or presence composition over the board's own hardware: `Composition:Camera` or
  `Composition:Presence` set to `Real` is run over it only on the Pi bench. The unit tests run the real drivers over the
  pretend camera hardware, lines and radar port.
- Each `Nagwag.slnx` entry is added by whoever writes the file: a project, its page in `docs/projects/`, a hook or a CI
  file by the software engineer, any other doc, a skill, a rule or an agent file by the technical writer.
- A change under `.claude/hooks/` or `.claude/agents/`, or to a `.claude/settings*.json`, carries Louis's own word,
  never an owner's pick, since each changes what the guards enforce (rule 10 of `docs/CLAUDE.md`).
- The bench gate, past what `BenchGateProofTests` reads: whether each proof names the right case, any name added to its
  list of parts that need one proof, and that the gate opens by its table alone.
- What `RunnerReachTests` can't see in the bench runner's `Bench/`: a type reached through `var`, or by its simple name
  from a namespace around `Bench/`, as `BenchRun` can be; a pin or port opened as a plain file; a name in code from a
  root outside the six it reads (`System`, `Microsoft`, `Nagwag`, `LouisAgent`, `ModelContextProtocol`, `NUnit`); a
  type loaded by its name in a string, such as `Type.GetType` or `Activator`; another type named `MarkedBoard` in a
  nearer namespace, which the gate would ask instead; and, since the door opens whole namespaces, anything else in
  them, such as `SpiChipSelects`, reached from `BoardMark/`.
- What `RealRigTests` can't see of a real bench rig: one made by reflection (`Activator`, `MakeGenericType`); a `typeof`
  that reaches NUnit through a list or a `TestFixtureData`; a real rig whose name starts with `Staged`; a check that
  keeps its rig after the case; a build-only test that hands its rig to a helper; a test written in the rig's own file;
  a static member there that builds the rig, called as `BenchCameraRig.Build()`, since a name before a dot is allowed;
  and a real driver built with no rig.
- A repeat `BenchRepeatTests` can't see: an attribute of our own that repeats a test (`IRepeatTest`), or `[Retry]` or
  `[Repeat]` under a `using` alias.
- A bench run's evidence (`/test-on-the-bench`): the run really happened and its observed values are true; a still
  carries no stranger's face; the repository's visibility suits what is committed (Louis, 2026-12-21: public is
  fine); and each verdict follows from its numbers. No file holds a key, an address or a serial number, each `.gz`
  opened. `RunPrivacyTests` reads the files, and the names of files and folders, for some of these. It can't see a
  picture; a secret with no name beside it, under another name such as `passphrase`, `pwd` or `key`, or after a plain
  colon or only a space; the later words of a secret without quotes; a secret in escaped JSON, or one of under eight
  characters; another part's serial number, unless it is 8 to 16 hex digits straight after `serial` or `serial number`;
  an address with its pairs joined by anything but `:` or `-`, or by nothing; a home network address; a Wi-Fi name; or
  the name of any device but a Hi-Link radar. No test sees a false answer about the radar either: that `none` is true,
  and that the rows match the log and the commit.
