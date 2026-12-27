---
paths: ["**/*.cs"]
---

# C# names: how a thing is named

Loaded when a `.cs` file is read or edited, beside `csharp.md`, which holds the other rules of the code. Every ADR
below is the framework's, linked.

## Names

| Kind | Name | Example |
|---|---|---|
| An action | A verb or verb phrase | `Read`, `Take`, `FindLastWordEnd` |
| An answer to an event | `On` and what happened | `OnPointerCame`, `OnCaptionLeft` |
| Awaited or streamed (`Task`, `ValueTask`, `IAsyncEnumerable`) | Ends in `Async` | `StreamPromptAsync` |
| A stream operator | An extension named for what it gives back, no `Async` | `turn.Paced(clock)` |
| Made from another of our types | What it makes, then `Of` | `LabelOf(part)` |
| From an outside shape (JSON, settings, a file) | What it does, then `From` | `ReadFrom(options)` |
| Chosen for a key | `For` | `RatesMappers.For(format)` |
| A class that holds something | `Create`, `Build` | `ChatPipeline.Build(…)` |
| From text | `Parse`, `TryParse` | `SettingChoice.TryParse` |
| An attempt that may miss | `Try…`, a Boolean, the result in `out` | `TryRead(out var update)` |
| A test's data builder | Named for what it builds | `Text("…")`, `Turn([…])` |

- **No bare `Of`, `From` or `With`**: a method's name says what it does (Louis, 2026-12-25), so `LabelOf` is fine. This
  holds for new code only: an older name stays, in a touched file too, and is never cleaned up in a sweep.
- A property or field is a noun or adjective; a yes or no reads affirmative.
- An extension method only as a stream operator on an interface, or where an instance method would break a
  dependency rule; its class is named for its idea, never `…Extensions`.
- No `Get` on what should be a property, no abbreviation, no `Ex` or `2` suffix.
- A type is a noun for what it is, no prefix, no empty word (`Manager`, `Helper`, `Utils`, `Data`, `Info`, `Service`,
  `Base`; `TypeNameTests`, in `tests/Nagwag.Rules.Tests`, holds it); .NET's endings (`…Exception`, `…Attribute`,
  `…EventArgs`) and ours (`…Holes`, `…Request`, `…Reply`, `…Handlers`, `…Options`, `…Tests`); an interface `I…`; an
  enum singular, plural if `[Flags]`; generics `T…`.
- **No source folder is named `Logs`**, in any case; `Logging` is fine. `.gitignore` leaves out every `logs/` folder, and
  on Windows, where git ignores case, `Logs/` too, so its files are never committed and nothing says so. Look for each
  new file in `git status`.
- A touched file leaves with every method and type named this way; a rename goes through Rider, a type with its file.
  Rider's rename tool renames the type but leaves its file under the old name, so move the file with `mv` after.

*Decided in:* [the framework's ADR 0126][f0126].

[f0126]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0126-a-name-says-what-it-is-by-its-kind.md
