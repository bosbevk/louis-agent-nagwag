# NCL3.2.2, the syntax checks (14 December 2026)

![NCL3.2.2 at a glance: Nagwag.Rules.Tests gains one C# reader on Roslyn; the layout; the shape of a file and its names; locks and limits; the hand list emptied](diagrams/NCL3.2.2-the-syntax-checks.svg)

This is the last child of NCL3, the rule tests. NCL3.1 and NCL3.2.1 moved every rule a plain reader of text, XML or
JSON can hold out of a reviewer's memory and into `tests/Nagwag.Rules.Tests`. What was left needed a reader of C#
itself: where a type's namespace and folder sit and which folders use which, how many types a file holds, what a type
is called, where a lock sits and where a limits object comes from. This child brings those seven rules, in nine steps,
and leaves `tests.md`'s list of what is checked by hand holding only what needs judgement. It works on testing and
shipping, skill 18 of the [goal](../GOAL.md).

## One reader, kept small

The rules here read Roslyn's syntax tree, the shape the C# compiler itself builds from the text. A tree knows a
string from a comment from code, which a text search never could, so a name inside a string literal or a comment
can't be mistaken for a use. It doesn't know what each name means, as a full compilation would, and none of these
rules needs that. So the one new package, `Microsoft.CodeAnalysis.CSharp` 5.12.0, the same version as the SDK's own
compiler, sits in `Nagwag.Rules.Tests` alone, and the reader around it is one small file, `CSharpFiles`, that finds
every `.cs` file under `src/` and `tests/` and parses each once, the first time a test asks.

The plan first carried more: a second reader for compiled assemblies, a reader for every `#if` branch, and types for
each kind of dependency, all modelled on the framework's own. Louis stopped it there: "we are over engineering".
Nagwag has no `#if` at all, and the framework's own locks and limits tests do without any of it, each one parsing
the file and walking the tree itself. So every test here does the same, and the plan went from ten heavy steps to
nine light ones.

NCL3.1's three text readers moved onto the tree too. They used to blank out every string and comment before reading
attributes. Their planted cases were the safety net: each stayed byte for byte, and each had to pass after the
rewrite. One case was planted first to fail on the old reader: a test class declared as a `record`, which the old
class pattern never saw. Two expectations changed on purpose, because the tree now reads what the text reader called
unreadable: `[Category(name: "Integration")]` and a category with a comment before its value are both what NUnit
itself reads as the Integration category.

## The layout

`NamespaceFolderTests` holds that each file's namespace is its folder's path, in `src/` and `tests/`; a program of
top-level statements has none and needs none. Every file already agreed.

`SiblingFoldersTests` holds that two folders side by side in `src/` never use each other in a circle, while a folder
and its own subfolders may. It reads the usings and every `Nagwag` name written out in code, counts each use at the
two folders' nearest common parent, and names every cycle, not only two folders that use each other. That mattered on
the first run: in the infrared lights' driver, `Loop` used `Protection`, `Protection` used `History`,
and both `History` and `Protection` used `Loop`, a circle of three. Every use back into `Loop` was for one small value,
`RunningTime`, the time the loop watched, so it moved into a folder of its own, `InfraredLights/Time/`, and the circle
opened. Test projects are left out on purpose: their shared fakes and rigs make circles no defect follows, and the
framework holds its own rule for its core alone.

## The shape of a file, and its names

`OneTypePerFileTests` holds one top-level type to a file; a nested type is part of its outer one. It found one file,
the pictures' manifest in the pretend camera's tests, with five records, used only by their own test, so they nest
there now. `HiddenCodeTests` allows `partial` only where a source generator needs it, a `[LibraryImport]` or a
`[GeneratedRegex]` member, or a page's code-behind, and no `#region` or `#if`; the storage's calls into Linux are the
only `partial` today.

`TypeNameTests` holds the framework's seven empty words, `Manager`, `Helper`, `Utils`, `Data`, `Info`, `Service` and
`Base`, never a type's name or its last word, since such a word says nothing of what the type is. It named three types:
the device service's host, its test class and the tests' fixture, which Rider renamed to `DeviceHost`, `DeviceHostTests`
and `InMemoryDeviceHost`. The host's builder, never named since `Builder` ends it, was renamed `DeviceHostBuilder`
beside them, on Louis's pick. The older write-ups keep the old name, since they tell what was true then.

## Locks and limits

`LocksStaySynchronousTests` and `LimitsAreGivenTests` are the framework's, written again in Nagwag. The first names a
lock, a `Monitor` taken or a blocking `Wait` inside async code, where the thread that carries on after an `await` may
be another one. It found one, in a test, now a small synchronous method under the same lock. The second names a part
in `src/` that makes, defaults or copies out its own limits object. It found the pretend lights making their own
`LightsLimits`, which the running service uses today. The values moved, unchanged, to `LightsLimits.Provisional`,
beside the frame and speech defaults that already sit on their own limits types, and a new test pins every value.
Since those are the lights' protection limits, that step has its boundary review beside the code review.

## What was measured

`Nagwag.Rules.Tests` now holds 429 tests, with one skip that was there before. Each new rule was seen failing
on planted cases only it catches, and five of the seven failed first on the real repository, each naming what the
plan had measured by search, with one more: the drivers' cycle, the manifest's five records, three empty names where
the search had found two (the host's test class was the third), the one lock and the one limits object. Nothing else
turned up. No eval measured this part, since nothing here reaches a
model.

## The trade-offs

Reading syntax only keeps the tests fast and the package small, and costs precision: a check reads names, not types,
so the cycle check doesn't see a use of a sibling's type through `var`, a name written from an enclosing
namespace, or a `global using` or a project's `<Using>` item of a Nagwag namespace. None exists today, and a review
watches for them, as the limits test's own missed shapes are watched: the rules files say each test holds what it
reads, and `tests.md` lists the rest. The compiled
reader that would see it was weighed and left out, as more than the rule needed. Leaving test projects out of the
cycle check keeps their support where the tests use it, at the cost of one rule fewer there.

## What didn't work, or surprised

The first draft of the plan was too big, and it took Louis to say so. Each piece came from copying the framework
faithfully, and each looked reasonable alone; together they would have doubled the work for rules that found, between
them, seven breaches. A reviewer of the plan also found the limits test would have failed on the pretend lights, which
the first search had missed: a search for `new XLimits()` doesn't see `new(...)` given to a limits-typed property.

## For the framework

Nothing to move: every test here is the framework's own idea written again, and `CSharpFiles` is one small file of Nagwag's own walk.

## What to read

`.claude/rules/csharp.md`, *Size and shape*, and `csharp-locks.md` name each test beside its rule, and `tests.md`'s
*What is still checked by hand* is now the short list of what needs a person.

---
[Write-ups](README.md) · [Goal](../GOAL.md)
