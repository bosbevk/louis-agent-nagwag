# Building and testing a step

Part of [`/do-a-step`](SKILL.md).

## Which tests to run while you build

Louis, 2026-11-07: "We should only run the tests of the code we touched, and when done at the end run a full
suite".

- **The projects the step touches.** That is the step's own test project, and the project that tests anything it changed.
- **The rules that read the whole repo**, on every step: `Nagwag.Rules.Tests`, run whole. Draw the changed pictures
  first, since a picture that draws wrong can still change its doc, and this run reads the docs. Its `FileSizeTests` and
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

## A builder who only drafts

A builder briefed to draft, and to write nothing in the checkout, still sees red and green. It tries them in a scratch
copy of `src`, `tests` and the root build files, without `bin` or `obj`. It puts its drafts over that copy, and takes the
copy away at the end. Before it hands back, it compares each drafted file's base with the checkout, and names the files
to merge and not copy.

## Running a built integration test on Linux

A step that changes how a program starts, stops or writes its output is run on Linux too before it is pushed. With
Docker Desktop running, copy the test project's `bin/Debug/net11.0` into a folder in the scratchpad. Copy it with
`tar -C <out> -cf - . | tar -C <folder> -xf -`, and list the folder before starting the container. Put `Nagwag.slnx`
one level up from the copy. Mount that in `mcr.microsoft.com/dotnet/sdk:11.0`, with `--rm` and a `timeout`; in Git Bash
set `MSYS_NO_PATHCONV=1`. Inside, `unset ASPNETCORE_HTTP_PORTS`, which the image sets and the service's address guard
refuses, then `dotnet test <the dll> --filter …`. Each container has its own port 5100, so several run side by side. A
script stops a program it started in the background with TERM, since bash starts it with Ctrl+C ignored. A test that
needs a tool the image lacks isn't covered.

That copy is enough only for tests that start the device service. A test that starts the bench's command line finds it
by climbing to the folder that holds `Nagwag.slnx`, so also copy `src/Nagwag.Bench.Cli/bin/Debug/net11.0` and
`src/Nagwag.Bench.Cli/appsettings.json`, and put the test project's output at its own repository path too, each at its
own path under that folder.

A Windows build holds no Linux launcher for `ScriptedRpicamStill`, the stand-in for the camera's still utility, so the
camera adapter's integration tests fail in that copy. Publish
`tests/Nagwag.Devices.Drivers.ScriptedRpicamStill` with `-r linux-x64 --self-contained false` and `-o` naming a folder
in the scratchpad. Take the stand-in's `.exe` out of the copy, and copy the published launcher, the file with no ending,
into it.

When a test races, run the container with `--cpuset-cpus 0-3`. It stands in for GitHub's small runner, which has
[4 CPUs for a public repository](https://docs.github.com/en/actions/reference/runners/github-hosted-runners).

## The last build

The step's last clean build comes after the formatter's changes are settled. A change after it makes the built copies
stale, and a `--no-build` run then tests the older code.

## A slow run, and one that was cut off

Know how long a run should take before you call it hung. On this PC the drivers' unit tests take about 30 seconds, so
minutes of silence from them are worth looking into. The service's integration tests take about 4 and a half minutes,
and its unit tests just under one, so give those their time before you stop them.

Give a run a limit longer than it takes. To see that it moves, add `--logger "console;verbosity=normal"`, which shows
each case as it passes. A run that a time limit cut off still prints `Passed!`, so that word in its log is no result.
Compare the total with the one you expect.

A run cut by the shell's time limit reports a crashed test host; check the time first, and split the run.

## When code moves together with its tests

Put the new home's shells and its tests in first: each type with its members, stubbed as the skill's *Test first* says.
The caller stays on the old code for the red run, so what goes red is the new home and nothing else. Then fill the
shells, see them green, move the caller over and take the old code out.

Before half of a method moves out of a `try`, list what the other half's exceptions were catching, since a check may be
hiding there. In N1.5's step 1 the read of the Eye's health moved out, and the sentence made from it stayed behind.
Making that sentence had been what caught a health with a hole in it, so the reader had to check for one itself. A check
found this way is new logic in the new home, so it gets its own failing test.

## On a PC short of memory

Build and test with `-m:3 -nodeReuse:false`, which this laptop's whole runs have used without running short, or with
`-m:1` while another session runs too. Start one build at a time, the other sessions' counted, then use `--no-build`.
`dotnet run` doesn't pass those switches on and leaves MSBuild processes behind, so build first and start it with
`dotnet run --no-build`
([MSBuild's switches](https://learn.microsoft.com/visualstudio/msbuild/msbuild-command-line-reference)). When memory
is shorter still, add `-p:UseSharedCompilation=false` and build one project a call.

While a program from the same checkout is running, what works is a Debug build only, with
`--no-restore -m:1 -nodeReuse:false -p:UseSharedCompilation=false`, so no build process stays behind.

## While builds are paused

Write the rows, the shapes, the stubs, the tests and the docs' drafts first, and leave the red run for later. No body is
filled in until its test has been seen red, and code already drafted waits in the scratchpad. When the stubs and tests
are written and the build slot hasn't come, hand back saying that nothing ran, that the docs are ahead of the code, and
which page runs ahead. When the tests compile but can't run yet, hand back the exact cases that must fail, each with
what it should show.

A fault in code that is already built can still be proved: run that built program on made-up input, and keep what it
says. It proves the code as it was built, not what you changed since.

Write the pictures' JSON too. A picture is still drawn while builds are paused, with the copy of the tool already built,
as [`/draw-a-diagram`](../draw-a-diagram/SKILL.md) says in step 2.

For a change to a skill or a rules file, count its lines and check its links by hand, and name the rule tests still to
run: `SkillFilesTests`, `SkillPointerTests` and `InstructionFileSizeTests`.

## Before a version change

When a step takes a new version of a package that shapes what the model is sent, write the golden files of that on the old
versions first, then change the versions. The diff then shows what the new version changed.

## Seeing a coloured screen

A test redirects the console, so it gets the plain screen and never the coloured one. In Git Bash,
`winpty -Xallow-non-tty <the built program>` gives the program a console of its own, with its keys piped in and what it
writes read from the output. Run it on a scripted model, so it costs nothing. In a shell that says nothing of its size,
winpty can stop at once with "Assertion failed" about `cols` and `rows`.

## After changing a project file or the solution

Check the file's line endings with `git ls-files --eol <file>`, run on its own, never with `grep`, which on Windows
can't be trusted to see them. On a Windows checkout a project file and
`Nagwag.slnx` say `w/crlf`. When one says `w/lf`, run `unix2dos` on that one file, by its name, and check again. A file
that `.gitattributes` keeps at LF and that got CRLF goes back the same way with `dos2unix`.

## Scratch paths

Write a scratch path out in full. The path guard refuses a shell variable in a path it has to judge.

When the work stops, the hand-back names each draft kept for a later step and where it is, and says that the scratchpad
can be emptied, so whoever needs a draft saves it first.

[f0075]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0075-test-what-you-touch.md
