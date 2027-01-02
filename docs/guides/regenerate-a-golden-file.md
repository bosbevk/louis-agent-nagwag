# Regenerate a golden file

> **How-to.** Write a golden file again after you've changed, on purpose, what the model reads, and review that
> change as a diff before you commit it. **Elsewhere:** the rules Claude loads with a test file and a tool's texts,
> in `.claude/rules/tests.md` and `.claude/rules/prompts.md`; what every test holds, in
> [the tests' README](../../tests/README.md).

![Regenerate a golden file at a glance: sixteen golden files, the tools' texts, the device's three listings, two voices, the accepted Eyes and what a model is sent, are written again with LOUIS_UPDATE_GOLDEN=1 and their diff is read; on CI nothing is ever written, and a failed match names the first line that differs](diagrams/regenerate-a-golden-file.svg)

A golden file is a copy of some text, committed in the repository, that a test makes again on every run and compares
with the copy. Nagwag keeps what the model reads this way. The model acts on a tool's words, its hints, its schema
and the answers it gives, and on what its voice tells it, so none of them should change by accident. When one does
change, the test goes red. When you meant the change, you write the file again. The diff of that file then shows
you, and whoever reviews the step, what will now be different.

## The sixteen golden files

Four live in the device service's tests, three belong to its integration tests, two to the bench's command line's and
seven to the tests of the agent's own tools. Each is held by one test.

| Golden | Test | What it pins |
|---|---|---|
| `tests/Nagwag.Devices.Service.Tests/Messages/ToolMessageSnapshot.json` | `ToolMessageSnapshotTests` | Every `*ToolMessage` enum's template, the words the tools answer the model with |
| `tests/Nagwag.Devices.Service.Tests/Hosting/DeviceListingSnapshot.json` | `DeviceListingSnapshotTests` | Everything a complete pretend camera with its lights fitted lists: its tools, its resources and its resource templates |
| `tests/Nagwag.Devices.Service.Tests/Hosting/WithoutMotors/FixedEyeListingSnapshot.json` | `DeviceListingSnapshotTests` | The same for an Eye without motors, which lists no turning tool |
| `tests/Nagwag.Devices.Service.Tests/Hosting/Fitting/Opening/FastPhotosListingSnapshot.json` | `DeviceListingSnapshotTests` | The same with fast photos switched on, which lists the watch's tool and its photos too |
| `tests/Nagwag.Bench.Cli.Tests/Identity/BenchVoiceSnapshot.md` | `BenchVoiceSnapshotTests` | The bench agent's voice, `agents/bench/voice.md`, without its header |
| `tests/Nagwag.Bench.Cli.Tests/Awake/AwakeVoiceSnapshot.md` | `AwakeVoiceSnapshotTests` | The watchman's voice, without its header |
| `src/Nagwag.Bench.Cli/accepted-eyes.json` | `ShippedEyesTests` | The hashes of this repository's own Eye's tools, which the chat ships with |
| `tests/Nagwag.Devices.Service.IntegrationTests/BenchCli/Asked/FirstRequestSnapshot.md` | `FirstRequestSnapshotTests` | All the bench's model is sent with a chat's first line |
| `tests/Nagwag.Devices.Service.IntegrationTests/BenchCli/Asked/FirstRequestFixedEyeSnapshot.md` | `FirstRequestSnapshotTests` | The same on an Eye without motors: no turning tools, and the guide that says it can't turn |
| `tests/Nagwag.Packs.Watch.Tests/Reading/ReadingRequestSnapshot.md` | `ReadingRequestSnapshotTests` | Every word of our own sent to have two pictures read |
| `tests/Nagwag.Packs.Watch.Tests/Reading/Asking/AskingRequestSnapshot.md` | `PictureQuestionTests` | Every word of our own sent to ask one question about a picture |
| `tests/Nagwag.Packs.Watch.Tests/Reading/People/FirstLookSnapshot.md` | `PeopleRequestSnapshotTests` | All that goes to read a chat's first picture with its people listed, the form too |
| `tests/Nagwag.Packs.Watch.Tests/Reading/People/LaterLookSnapshot.md` | `PeopleRequestSnapshotTests` | The same for a later picture, with people of earlier ones to compare with |
| `tests/Nagwag.Packs.Watch.Tests/Reading/ReadingRequestStripSnapshot.md` | `ReadingRequestSnapshotTests` | Our words before a picture that has a strip under it |
| `tests/Nagwag.Packs.Watch.Tests/Reading/People/Places/FirstPlacedSnapshot.md` | `PlacedRequestSnapshotTests` | All that goes to a model that gives places for a first picture, the form too |
| `tests/Nagwag.Packs.Watch.Tests/Reading/People/Places/LaterPlacedSnapshot.md` | `PlacedRequestSnapshotTests` | The same for a later picture, with a strip and somebody to compare with |

The message golden finds its enums by their name. It takes every enum in the service whose name ends `ToolMessage`,
with a `Messages` part somewhere in its namespace. So a new tool's texts are pinned the moment they exist.
Each text is keyed by its enum and member, such as `LightsToolMessage.IlluminationSet`, and the keys are sorted. The
text is the template exactly as the source writes it, with its holes left as `{Output}`. The framework writes a hole
as `<Output>` in its goldens; Nagwag keeps the source's own braces, so no hole can be taken for a real angle bracket,
and a template's diff reads the same as its golden's.

The listing golden starts the camera the way its program composes it, lights and all, and asks it what it offers,
through a real MCP client. A second file holds the same for an Eye without motors, which has no tool to turn it. Every
tool is there in the order the device lists it. Each has its name, title and
description, its input schema with each parameter's description, its output schema and its four hints. The output
schema is `null` for a tool that gives none. Then come the resources, read at a fixed address, and the templates,
whose address the caller fills in. Each has its name, title, address, MIME type and description. Today that is seven
tools, `nagwag://infrared` and `nagwag://health`, and the `camera_frame` template.

The voice's test reads the voice out of the built assembly. It takes the header off with the framework's own header
reader, since the header is for the framework and the model never reads it. What's left is the golden, as Markdown.

The first request's test types one line into the bench's own chat, on a pretend Eye with motors and on one without. A
scripted model stands in for the real one and keeps what it is sent. Each golden holds all of that: the framework's
principles and the agent's voice, the settings, the tools with their words, and the line itself. Without motors there is
one thing more, the watch pack's short guide that this Eye can't turn, after the voice. So a new version of the
framework that asks the model in another way shows here too. When the first of the two files changes, the bench's
recordings from before no longer fit. Only a new run with the real model makes new ones. The evals play on an Eye with
motors, so the other file touches none of them.

The reading request's test has a scripted model read two pictures, and keeps every word it was sent that is ours. The
framework's principles, which go before them, are held by the first request's golden.

Two golden files can hold the same words. A change to the voice moves the voice's file and both first requests. A change
to what one of the Eye's six tools the bench's agent has says of itself moves the listing and the first request of the
Eye with motors. When an Eye without motors has that tool too, it moves all four. A change to the guide moves the first
request of the Eye without motors alone.

The service's four files and `accepted-eyes.json` are indented JSON, and the other eleven are Markdown. All sixteen are
written with `\n` line ends, one at the very end, and UTF-8 with no byte order mark. A `\n` inside a pinned tool text is
the raw string's own line break, and the model is sent it just as it's written. A test finds its golden by climbing from where the tests run to
the folder that holds `Nagwag.slnx`, so the path in the table is the path it reads.

## The strip's letters

One more golden isn't text. The sheets of letters the Eye draws its strip from,
`src/Nagwag.Devices.Service/Frames/Strip/Letters/*.pgm`, are drawn from two fonts by `BakedLettersTests`, in
`tests/Nagwag.Pictures.Tests/Strip`. To draw them again, run
`dotnet test tests/Nagwag.Pictures.Tests --filter "BakedLettersTests"` on Windows with the variable set as below, and
look at a strip drawn from them before you commit, since a sheet's diff shows nothing you can read.

## When a golden test fails

The failure tells you which kind it is. A golden file that isn't there fails naming the file and the variable that
writes it. A golden that differs fails naming the file and the first line that differs. It shows that line twice,
as the golden has it and as the test made it. For example, changing "warn no one" to "warn nobody" in the lights
tool's description fails at line 354 of the listing golden, with both versions of that description underneath.

If you didn't mean that change, what you changed is wrong: fix it and run the test again. If you did, write the
golden again, as below.

## Write it again

![The steps: change what the model reads on purpose, the golden test names the first line that differs, run the tests with the variable set to 1, read the diff of the golden file written again, fix the change if it isn't what you meant, run again with the variable cleared, and commit the file with the change](diagrams/regenerate-a-golden-file-flow.svg)

1. Make the change you meant, such as a new word in a tool's `[Description]`, in a `*ToolMessage` template or in the
   bench's voice.
2. Run the golden tests of what you changed with `LOUIS_UPDATE_GOLDEN=1`. In Git Bash or on Linux, the first line is
   for the service's tool words, the second for the bench's and the watchman's voices, the third for the first requests
   and the accepted Eyes, and the fourth for what a model is sent about pictures. The third starts a pretend Eye, so port
   5100 has to be free:

   ```bash
   LOUIS_UPDATE_GOLDEN=1 dotnet test tests/Nagwag.Devices.Service.Tests --filter "ToolMessageSnapshotTests|DeviceListingSnapshotTests"
   LOUIS_UPDATE_GOLDEN=1 dotnet test tests/Nagwag.Bench.Cli.Tests --filter "VoiceSnapshotTests"
   LOUIS_UPDATE_GOLDEN=1 dotnet test tests/Nagwag.Devices.Service.IntegrationTests --filter "FirstRequestSnapshotTests|ShippedEyesTests"
   LOUIS_UPDATE_GOLDEN=1 dotnet test tests/Nagwag.Packs.Watch.Tests --filter "RequestSnapshotTests|PictureQuestionTests"
   ```

   In PowerShell, set the variable and clear it after the run, in a `finally`, so it's cleared even when the run
   fails. For the other three, put their project and filter in place of the service's:

   ```powershell
   $env:LOUIS_UPDATE_GOLDEN = '1'
   try { dotnet test tests/Nagwag.Devices.Service.Tests --filter "ToolMessageSnapshotTests|DeviceListingSnapshotTests" }
   finally { Remove-Item Env:LOUIS_UPDATE_GOLDEN }
   ```

   Each golden test writes its file and passes, saying which file it wrote.
3. Read the diff with `git diff`, naming the test project you ran. It should show your change and nothing else. A
   golden file git doesn't track yet shows no diff, so read the file itself. If you see more than you changed, or
   not what you meant, fix the change and go back to step 2.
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

The tests that call `Golden.Match` are the text goldens' tests. The helper behind it, `Golden`, sits in
`tests/Nagwag.Testing`, a library the test projects share and that holds no tests. Only `BakedLettersTests` reads the
variable for itself. So this lists the text goldens' tests, and from their folders the projects whose goldens a run may
write:

```bash
git grep -l "Golden.Match" -- '*.cs'
```

Today it names ten test files, which hold the sixteen goldens above: the listing's test holds three, and the first
request's, the reading request's, the people's and the places' two each.

---
[Docs index](../README.md) · Related: [Guides](README.md) · [The tests](../../tests/README.md) ·
[Nagwag.Devices.Service](../projects/Nagwag.Devices.Service.md) ·
[Nagwag.Bench.Cli](../projects/Nagwag.Bench.Cli.md) · the framework's
[Write and run tests](https://github.com/bosbevk/louis-agent/blob/main/src/docs/guides/write-tests.md#regenerate-a-golden-file)
