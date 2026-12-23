# Ask the Eye from a terminal

> **How-to.** Ask and order the Eye, Nagwag's camera device, in plain words from a Windows PowerShell terminal.
> **Elsewhere:** how the program works is in [Nagwag.Bench.Cli](../projects/Nagwag.Bench.Cli.md), and what the Eye
> allows is in [Nagwag.Devices.Service](../projects/Nagwag.Devices.Service.md).

![Ask the Eye from a terminal at a glance: your Anthropic key is kept once, a pretend Eye is started, a question or an order is typed in plain words, anything that acts waits for your yes, and each answer shows its cost](diagrams/ask-the-eye-from-a-terminal.svg)

You type something like "do you notice anything?" or "move 10 degrees left", and a small agent turns it into calls to
the Eye. A reading needs nothing more from you. Anything that acts in the world waits for your `y`. The page goes in
the order you'd do it: your key, a pretend Eye, the first start, asking, ordering, and ending.

![The steps: keep your key once, start a pretend Eye, start the program, do what it says if it stops, ask or order, answer y or n when a call would act, read the answer and its cost, and type exit](diagrams/ask-the-eye-from-a-terminal-flow.svg)

## What you need, once

You need this repository on your machine, building. Its packages come partly from the framework's feed, which asks for
a GitHub username and token. [`nuget.config`](../../nuget.config) says which two environment variables hold them.

You also need an Anthropic key. Keep it in .NET's user secrets, from the program's own folder:

```powershell
cd src/Nagwag.Bench.Cli
dotnet user-secrets set "Llm:Profiles:anthropic:ApiKey" "<your key>"
```

That store is a file outside the repository, under `%APPDATA%\Microsoft\UserSecrets`. It is
[not encrypted](https://learn.microsoft.com/aspnet/core/security/app-secrets), and each Windows user has their own.
Never paste the key, or the GitHub token, into a chat or a file. PowerShell also keeps a history file of what you type.
[Microsoft says](https://learn.microsoft.com/powershell/module/psreadline/about/about_psreadline) it leaves out a line
that holds `apikey`, as this one does.

## Start the pretend Eye

Open a second terminal at the repository's root, and leave it running:

```powershell
dotnet run --project src/Nagwag.Devices.Service -- --Device:Area=front-yard
```

This is the plain pretend Eye. Its sensors never notice anyone, so it only watches: it stays in Watching, the state it
rests in. You can ask what its sensors notice and whether anything is warm. It refuses a picture, a turn and a
sentence, even after you've said yes. That is the Eye working as it should.

## Start the program the first time

Back in the first terminal, in `src/Nagwag.Bench.Cli`, start it:

```powershell
dotnet run
```

The first time, it stops. The model reads every word the Eye says about its tools, so a person has to read those words
first. Look at the log lines above the stop. For each tool they show whether it only reads, whether it destroys, and
what the Eye says of it in its own words. The stop ends with a hash, a short fingerprint of those words. When you're
happy with what you read, keep the hash and start again:

```powershell
dotnet user-secrets set "McpServers:Servers:eye:Hash" "<the hash>"
dotnet run
```

If it stops like this again later, the words changed. Read them again before you set the new hash: which tool changed,
what it can now do, and which limits it names. A committed copy of what the pretend Eye lists is kept with its tests,
so its latest changes show there:

```powershell
git log -p -3 -- tests/Nagwag.Devices.Service.Tests/Hosting/DeviceListingSnapshot.json
```

## Ask it something

When the chat opens, the line just above `You:` says which Eye you have. On the plain pretend Eye it should read:

```text
Pretend on this Eye: camera_module, head_position, radar, heat_sensor, thermal_sensor, infrared_lights, speaker, board_link. An order to one of those does nothing real. The Eye is in watching. Not ok: infrared_lights (protection_lockout).
```

"Not ok: infrared_lights (protection_lockout)" is normal here. The pretend Eye's settings name no folder for the
lights' protection history, and without that history it keeps its lights locked out. The line is for you alone, and the
agent never sees it. It is read once, so start the program again after you swap Eyes.

Now type what you want to know, one line at a time:

```text
do you notice anything?
is anything warm?
take a picture
```

On the plain Eye the first two are answered, and the picture is refused. A picture is never shown to you: you get when
it was taken and which way the camera faced. To ask one question without a chat, put it on the command:

```powershell
dotnet run -- "Do you notice anything?"
```

## Order it about, with the held Eye

To see a picture taken or the head turn, you need an Eye that has noticed someone. Close the program, and stop the
plain Eye with Ctrl+C, since only one Eye can use port 5100. Then, at the repository's root:

```powershell
dotnet test tests/Nagwag.Devices.Service.IntegrationTests --tl:off --filter "FullyQualifiedName~HeldEye"
```

Wait for the line `The held Eye is ready for 10 minutes, facing pan -17, tilt 0.` Then start the program again in the
other terminal, with `dotnet run`. Keep an eye on the held Eye's terminal too. It prints each order its head gets, such
as `Order 1 to the head: pan -27, tilt 0.`, so you see what really arrived, whatever the chat says.

The held Eye is in Detection, the state after it has noticed someone. There it takes a picture, turns and tilts. It
refuses to say a sentence, and it refuses the warm places, which the plain Eye answers.

```text
move 10 degrees left
pan to 20
tilt up 5 degrees
```

Left is the camera's own left, which is your right when it faces you. To move by an amount, the agent takes a picture
to learn the angle, works out the new one, and orders that. From pan -17, 10 left is -27. A turn past 35 degrees either
way is refused, and the camera doesn't move.

## Answer the question

A call that acts waits for you, and the question shows the call whole:

```text
  ? Run eye_camera_set_pan degrees=-27? [y] yes, [a] yes for this chat, [n] no:
```

Read the angle before you say yes, because the model did the sum. Then answer:

| You type | What happens |
|---|---|
| `y` | That one call runs, once |
| `n`, or anything else, or nothing | Nothing runs |
| `a` | Yes to that exact call for the rest of the chat. After a lost answer it could run again without asking, so use `y` |
| Ctrl+C | No to every call in that reply |

The model may ask for a reading in the same reply as an order. Then you are asked about the reading too, and one reply
with two orders asks twice, before either runs.

Don't type ahead. The question takes the next line, so a `y` typed before it shows can answer it
([issue 279](https://github.com/bosbevk/louis-planning/issues/279)). Never pipe a `y` in, for the same reason.

If you answer `n`, the grey line under that call can still start with `done:`, followed by
`Tool call invocation rejected.` It didn't run.

## What it costs, and where the logs are

After each answer a grey line shows the turn's requests, tokens and cost, and the session's total. `/usage` in the chat
shows the session so far. The model is Claude Haiku 5.5, and its prices are in
[`prices.json`](../../src/Nagwag.Bench.Cli/prices.json). At start the program also fetches the day's exchange rates
from [Frankfurter](https://frankfurter.dev), to show costs in your own currency. Nothing of yours is in that request,
and with no answer the costs stay in US dollars.

The logs are in the repository's `logs/` folder, which git ignores: a log file for each run, the ledger
`usage-YYYY-MM.jsonl`, and the record of every tool call in `audit/`. Where the log and the record would hold what
you or the Eye said, they hold a hash and a length. When you need the words themselves for a check, set the first line
below in that terminal before you start, and run the second after:

```powershell
$env:Agent__LogContent = "full"
Remove-Item Env:Agent__LogContent
```

## The Eye on the bench

The Eye on the bench is reached through an SSH tunnel to its Pi:

```powershell
ssh -N -o ExitOnForwardFailure=yes -L 127.0.0.1:5100:127.0.0.1:5100 nagwag-eye@nagwag-eye.local
```

It uses port 5100, as the pretend Eyes do, so close them first. The option `ExitOnForwardFailure` makes ssh stop when
it can't have the port, instead of staying open for nothing. Ordering the bench Eye has its own run, still to come, so
use the pretend Eyes until then.

## When it stops

Each stop at the start ends the program, before any model is asked.

| It says | What it means | What to do |
|---|---|---|
| `There is no appsettings.json in …` | You started it from another folder | `cd src/Nagwag.Bench.Cli`, from the repository's root |
| `There is no Anthropic key` | The key is missing or blank | Set it, as under *What you need, once* |
| `The server eye hasn't answered since this host started` | No Eye is on port 5100, or the tunnel is closed | Start an Eye or open the tunnel, then start the program again |
| `McpServers:Servers:eye:Hash isn't set` | You haven't accepted the tools' words | Read them, set the hash, start again |
| `The tools of the server eye aren't the ones … was set for` | The words changed since you accepted them | Read them again, set the new hash |
| `… which the server eye doesn't list` | This Eye lacks a tool the settings name | Check that the Eye and the program are from the same commit |

In the chat, `Error:` and a reason means the reply failed, for example because the model refused your key. `[stopped]`
is your Ctrl+C. A call that says it was not run because the server couldn't be reached did nothing. One that says it may
or may not have run needs a look at the Eye before you order it again. A stop with a long .NET stack trace is something
the program doesn't know, such as an address that isn't one.

If the pretend Eye itself won't start because port 5100 is taken, another Eye or the tunnel holds it.

## End it

Type `exit` at `You:`, or press Ctrl+C while no reply is running. Then stop the Eye with Ctrl+C in its terminal, and
the tunnel the same way. The held Eye stops by itself after ten minutes.

## Not tried by hand yet

Tests hold the program's stops and its orders, with a scripted stand-in for the model. No real model has been asked by
hand, so how well one follows an order isn't known. Nobody has pressed Ctrl+C at a question in a real terminal either,
so it may wait for Enter before it says it stopped.

---
[Docs index](../README.md) · Related: [Guides](README.md) · [Nagwag.Bench.Cli](../projects/Nagwag.Bench.Cli.md) ·
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md) ·
[decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md)
