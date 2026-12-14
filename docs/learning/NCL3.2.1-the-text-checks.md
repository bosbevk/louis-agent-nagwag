# NCL3.2.1, the text checks (14 December 2026)

![NCL3.2.1 at a glance: six more rules Nagwag held by hand, now tests in Nagwag.Rules.Tests that read text, XML and JSON with no new package, C# lines, project names and packages, design docs, and the programs with their settings](diagrams/NCL3.2.1-the-text-checks.svg)

NCL3.1 moved the first rules Nagwag held by a reviewer's eye into `tests/Nagwag.Rules.Tests`. What it left on
`tests.md`'s list of what is still checked by hand split in two by what blocks each rule. Some need a C# parser, a new
package, and wait for NCL3.2.2. The rest can be read as plain text, XML or JSON, and this child brings them: six rules,
in eight steps and a follow-up, with no new package. One of them changed how Nagwag takes its packages at all, and that
decision now has its own record, 0019. It works on two skills of the [goal](../GOAL.md): safety and security (15), in
how packages reach the build, and testing and shipping (18).

Every test here keeps NCL3.1's shape. Each rule reads the real repository and passes with no list of exceptions, but
the one your pick named. Each case it catches is planted alone in a temporary folder, seen failing against a check that
finds nothing, and then caught by its own check and no other. A floor stops a test from passing by reading nothing.
The step that brought a rule rewrote that rule's own line to name its test, and took it off the hand list.

## The lines

The first rule was the simplest. No C# line runs past 120 characters, unless it holds a web address, which can't be
wrapped. `LineLengthTests` reads every `.cs` file under `src/` and `tests/`. Its first run went red on the real tree,
naming exactly the six lines the plan had counted, all in tests, and the step wrapped them by moving a long expected
text into a named local or splitting a summary over three lines. The rule's words in `csharp.md` changed to the test's
reading: a line that holds an address is exempt as a whole, because three `<seealso>` lines were long even with the
address taken out, and `csharp.md`'s own example was a `<seealso href>`.

The test earned its place at once. Every later step tripped it on a few of its own summary lines, and each was wrapped
before the step was shown.

## The projects and their packages

`ProjectNameTests` holds that each project sits at `<folder>/<folder>.csproj`, that its `RootNamespace`, when set, is
that name, and that the name starts `Nagwag.` with the dot. All 23 projects already did; the planted ones, a
`src/Watcher/Watcher.csproj` and a bare `Nagwag/Nagwag.csproj`, showed the check could see a slip.

The packages were the heart of this child. The rule was "no package goes in without Louis's yes", and until now it
lived only in a reviewer's attention: 13 packages, pinned in 11 project files, any of which could gain a line. Step 3
moved every version into one list, `Directory.Packages.props`, with NuGet's central package management on and version
overrides off. NuGet's own restore now refuses a package that isn't on the list and a version set anywhere else. It
also gave each package one feed. Nagwag restores from nuget.org and from the framework's feed on GitHub Packages, and
with two feeds and no mapping a restore could take a package of any name from either. Nothing named `LouisAgent` is on
nuget.org, so anyone could publish one there and a restore might take it: that is dependency confusion. The mapping in
`nuget.config` now sends `LouisAgent.*` only to the framework's feed and everything else only to nuget.org.

That change was proved, not assumed. On a fresh package folder each time, a restore without the mapping warned NU1507
about the two feeds, and one with it was silent. Each package's own record showed the five `LouisAgent.*` packages
came from the framework's feed and the 21 others from nuget.org. With `LouisAgent.*` mapped to nuget.org alone, the
restore failed on exactly those five. And the list of 26 restored packages was byte for byte the same before and
after. [Decision record 0019](../adr/0019-one-package-list-its-sources-mapped.md) says why, and what it costs.

A new line in the list still restores cleanly, so no offline test can see your yes for it; a review looks for it in
the plan. What a test can do is make sure the list can't be gone around, and `PackagesTests` does that by fixing which
build files may exist and what each may hold, not by chasing each property. There is one `nuget.config`, at the root,
found whatever its letter case, since NuGet reads three spellings on Linux. Its two feeds are held by name and by
address, its sign-in holds only the framework's two entries from the environment, and both its lists are cleared
first. The only MSBuild files are the root's two props files and each project, with no `<Import>`, no `<Target>` and a
known SDK. The switches and every property that steers a restore are set only in the list, and the list holds no
`Condition`. There is no `.csproj.user`, no `global.json` and no tools manifest. Each of those is a way MSBuild or
NuGet would read a file in the repository and take a package another way, and each is planted alone.

## The design docs

`DesignDocTests` holds that each project in `src/` with code has its page in `docs/projects/`. The page's opening quote
names its kind of doc in bold, and before its first heading it names exactly one project kind: a library, a contracts
library, a program or a console tool. "Contracts library" is tried before "library", so it isn't read as two kinds.
It reads the words only. Whether a page that says "program" is one is left to the review, beside its pictures.

## The programs and their settings

`ProgramsTests` holds that `hosts.md`'s paths, braces expanded, name the same five programs as repo-map.md's sentence,
both ways, that each is a project, and that every runnable project in `src/` is among them, but the docs' tool, named
once with its reason. It reads repo-map.md's five only from that one sentence, and fails if the sentence is gone, so a
rewording elsewhere can't feed it other names.

`AppSettingsTests` holds that a program's `appsettings.json` names every setting at its default and nothing more. The
plan's first design bound each section into its options type and compared it with the type's own defaults. The plan's
review saw that this can't notice a missing key: the binder leaves a missing property at its default, so the bound
record still equals the default one. The test now walks each type's settable properties into key paths and compares
them with the file's keys both ways, and binds only to check the values. The run showed why both ways matter. A key
named after a property with no setter, `Controller:LongestReadingGap`, is accepted by the binder even with unknown keys
refused, and its value is silently dropped; only the walk back from the file catches it.

`LaunchProfileTests` holds `hosts.md`'s words exactly. It works from a list of what is allowed rather than a list of
what is refused, so a key nobody thought of is caught too. The file holds only `$schema` and `profiles`. A profile
holds only `commandName`, which must be exactly `Project`, so the profile runs the program itself, and its
environment variables, each a string. Every key is given once, so nobody has to guess which of two values a
reader takes, and `profiles`, each profile and its variables must be objects, so a part of the wrong shape is named
rather than read as empty. The variables set only the environment's name for its kind of program,
`ASPNETCORE_ENVIRONMENT` on the Web SDK and `DOTNET_ENVIRONMENT` otherwise, or a setting the file names that differs
between two profiles. So `commandLineArgs` and `applicationUrl`, which reach configuration, are refused, and so is
`workingDirectory`, since the program reads its settings from the folder it starts in. Every key is matched in its
exact case, as the SDK reads the file, so `project` or `EnvironmentVariables` is caught rather than quietly passed
over; only the environment's name is matched ignoring case, as configuration reads it. The framework's own check
skips variables with the host's prefixes. This one doesn't, because a prefixed setting is host configuration, which
`appsettings.json` overrides, so it is either a line that does nothing or a stray.

## What was measured

`Nagwag.Rules.Tests` went from 116 tests to 346, with 345 passing and the one skip it already had, a symbolic link
Windows won't make. Six long lines were wrapped and one design doc's count of its settings' sections was corrected.
The package move was measured as above. No model was called, so nothing was spent, and no eval measured this child.

## The trade-offs

Fixing which build files may exist is strict. A future plan that needs a `global.json`, a build target or transitive
pinning will have to change the test first, in the same commit as its reason. That is the point: each is a door, and
opening one should be a decision someone reads.

The mapping guards a package being downloaded. A package already in a machine's shared packages folder is used without
any feed being asked, so on a developer's machine the guard covers only packages not yet cached. CI starts empty and
caches nothing, so it is guarded on every run. A packages folder for the repository alone would close that, at the
cost of a second cache in every clone; it wasn't taken.

## What didn't work, or surprised

The plan's own review found that step 7, as first written, couldn't fail on the very case it planted. A test whose red
case can't go red is the quietest kind of hole, and it was found only by asking of each planted case whether the
design could ever catch it.

Step 4 grew twice after it was built. The test as planned checked the feeds by name; changing a feed's address passed,
and NuGet hands the sign-in to a feed by its name, so a moved feed would have been sent the token. Four more doors
turned up the same way: a `Condition` on a switch, a `.csproj.user` MSBuild imports beside each project, a
`global.json`, and a build target. Each became a finding, was investigated, and was closed on your pick.

The reviews of the pull request then showed why a list of refused things never ends. The code review planted changes
in a copy of the repository and found a `.vbproj`, which the walk never read, and a list line whose version came
from a property. The boundary review found a build event that runs a shell command with no `<Target>`, and the
investigation behind it found `UsingTask`, which swaps out a task the SDK itself calls. A probe on a throwaway
project showed that code written in such a task runs during the restore, which on CI is the step that holds the
token. Three such holes in one refused list was the argument for turning it round. Each build file now holds only
the elements, items and properties the repository uses today, a launch profile only what `hosts.md` names, every
project reference points inside `src/` or `tests/`, and no binary is committed. A new property costs a line in the
test, and that line is what a review sees.

## For the framework

Nothing moves now. `PackagesTests`, with its walk, its config check and its content check, is general to any product
that takes the framework's packages with central management and a mapping; it would move only once the framework or
another product keeps such a list. `AppSettingsTests`' two-way walk would serve the framework's own
`AppSettingsDefaults`, which compares a rendered file and can't see a get-only property's name either.

## What to read

`tests/Nagwag.Rules.Tests`, the folders `Sizes/`, `Projects/` with `Projects/Packages/`, `Docs/` and `Programs/`;
[decision record 0019](../adr/0019-one-package-list-its-sources-mapped.md); `Directory.Packages.props` and
`nuget.config`; and `.claude/rules/tests.md`, whose hand list now keeps only NCL3.2.2's rules and those that stay by
hand for good.

---
[Write-ups](README.md) · [Goal](../GOAL.md)
