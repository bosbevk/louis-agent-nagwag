# Regenerate a golden file

> **How-to.** Write a golden file again after you've changed, on purpose, what the model reads, and review that
> change as a diff before you commit it. **Elsewhere:** the rules Claude loads with a test file and a tool's texts,
> in `.claude/rules/tests.md` and `.claude/rules/prompts.md`; what every test holds, in
> [the tests' README](../../tests/README.md).

![Regenerate a golden file at a glance: two golden files, the tools' texts and the device's listing, are written again with LOUIS_UPDATE_GOLDEN=1 and their diff is read; on CI nothing is ever written, and a failed match names the first line that differs](diagrams/regenerate-a-golden-file.svg)

A golden file is a copy of some text, committed in the repository, that a test makes again on every run and compares
with the copy. Nagwag keeps what the model reads this way. The model acts on a tool's words, its hints, its schema
and the answers it gives, so none of them should change by accident. When one does change, the test goes red. When
you meant the change, you write the file again. The diff of that file then shows you, and whoever reviews the step,
exactly what the model will now read.

## The two golden files

Both live in the device service's tests, each beside the test that holds it.

| Golden | Test | What it pins |
|---|---|---|
| `tests/Nagwag.Devices.Service.Tests/Messages/ToolMessageSnapshot.json` | `ToolMessageSnapshotTests` | Every `*ToolMessage` enum's template, the words the tools answer the model with |
| `tests/Nagwag.Devices.Service.Tests/Hosting/DeviceListingSnapshot.json` | `DeviceListingSnapshotTests` | Everything a complete pretend camera with its lights fitted lists: its tools, its resources and its resource templates |

The message golden finds its enums by their name. It takes every enum in the service whose name ends `ToolMessage`,
with a `Messages` part somewhere in its namespace. So a new tool's texts are pinned the moment they exist.
Each text is keyed by its enum and member, such as `LightsToolMessage.IlluminationSet`, and the keys are sorted. The
text is the template exactly as the source writes it, with its holes left as `{Output}`. The framework writes a hole
as `<Output>` in its goldens; Nagwag keeps the source's own braces, so no hole can be taken for a real angle bracket,
and a template's diff reads the same as its golden's.

The listing golden starts the camera the way its program composes it, lights and all, and asks it what it offers,
through a real MCP client. Every tool is there in the order the device lists it. Each has its name, title and
description, its input schema with each parameter's description, its output schema and its four hints. The output
schema is `null` for a tool that gives none. Then come the resources, read at a fixed address, and the templates,
whose address the caller fills in. Each has its name, title, address, MIME type and description. Today that is seven
tools, `nagwag://infrared` and `nagwag://health`, and the `camera_frame` template.

Both files are indented JSON, with `\n` line ends, one at the very end, and UTF-8 with no byte order mark. A `\n`
inside a pinned text is the raw string's own line break, and the model is sent it just as it's written. A test finds
its golden by climbing from where the tests run to the folder that holds `Nagwag.slnx`, so the path in the table is
the path it reads.

## When a golden test fails

The failure tells you which kind it is. A golden file that isn't there fails naming the file and the variable that
writes it. A golden that differs fails naming the file and the first line that differs. It shows that line twice,
as the golden has it and as the test made it. For example, changing "warn no one" to "warn nobody" in the lights
tool's description fails at line 329 of the listing golden, with both versions of that description underneath.

If you didn't mean that change, the code is what's wrong: fix it and run the test again. If you did, write the
golden again, as below.

## Write it again

![The steps: change a tool's words on purpose, the golden test names the first line that differs, run the tests with the variable set to 1, read the diff of the golden file written again, fix the code if it isn't what you meant, run again with the variable cleared, and commit the file with the change](diagrams/regenerate-a-golden-file-flow.svg)

1. Make the change you meant, such as a new word in a tool's `[Description]` or in a `*ToolMessage` template.
2. Run the golden tests with `LOUIS_UPDATE_GOLDEN=1`. In Git Bash or on Linux:

   ```bash
   LOUIS_UPDATE_GOLDEN=1 dotnet test tests/Nagwag.Devices.Service.Tests --filter "ToolMessageSnapshotTests|DeviceListingSnapshotTests"
   ```

   In PowerShell, set the variable and clear it after the run, in a `finally`, so it's cleared even when the run
   fails:

   ```powershell
   $env:LOUIS_UPDATE_GOLDEN = '1'
   try { dotnet test tests/Nagwag.Devices.Service.Tests --filter "ToolMessageSnapshotTests|DeviceListingSnapshotTests" }
   finally { Remove-Item Env:LOUIS_UPDATE_GOLDEN }
   ```

   Each golden test writes its file and passes, saying which file it wrote.
3. Read the diff with `git diff -- tests/Nagwag.Devices.Service.Tests`. It should show your change and nothing else.
   If it shows more, or not what you meant, fix the code and go back to step 2.
4. Run the same tests again with the variable cleared. They pass, now by comparing.
5. Commit the golden file in the same commit as the change that moved it, so the diff that reviews the change
   travels with it.

## What keeps a golden from being written by mistake

The variable writes only when it is exactly `1`. But a variable left set in a PowerShell window stays set for every
later run there. Each of those runs writes the goldens instead of checking them, so a change would pass unseen.
That's why the PowerShell command clears it in a `finally`.

A golden is never written on CI. GitHub Actions always sets `CI` to `true`, and with `CI=true` a golden test that's
asked to write fails instead, saying the file was left as it is, and writes nothing. So a check on GitHub can only
compare, and `git status` stays clean.

## Find the golden files

The only code that reads the variable is a test project's golden helper, `Golden.cs`. So this lists the helpers, and
from them the projects whose goldens a run may write:

```bash
git grep -l LOUIS_UPDATE_GOLDEN -- '*.cs'
```

Today it names one, the device service's tests. The tests that call that helper's `Golden.Match` are the golden tests.

---
[Docs index](../README.md) · Related: [Guides](README.md) · [The tests](../../tests/README.md) ·
[Nagwag.Devices.Service](../projects/Nagwag.Devices.Service.md) · the framework's
[Write and run tests](https://github.com/bosbevk/louis-agent/blob/main/src/docs/guides/write-tests.md#regenerate-a-golden-file)
