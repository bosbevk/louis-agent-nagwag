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

You also need a key for the model the chat talks to, kept in .NET's user secrets. As it comes that is Claude Haiku at
Anthropic, so it's an Anthropic key; [another model](#pick-another-model) may need another key, or none. The command
takes PowerShell 7.1 or newer, the version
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
dotnet publish src/Nagwag.Bench.Cli -c Release -o bin/chat -p:IncludeNativeLibrariesForSelfExtract=true
```

In `bin/chat` you now have `louis-agent Eye.exe` (38.7 MB) with its settings files beside it, three it always reads and
five small ones for [a pair of models](the-settings.md#one-program-a-settings-file-for-each-pair). The switch puts the
drawing library inside the program; without it `libSkiaSharp.dll` lies beside the program and has to stay there.
Publishing also leaves `libSkiaSharp.pdb` there, 101 MB that only programmers use. Delete it by hand:

```powershell
Remove-Item bin/chat/libSkiaSharp.pdb
```

Your photos stay on this computer as the program comes, so it opens only with a Looking agent that runs here. Start it
with [the settings file of such a pair](the-settings.md#one-program-a-settings-file-for-each-pair), such as
`haiku-gemma.json`. A plain start stops and says why, until you choose such a model yourself.

You can also double-click the program. When it ends with a message in a window of its own, it waits for a key, so you can read
it. From source, `dotnet run` in `src/Nagwag.Bench.Cli` does the same.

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
the camera, such as `Camera   ok   pretend`, one about RF-DETR, which finds people on the photos, a row for each agent
with its model and effort, and a few lines:

- `I'm watching. Your Eye is on.`, or why it isn't watching.
- What is wrong, what is in fault and what is pretend, such as `This is a pretend Eye.`, only when there is something
  to say.
- `Photos go to …`, with the model and where it runs, while a photo may go to the AI, or `Photos are kept local.` with
  [`Pictures:StayHere`](the-settings.md#where-your-photos-go) on.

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
and does by itself, and `listen` brings it back. It still tells you if it can't hear the Eye. `exit` ends.

`show me`, `show it`, `open the photo` and `wys dit` open the newest photo of the chat at once, also when it shows
nobody, and `show the person`, `show him`, `show her` and `show them` the newest it told you of with somebody in it. A
`but` or a `please` around them changes nothing. `yes` and `ja` do the same for a photo it just offered. All of these
work while the Eye is away too, except that a `yes` needs its offer to stand.

Name a person, a time or another photo, as in "who is woman 2? show me" or "show me the one of 18:17", and the line goes
to the AI, which opens the photo it told you of.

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

## Pick another model

The chat can talk to any company's model, and `Llm:Profile` picks a profile. Four come with the program: `anthropic`
(Claude Haiku, the one as it comes), `sonnet` (Claude Sonnet), `ollama`, a small model on your own computer that can't
see pictures, and `gemma`, one there that can, on
[a server you start yourself](the-settings.md#a-model-on-this-computer-with-llamacpp). Your user secrets
win over the `appsettings.json` beside the program, which publishing again may write over.

```powershell
dotnet user-secrets set "Llm:Profile" "sonnet"
```

Each profile has its own key, under `Llm:Profiles:<name>:ApiKey`, so `sonnet` wants one even if it's the same as
`anthropic`'s. A model on your own computer needs none. To add your own, give it a name, `Provider` (`anthropic`,
`ollama` or `openai-compatible`), `Model`, `Alias` (your own short word, in lower case) and `Endpoint`, which
`openai-compatible` can't do without. `ModelPictures:<name>:CanSee` is `yes`, `no` or `untried`. It belongs to the
profile, so check it when you put another model in one.

`Llm:Profile` is the model for everything. To have one model read the photos and another talk to you, see
[which model each agent runs on](the-settings.md#which-model-each-agent-runs-on).

For the address, use one you trust, over `https`, or a model on your own computer. Write it whole, with no user name or
password in it. A key goes only over `https` or to this computer. A model on another computer at home that wants no key
may use `http`. If an address won't do, the start names the setting to mend.

**We haven't tried this example.** It is [`qwen3-vl:4b`](https://ollama.com/library/qwen3-vl), which Ollama lists as
taking pictures and using tools. Get it with `ollama pull qwen3-vl:4b`, then from `src/Nagwag.Bench.Cli`:

```powershell
dotnet user-secrets set "Llm:Profiles:home:Provider" "ollama"
dotnet user-secrets set "Llm:Profiles:home:Model" "qwen3-vl:4b"
dotnet user-secrets set "Llm:Profiles:home:Alias" "home"
dotnet user-secrets set "Llm:Profiles:home:Endpoint" "http://127.0.0.1:11434"
dotnet user-secrets set "ModelPictures:home:CanSee" "untried"
dotnet user-secrets set "Llm:Profile" "home"
```

Without a price the model works all the same, but the chat says it can't count what it costs. To have it counted, add
this line under `models` in `prices.json`, beside the program, or in `src/Nagwag.Bench.Cli/prices.json` before you
publish again. It costs nothing on your own computer:

```json
"qwen3-vl:4b": { "input": 0, "output": 0, "cache_read": 0, "cache_write_5m": 0, "cache_write_1h": 0 }
```

A line counts for every model whose name starts with its key, so write the whole name, or a paid model could be counted
as free. With `Agent:PricesUrl` set, the prices there count instead, and the file's when it doesn't answer.

The start tells you where you stand. A model that can't see gets no picture, and it says it can't look. For an `untried`
one it says nobody has tested how well it sees, and an answer naming nothing and nobody is told as "can't tell". With no
price it says it can't count the cost, and looks all the same. While a photo may go to a model, it says which and
where, such as "on this computer". For an `http` model on another computer, that line ends "and the way there isn't
protected".

## Let the AI say what the camera sees

Both photo switches are on as the program comes. With `Pictures:GoToTheAi`, a photo goes to the AI model you chose. That
has to be one on this computer, or the chat doesn't start, until you set
[`Pictures:StayHere`](the-settings.md#where-your-photos-go) to `false`.
With `Pictures:LookByThemselves`, a watchman wakes when the sensors notice something. It looks at the first movement,
says what it sees in one or two sentences and offers the photo:

```text
14:02:09  Man 1 sits at the desk, hands behind his head. Want to see it?
```

With the person finder on, you also see who says what. RF-DETR, on your own computer, and the Looking agent each look at
the photo, and the line under them is the answer:

```text
● 20:49:35  The motion sensor noticed something
  ├ RF-DETR         1 person, 88% sure
  └ Looking agent   2 people · a red tractor, parked
  I see 1 person, maybe 2. One is crossing the yard, in the middle, and one is
  walking along the path, on the right. Want to see it?
```

The program tells it like a story. Somebody comes, and from then on it says "they": "They are gone. I didn't see which
way they went." With more people it tells them apart by what they wear or where they stand, as in "The one in the black
jacket is gone." It uses a number only when nothing else tells them apart. A parked car is told of once, and again when
it drives off. Photos that show the same person again say nothing, and when the sensors go quiet you read once "They are
still there, standing in the middle."

When you type something, the answer stands right under your line and begins with "Orbi:", so you can tell your talk from
what the watchman tells by itself. An event that comes while Orbi answers waits for the end of the answer. Somebody who
is there, or may be, waits five or six seconds at most, and then comes between two sentences of a long answer, which goes
on below it. A sentence that was half written moves down with it. Only while Orbi waits for your yes or no does
everything wait, so answer that first.

When both see nobody, the sensor's line ends "nobody, both agree". You read that once in ten minutes, unless
somebody came in between. A sensor that says yes right at the start is looked at too, and you read nothing of it when
nobody is there. When nobody came for five minutes after somebody left, you read once "It is quiet
again. Nobody came back." White words are sure, and yellow ones aren't, or say that something is wrong. When only one of
them sees somebody you read "Maybe a person", never that nobody is there, so look yourself. "I see 1 person, maybe 2."
means that one is sure.

On a busy computer a photo may be looked at a while after it was taken. When somebody turns out to be on one, and you
weren't told of them, you read "I found somebody on an earlier photo, from 18:36:11: a person, on the right. Want to see
it?" The time is the photo's, so they may be gone by now.

With more than three people you read one number for them all, such as "I see about 11 people, most of them in the
middle." You read it again once there are at least three more. Only somebody you have to be warned of, such as one with a
weapon, still gets a line.

The watchman calls people by a word and a number, such as "man 1" or "woman 2", so you can tell who came back from who
is new. When it has nothing of its own to say, you may read "I see somebody who looks like man 1." When it sounds too
sure, the program adds "Looks like man 1 again." When you read "I saw more than this. Ask me.", its answer was too long
to show, so ask it "what more?"

It goes by clothes, their colour, hat, shoes and what somebody carries, never by a face, and it's never certain. When it
can't tell, somebody who stays keeps their number. You may also read "There's a man, I can't tell yet if it's man 1.", and
the next clear photo then decides; until then he is only "man" on the photo. An animal gets no number, only a box
such as "dog A". When the AI can't tell whether it is one, you read "Somebody or an animal is there, I can't tell
which.", and the box says "person or animal". Look yourself then, since it may be a person. Somebody who comes back later in another
coat may get a new number, and two people dressed alike may be taken for one. So a number is no reason to stay in bed. It
knows no real name, and everything is forgotten when the chat closes. To know people again, a few fixed words about those
seen earlier go along with the next photo to the model you chose. No older photo does.

To you it is one watchman. It knows what it told you in this chat, so you can ask about that, and all of it is
forgotten when the chat ends. Times are your own.

When the first reading leaves something unclear, the watchman may ask about that same photo with a question of its own.
The watchman may also look closer at one marked place: a larger cut of that same photo goes to the model you chose.
That makes four looks at one photo in all: the first reading, and up to three questions or closer looks.

When you say `yes` or type `show me`, the photo opens with a purple box round each person, named "man 1".
Under the name stands what he wears and whether he stands, sits, walks, lies down or is bent down, such as "blue shirt,
sitting", as far as that is clear and there is room beside him. The name is
the same when they only look like man 1: the watchman tells you of that doubt in words, not on the photo. A thing the
watchman told you of has a box with a word and its letter, such as "bottle B", as in "Something lies by the gate (B)." When
it has no plain word for it you read "thing B", so ask what it is. An animal has a box too, and so has what somebody
holds. The place's own furniture has none. The boxes are the AI's pointers, not proof: one can be off or missing. When
it told you of something that has no box, it says so: "I couldn't point at the cat." "I couldn't point at them on the photo." means it saw people but boxed none of them, never that nobody
is there. "I couldn't point at everything on the photo." means only some of what it told you of has a box. "I couldn't
point at anybody on the photo." means that it counted nobody, or couldn't tell, though its words may have told of
somebody. Look for yourself then.

The first line about somebody comes before the boxes are ready. Say `yes` that quickly and the photo opens at once
without them. A second window with the boxes follows after some seconds, with "Here it is with the marks." It doesn't
come when you type `quiet` or open another photo first.

The boxes go on a copy, named like the photo with `-marked` before `.jpg`. The photo as the Eye took it is kept beside it
under its own name, and no AI ever gets the copy.

All of that is with a model whose settings say it gives places (`Places` at `pixels` or `thousandths`, in [the
settings](the-settings.md#whether-the-ai-marks-your-photos)). Of the models that come with the program only `anthropic`
does. With any other, such as Gemma, the boxes come from RF-DETR, the program on your PC that finds people. Then there
is a box round each person it is sure of, and round each animal and vehicle it found. Beside the box stands a short name
instead of a number or a letter: what somebody wears, such as "blue shirt", or "person" when nobody knows that or can't
say which of several people it is, and "dog" or "vehicle" for the rest. Somebody who only may be there has no box.
Nothing is said of a gate or a bottle without one, since RF-DETR doesn't look for those. When it found nothing, is off
or was too late, the plain photo opens.

It keeps looking while you wait for an answer or for your own yes to a question, so you can hear of somebody right after
it. What it tells you never answers that question for you.

While somebody stays and the sensors keep noticing, it looks again as soon as it's done with the last photo. When
three photos in a row that it took by itself show nobody and nothing new, it waits a little before the next, at most
`Awake:LongestPause`, which is ten seconds as it comes. Whatever moves is looked at at once all the same. When
nothing is new, it says no more than a short line now and then that it's still looking. How often the Eye takes a photo
meanwhile is [a setting](the-settings.md), `Awake:PhotoEvery`. When you read "A moment earlier:", the watchman speaks
of an older photo than the newest one, and the line has that photo's time. Once you know of something newer it does so
only for a warning, or for somebody you never heard of. When its photo shows nobody and it has nothing else to tell you,
you get the sensors' own line with its time, so you can see that they've gone. The next movement after that is looked at
right away.

With a model on your own computer, most of these looks go by a smaller photo, which is read sooner. Somebody small or half
hidden who joins while the number of people stays the same can then be missed for up to a minute.

It holds the sensors' lines back while it looks, for about ten seconds at most. When it can't look, you get those
lines and one that says why. It looks only in a chat, and each look costs a little. The program counts that
cost and sets no limit to it. What it may cost you set with your AI's provider, as
[the settings page](the-settings.md#what-looking-may-cost) says. Once the provider says no, you hear that he can't
look any more, the sensors' own lines go on, and he tries again every minute while they notice something. Each new visit
then gets one line that says since when he can't look, and a long visit gets it once an hour. You hear when he can look
again. A real camera is asked just like a pretend one. An Eye that is too warm says no or makes it wait.

When you ask `what do you see?`, the program takes a new photo and opens it on your screen. That one photo goes to the
model in a call of its own with no tools, and the chat's AI gets only the words. After some seconds a second window shows
the same photo with the boxes, and the chat says "Here it is with the marks." `take a picture` does that too. People
keep their number from the watchman's photos, so "man 1" there looks like the "man 1" of before, and only "man" is somebody
the program can't place yet. For that, a few words about people seen earlier go along. Each message you type gets one
reading at most. When the model can't tell whether anybody is there, the program prints `Couldn't tell whether anybody is in
this photo.` **No such line is never proof that nobody is there.** The model can be wrong, or be fooled by writing in
the picture. It is told never to say a name, though it may say that it could be the same person as before, and why. The
watchman's numbers are no names either.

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
watchman then says in a sentence or two what is on it, so that photo goes to the AI you chose too. With
`Pictures:GoToTheAi` off it still opens, and the watchman says it may not look. The chat's AI never gets the picture
itself, only words about it. From a pretend Eye it is a stored night picture.

A photo from the Eye has a strip under it with "louis-agent Eye" and the date and time where the camera hangs, and
"Pretend" too from a pretend Eye, while the chat gives your own time. When a photo has none, the program says so:

```text
This photo is from the Eye, but has no strip: the Eye couldn't put it on.
This photo is from the Eye, but has no strip. The Eye didn't say why.
```

Photos the program opens are kept in `%LOCALAPPDATA%\louis-agent Eye\bench-photos`, closed to other people on the computer
though its administrators can open it, and deleted when you type `exit`. The photos you ask for stay in
[the folder of kept photos](#look-back-at-what-the-watchman-saw) as well. Save a copy from the viewer to keep another. A
single question's photo, one your viewer still holds and those of a chat that was cut off stay until you next start the
program. One of the watchman's photos is written there, with its marked copy if it has one, only when you ask to see it.
What Windows itself keeps hasn't been looked at.

When no photo comes, the agent says why. In Watching, the Eye's
[photo switch](set-the-camera-on-the-bench.md#allow-a-picture-while-the-eye-watches) may be off. A state change may have
cut the picture off, so ask again. Photos open only on Windows.

### Look back at what the watchman saw

Every photo the Eye takes for the watchman is also kept on your PC, as it was taken, and stays after the chat ends. It is
written the moment it comes in, before any AI looks at it. So is every photo you ask for. The chat says where as it
starts:

```text
Photos I look at while I watch, and photos you ask for, are kept in C:\Users\you\Documents\louis-agent Eye\events, for 7 days and up to 20 GB.
```

Each event has a folder of its own by your local day and time, such as `2026-12-31\20-15-03`. Only your Windows account
can open it, beside Windows itself and the computer's administrators. Start with `story.txt`. It says what happened, in
the words you saw in the chat, with the times. When the chat said nothing, it says which sensor noticed something. The
photos as they were taken are in `photos`, `photo-1.jpg` and on. In `with-boxes` are only those with somebody or something
on them, under the same name, with the boxes and words you see when you ask for such a photo. They come a moment after
the photo. In `strips` are the film strips the watchman's AI looked at, a few photos on one picture. With less than 1 GB
free on your disk no copy with boxes and no strip is kept, so the photos have that room. When all events together get too
large, the oldest lose those two first, so an older event may have only its photos.

The files for the program itself are in `agents`, out of your way. `what-it-saw.json` says when each photo was taken,
which sensors noticed something, all that was read on it and by which model, and what the chat told you. Its times are in
UTC. `scene.json` has what the watchman was told in place of the photo, for each look, with its time, its photo and
whether somebody in it is only a maybe. `scene-for-model.svg` is the newest look as a drawing with all its words, the one
an AI may read. An event from before this has all its files together, and everything works with it as ever.

`scene.svg`, beside the story, is a picture for you, which you can open in a browser. It shows everybody who was there during the event
where they were last seen, each with a short plate, such as "blue shirt" and "11:44 to 11:45" under it. Whoever is gone
is paler, and a dashed line means maybe a person. It is on your own drawing of the place if you
[gave one](the-settings.md#in-which-form-the-watchman-gets-a-scene), and else on a plain ground.

A photo you ask for goes with the event that goes on, and `what-it-saw.json` then says `askedFor` beside it. When nothing
goes on, it gets a folder of its own. It is kept once, also when you open it again or ask more about it.

You can ask the chat about those events, also about one from before you started it, such as "who was at the gate on
Tuesday evening?" It looks them up and reads the words that were kept. It gets no photo that way, and no path on your PC.
Those words do go to the model you chat with, as everything in the chat does. An older event says less, since less was
kept then.

Ask to see them too, such as "show me all photos of the one with the blue shirt", or name a time, such as "show me the
person at 23:00:36". Then you get the photos of that minute, the nearest first. One photo opens in your picture
viewer. Several open together in your browser, each under its day and time, twelve at most, and the chat says how many
more there are. Each has the same boxes as a photo of now, such as "blue shirt", and the kept photo itself stays as it
was. A photo of an older event may have none. They are found by what was read of the clothes and the rest, never by a
face, so they may be different people. A photo that was never read in full can't be found this way, and the chat says
how many of those there are. Ask about one of them, such as "what does the man hold?", and that photo goes to the model
that reads your photos, as with any other question about a picture.

When you [keep only people, cars and animals](the-settings.md#the-photos-kept-on-your-pc), the photos with nothing on
them are moved to the folder `empty-photos` once their event is over, and deleted a day later. Until then you can look
through them there. Asking for all photos shows only those that stayed, under the numbers they always had.

The oldest events go by themselves once they are too old or take too much room, always a whole event at a time. That
only happens while the program runs, so what is there stays while it is closed. Copy an event out of there to keep it.
Whatever else you put in that folder is left alone, unless you give it the name of one of our files inside an event, such
as `photo-1.jpg`. When an event's `what-it-saw.json` is damaged, the rest of it still goes once it is too old, and that
file stays. How long,
how much and where are [settings of yours](the-settings.md#the-photos-kept-on-your-pc).

The watchman looks at nothing while `Pictures:GoToTheAi` or `Pictures:LookByThemselves` is off, or while you have the chat
`quiet`, so then only the photos you ask for are kept. With `Pictures:GoToTheAi` off you can still ask to be shown a
photo, which no AI gets, and that one is kept too. When a photo can't be written, on a full disk for example, the chat
says so once and goes on.

Photos of the watch can also get lost on their way, when the network is away for long for example. Once the movement is
over the chat says how many and why, one line for each reason:

```text
3 photos were lost: the network was away for 12 seconds.
```

The line on the window's last row counts them for the whole chat, beside what it cost: `Spent: R0,42 · Photos
lost: 3 of 10, 70% success (network)`.

When the Eye itself was started again nobody can count them, so it says `Photos may be missing: the Eye started again at
18:40.` The event's `what-it-saw.json` has the same under `lost`. What the Eye took after you asked for `quiet` isn't
fetched and doesn't count as lost.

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

At a start the published program unpacks its drawing part into your own temporary folder. When that folder can't be
written, Windows' .NET stops before the program runs, with "Failure processing application bundle. Failed to create
directory […\louis-agent Eye\] for extracting bundled files. Error code: 5". Make sure you may write in your temporary
folder and that the disk isn't full. Or set `DOTNET_BUNDLE_EXTRACT_BASE_DIR` to a folder of your own that nobody else
can write to, and start again.

| It says | What to do |
|---|---|
| `Put your whole question inside quotes` | Type it as the stop shows |
| `What stands in that file isn't shown here` | Mend or delete the file it names |
| `A setting holds something it doesn't take`, `is outside its range`, `can't be read`, `No setting takes`, `holds no group of settings` or `isn't a plain name` | Mend the setting it names, or take it away wherever you set it |
| `Pictures:GoToClaude is called Pictures:GoToTheAi now` | Set your no under the new name and remove the old one, as it shows |
| `There is no appsettings.json in …` | Publish the program again |
| `No model is chosen`, `There is no key for the model …`, `This program can't talk to …`, `a model that speaks OpenAI's way needs its address`, `has to start with https://` or `holds a user name or a password` | Do what it shows; see [Pick another model](#pick-another-model) |
| `Your Eye is already open in another window` | One window watches an Eye at a time. Use the open one, or close it first. A question on the command line still works beside it |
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
dotnet run --no-build --project tests/Nagwag.Bench.Checks -- looks C:\some\photos
dotnet run --no-build --project tests/Nagwag.Bench.Checks -- scenes
```

`looks` needs no Eye: it has your chosen model look at each photo of a folder twice, and draws the boxes of both looks.
Keep that folder outside the repository. `scenes` shows what would be asked about twelve made-up scenes and what that
would cost, `scenes ask` asks Haiku, and `scenes ask gemma` asks your own Gemma for nothing. `evals` alone plays and
pays nothing: it lists the commands, what each may spend and every id. `typed` types lines into the real program and
opens a window on your screen. What each one marks and what its answers mean is in
[the eval](../projects/Nagwag.Bench.Cli.md#the-eval-that-asks-the-real-model) and the parts after it.

---
[Docs index](../README.md) · Related: [Guides](README.md) · [Nagwag.Bench.Cli](../projects/Nagwag.Bench.Cli.md) ·
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md) ·
[decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md) ·
[decision record 0016](../adr/0016-camera-captures-are-returned-by-reference.md)
