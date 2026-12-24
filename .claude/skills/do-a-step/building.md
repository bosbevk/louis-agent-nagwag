# Building and testing a step

Part of [`/do-a-step`](SKILL.md).

## Which tests to run while you build

Louis, 2026-11-07: "We should only run the tests of the code we touched, and when done at the end run a full
suite".

- **The projects the step touches.** That is the step's own test project, and the project that tests anything it changed.
- **The rules that read the whole repo**, on every step: `Nagwag.Rules.Tests`, run whole. Its `FileSizeTests` and
  `FolderSizeTests` hold `csharp.md`'s sizes, `SolutionListsEveryProjectTests` that `Nagwag.slnx` lists exactly the
  projects of `src/` and `tests/`, and `ProjectNameTests` that a project is named for its namespace, starting
  `Nagwag.`. `PackagesTests` holds `Directory.Packages.props` as the one list of packages; no test sees Louis's yes
  for a new line, so a review finds it in the plan
  ([record 0019](../../../docs/adr/0019-one-package-list-its-sources-mapped.md)).
- **Every project that reads a shared file.** What you touch is every project that reads the file, not the folder
  the file is in. The device contract is read by the pretend devices, the device service and the agent's pack.
  Search for who reads a file before you change it, and run their tests.
- **The full suite of unit tests runs before the pull request**, after `main` is merged into the branch, and it
  must pass ([the framework's ADR 0075][f0075]). It is not run while a step is built.

A step that moves tests lists their cases before and after, with `--list-tests -- NUnit.DisplayName=FullName` on
`dotnet test`. The plain list hides which rig a case ran on.

A `FullyQualifiedName~X` filter also matches a set-up fixture named `X`, and then runs its whole project.

## On a PC short of memory

Build and test with `-m:3 -nodeReuse:false`, which this laptop's whole runs have used without running short, or with
`-m:2` beside another session's run. Start one run at a time, then use `--no-build`. `dotnet run` doesn't pass those
switches on and leaves MSBuild processes behind, so build first and start it with `dotnet run --no-build`
([MSBuild's switches](https://learn.microsoft.com/visualstudio/msbuild/msbuild-command-line-reference)).

## While builds are paused

Write the rows, the shapes, the stubs, the tests and the docs' drafts first, and leave the red run for later. No body is
filled in until its test has been seen red, and code already drafted waits in the scratchpad. Then hand back saying that
nothing ran, that the docs are ahead of the code, and which page runs ahead.

## Scratch paths

Write a scratch path out in full. The path guard refuses a shell variable in a path it has to judge.

[f0075]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0075-test-what-you-touch.md
