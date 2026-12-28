# Ask the Eye from a terminal

> **How-to.** Ask and order the Eye, Nagwag's camera device, in plain words from a window on your Windows computer.
> **Elsewhere:** how the program works is in [Nagwag.Bench.Cli](../projects/Nagwag.Bench.Cli.md), and what the Eye
> allows is in [Nagwag.Devices.Service](../projects/Nagwag.Devices.Service.md).

![Ask the Eye from a terminal at a glance: the program is published once and started by a double click, it opens its own line to the Eye, it looks by itself when a sensor notices something, anything that acts waits for your yes, and two switches keep photos from the AI](diagrams/ask-the-eye-from-a-terminal.svg)

You type something like "do you notice anything?" and a small agent turns it into calls to the Eye. It also speaks
first: when a sensor notices something, it looks and tells you. A reading needs nothing more from you. Anything that
acts in the world waits for your yes, every time.

![The steps: keep your key once, publish the program once, double-click it, it opens the line to the Eye, do what it says if it stops, ask or order, answer y or n when a call would act, and type exit](diagrams/ask-the-eye-from-a-terminal-flow.svg)

## What you need, once

You need this repository on your machine, building, and .NET 11. Some packages come from the framework's feed, which
asks for a GitHub username and token; [`nuget.config`](../../nuget.config) says which environment variables hold them.

You also need an Anthropic key, kept in .NET's user secrets. The command takes PowerShell 7.1 or newer, the version
[that added `-MaskInput`](https://learn.microsoft.com/powershell/module/microsoft.powershell.utility/read-host#-maskinput):

```powershell
cd src/Nagwag.Bench.Cli
dotnet user-secrets set "Llm:Profiles:anthropic:ApiKey" (Read-Host "Paste your key" -MaskInput)
```

What you paste shows as asterisks. The store is a file outside the repository, under `%APPDATA%\Microsoft\UserSecrets`,
and it is [not encrypted](https://learn.microsoft.com/aspnet/core/security/app-secrets). Never paste a key or a token
into a chat or a file, and never edit `secrets.json` by hand. If the program says a settings file can't be read, mend or
delete that file before you run `dotnet user-secrets`, which prints what stands in a file it can't read.

Every setting but a secret stands in `src/Nagwag.Bench.Cli/appsettings.json`, and your user secrets win over it. The
numbers, the ones for the line to the Eye among them, are in [the settings](the-settings.md).

For the Eye on the bench, your own ssh key has to get you in with no password. Connect once by hand first, so your
computer knows the Eye: `ssh nagwag-eye@nagwag-eye.local`.

## Publish it and start it

From the repository's root:

```powershell
dotnet publish src/Nagwag.Bench.Cli -c Release -o bin/chat
```

In `bin/chat` you now have `louis-agent Eye.exe` with its three settings files beside it. Double-click it. When it ends
with a message in a window of its own, it waits for a key, so you can read it. From source, `dotnet run` in
`src/Nagwag.Bench.Cli` does the same.

## The line to the Eye

When nothing answers on the Eye's address on your computer, the program opens the line itself, with Windows' own `ssh`
and no window, and closes it when it ends. A line that is open already, or a pretend Eye that answers there, is used and
left alone. A line that drops while you chat is opened again. Only Windows does this.

| It says | What it means |
|---|---|
| `Reached the Eye at …` | The Eye answered over a line the program opened, which it closes when it ends |
| `Your Eye isn't on yet. I'll keep trying.` | Switch it on. The chat opens by itself once it answers; Ctrl+C stops waiting |
| `ssh wasn't found` | Add OpenSSH Client to Windows' optional features |
| `it didn't accept your key` | Try the `ssh` command it shows. It has to get in without asking for a password |
| `this computer doesn't know the Eye's key, or the key has changed` | Connect once by hand and read what ssh says |
| `something else holds its port here` | Close whatever uses port 5100, or the port you set |

What ssh wrote goes to the log. If you ever need the line by hand, this is it:

```powershell
ssh -N -o ExitOnForwardFailure=yes -L 127.0.0.1:5100:127.0.0.1:5100 nagwag-eye@nagwag-eye.local
```

## A pretend Eye to try

To try things without the real one, open a second terminal at the repository's root and leave it running:

```powershell
dotnet run --project src/Nagwag.Devices.Service -- --Device:Area=front-yard
```

Its sensors never notice anyone, so it only watches. It answers about its sensors, takes a picture, and refuses a turn
and a sentence even after your yes. Add `--Composition:Head=None` for an Eye without motors, like the one on the bench.

### Start an Eye with an alert on

To see a turn or hear a sentence, you need an Eye in an alert. Close the program, stop any other Eye or tunnel, since
only one can use port 5100, and run `dotnet run --project tests/Nagwag.Bench.AlertEye`. Wait for the line that starts
with `Ready, facing pan -17, tilt 0.`, then start the program. It prints each order its head gets, so you see what
really arrived. Ctrl+C stops it.

## The first lines

The program knows the Eyes it ships with, so you copy no hash. It opens with a card named louis-agent Eye, a row about
the camera, such as `Camera   ok   pretend`, and a few lines:

- `I'm watching. Your Eye is on.`, or why it isn't watching.
- What is wrong, what is in fault and what is pretend, such as `This is a pretend Eye.`, only when there is something
  to say.
- `Photos go to …`, with the model and where it runs, while a photo may go to the AI.

The rest, such as the Eye's state, which parts are pretend and the parts it hasn't got, is in the log. Before you order
anything, ask `how is the Eye?`, which names the pretend parts.

Each time you type a line, the program checks the Eye again. If another one answers, or its pretend parts or photo
switch changed, the chat ends and what you typed doesn't run. If it can't hear the Eye, the chat stays open, that line
doesn't run and a waiting question counts as no. Start the program again whenever you swap Eyes.

## Ask it something

```text
do you notice anything?
how warm are you?
take a picture
what do you see?
```

For how it is or how warm, the agent reads the Eye's health with `ReadEyeHealth` and tells you what is broken first. A
warmth answer is the chip in the Eye's small computer, not the room or the air. To ask one question without a chat,
put it in quotes: `dotnet run -- "Do you notice anything?"`. `/tools` lists what needs your yes, and `/help` lists the
other commands.

Some words are for the program itself, alone on a line, and the AI never gets them. `quiet` stops what the chat says
and does by itself, and `listen` brings it back. It still tells you if it can't hear the Eye. `show me` or `wys my`
opens the photo it last told you of, and `yes` or `ja` does too while that offer is the last thing said. `exit` ends.

### Say yes to a part

The chat goes by what your Eye has: a motion sensor and a radar, and as it comes no heat camera or speaker. To try one,
stop the chat, and from `src/Nagwag.Bench.Cli`:

```powershell
dotnet user-secrets set "EyeParts:Speaker" true
dotnet user-secrets set "EyeParts:HeatCamera" true
```

Set only what you want, and start again. `dotnet user-secrets remove "EyeParts:Speaker"` takes it back.

## Order it about

```text
move 10 degrees left
pan to 15
say good evening
```

Left is the camera's own left, which is your right when it faces you. To move by an amount, the agent first takes a
picture to learn the angle. A turn past 35 degrees either way is refused. An Eye without motors has no turning tools,
and the agent is told to say so. The pretend speaker makes no sound.

A call that acts waits for you, shown whole. Read the angle, because the model did the sum, then answer:

| You type | What happens |
|---|---|
| `y` or `yes` | That one call runs, once |
| `n`, anything else, or nothing | It doesn't run |
| Ctrl+C, then Enter | Nothing you were asked about runs, and the chat stays open |

An act asks each time. A reading asked in the same reply as an order also offers `[a] yes for this chat`, which never
lets a turn or a sentence run. Ctrl+C while a call is already running is another matter: the order may have run, so
look at the Eye before you order again.

## Let the AI say what the camera sees

Both photo switches are on as the program comes. With `Pictures:GoToTheAi`, a photo goes to the AI model you chose.
With `Pictures:LookByThemselves`, a watchman wakes when the sensors notice something. It looks at the first movement,
says what it sees in one or two sentences and offers the photo:

```text
14:02  A man sits at the desk, hands behind his head. Nothing that needs you. Want to see it?
```

While somebody stays and the sensors keep noticing, it looks again after about 2 minutes, and then about every 5. When
nothing is new, it says nothing. When its photo shows nobody and it has nothing else to tell you, you get the sensors'
own line with its time, so you can see that they've gone. The next movement after that is looked at right away.

It holds the sensors' lines back while it looks, never for more than five minutes. When it can't look, you get those
lines and one that says why. It looks only in a chat, at most twelve times an hour, and each look costs a little. A real
camera is asked just like a pretend one. An Eye that is too warm says no or makes it wait.

When you ask `what do you see?`, the program takes a new photo and opens it on your screen. That one photo goes to the
model in a call of its own with no tools, and the chat's AI gets only the words. Each message you type gets one reading
at most. When the model can't tell whether anybody is there, the program prints `Couldn't tell whether anybody is in
this photo.` **No such line is never proof that nobody is there.** The model can be wrong, or be fooled by writing in
the picture. It is told never to say who somebody is.

A photo of your yard shows whoever stands in it. To switch off either one, stop the chat, then from
`src/Nagwag.Bench.Cli`:

```powershell
dotnet user-secrets set "Pictures:GoToTheAi" false
dotnet user-secrets set "Pictures:LookByThemselves" false
```

The first keeps every photo from the AI, the second only stops it looking by itself. `dotnet user-secrets remove` turns
a switch on again. Each takes `true` or `false`, and anything else stops the start. An environment variable such as
`Pictures__GoToTheAi` wins over your user secrets. `GoToTheAi` used to be `Pictures:GoToClaude`: if you still have that
name at `true`, the program tells you to take it away, and at anything else it doesn't start.

## See a photo

`take a picture` needs no yes. The photo opens in your Windows viewer, over the terminal, so click back on the chat. The
agent says when it was taken, in UTC, and never gets the picture itself. From a pretend Eye it is a stored night
picture.

A photo from a pretend Eye has a strip under it with "louis-agent Eye", "Pretend", and the date and time where the camera
hangs, while the agent gives the time in UTC. When a photo has none, the program says so:

```text
This photo is from the Eye, but has no strip: it is switched off there.
This photo is from the Eye, but has no strip: the Eye couldn't put it on.
This photo is from the Eye, but has no strip. The Eye didn't say why.
```

A real Eye has its strip switched off today, so each of its photos brings the first line.

Photos the program opens are kept in `%LOCALAPPDATA%\louis-agent Eye\bench-photos`, closed to other people on the computer
though its administrators can open it, and deleted when you type `exit`. Save a copy from the viewer to keep one. A
single question's photo, one your viewer still holds and those of a chat that was cut off stay until you next start the
program. The watchman's photos stay in memory, and one is written there only when you ask to see it. What Windows
itself keeps hasn't been looked at.

When no photo comes, the agent says why. In Watching, the Eye's
[photo switch](set-the-camera-on-the-bench.md#allow-a-picture-while-the-eye-watches) may be off. A state change may have
cut the picture off, so ask again. Photos open only on Windows.

### Let a photo open by itself

This is the older way, with no AI. It needs `Pictures:LookByThemselves` at `false`, `Pictures:OpenByThemselves` at
`true`, both sensors and a pretend camera. One photo then opens for a movement both sensors noticed.

## What it costs, and where the logs are

A grey line after each answer shows the requests, tokens and cost, and `/usage` shows the session. The prices are in
[`prices.json`](../../src/Nagwag.Bench.Cli/prices.json). Exchange rates come from
[Frankfurter](https://frankfurter.dev), and nothing of yours is in that request.

A published program keeps its logs in `logs` beside it, so in `bin/chat/logs`, or in your own local app data if it may
not write there. From source they are in the repository's `logs/`, which git ignores. The logs hold a hash and a length
where your words or the Eye's would stand. To keep the words for a check, set `$env:Agent__LogContent = "full"` before
you start it from that terminal.

A chat's log also keeps when the sensors noticed something, so it tells when somebody may have moved about at home. Take
care with that file.

## The Eye on the bench

[Start the Eye on the Pi](start-the-eye-on-the-pi.md) says how to start it. Then close any pretend Eye and double-click
the program, which opens the line itself. That Eye has no motors, so there is no turn to order, and its photos are of
whoever stands in front of its camera. Ordering a sentence there has its own run, still to come, so use the pretend Eyes
for that.

## When it stops

A stop at the start ends the program before any model is asked.

| It says | What to do |
|---|---|
| `Put your whole question inside quotes` | Type it as the stop shows |
| `What stands in that file isn't shown here` | Mend or delete the file it names |
| `A setting holds something it doesn't take`, `is outside its range`, `can't be read`, `No setting takes`, `holds no group of settings` or `isn't a plain name` | Mend the setting it names, or take it away wherever you set it |
| `Pictures:GoToClaude is called Pictures:GoToTheAi now` | Set your no under the new name and remove the old one, as it shows |
| `There is no appsettings.json in …` | Publish the program again |
| `No model is chosen` or `There is no Anthropic key` | Do what it shows |
| `Your Eye isn't on. Switch it on and start me again.` | Said for a question, or input from elsewhere. Check the Eye's power and your Wi-Fi, and see [the line](#the-line-to-the-eye) |
| `Your Eye answered with something I don't understand` | Update the Eye or the program: they may be from different commits |
| `Something went wrong, and I had to stop` | The folder it names holds the whole failure in a `crash-….log` |
| `This program doesn't know this Eye's version` | Update the Eye or the program. The log has the tools' hash |
| `Unknown toolset(s): eye` | Put the `eye` server back under `McpServers:Servers` in `appsettings.json` |
| `which the server eye doesn't list` | Check that the Eye and the program are from the same commit |

A stop that asks for a hash means the program's own list of Eyes couldn't vouch for this one. Read what the log says of
its tools before you set it. In the chat, `Error:` means the reply failed and `[stopped]` is your Ctrl+C.

## Check how often it gets an order right

A model answers differently each time, so an eval plays the same conversations many times and counts. It costs money,
starts its own pretend Eye on port 5100, and goes by your own `McpServers:Servers:eye:Hash`, for the Eye with motors and
every part on. A second model, the judge, marks what the agent said, and a kept run can be played back for nothing.

```powershell
dotnet build tests/Nagwag.Bench.Checks -nodeReuse:false
dotnet run --no-build --project tests/Nagwag.Bench.Checks -- evals
dotnet run --no-build --project tests/Nagwag.Bench.Checks -- judge trial
dotnet run --no-build --project tests/Nagwag.Bench.Checks -- replay move-9-degrees-left
dotnet run --no-build --project tests/Nagwag.Bench.Checks -- typed
```

`evals` alone plays and pays nothing: it lists the commands, what each may spend and every id. `typed` types lines into
the real program and opens a window on your screen. What each one marks and what its answers mean is in
[the eval](../projects/Nagwag.Bench.Cli.md#the-eval-that-asks-the-real-model) and the parts after it.

---
[Docs index](../README.md) · Related: [Guides](README.md) · [Nagwag.Bench.Cli](../projects/Nagwag.Bench.Cli.md) ·
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md) ·
[decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md) ·
[decision record 0016](../adr/0016-camera-captures-are-returned-by-reference.md)
