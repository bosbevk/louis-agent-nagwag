---
name: do-a-step
description: Builds one step of a plan in Nagwag's repository, test first, a device tool's test on its pretend twin first. Use when a step of a Nagwag plan starts, when Louis says go, nxt or continue for a step, or when a fix or a small change is about to be built. Holds what to read first, how the test is written and seen failing, which tests run while building, the rules that stay checked by hand, and when to stop and ask, for the boundary review or a part that isn't on the bench.
---

# Do a step

A step is one commit with its test, small enough for Louis to review in about ten minutes. Six stops come first.

1. **Build only the step Louis asked for.** Not the next step, and not a tidy-up beside it.
2. **The test comes first, and you see it fail.** It fails on an assertion, not on a compile error. Keep the
   failing output. The step is shown with it, and it is told there and in the pull request, never in a comment in
   the test: no "written first", no "failed on the red run" ([the framework's ADR 0050][f0050]).
3. **A choice the plan doesn't settle stops the step.** Send it to its owner with
   [`/put-a-finding`](../put-a-finding/SKILL.md), whose pick is taken; run as a builder, hand it back to the session
   that started you, which sends it. Nothing that depends on the choice is built first.
4. **Code changes by editing the file, never by a script.** A rename goes through Rider's rename, which follows
   every reference ([the framework's ADR 0052][f0052]). A pure move may copy whole line ranges, proved
   byte-identical ([the framework's ADR 0054][f0054]).
5. **A step that can reach the siren, a relay or the armed state stops for its boundary review**, on the same push
   as the code review, as [the hard stops](../../../docs/CLAUDE.md#hard-stops) say.
6. **Nothing is bought.** A part the step needs that isn't on the bench is said, with its South African shop's
   page, and never ordered ([the hard stops](../../../docs/CLAUDE.md#hard-stops)).

## Read before you write

During the planned test keep the prediction, version, conditions and observed result together. Label simulation
and physical measurements separately. Use /test-on-the-bench for a real device. Leave absent readings unknown.
Capture this in the step's existing record without adding a reporting task.

- **The step in the plan**: what it builds, its test, and the types its namespace map names. Hold each name you
  are about to write, the plan's too, to [the framework's ADR 0126][f0126] and ask whether a reader would know what
  it is without looking it up. A doubtful one goes to its owner as a finding before it is written, never quietly
  renamed. If the plan, the step, or a file or folder it names, a scratchpad file too, isn't there, stop and say
  what is missing. Never make up a stand-in to work on.
- **The code the step touches**, and how the repo solved the nearest problem.
- **Everything that reads a name you change.** Search the whole repo for the old name, with Rider's `search_text`,
  before the change, and change every reader in the same step.
- **The tests that will run against it.** *Which tests to run while you build*, below, says how to find them.
- **What the step fits.** When a step fits something, search the docs, their pictures' JSON and their alt texts for
  "yet", "nothing makes", "today", "pretend" and "only" beside its name. A text that names a doc names one there now.
- **The room the step needs.** Before a new type or a new member goes in, count the file's code lines against
  `csharp.md`'s 200 (blank and comment lines don't count) and the folder's source files against its six.
  `FileSizeTests` and `FolderSizeTests` hold both once the step is built. A file or a folder the step would push
  over is a finding to put before the code, with where the new part could go instead, never found after the test
  passes.
- **A project's first code.** Rules that skipped the project while it was empty now read it. As soon as
  `Nagwag.Rules.Tests` references it, run those tests whole, right then, not at the step's end.
- **The programs it touches.** A step that adds, removes or renames one of the five programs changes `hosts.md`'s
  paths in the same commit, and `ProgramsTests` fails when they stop matching
  ([repo-map.md](../../rules/repo-map.md)).
- **What the step waits on outside the repository**, such as a package version, a tag or a token, is checked
  first. A missing one stops the step before any file changes, and is said with what would unblock it. The
  framework's feed is one: its token is the session's alone, so a builder runs `dotnet` plainly, and a restore error
  that names the feed, such as a 401, stops the step until the session has restored with the feed's sign-in.
- **The docs of what the step rests on, on the web.** A library call, an API, a platform's limit, a tool's flag or
  a part's rating that the step uses is read in its own documentation or its maker's data sheet that day, never
  recalled. The step's explanation says what was read, with the link.

## Test first

A step that changes behaviour starts with its test ([the framework's ADR 0014][f0014]).

1. **Write the test** for the behaviour the step adds, in `tests/`, in the folder that mirrors the source:
   `tests/Nagwag.Devices.Emulators.Tests/Camera/` tests `src/Nagwag.Devices.Emulators/Camera/`. A fix starts with
   a test that reproduces the bug. With no test project yet, adding one adds packages, so the step stops before
   the test is written and puts the packages to Louis with [`/put-a-finding`](../put-a-finding/SKILL.md).
2. **See it fail for the right reason.** Run just that test, with `dotnet test <project> --filter
   "FullyQualifiedName~MyTests"`. Give a new member a stub, `throw new NotImplementedException()`, so the test compiles
   and fails on its assertion; a test written only through members that exist needs none. Where that throw would fire
   before the assertion (a constructor, a member on the arrange path), stub with the emptiest answer instead (0, false,
   a completed or faulted task, no check), so each case fails on its own assertion; a stub returning defaults lets the
   cases that must stay quiet pass on the red run, so the step names them. Keep the output. A red case inside
   `Assert.Multiple` can hide a throw from the trx's message, so read each failed case's stack trace too (N2.2.1.2.4's
   L1). A new test that is green from the start, such as a check of a guarantee that already holds (a cross-check, a
   contract, a pin), is proved by putting the mistake in on purpose: seed it in the tree with Edit, see the test fail,
   name its red output, and take it out. Or prove it on a changed copy in your own scratchpad folder, made to fail, then
   remove the copy. Where a case has two checks, put the count at
   the part first, or the other check hides it. Plant and revert a seeded defect as whole lines, mark it with one word,
   and grep for that word after each revert. After the last revert, a file you touched only to plant in shows no line in
   `git status`. A rules test the repository already passes is proved red by stubbing its readers to find nothing, so
   its planted cases and self-check fail; with no code to stub, prove each planted case by an exact expected list, a
   passing case beside each failing one (`AgentPointerTests`). Code on its own thread (`Task.Run`): move a
   `FakeTimeProvider` one tick short of the deadline, let real time pass briefly, then move the last tick (N7.5). Such a
   test waits through a helper that asserts it finished within the wait, so red fails on an assertion, not a timeout. A
   test of a fitted driver waits on `StartupSignal`, not `ApplicationStarted`. A git read is the only command in its
   Bash call: the git guard refuses a chain after it. A test that fails only by chance gets the delay that makes the
   race certain: the old test then fails, the new one passes, and the new one still fails when what it waits for never
   comes. A planted mistake that goes red on the real thing and stays green on the fake means the fake's test is too
   blunt: sharpen it until it goes red too. Read each red test's message: a failure the stub itself threw is no red.
3. **Write the code until it passes.** Then run the project's whole suite, not only the filter, and tidy with
   everything green. After adding cases to a shell suite, such as a hook's, say the rise its count should show and
   why, and check it did: the git guard's suite counts each case, then one more for each new passing Bash case that
   spells git with no operator in it and for each passing heredoc into the agent's own folder.

**A device tool is tested on its pretend twin first** ([decision record 0001][n0001], and
[tests.md](../../rules/tests.md)). The test is written against the shared contract in `Nagwag.Devices.Contract`,
not the pretend device's insides, and runs against the pretend device first. The same test then runs against the
real device, in the part that brings it, and every place the two differ is written down.

**The rules that need judgement**, which no test holds, are checked by hand in its review, against
[the list in tests.md](../../rules/tests.md#what-is-still-checked-by-hand)
([docs/CLAUDE.md](../../../docs/CLAUDE.md#the-loop-of-a-step), *Which tests, and when*). The step says which
checks it ran. A test of a refusal asserts the words that name its reason, not only that it stopped: a non-zero exit
or a thrown error is what every refusal gives, so a check that refuses for another reason turns the test green with
the code broken. A case that must pass sits beside each one, to prove the comparison was made. A device that refuses a
request past its limit is the first place this matters ([decision record 0004][n0004]).

A fake fails the way the real thing does, at the point the test is about, so read the real one's source or data
sheet before you write it. A pretend device takes its time when slowness is what is tested, and refuses what the
real one refuses, or the test passes on broken code. A docs-only or configuration-only step has no test first, and a
change the tests can't reach says how it was checked instead. The shared fakes and how a test project is added are
in the framework's [Write and run tests][guide].

A wall test, one that reads compiled code for who may call a method, proves each kind of catch with a caught case:
a type of its own that holds only that offence, in a `CaughtCases/` folder beside the wall, asserted by its name.
Nested in the wall's class it is charged to the class, which already calls the target (N2.2.1.2.4's L1).

Loosening a rule test, so that it holds less than before, takes three things. A direct test of the loosened reading,
with a case that lasts whatever the repository later holds, as `MessageUseTests` compiles its own. A look for other
ways round the rule that the new reading leaves open. And what the rule holds, listed before and after and compared,
so nothing drops out unseen.

A deletion's test first is a list that names what goes, changed first and seen failing on the thing still there. A
removed test case only stops running, so it can't fail: when a list is all there is, say so when the step is shown. A
test that must stay quiet can't be seen failing first either: name it as one when shown, and prove it with a seeded
defect. A step that changes a rule searches the tests for each case pinning the old one, and names them.

A refactor that changes no behaviour has no new test first either. Fowler's refactoring changes the code's inside
"without changing its observable behavior", so the tests already there hold it, passing before and after, unchanged.
Show them named, with what they assert, and say that no new one was written. Logic that only moves, into a new class
too, stays held by them. A refactor that adds logic the old code didn't have, or changes what a caller sees, is not
pure: that part gets its test first. If no test holds the behaviour that moves, say so before moving it, and send it
to its owner with `/put-a-finding`. A pure move of a nested class to its own file is proved by a
diff after dedenting, where only access modifiers and the type's own name differ; after Rider's safe delete, check
the file is gone. Rider's move-to-namespace leaves the file, so a move to a new folder adds a byte-identical file move.

A check over the real `src/` is seen red too, by a file planted there for one run and deleted after. Lift code out first
as it is, with its tests unchanged and green, then add new behaviour with its own failing test.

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
- **On a PC short of memory**, build and test with `-m:2 --nodeReuse:false`, one build or test run at a time, and
  test with `--no-build` once built ([MSBuild's switches](https://learn.microsoft.com/visualstudio/msbuild/msbuild-command-line-reference)).
- **The full suite of unit tests runs before the pull request**, after `main` is merged into the branch, and it
  must pass ([the framework's ADR 0075][f0075]). It is not run while a step is built.

## Who builds it

The software engineer builds a step's code, never the session that talks to Louis. A builder hands back unbuilt a
brief whose text names no model and no effort. It hands back the files it changed, the test failing and then passing,
the tests it ran, and anything it stopped on. If you are the session, read [briefing.md](briefing.md) before you brief
a builder, and again before you check what it hands back. Then finish the step with
[`/finish-a-step`](../finish-a-step/SKILL.md).

## An example

The framework's own, FX204, the guide's bar crashing when an answer grew a form. The test came first, in the
folder that mirrors the source: `CaptionHandOverTests.AnAnswerThatNowNeedsTheTalk_DoesNotLeaveAsACaption` plays a
caption, then a form, then letting go. Run alone, it failed on its assertion, `But was: <Turn>`, which was kept to
show. One line in `CaptionHandOver.Draw` made it pass. Then the whole web test project ran, 1,381 tests, and the bar
was looked at in a browser.

## References

- [docs/CLAUDE.md](../../../docs/CLAUDE.md), *The loop of a step*, *Which tests, and when* and the hard stops
- [Decision record 0001][n0001], the pretend twin first, and [record 0004][n0004], a device's own limits
- [tests.md](../../rules/tests.md), [csharp.md](../../rules/csharp.md) and [repo-map.md](../../rules/repo-map.md)
- [The framework's ADR 0014][f0014], test first, and [ADR 0075][f0075], test what you touch
- [The framework's ADR 0052][f0052], edit never a script, and [ADR 0054][f0054], a move may copy line ranges
- [The framework's ADR 0050][f0050] and [ADR 0126][f0126], comments and names
- The framework's [Write and run tests][guide]: the commands, the shared fakes, the golden files
- Martin Fowler, [Definition of refactoring](https://martinfowler.com/bliki/DefinitionOfRefactoring.html) and
  [refactoring.com](https://refactoring.com/): "a series of small behavior preserving transformations"
- The framework's [do-a-step](https://github.com/bosbevk/louis-agent/blob/main/.claude/skills/do-a-step/SKILL.md),
  rewritten here

[n0001]: ../../../docs/adr/0001-three-standing-rules.md
[n0004]: ../../../docs/adr/0004-a-devices-limits-live-in-the-device.md
[f0014]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0014-test-first.md
[f0050]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0050-summaries-like-a-person.md
[f0052]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0052-edit-never-script.md
[f0054]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0054-a-move-may-copy-line-ranges.md
[f0075]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0075-test-what-you-touch.md
[f0126]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0126-a-name-says-what-it-is-by-its-kind.md
[guide]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/guides/write-tests.md
