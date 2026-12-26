---
paths: ["**/*.cs"]
---

# C#: the how of every rule

Loaded when a `.cs` file is read or edited. How a summary is written is in `csharp-summaries.md`, how a lock is
held in `csharp-locks.md`, and how a thing is named in `csharp-names.md`; all three load alongside this file. Every
ADR below is the framework's, linked. A type named as the framework's is in one of its packages, and which one a
project takes is settled in its part. Which code these rules cover, and what "fix as you touch" covers, is in
[csharp-scope.md](csharp-scope.md).

## A choice between outcomes

- **More than two outcomes are never nested.** Not `a ? x : b ? y : z`, and not `if`s inside `if`s.
- **Use a switch expression on the shape**, one arm per case, read like a table:
  `c switch { { Total: 1, Agreed: 1 } => …, { Agreed: 0 } => …, _ => … }`.
- **Or use guard clauses**, one `if (…) return …;` per case from the top.
- One plain `a ? x : y` stays. Neither form is named in a `<remarks>`: it is how all code is written, no pattern.

*Decided in:* [the framework's ADR 0051][f0051].

## A regular expression is the last option

Plain string methods, a small reader or a typed parser come first. When nothing plainer does it, use a named
`[GeneratedRegex]`, with one matching and one non-matching example in its summary, and `NonBacktracking` on outside
input. An existing one is replaced as the code is touched, never in a sweep.

*Decided in:* [the framework's ADR 0057][f0057].

## Values, and what is stored or sent

- **Records for values, classes for things.** A request, an answer, a key or a line of a file is a record. What
  owns a lock, a client or a file, or changes over time, is a class. A record holds no resource; it may carry a port
  it doesn't own, as `PresenceInputs` does, and its summary then says who lets the port go. Both are sealed.
- **Required for existence, optional for configuration.** The constructor takes what a type can't be without; an
  option is an init property with a default, never `required` in a constructor's place; an options type is all
  defaulted and parameterless. A limits object is required: a part takes it and reads it where used, never `= null`,
  `?? new XLimits()`, `new XLimits().Value` or a copied value; a clock's fallback isn't one. State that starts at a
  limit is kept nullable, none meaning the limit, and read where it is used. The framework's `LimitsAreGivenTests`
  holds it there; here it holds the shapes it reads over `src/`, and a review the rest (`tests-by-hand.md`).
- **A default doesn't survive a JSON `null`.** Since .NET 10 it [binds as null][null-settings]: a text is null, so check
  it with `IsNullOrWhiteSpace`, and a number, an enum or a `TimeSpan` that isn't nullable becomes 0, with no error. In a
  list or a dictionary of options, an entry with a number .NET can't read vanishes whole, with no error, so hold that
  number as text and check it. The vanishing is read in .NET's source (`ConfigurationBinder`, v11.0.0), not run.
- **A `null` or `{}` where a settings section belongs leaves earlier values standing**, and `TryGetValue(null)` is how
  to see it.
- **JSON goes through records.** A known shape is a record the serializer writes and reads, with one options
  object per wire, never changed for one caller. `JsonObject` is only for a shape decided at run time,
  `JsonElement` for input we don't own (a string read with `GetString()`, never `GetRawText()`), and
  `Utf8JsonWriter` only when the bytes are the contract. Never an anonymous object for anything serialized, such as
  `Results.Json(new { … })`: a reply, a body, a stored document or a message's holes is a named record.
- **A record a strict reader fills has no public property it works out itself.** The serializer knows such a name and
  skips its value, so even a reader that refuses unknown names says nothing when a person writes or edits it. Make it a
  method, as the framework's `Mark.CountsAsMet()` is. A property the constructor fills isn't one of these. The one
  exception is a record our own program writes for a person to read, such as an eval run's verdict and counts: they may
  stand in the file, they are worked out again on reading, and a test changes one and sees that nothing follows.
- **Nor has it a constructor default**, and an init property its file must hold carries `[JsonRequired]`; an eval file,
  which a person writes, keeps defaults for its optional names. A strict reader checks its lists for nulls itself, since
  `RespectNullableAnnotations` lets one in, and a test puts one there.
- **A record built from another type has a static `Of`** (`ToolsetRow.Of(toolset, context)`), never inline in a lambda.
- **Dates are UTC**, stored, logged and sent as ISO 8601 (`2026-10-28T13:02:21Z`); "now" is `GetUtcNow()`, never
  `DateTime.Now`; a screen converts for the reader; a golden holds UTC; a future event keeps local time and zone.
  A time in a record on a wire is a `DateTimeOffset` carrying `[property: JsonConverter(typeof(UtcTimeConverter))]`,
  which writes `Z` and reads only `Z`; the contract's test holds it.
- **Nothing is backward compatible before a sale.** No alias, lenient reader or second parser for what we store
  or send between our own parts.

*Decided in:* [the framework's ADR 0040][f0040], [0041][f0041], [0046][f0046], [0049][f0049], [0119][f0119].

## Choices, texts and named types

- **A choice is an enum.** A value from a fixed set is an enum. It is parsed once, where it enters, with the
  framework's `SettingChoice.TryParse` (`LouisAgent.Choices`: case ignored, aliases, never a number). It is written
  with `.Wire()`, the text on `[WireName]`, never `ToString()`. Code switches on the enum, and the "supported" list
  comes from it. `EnumToStringTests`, in `tests/Nagwag.Rules.Tests`, finds a `ToString()` on one of our enums in the
  compiled `src` code, all but a record's own text, and `"a" + e` too. It can't see an enum written into `$"{…}"`,
  one boxed into any `object` parameter (`Convert.ToString`, `string.Format`, a logger's arguments), `ToString`
  given a format alone as in `ToString("D")`, or `ToString` inside a generic method, so those are checked in review.
- **A protocol identifier is matched exactly** (Louis, 2026-12-07). When resolving an externally supplied protocol
  identifier for admission or dispatch, use its exact `Wire()` name with ordinal comparison. Do not use
  `SettingChoice.TryParse`, case folding or aliases for protocol identifiers whose matching rules are exact.
  `SettingChoice.TryParse` remains appropriate for configuration and user-facing choices whose contract explicitly
  allows case-insensitive parsing and aliases. MCP's tool names are one: its [tools spec][mcp-tools] says they
  "SHOULD be considered case-sensitive", so the device's gate finds a tool by its exact served name.
- **A name that repeats is an enum too**: a toolset, a role, a mode. Each pluggable project (pack, identity, eval
  set) keeps its own copy, and the rest share one. Wire names stay as they are.
- **No message text inline.** Exceptions, log lines, tool results and user text are message enum members with a
  `[Description]` template, filled by name (the framework's `MessageText.Format`).
- **Logs go through `ILogger` to stderr**, since stdout is a protocol for the ACP and MCP servers.
- **A text the model reads holds no name and no date of who decided it**: a tool's `[Description]`, a tool's
  message. The rule and its reason are in `prompts.md`.
- **Named types, declared, then passed.** No anonymous types and no `dynamic`, unless one is plainly the best option,
  with a `//` line saying why. Existing code changes as it is touched.
  - A message's holes are a record named `{Member}Holes`, in a `Holes/` folder beside its enum. The member names
    it: `[Holes(typeof(EndWithToolHoles))]`. Its properties equal the template's holes, and a template with holes
    names its record: `MessageEnumsTests`, in `tests/Nagwag.Rules.Tests/Messages/`, holds both through the
    framework's `LouisAgent.Abstractions.Testing`. A project is held once it uses `HolesAttribute`, `MessageText`
    or `MessageLogging`, and `MessageUseTests` holds that.
  - An object built for a call (holes, an initializer) is first a local named for what it is, then passed:
    `var owedTool = new EndWithToolHoles(owed);` then `MessageText.Format(AgentToolMessage.EndWithTool, owedTool)`.
    It is never built inside the call's parentheses.

*Decided in:* [the framework's ADR 0024][f0024], [0043][f0043], [0009][f0009], [0119][f0119].

## Ask the type

What is known about a thing lives on a named type for it, and code asks that type: a sum, a measure, a format, a
parse, a default, a check. Nothing is worked out where it stands that a type could answer. At review, ask of any
line: could a type answer this? These shapes say none was asked.

| What you see | Its name | The cure |
|---|---|---|
| A bare number or string passed around for a small idea: a width, a price, a range | Primitive Obsession | A value type for the idea, a record (the framework's ADR 0040), with what it can work out as its members |
| A method that works on another type's data more than on its own | Feature Envy | Move the working-out to that type. Where its record stays plain data, to a type beside what uses it |
| The same sum, measure, format or check written out in two places | Duplicate Code | One member on the type that owns it, and both places call it |
| One change that needs small edits in many classes | Shotgun Surgery | Move what changes together into one type |
| A number with a meaning, written as a digit | Magic number | A named constant on the type that owns the meaning. A plain 0 or 1, or a loop's step, needs none |

- **A Strategy is no breach.** Its behaviour stands apart from the data on purpose, so it can be swapped.
- **No type for knowledge no code asks for** ([the framework's ADR 0055][f0055]).
- **A touched file is fixed at once**: it leaves with none of these shapes, as `csharp-scope.md` says.
- A file no step touches waits, or is fixed in a sweep a plan names. These shapes need judgement, so no rule test
  holds them: each review checks them by hand, as `tests-by-hand.md`'s list says.

*Decided in:* [the framework's ADR 0123][f0123].

## Size and shape

- **A file under `src/` holds at most 200 lines of code, and one under `tests/` 400**, a rules class or a helper too.
  Empty lines and `//` lines don't count. `FileSizeTests`, in `tests/Nagwag.Rules.Tests`, holds it, as the framework's.
- **A folder with two kinds of thing, or more than six source files, gets subfolders by concern.** A source file is
  a `.cs` or a `.razor`, a page's code-behind counted with its page. `FolderSizeTests`, in
  `tests/Nagwag.Rules.Tests`, holds the count, as the framework's does there; two kinds of thing is checked in review.
- **Split a bigger class by responsibility.** Group its methods by the fields they use and the reason they would
  change. Give each group its own class, named for what it does, as `GitRunner` and `BranchPrinter` are. The
  original keeps the flow. Pure logic gets its own tests. I/O stays at the edge.
- **One top-level type to a file**; a nested type is part of its outer one. `OneTypePerFileTests`, in
  `tests/Nagwag.Rules.Tests`, holds it.
- **Nothing that hides the size instead of splitting it**: `partial` only for a `[LibraryImport]`, a
  `[GeneratedRegex]` or a code-behind, no `#region`, and no `#if` in `src/` or `tests/`, as rule tests can't see in one.
  `HiddenCodeTests`, in `tests/Nagwag.Rules.Tests`, holds these. Empty-word names are in `csharp-names.md`.
- **Namespace = folder path, and dependencies run one way.** `NamespaceFolderTests`, in `tests/Nagwag.Rules.Tests`,
  holds the namespace half in src/ and tests/. `SiblingFoldersTests` holds the uses it reads, each using and each
  name written out from `Nagwag`, to no cycle between sibling folders in src/, a folder and its subfolders free;
  test projects are left out, and `tests-by-hand.md`'s list names the uses it can't read.

*Decided in:* [the framework's ADR 0010][f0010], [0034][f0034], [0044][f0044].

## Layout

The layout rules are the root `.editorconfig`: four spaces, a 120-character line, one file-scoped namespace line with the
usings above it, each brace on its own line and no trailing spaces. An initializer (`new { … }`, `new Foo { … }`) with
two or more properties puts each on its own line, one on one.

`LineLengthTests`, in `tests/Nagwag.Rules.Tests`, holds the 120. A line that holds a web address is left out as a
whole, as a `<seealso href>` line shows, since an address can't be wrapped; every other line stays within it. A long
`[Description]`, a message template or a page's words is a raw string (`"""`), never `+` joins: C# keeps LF
(`.gitattributes`), so the model reads one text everywhere. An old `+` the model reads or a golden pins waits for
its recordings. Any other string is built with `$"{…}"`, a `const` too, never `+`.

## How a file is changed

- **Code and comments change only by editing the file.** Never a script that rewrites source files. A pure move
  may copy whole line ranges, proved byte-identical ([the framework's ADR 0054][f0054]).
- **Layout changes only through the formatter**: Rider's *Reformat Code*, never on an enum with `[Description]`
  texts, then `dotnet format Nagwag.slnx --include <the commit's .cs files>`, which has the last word: CI checks it.
  On Windows it can write CRLF into a file, though `.gitattributes` keeps every `.cs` file at LF. So look at the files
  it touched with `git ls-files --eol`, and put LF back with `dos2unix`.
- **After Rider's reformat, check raw-string literals** (a tool's `[Description]`, say): Rider re-indents them to
  their opening quotes, which can push lines past 120, and `dotnet format` doesn't undo it. Undo each one you didn't
  change. Rider can also join attributes onto one line, or split one from its member.
- **A `//` or `///` line over 120 is wrapped by hand**, since Rider never wraps a comment, and so is every long line
  where no Rider runs. Then run `LineLengthTests` alone before the full check: one character over costs a whole run.
  Without a build, Git Bash names the same lines, CRLF or not:
  `LC_ALL=C.UTF-8 awk '{sub(/\r$/,"")} length($0)>120&&!/https?:\/\//{print FILENAME":"FNR}' <files>`.
- **The test and Rider's tools first**: [the loop](../../docs/CLAUDE.md#the-loop-of-a-step). Tests run on Linux too.

*Decided in:* [the framework's ADR 0052][f0052], [0054][f0054], [0014][f0014].

[f0009]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md
[f0010]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0010-folders-by-concern.md
[f0014]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0014-test-first.md
[f0024]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md
[f0034]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0034-code-a-person-can-maintain.md
[f0040]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md
[f0041]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md
[f0043]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0043-repeated-names-are-enums.md
[f0044]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0044-the-size-limit-counts-code.md
[f0046]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0046-dates-are-utc.md
[f0049]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0049-nothing-is-compatible-before-a-sale.md
[f0051]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0051-flat-conditionals-and-named-endpoints.md
[f0052]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0052-edit-never-script.md
[f0054]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0054-a-move-may-copy-line-ranges.md
[f0055]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0055-keep-it-simple.md
[f0057]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0057-regex-is-the-last-option.md
[f0119]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0119-declare-name-then-pass.md
[f0123]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md
[mcp-tools]: https://modelcontextprotocol.io/specification/2025-11-25/server/tools#tool-names
[null-settings]: https://learn.microsoft.com/dotnet/core/compatibility/extensions/10.0/configuration-null-values-preserved
