# NCL3.1, the named checks (13 December 2026)

![NCL3.1 at a glance: the rules Nagwag held by hand, now tests in one project that reads the whole repository, in four groups, files and folders, projects, the compiled code and messages, all over one walk with samples that fail](diagrams/NCL3.1-the-named-checks.svg)

Until this cleanup, most of Nagwag's rules about its own repository were held by a reviewer's eye. A file of 230
lines, a folder of eight files, a test project that took another test project, a message whose holes record had
lost a hole: each was caught only if a review happened to look. NCL3.1 is the first child of NCL3, the rule tests,
and it turns the rules a test can read today into tests in one project, `tests/Nagwag.Rules.Tests`, which runs whole
on every step and in the check on GitHub. It took ten steps and works on two skills of the [goal](../GOAL.md):
context engineering (7), since the instruction files and skills are held to their shape, and testing and shipping
(18).

## One walk over the repository

Every rule here reads files, so the first step built the one walk they share. `RepositoryFiles` finds the root by
`Nagwag.slnx` and walks down, leaving out `bin`, `obj`, links and any folder that holds a `.git` entry. That last
clause matters more than it looks: Claude's own worktrees sit under `.claude/worktrees/`, each a whole copy of the
repository, and reading them would count every file twice or three times. The test that proves it plants a worktree
exactly where the real ones sit, and it was seen failing with the `.git` clause dropped.

## The files and the folders

Steps 1 to 4 hold sizes. Every `CLAUDE.md`, rules file and skill stays within 200 lines, since a long instruction
file is read less carefully and costs context on every turn. Each skill keeps its shape: a `SKILL.md` named for its
folder, with a description, an example and its references, a `tests.md` beside it, its rows in `docs/CLAUDE.md` and
`.claude/README.md`, and its files in `Nagwag.slnx`. Every C# file under `src/` stays within 200 lines of code and
every test file within 400, counted the way the framework's ADR 0044 counts. Every folder holds at most six source
files. Each limit was seen failing one over and passing at the limit.

## The projects

Steps 5, 6, 7 and 10 hold how the test projects fit together. A test project references no other test project, and
every support project in `tests/` says it holds no tests. A test class carries the `Integration` category exactly
when it lives in an `.IntegrationTests` project, and one that starts a process has to. That check found three tests
in the wrong place: two `OnKestrel_` tests and `ReloadTests` bound a real port, so a running service broke the unit
run. Step 7 moved them to the service's integration tests, with a wall that the service's friends are exactly its
two test projects. Step 10, added during the build, names any project the solution doesn't list, since the check on
GitHub runs only what `Nagwag.slnx` lists and a project left out would run nowhere while everything stayed green.

## The compiled code

Step 8 reads compiled code rather than source. `EnumToStringScan` opens every `src` assembly through
`System.Reflection.Metadata` and finds a `ToString()` on one of Nagwag's own enums, whether the value was boxed or
called through a constrained call. Its first run surprised: every record's compiler-written `PrintMembers` carries a
constrained `ToString` on each enum member, so that one method is left out by name. The scan can't see everything,
and `csharp.md` names exactly what it misses: an enum written into an interpolated string, one passed into any
`object` parameter, a format alone, and a call inside a generic method. Those stay a reviewer's job.

## The messages, through the framework's package

Step 9 waited for CL95 in louis-agent, which released the framework's message checks as their own package,
`LouisAgent.Abstractions.Testing` 0.1.0. Nagwag takes it like any framework package (decision record 0015) and
holds every message enum to its four checks: a holes record matches its template, a template with holes names its
record, every member has a text of its own, and every brace belongs to a named hole. The plan hadn't said what makes
an enum a message enum, and Louis picked the folder: any enum with `Messages` as a segment of its namespace, which is
how the device service's golden test already finds them. A guard beside it fails an enum with a text, or named for
one, that sits outside such a folder, since the check would never see it there. Today it holds 19 enums, the
service's 18 and `DocDiagramsUserText`.

The package needs `LouisAgent.Abstractions` 0.2.0, a newer version than Nagwag's programs took, so the rules tests
would have judged the code against a different framework than the one it ships with. Nothing the checks read
differed between the two, but Louis chose one version everywhere: the device service and the drawing tool now take
`LouisAgent.Abstractions` 0.2.0, and the contract `LouisAgent.Choices` 0.3.0.

## What the reviews changed

Three reviews read the branch before it merged: the code review, the boundary review and an outside one. The outside
review found the two checks reading C# attributes two ways, each missing real cases: the integration check read the mark
as a string, so a spaced, renamed or fully named `Category` slipped past, and the support-project check's regex took a
test named in a comment for a real one. Both now ask one reader, `AttributeSections`, over code with its comments and
strings blanked, and a test is any of NUnit 4.3.2's seven builders. The mark is read by the attribute's name and its one
literal value, an unreadable value is named, and in a unit project an Integration category anywhere in a file is named,
because NUnit carries a class's category to the tests nested in it and derived from it, and the unit run on GitHub
leaves Integration out. That made the integration check too big for one file, so the reading of a category moved to
`CategoryMarks` and the test class only judges placement.

The code review asked for smaller things: `RepositoryFiles` now answers the path from the root and the top folders'
names, which every check asks instead of working them out, `ProjectFiles` became `ProjectFile`, since it reads one, two
regexes became plain checks, and the seven checks that each made their own temporary folder share `TemporaryFolder`. It
also caught a skill's repeated front-matter key, which used to throw, now named with its skill.

Two flaky tests surfaced on the way, both older than this branch and both a wait on the wrong signal. The check on
GitHub failed once because `ControllerRig.WakeAsync` could pass on the previous visit's event while the controller was
still ending it; it now waits for a new one, proved by a test that holds that moment open. And
`AfterACancelledMove_TheCameraTakesTheNext` failed 17 runs in 20 on this machine: the fake camera reports it stopped a
moment before the service frees the camera, and the next move is refused with "ask again", the camera working as
designed. That test and its picture twin now ask again, as the speech tests already did, and failed none of 20.

## What was measured

The rules project went from nothing to 116 tests, one skipped on Windows because it needs a symbolic link. The whole
suite, unit and integration tests, ran 1,781 with `main` merged in, 1,780 passing and that one skipped, and the four
hook case files had nothing wrong. No eval measured this cleanup, since it changes no model's work.

## The trade-offs

Every check carries a floor in place of a pinned count: the scan must read at least so many files or name two known
projects, rather than exactly 147. A pinned count would break on every new file, and people learn to edit the number
without looking. A floor still fails when a check silently reads nothing. No check carries a list of exceptions,
which kept the rules honest but meant moving the three socket tests instead of excusing them. The message checks
come from a package, not a copy, so a fix lands once in the framework; the price was waiting for CL95.

## What didn't work, or surprised

The investigator's model was first passed only in words, and so ran at the session's effort, not the one asked for.
Rule 10 of `docs/CLAUDE.md` now picks the investigator's model by the finding's difficulty, and a hook,
`investigator-model-by-difficulty.sh`, refuses any other pair before the agent starts. Proved live, it caught the
first wrong start at once. The step 8 scan's first gaps list was wrong in two places, which an investigation on Opus
found when one on Sonnet had not.

## For the framework

`RepositoryFiles`, `ProjectFile`, `CodeWithoutLiterals` and `AttributeSections` in `tests/Nagwag.Rules.Tests` are
general: any product on the framework could walk its repository, read its project files and blank its comments and
strings the same way. `EnumToStringScan` is the other, and CL95 already folds a fix of the framework's own scan in its
shape.

## What to read

`tests/Nagwag.Rules.Tests`, folder by folder; `.claude/rules/tests.md`, whose *What is still checked by hand* lists
what no test holds yet, for NCL3's next child; and `csharp.md` and `hosts.md`, where each rule names its test.

---
[Write-ups](README.md) · [Goal](../GOAL.md)
