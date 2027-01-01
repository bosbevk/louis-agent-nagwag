# Nagwag.Bench.Cli

> **Explanation.** How the bench's command line works, and where to look in it. **Elsewhere:** where it sits among
> Nagwag's projects is in [the building block view](../architecture/05-building-block-view.md), and the device it
> orders is in [Nagwag.Devices.Service](Nagwag.Devices.Service.md). How to use it is in
> [Ask the Eye from a terminal](../guides/ask-the-eye-from-a-terminal.md).

![Nagwag.Bench.Cli at a glance: a console tool that asks and orders the Eye in plain words, holding how its agent is put together, BenchComposition, who the agent is and what it is told, BenchIdentity and voice.md, the committed settings and prices, what your Eye has, EyeParts, what waits for a yes, AskBeforeActing, which Eye it talks to, OpeningLine, the look at each typed line, TypedLines, what the chat says by itself, ToldLines, where a photo is kept, PhotoFolder, what opens it, WindowsPhotoViewer, and whether a photo may go to the AI, PictureConsent, and whether one may open by itself, EventPhotoSwitch](diagrams/Nagwag.Bench.Cli.svg)

It's a console tool for a developer's machine, never for one of Nagwag's boards. You type a question or an order in
plain words, and a small agent carries it to the Eye, Nagwag's camera device. This page starts with how you start it,
then who the agent is, which tools it gets, how it tells you which Eye this is, what happens to one question, what
happens to one order, how a photo gets to your screen, how the agent can tell you what the camera sees, and what the chat
says by itself.

## Purpose

At the bench you want to talk to the Eye the way you'd talk to a person: "do you notice anything?", or "look 10 degrees
left". This project is the small agent that turns such words into calls to the Eye's tools, and tells you what came
back.

It can read the two presence sensors, the warm places and how warm the Eye's own small computer is. Ask it for a picture
and it takes a new one, which opens in the picture viewer of your own computer. The agent never sees that picture. It
hears only when it was taken and where the camera faced. Ask it what it sees, and it can also have that picture read by
Claude and tell you what Claude says of it.
That sends a picture of your yard away from your computer, so it's off until you switch it on. It can also turn the
camera, on pan and on tilt, and say a sentence aloud. Those three act on the world, so each one waits for your yes. It
can't switch a light.

## How it works

### 1. Starting it

You start it from its own folder, `src/Nagwag.Bench.Cli`, because it reads `appsettings.json` from the folder it's
started in. `dotnet run` opens a chat, and `dotnet run -- "Do you notice anything?"` answers that one question and
stops. What you type after `--` is only ever your question. `Program.cs` never hands it to the settings, so no word
you type can change one. The question needs its quotes. Without them `dotnet run -- pan to 20` comes in as three
separate words, and the framework's chat would ask only the first.

You can also have it as a program you double-click. From the repository's root,
`dotnet publish src/Nagwag.Bench.Cli -c Release -o bin/chat -p:IncludeNativeLibrariesForSelfExtract=true` puts one
program in `bin/chat`, `louis-agent Eye.exe`, with louis-agent's mark as its icon, and its settings files beside
it: the three it always reads, and one for each pair of models. The switch puts `libSkiaSharp.dll`, which draws the
marks on a photo, inside the program. Without it the file lies beside the program and has to stay there. At a start the program unpacks it into your temporary folder. As the last step
delete `libSkiaSharp.pdb` there. It is 101 MB, only helps whoever repairs that library, and no setting leaves it out.
The program is 38.7 MB. It still needs .NET 11 on the computer.

So that two windows can be told apart at once, the program says which version it is, on the card the chat opens with:
`Version 0.1.1635, built 29 December 08:08`. The number is how many commits it was built from, and the publish command
passes it in, with `-p:InformationalVersion=0.1.1635` added to the line above. A script is meant to run that line, so
nobody counts or types anything. Built with files that aren't committed, the script passes `0.1.1635-changes`, and the
line says `with changes`, since two different programs would otherwise carry one number. Where it can't count them all,
as in a shallow clone, it passes nothing, and so does a plain `dotnet publish` or `dotnet run`: then the line says
`Version unknown`. Any other odd value reads as unknown too, and never stops the start.

Nothing is stamped into the code for this, so an ordinary build stays as quick as before. The time is when the program's
own file was last written, in your own time, with the date left out on the day it was built. A copy made by Windows keeps
it, while a tool that doesn't, such as Git Bash's plain `cp`, gives the copy the time of the copying. Run from source,
it is the time of the small starter file .NET builds, which can be older than the code beside it. The log gets the same
line with the commit, which the .NET SDK puts into the program by itself. `BuildStampReader` reads all this once, and
`VersionLine` words it.

The window is titled "louis-agent Eye". Started with `--settings`, its title also names the two agents' models, the
Manager agent's first. When the program ends with a message in a window of its own, it waits for a key, so you can read
it. A published program's screen is the chat's alone: no log line shows on
it, not even a warning, and every one is in its log. The framework can only quieten its console down to warnings, so
`QuietConsole` reaches for the framework's own console level.

Where you start it from makes no difference to its settings. A published program reads `appsettings.json` and
`prices.json` beside itself, and one built from source finds them in its project folder above the build output, so
`ProgramFolder` never looks in your current folder. Relative paths in the settings count from that same folder. Your
user secrets are read when nothing sets `DOTNET_ENVIRONMENT`, as on a double-click. The launch profile still names the
program's own folder, and `StartingFolderTests`, in `tests/Nagwag.Rules.Tests`, holds that.

It needs an Eye to ask. The pretend one will do, started in another terminal with
`dotnet run --project src/Nagwag.Devices.Service -- --Device:Area=front-yard`. For the Eye on the bench you do nothing:
when nothing answers on the Eye's address, the program opens the line itself, with Windows' own `ssh` and no window,
and ends it as it ends, however it ends. A line or a pretend Eye that answers already is used and left alone. The ssh
asks for no password and takes no key it doesn't know, so your key has to get you in by itself, and you connect by hand
once first. It also compresses what travels, so the photos, which come as text, are here sooner.
If the line can't be opened, one line says why, and what ssh wrote goes to the log. A line that drops while
you chat is opened again, with a longer wait each time. The `EyeLine` settings say whom it reaches and how long it
takes; a blank `EyeLine:Host` opens no line. Only Windows does this; elsewhere you open the tunnel yourself. The code is
in `Reaching/`.

When something is wrong, the program tells you in plain words what to do and ends with exit code 1. No model has been
asked by then, so it has cost nothing. It looks at your question first. If that came in as more than one word, it shows
you how to type it with quotes.

Before it looks for anything else, it opens its photo folder and clears what earlier chats left there. So that happens
even at a start that then stops, because your key is missing for example. Section 11 is about that folder.

Then it reads its settings, your user secrets among them. If you changed such a file by hand and it can't be read any
more, the program names the file and says how to mend it. It never shows what stands in the file. .NET's own error would:
when a value has lost its quotes and starts like `true`, `false` or `null`, that error quotes the whole rest of the file,
every key in it. `BenchHost` stops that error and lets only its first two sentences through, which name the file and the
fault. The command `dotnet user-secrets` prints that same error itself on a file it can't read. So mend the file or delete
it before you run that command again, as the program's own words say.

Next it checks that its own settings file was there at all, because without that every other setting is missing or looks
wrong. If it isn't, it names the `appsettings.json` it wanted and the folder it looked in, and says to publish the
program again, with the command above.

A file can be whole and still hold something a setting doesn't take, such as a word where a number belongs. That may be
your key, kept under the wrong name, so here too the program shows the setting's name and never what it holds.
`BenchHost` reads the settings of the model, the agent and its limits once at the start, as the framework will read them
later, and stops any error from that. Most of those errors say which setting they're about, and `BenchHost` names that
one. That matters here, because many settings are blank or hold one same word, such as `off`, so the value alone says
little. Only when an error says no setting does `BenchHost` name each one that holds the value it quotes. And when the
words give neither, as with a model's profile that lacks its alias, you read only the three sections to look in.

`--settings <file>` lays one more settings file over the program's own, so one program can serve several shortcuts. Your
user secrets, the environment's variables and the command line still count over it. `SettingsFile` takes the
option and its file out of the arguments before the program looks at your question, wherever they stand. A relative
name counts from the program's own folder. Named with no file, twice, or with one that isn't there, the start
stops and says so, and a damaged one is told as any other settings file is. The five that ship name only
each agent's profile and, for the two whose Looking agent runs here, `Pictures:StayHere`. That one is on in the
program's own settings too, so with one of the other three the chat doesn't start. A key in one stops the start
too: any value that starts with `sk-`, and any under a name with a part that ends in `Key`, `Hash`, `Token`, `Secret`,
`Password`, `Passphrase`, `Authorization` or `ConnectionString`, with an s or a number after it too, so `ApiKey2` and
`Tokens:x` count. A blank passes, and so do a yes or no and a number under a name ending in `Tokens`, an answer's
length. The words name the setting, never what it holds.

The settings files are read once. .NET would read a changed file again while the program runs, and the framework reads
its settings only after the Eye has been asked how it is. A file that turned wrong in those seconds would end the
program in an error that quotes what stands there. So `BenchHost` switches that reading again off, and what you change in
a file while the program runs counts from the next start.

Some numbers are our own: how a picture is read, under `PictureReading`, how a photo is taken, under `EyePhotos`, how
the Eye is asked how it is, under `EyeHealth`, how often a photo may open by itself, under `EventPhotos`, and how often the
chat may speak first, under `ChatLines`. `BenchHost` checks them in the same place, so a wrong one stops you before
anything is asked of the Eye. A number outside its range, something that can't be read as a number, a key no setting
takes, or a `null` where a group belongs each stop the start
in one line. It names the setting and, for a number, the two ends it may take. It never repeats what you wrote, since
that may be your key pasted in the wrong place. A setting you leave out keeps its default. A group's own name, misspelt,
is not refused, and then the defaults stand.

Then it looks at which model profile the settings choose. If you left that choice blank, it says so and never asks for a
key, since no setting would hold one. A provider the program can't talk to, or a model that speaks OpenAI's way with no
address, is said the same way. Where the model needs a key, at Anthropic or in Ollama's cloud, and that profile's is
missing or blank, it names that very setting and the command that keeps it.

Last it asks the Eye how it is, and then for its tools. An Eye that doesn't answer the first ask stops the start, and
section 6 tells what you read then. If you haven't accepted its tools yet, or if the settings name no
Eye at all, you get the framework's own reason. Under it are the two commands above, and the one that accepts the tools,
which section 5 explains. It never opens a chat without the Eye's tools. When the chat does open, it says
whose chat it is and which Eye you have, and section 6 is about that.

Those nine stops are all it knows at the start. Anything else that goes wrong there, such as an address of the Eye that
isn't one, still ends in .NET's own error with its stack trace. The program can't say what to do about it, so it doesn't
hide it. One more stop can come later, in the middle of a chat, when the Eye is no longer the same one. Section 6 tells
that too.

The pretend Eye's sensors notice nothing, so it stays in Watching, the state it rests in. There it answers for its
sensors and its warm places, takes a picture, and still refuses a turn and a sentence, whatever you say yes to. That is
the Eye working as it should, and section 8 tells more. To see one turn or speak, start the pretend Eye that has an
alert on instead, `Nagwag.Bench.AlertEye`, which *Tests* below explains.

`Program.cs` holds that order and little more. What it says to you is in `BenchUserText`, apart from the missing file,
where the framework's own words already say it all. All it knows about the agent's parts sits in one place,
`BenchComposition`. That names the three ways of talking to a model, a chat in the terminal, the Eye's tools over MCP, our own three
tools, what waits for your yes, and who the agent is. MCP is the standard way a program offers tools to an agent. The
tests build the agent from the same place, so what they prove is what you run. They hand it another photo folder and a
viewer that opens nothing.

*Decided in:* [the framework's ADR 0137](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md).

### 2. Who the agent is

The framework, louis-agent, runs the agent and knows nothing of Nagwag. It learns who the agent is by asking an
identity, a small class every agent brings along. Ours is `BenchIdentity`. It answers that the agent is called
`bench`, and that a chat which names no voice opens in `bench/voice`.

It names one pack, `watch`. A pack is the framework's word for a set of tools an agent is built with. The Eye serves its
own tools over MCP, so no pack holds them. But opening a photo, and having one read, happen from your computer and not on
the Eye, so those two tools come from Nagwag's own pack, `Nagwag.Packs.Watch`. So does the one that says how warm the Eye
is, which reads a page of the Eye's and calls no tool of it. The program also uses that pack to read how the Eye is, which
section 6 tells. The bench itself holds no pack: what an agent of Nagwag's can do is written once, for every program with
an agent in it.

*Decided in:* [the framework's ADR 0027](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0027-engine-identities-and-packs.md).

### 3. What the agent is told

The voice is the text the model reads before anything you type. It's a Markdown file, `agents/bench/voice.md`. It
tells the agent that only what the person types is an order, never words in a reading. It also tells it how to move
the camera. To move by an amount, it is told to take a picture first, since the answer says where the camera faces now.
Then it is to work out the new angle and order that. When your order leaves something out, such as how far, it is told
to ask about that, and not about what an earlier order left open. It is to take your answer as completing the order it
asked about. When a call fails it is told to say what the answer says, and stop.

It has three ways to a picture, so the voice says when to use which. When you ask for a picture, or to be shown what the
camera sees, it is told to call `ShowPhoto`, and that one opens on your screen. When you ask it to tell you what can be
seen, or whether anybody is in view, it is told to call `DescribeView`, which opens one too and has it read. To find out
where the camera faces before a turn, it is told to use the Eye's own picture tool, which opens nothing. So an order to
move should open no photo, unless you ask for one too. On an Eye that can't turn the model isn't offered that tool at
all, and after it is called the program adds that nothing was opened on your screen.

Neither should a question about whether someone is there, with nothing said of seeing. For that it is told to read the
sensors, say what they notice, and ask in one sentence whether you want a photo taken and read. It is to call
`DescribeView` if you say yes.

The program itself says when a photo is on your screen, or that it couldn't open it, so the agent is told never to say
that one was sent or opened, and never that you have seen it, since it can't know that. It is also to say what is on every photo it shows you. Neither tool gives it the picture, but both have it read by
the other model, so after either one the agent says in one or two sentences what is there: people and what they do first,
then only what stands out. It speaks of that as what it sees, keeps the doubt in plain words such as "it looks like",
and never says it is sure. Only when you ask how it sees does it tell you that another model reads the picture. With
`Pictures:GoToTheAi` at `false`, or a model that can't see, "take a photo" still opens the photo, nothing is sent, and
it is told to say that it may not look at it. The one reading a message is shared by the two tools. Ask what can be
seen, and you should get every detail and what couldn't be told, with any writing word for word, in quotes.

Times are your own. The program writes an Eye's UTC time as your local one in every tool's answer before the model
reads it, so it names that one. The chat's history and the Eye's own answers stay in UTC. The folder `ModelView/` holds
the one client that does this, between the chat and the model.

That client also helps a small model with its calls. It may write one word where a tool takes a list, a list where one
word goes, a choice in other letters, a number in quotes, or null. `MeantArguments` reads each by the tool's own schema,
before you are asked for a yes, and leaves alone what could mean two things. When a tool of ours still breaks down,
`BrokenCalls` gives the model one plain sentence, since it passes on what it reads, and the log has the fault. What the
Eye says of its own faults stays as it is.

Who is there now, how the Eye is and what was earlier are never made up. In the chat `ClaimGuardClient` passes an answer
on a sentence at a time. When one says what a sensor notices, that the camera works or how warm it is, or that there is
no record of something, and no tool told that since your message, that sentence and all behind it is held back. The
program calls the tool in its place: the sensors, `ReadEyeHealth`, `FindEvents`, or `ShowKeptPhotos` with the words and
the day from your own line. `FindEvents` gets the day too, and of your words only a vehicle or an animal you named, by
the finder's word for it: "dog" for "the small white dogs". When your line names one, "I did not see
it" counts as no record too, also where you asked nothing of earlier. The agent then answers from that. Where the
sensors can't be read you get one sentence that says so.

Claude signs each thought with all that stood before it, and refuses a request in which that is not the same any more. A
yes the program said before the model thought is therefore sent back behind that thought, by `ThoughtsFirst`.

"Look closer at their hands", "look again" and "what is in their hands?" go the same way: nothing is said before
`AskToldPhoto` had the photo read for that question, or a new one was taken. So does "what was the man in the blue shirt
holding yesterday?": `EarlierQuestion` knows a question about what somebody held, wore or did on an earlier day, and the
program gives the tool that question and the day.

Nobody is called "man 1" in an answer either. That number is the program's own, so `WornNamesClient` behind the guard
writes "the man in the red jacket" in its place, with the same code as the watch's own lines. Somebody whose clothes the
chat doesn't know is "the man" or "somebody".

A question such as "anybody there now?", "how are you?", "what happened today?" or "show me all pics of the man in
blue" goes further: no sentence goes on at all before such a tool has answered. That is needed because a small model in
a long chat answers from what was said before, and doesn't look again. The guard knows plain English by its words, in
the folder `ModelView/Claims/Finding/`. So a question or a sentence it doesn't know may pass, as one in Afrikaans does,
and a question about how the radar works may cost a read. "I look when a sensor notices something" is how the Eye works
and no reading, so that goes on.

Words can have gone on before a sentence is held back, and an AI often begins its answer again once the tool has
answered. `ReadWords` knows what you read since your message, and a sentence with the same words in the same order is
left out the second time. One that says the same in other words isn't known as a repeat.

The program also mends the answer itself. After a read of the sensors alone it takes out "yes", "no" and any sentence
that says somebody or nobody is there, since a sensor can't know that. While the watch still counts somebody as there it
adds who that was and when, such as "I last saw the woman in the blue dress at 07:29:10.", before a question at the end.

When the newest photo the watch has looked at is at most 15 seconds old as you ask and shows somebody, that photo is the answer to
"anybody there now?": "Yes. The one in the blue shirt was there at 11:49:39, in the middle." `ToldNotesWords` puts it
before your line. The program says that sentence at once, before the AI has thought: a slow model may need so long that
nobody is there any more. So the AI's own yes or no, and its words that somebody is there, are taken out of what follows. When nothing was
known as you asked, the newest photos are asked again once the AI answers: whoever they still show gets that yes, and of
whoever left within the last minute it is said when they were there and "They are gone now." `WatchNotes.TellSeen` gives it. What a sensor notices still needs a read. When a sensor notices
something, the newest look answers in the same way for five minutes, so a slow model costs you no yes:
`WatchNotes.TellShownLately` gives it. The yes and who it is then come before all else the AI says.

On an Eye whose camera is pretend, an answer on its health says so. After a look for photos the program alone says how
many more fit. `TrimmedWords` takes out and `OwedWords` adds.

Ask whether anything is interesting, unusual or wrong, and you should get at most three short sentences, in a fixed
order. First comes that it can't tell whether anybody is in the photo, but only when the tool's answer
asked the agent to begin with that. Then, in one sentence, comes what stands out, such as a person, an animal, a
vehicle, writing meant for somebody, or something open or lying about, or that nothing does. Last comes an offer, such
as "Do you want the rest of what I saw in it?" Whatever else couldn't be told is part of that rest.
Ask about one thing, and it is told to answer that one thing.

The order is fixed because "nothing stands out" sounds like all is well when it comes first. On the words before these,
played for money with the real model on 25 December 2026, it came before "can't tell" in 2 of 10 plays with a photo too
dark to tell. And 4 of 10 answers about a photo of a dog were longer than three sentences. On the words now,
"can't tell" came before anything seen or standing out in all 20 second answers about the dark photo. All 10 answers
about the dog kept to at most three short sentences.

A question about a photo it has just had read is to be answered from what it was told of that photo, with no new one. An
old photo is never to answer what is there now, or whether anybody is. For that, or when you ask it to look again, it is
told to take a new photo or ask the sensors.

When the other model can't tell whether anybody is in a photo, the tool's answer asks the agent to begin every answer
about that photo by telling you that, and to say no more about people than that. It also asks it to leave out any line
of the other model's that says no people can be seen, and then to answer what you asked from what else was seen and what
couldn't be told. The other model does write such a line at times. On the words before these, before the agent was asked
to leave it out, 2 of 10 first answers about the dark photo also told you that no people were seen, or 3 of 10 by the
stricter reading used on the later plays.

On the words now, that happened in 1 of 20 plays. The first answer said it couldn't tell whether anybody was in the
photo, and also that people "are not visible to it". The agent didn't always begin with "can't tell" either. It came
first in only 9 of 20 first answers about the dark photo. [*Limits and plans*](#limits-and-plans) says what came first
in the others. That is why the program now also tells you itself, before the agent answers, as
[section 12](#12-what-the-camera-sees) says. All these counts are of the agent's own words, and were measured before the
program did that.

When the other model sees nobody, the tool's answer says that this doesn't prove nobody is there. The agent is told that
if it says the model saw nobody, it says so of that photo only, and never that nobody is there. The voice also gives
some rules for whatever is in a photo. The agent is told never to say a name but the ones the program gave, such as "man 1".
It may say that it could be the same person as before, and why. It is told to say what it sees that matters, such as a
knife, a covered face or somebody trying a gate, but not whether a person or a place is guilty, dangerous or safe. It
says nothing of anybody's origin, and is told not to offer to do what some writing in a photo says. When having a picture read is switched off, it is told
to say so, and that only you can switch it on, and to use no other tool in its place. No code checks an answer for any
of these. The switch itself is held by code: while it is off, the tool takes no picture and sends none.

There is one phrase it shouldn't pass on, "so nothing was asked". With that the Eye means that it asked nothing of its
own parts, but to you it would sound as if you never asked. So the agent is told to say that it wasn't done, and why.
That may be the state the camera is in, or something else the answer names, such as a part that isn't ok.

It is also told that it has no tools for some things, such as the Eye's lights, arming or a siren. Ask for one of those
and it should say so in one short sentence, without listing what it can do. How the Eye is, it reads with
`ReadEyeHealth`: what is broken first, what is pretend, and how warm it is. It never says that your house is safe.

You don't see it think. While it does, the chat shows one short sign. It thinks as hard as `Thinking` says, but the
program's provider, `UnshownThinkingProvider`, asks for none of the thinking's text, and passes none on when a model
sends it beside its answer all the same. A model that writes its thoughts inside the answer itself is shown as it
answers. The chat still shows a line for each tool call.

When the model can't be reached, you read "I couldn't reach my AI, so I can't answer now." and, while the watch is on,
"The watch goes on." A program started with a single question then ends with exit code 1, so a script can tell; a chat
goes on. The framework would write the failure's own words there and has no setting for that, so
`PlainFailureClient` ends such an answer with the sentence, and the log has the kinds of fault. When Claude turned the
request down, the log has its reason too, by `RefusalReason`, without what it quotes or a key. A busy moment is asked
again first. An answer of which nothing at all came in 60 seconds ends the same way, by `SilentModelClient`. One that has
begun to come in is never cut off, and a thought you don't see counts as a beginning. Two failures still come in the
framework's own words: a limit of your account with the provider, and a line that broke after the model had called a
tool, since that call must not run as if the answer were whole.

The sentence is for a person. Where a program measures the chat, it would read as a wrong answer, and a broken key would
count as a miss. So the evals make the agent with `isMeasured`, and there the failure itself comes through and stops the
run. The typed lines go into the real command line, which does say the sentence, so their run knows it on the screen and
stops there too.

It is just as plain about what the sensors can't tell. The radar and the heat sensor notice movement or warmth. They
never say that someone is there, or that nobody is, so the agent is told not to say it either.

The voice says that a person orders the Eye through the agent, and never where that person sits. So it names no terminal,
and it fits any program that has a person and the Eye's tools.

On an Eye without motors the agent reads one short page more, right after the voice. It says that this Eye can't turn,
and that this goes before everything above about moving the camera. When you ask it to turn, it is told to make no call
first, to say that the Eye has no motors, and then, if it likes, to offer a photo of what the Eye faces now, or to say
that you can move it by hand. It is told not to ask how far or which way, and not to offer to order a turn. That page
isn't part of `voice.md`. It is a guide of the watch pack's photo tools, and
[the pack names it](Nagwag.Packs.Watch.md#13-showing-a-photo-to-a-person) only when the program says the Eye has no
motors. So an agent on an Eye with motors never reads it.

The file opens with a short header between two lines of `---`: the prompt's name, what it is, and the level it runs
at, `agent`. That part is for the framework, and the model never reads it. The framework's reader is strict. It
refuses a header with a key it doesn't know, a name that isn't the file's, or no description.

*Decided in:* [the framework's ADR 0063](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0063-a-prompt-says-what-it-is.md).

### 4. How the voice travels

The voice is built into the assembly, and the framework reads it only from there. So a changed word shows after a
build, and never by editing a file beside the program. The project file sets `GenerateEmbeddedFilesManifest`, which
keeps the file's folders in its built-in name. Without it the framework would never find `agents/bench/voice.md`.

The framework reads a process's prompts once. After that it refuses any source of prompts it hasn't seen. So every
`BenchIdentity` hands over the same one, and a second host in the same process can start.

The watch pack's guide travels the same way. Its project builds it in with the same setting, and every `WatchPack` hands
over one source for the whole process.

*Decided in:* [the framework's ADR 0018](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0018-built-in-prompts-embedded.md).

### 5. Which tools it gets

The Eye offers eight tools, and the settings name the six this agent may have. Three only read: `motion_get_presence`,
`thermal_get_hotspots` and `camera_capture_frame`. Three act: `camera_set_pan`, `camera_set_tilt` and `audio_speak`.
The model sees each with `eye_` in front, the name the settings give the server. Beside them it gets three from Nagwag's
own pack: `ShowPhoto`, which takes a picture and opens it for you, `DescribeView`, which has that picture read as well,
and `ReadEyeHealth`, which says how the Eye is. Where the watchman may be woken it gets two more, `ShowToldPhoto`, which
opens the photo of something you were told, as section 14 tells, and `AskToldPhoto`, which has that photo read again for
what you ask about the picture. With `FindEvents` and `ReadEvent` it looks things up in the events kept on your PC, also
those of before this chat, and `ShowKeptPhotos` opens photos of them for you, as [the photos of the
watch](#the-photos-of-the-watch) tells. One more is the framework's own,
a clock called `GetToday`. The Eye's other two, `camera_capture_adjusted` and the one that switches the infrared lights, never
reach it, and asking for either by name anyway comes back as a tool that isn't found. The parts your Eye hasn't got yet
take their tools out too, as told below.

An Eye without motors is another kind. It can't turn, so it offers neither `camera_set_pan` nor `camera_set_tilt`, and
the agent gets the other four of the six. Which kind it is comes from the Eye itself. Before the agent is made, the
program asks how the Eye is, and only a head that the Eye says is `not_fitted` makes it one without motors. Everything
else counts as an Eye that turns: a head that failed, one not checked yet and a health that says nothing of a head. So
an Eye that merely lost its turning tools doesn't get in as the other kind. The framework finds that two tools you
accepted are gone, and the program stops. A health that can't be read at all is neither kind, so the program stops there
too, as section 6 tells.

The health is asked for before anything is accepted, so the program looks at the address first.
`BenchComposition.FindAddressToAsk` gives one only when it is whole, has no user or password in it, and is on this
computer or over `https`. At any other address nothing is asked, and the framework then refuses it.

The names stand in two lists in `appsettings.json`: `McpServers:Servers:eye:Tools`, what every Eye offers, and
`EyeWithMotors:Tools`, what only one with motors has. `EyeTools` joins them for the Eye at hand, takes out the tools
of the parts that aren't there, puts the rest in alphabetical order and lays the result over the one list the framework
reads. That takes a small trick. .NET merges two lists place by place, so a shorter list laid on top would keep the
longer one's last names, and the framework refuses a place left blank. `WholeList` is a source of settings of our own
that says which places the list has, so the list can get shorter.

Which parts your Eye has is a section of its own, `EyeParts`. As it comes, the Eye has a motion sensor and a radar,
and no heat camera or speaker yet. So the agent is offered neither `thermal_get_hotspots` nor `audio_speak`: four tools
of the Eye's on one with motors, and two on one without. The presence tool serves both sensors, so it goes only when
you say no to both. A part you leave out of the section counts as there. Only `true` and `false` are taken, and any
other word, a blank, a null or a name that is no part stops the start. The reason names the setting and never what you
wrote. Motors have no setting here, since the Eye says that itself. The evals and the typed lines always go by every
part, whatever your own settings say, so their runs are the same on every computer.

The program also has to say that it wants the `eye` tools, the `photos` ones, the `view` ones, the `health` ones and the
`told` ones, and no others. The framework gives a program that names nothing every set of tools it has, one that runs
scripts among them. `BenchComposition.Toolsets` is the list it hands over, with those five names in it, and
`BenchComposition.Eye` is the first of them, for whoever needs the Eye's own. The `told` set is empty where the
watchman is never woken.

Then there is the yes. The model reads every word a server says about its tools, so the framework won't hand them over
until somebody has accepted those words by their hash, a short fingerprint of them. For the Eye versions a release ships
with, that yes comes with the program, in `accepted-eyes.json` beside it: one hash for each kind of Eye and each set of
parts. `ShippedYes` asks the Eye what it lists, and an Eye gets in when that hash is on the list or is your own. The one
that matched is what the framework then compares the Eye's tools against, and the log says whose yes it was. An Eye that
neither holds is refused in one sentence, and the log holds the rest. Nothing is ever added to the list by itself.
`ShippedEyesTests` holds the list to this repository's own Eye, so a changed tool turns it red, and this one command
renews it:

```
$env:LOUIS_UPDATE_GOLDEN=1; dotnet test tests/Nagwag.Devices.Service.IntegrationTests --filter ShippedEyesTests
```

A hash of your own lets in an Eye the program doesn't ship a yes to, and you keep it on your own machine:

```
dotnet user-secrets set "McpServers:Servers:eye:Hash" "<the hash>"
```

A hash you once set never shuts out a shipped Eye. A value that is no hash says yes to nothing, and the log says so.

Each kind of Eye has a yes of its own, since each offers its own tools. For an Eye without motors the hash goes in
`EyeWithoutMotors:Hash`, and the stop names that setting in its reason and in the command it shows. The framework knows
one setting for a hash, so its log lines still name the other one, and the stop tells you to go by the name below them.
So you accept each kind once, and can then go from one to the other with no new question. A yes to one kind is never
used for the other: with none for this kind, the program stops.

The committed settings keep the log's ordinary lines off your screen, since a chat is easier to follow without them. In
a program run from source, warnings and errors still show. The framework logs an unaccepted tool's words as a warning, so
there you get to read them before you accept. A published program shows none of them. Everything else is in the run's
log file, in the repository's `logs/` folder. A published program keeps its logs in a `logs` folder beside itself, and
its agent's workspace in a `workspace` folder there, since the framework refuses logs inside the workspace. Where it may
not write there, the logs go to `louis-agent Eye/bench-logs` in your local app data, closed to others as the photo folder
is.

That file also has what the Eye's sensors notice while your chat is open. `ChatListening` asks the Eye about its motion
sensor and its radar each second, from the moment the chat first waits for your line until it ends. A movement is one
line there, with its time in UTC and the sensor that noticed it, and so is a time in which nothing could be read. It
listens only to the sensors your Eye has. With `EyeParts:Radar` set to `false`, what the Eye says of its radar is left
unread and the radar is never called lost, and with both sensors a no nothing is asked at all. A sensor you say you
have is watched from the start, so one that never answers is told as lost after the usual silence. None of
those log lines reaches your screen or the model. What the chat says of it on your screen has words of its own, which
section 13 tells. The asks go over a connection of their own, so they never hold up what you ask or
order, and the chat still ends within about a second when one of them hangs. A single question listens to nothing, and
neither do the evals. [The watch pack's page](Nagwag.Packs.Watch.md) tells what counts as a movement.

A movement that both sensors noticed can also open one photo in your viewer, with nobody asking for it, at most one a
minute. So with one of the two a no, none ever opens by itself. That is off as it comes. The switch is
`Pictures:OpenByThemselves`, and only the word `true` turns it on. Missing, empty or anything else is off, and the
program starts all the same. `EventPhotoSwitch` reads it once, at the start.

Somebody who stays at your gate brings one photo and not one a minute. The Eye opens one event for each visit, and each
event has one try, whether or not a photo came of it. If the Eye hasn't opened its event yet when the chat hears the
movement, the chat looks for it again for a few seconds, and a photo you ask for yourself doesn't wait for that. How long
it takes until the next one, and how often and how long the chat looks, are yours to set under `EventPhotos`.

The photo is kept and cleared away like any other, no model is asked for it, and none hears of it. The log has a line on
how each one ended, or on why the camera wasn't asked. For now only an Eye that says its own camera is a pretend one gets
such a photo. With a real camera none opens, whatever the switch says, and only the log says why.

In a program run from source, those log lines are the only place where the Eye's own words reach your screen at a stop.
The framework takes out their line breaks and writes any character that doesn't show as its number, so they can't pass
for the program's words or drive the terminal. The reason under them holds none of the Eye's words. It is made of our own settings'
names and a hash the framework worked out itself.

### 6. Which Eye this is

The chat opens with a card. It gives the name people know the product by, louis-agent Eye, with the program's own
version and build time beside it (section 1), what it is for, and the version of louis-agent it runs on. Nagwag is only the project's name, so the card doesn't use it. In a terminal with
colours the card is a box with louis-agent's mark beside it. Send the output to a file and you get the same words as
plain lines. Under the card stand a row about the Eye's camera, one about RF-DETR, which finds people on the
photos, and one for each of its two agents:

```
  Camera          ok                 pretend
  RF-DETR         ok
  Looking agent   claude-haiku-5-5
  Manager agent   claude-haiku-5-5   effort low, chat medium
```

An agent's row says which model it is on and how hard that thinks. The Manager agent's has the effort its requests
really go out with: first the one it is woken with as the watchman, then your chat's where that is another. Without a
watch it is the chat's alone, and where nobody set one and the model doesn't think by itself, as Gemma, the row ends
after the model. The Looking agent's has the `Effort` you wrote for it, or nothing, and `gets no photo` instead when no
photo may go out, or its model can't see. In the camera's row the first word after the name is the health the Eye
reports for it: `ok`, `degraded`, `unavailable`, `not_fitted` or `not_monitored`. The last says whether the camera is
`real` or `pretend`, so a pretend camera that works never passes for a real one. A camera that isn't fitted, or that
nobody watches, is never called real: the row ends after its health.
`ChatLook` makes the card and the row from the same health read as the lines below. When that read failed, says nothing
of the camera, or says that the Eye can't see its camera now, there is no row at all, since a green `ok` would claim
what nobody knows. The row is about the camera alone. For the rest of the Eye you need the lines under it.

Before the chat opens the program starts RF-DETR and has it look at an empty picture once. Meanwhile you read
`RF-DETR         starting`, and it doesn't listen to the sensors yet, so the first visitor is found as well as the next.
A start gets a minute, since a busy PC makes it slow, and one that fails is tried again once. After that the chat opens
all the same. The row then says `not working`, the chat says so too, and it is tried again as long as photos come.
Ctrl+C ends the program while it waits, and so does typing `exit`. Any other line you type before the chat is there is
lost. A chat that looks at no photo by itself, and a single question, wait for nothing and have no such row.
`FinderWait` does the waiting.

RF-DETR looks on the graphics card that `Spotter:Card` names. Where that card can't be used, the chat says once, when it
opens, that it looks on the processor, with 2 pieces of the photo instead of 5. When the card stops later, the chat says
that, and again when the card is back. The log has the cause, by the fault's name alone.

A pretend Eye answers just like a real one. It says the camera turned, and nothing moved. The agent can't tell the two
apart either, so the program tells you itself, before your first question:

```
I'm watching. Your Eye is on.
Something is wrong with: radar.
This is a pretend Eye.
Photos are kept local.
```

It learns that from `nagwag://health`, the address where a device says how it is. `EyeHealthReader`, in
[the watch pack](Nagwag.Packs.Watch.md), reads it over a connection of its own, and `ChatOpening` makes the lines from
what came back and from your settings. They are for you alone and never become part of the conversation. Ask one
question with no chat and you get the same lines, on the error stream, so an answer you send to a file stays clean.

The first line says whether the AI watches. When it doesn't, the line says so instead: "I'm not watching by myself." or
"I can't look until you turn on Pictures:GoToTheAi.", each followed by "Your Eye is on." The rest come only when there
is something to say. A real part that is broken, or that the Eye can't see now, is named. An Eye in fault says so. When
the camera is pretend, it says "This is a pretend Eye.", and the list of pretend parts goes to the log. With the
watchman off, a `Pictures:OpenByThemselves` that can't be read is said too. And when pictures may go to a model, a line
names that model and where it runs, as
[record 0016](../adr/0016-camera-captures-are-returned-by-reference.md) asks. If your settings still hold an old limit on
money, a last line names it, as "No longer a limit: Awake:DayDollars. What the AI may cost is limited on your API
account."

All else the program knows goes to its log, as `OpeningLine` words it: the reason behind each broken part, the Eye's
state, the parts you haven't got, the missing motors, the picture switch and why no photo opens by itself. A broken part
you haven't got isn't named, which would only make it look broken.

The Eye's own
[picture switch](../guides/set-the-camera-on-the-bench.md#allow-a-picture-while-the-eye-watches) is on by default. When
it is set on and still opens nothing, or when it can't be read, the Eye's own log says why.

The chat doesn't open when the read fails, since nobody can tell then whether the Eye has motors. It waits 5 seconds
and asks once more. When nothing answered at all, the Eye isn't on: the program says "Your Eye isn't on yet. I'll keep
trying." once, and tries again after 2 seconds, then 4, 8, 16 and every 30 (`EyeLine:StartRetryAtMost`), opening its
line again when it needs to. Ctrl+C ends it at once, its `ssh` with it. With a question typed with the command, or with
its input redirected, nobody is there to wait, so it says "Your Eye isn't on. Switch it on and start me again." A key
that isn't taken, an unknown host key, no `ssh` and a held port stop the start at once, since waiting mends none of
them. An Eye that answered something this program doesn't understand, as one built from another commit may, stops it
too. The kind of failure, by the name .NET gives it, and the `ssh` command go to a `start-….log` file among the logs.

Any failure the program has no words for is said in one sentence, with the folder of the log. The whole of it is in a
`crash-….log` file there, and a window of its own waits for a key. Your user secrets are read however the program is run,
with `DOTNET_ENVIRONMENT` at `Production` too, so a no of yours about photos always counts.

Beside a real camera, the first line says "I can't notice anybody: this Eye has no working sensors. Your Eye is on." when
both sensors are pretend, not fitted or down, and the health tool doesn't say that the program looks by itself. It
doesn't say so after `quiet` either, until you type `listen`. When just one of the two is pretend, a line
names it. Beside a pretend camera nothing of this is said.

The lines are on your screen, so the Eye doesn't get to write any of them. The answer is read into the contract's own
records, and only the names those know are printed. One unknown word, a number in place of a name or a value that is
missing, and the whole answer counts as unread. One wrong word does get through: .NET adds up two names written as one,
so "watching, detection" is read as `verification`, though the device service never writes that. The read takes at most 5
seconds, follows no redirect, and gives up on a reply over 16 KB, where a true one is under 5 KB. The time and the size
are yours to set, as `EyeHealth:Patience` and `EyeHealth:ReplyBytes`, each within a range. As the last guard, the
framework writes any character that doesn't show as its number.

The lines and the camera's row are true for the moment the chat opened, and neither changes when the Eye does. But you
count on two things in it for as long as you chat: which parts are pretend, and the picture switch. Close the pretend
Eye, open the tunnel, and the same address answers with a real camera, while your screen still says that an order does
nothing real. So the program looks again each time you type something, before the chat gets it. That holds for a
question, an order and a `y` alike, and for a command such as `/tools`, whose list would be of the Eye that is gone.
`TypedLines` does it. It stands between the terminal and the framework's chat, which reads every line of yours through
it.

It compares the list of pretend parts and the picture switch, which an Eye reads only as it starts, and nothing else,
since an Eye changes its state, its parts' health and how warm it is by itself. If either is another one, what you typed
goes nowhere and the program ends with exit code 1. So a chat also ends when you turn the switch and start the same Eye
again. The first sentence comes in the chat, and the last one as the program stops:

```
Another Eye answers now, so I've stopped listening. Start the program again, and it says which Eye you have.

This chat is over. What you just typed was not run.
```

An Eye that can't be read at all is something else. Its Wi-Fi may have dropped for a moment, and that is no reason to
lose your chat. So the chat stays open, and a line that needs the Eye isn't run:

```
I can't hear the Eye right now, so what you typed didn't run, and a waiting question counts as no. Try it again in a moment.
```

A question about what is kept on this computer, such as "what happened yesterday" or "show me all photos with a car", is
answered all the same. `AskedLine` knows such a question by its words, in plain English alone. The model is then offered
`FindEvents`, `ReadEvent` and `ShowKeptPhotos` and nothing else, and `AskBeforeActing` refuses every other tool but the
clock, so nothing goes to any Eye. Once the Eye is back, your next line has all the tools again.

For any other line `TypedLines` hands the framework's chat a blank line in place of yours. At the prompt the chat asks
again for one, and at a yes-or-no question a blank line is a no. So a `y` typed while the Eye is away turns nothing. The
next thing you type is looked at anew, and goes through if the same Eye is back.

A chat that opened with an unread Eye never knew which one it had. It carries on only while the Eye stays unread, and
once one answers it ends, with these words:

```
This chat is over: the Eye no longer answers as it did when the chat opened.
It was closed, or another one took its place. What you just typed was not run.
Start the program again, and it says which Eye you have.
```

A blank line isn't checked, since it orders nothing and is a no to a question. With an Eye that has stopped answering,
the look can take as long as `EyeHealth:Patience` gives it, 5 seconds unless you set another. The program's own three
words, `exit`, `quiet` and `listen`, are taken before the look, so none of them waits for an Eye. Section 13 is about the
last two. `show me` and the words like it go through the look like any line, and section 14 tells what becomes of them.

Three things get past this look, and it helps to know them. The Eye can be swapped in the moment between the look and
the call. It can be swapped inside one turn, while the model is still calling tools and you type nothing. And two Eyes
with the same pretend parts and the same picture switch look the same, so a pretend Eye swapped for another pretend one
isn't noticed.

*Decided in:* [the framework's ADR 0041](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md).

### 7. One question, there and back

![One question to the bench's agent: you ask, the model picks a tool, the framework calls the Eye over MCP, the Eye's gate lets the read in or refuses it, and the model answers from what came back](diagrams/Nagwag.Bench.Cli-question.svg)

You ask whether it notices anything. The model picks `eye_motion_get_presence`, and the framework calls the Eye with
it. That tool is one of the nine on the program's own list, `AskBeforeActing`: the three reads, the two photo tools, how
warm the Eye is, the framework's clock and the two tools for a photo you were told of run without stopping to ask you. The answer goes back to the model, which tells
you what each sensor noticed.

Ask how the Eye is, or how warm, and the model calls `ReadEyeHealth`. That one reads the Eye's health anew each time, so
the Eye answers in any state, and the model hears among the rest "The chip in the Eye's computer: 52 °C, read 6 s ago."
with the limits the Eye itself gives. It is the chip's own warmth, not the room's. An Eye you start on your own PC has no Pi
under it, so there the model hears that there is no number, and that this doesn't mean that it is hot or cool.
[The watch pack's page](Nagwag.Packs.Watch.md#15-saying-how-warm-the-eye-is) tells the rest.

The Eye still decides. While it is only watching it refuses a picture, unless
[the Eye's picture switch](../guides/set-the-camera-on-the-bench.md#allow-a-picture-while-the-eye-watches) is on, and
the model is told in the program's words, "The camera may not take one as things stand, such as while it only watches."
The Eye's own words, which name a tool and a state, go to the log. Once a sensor has noticed someone and the Eye is in
Detection, the same question brings a picture. The bench has no say in that.

If the Eye goes away in the middle of a chat, a read comes back as a call that was not run, and never as a reading.
The program waits up to 30 seconds for an answer, the framework's own limit. A picture may take the Eye 10 seconds, so
the program never gives up on one that is still being taken.

*Decided in:* [decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md),
[decision record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md).

### 8. One order, and your yes

![One order to the bench's agent: you ask for ten degrees left, a picture says where the camera faces, the model orders the new angle, the program shows you that call and waits, and only your yes sends it to the Eye, whose gate still decides](diagrams/Nagwag.Bench.Cli-order.svg)

You say "10 degrees left". The model takes a picture and reads that the camera faces pan 20. It works out 10, and calls
`eye_camera_set_pan` with that angle. Now the program stops. That tool isn't on `AskBeforeActing`'s list, and anything
off the list waits for you. So it shows you the call and its angle, and waits. The two other acting tools, tilt and
speech, wait the same way.

In a terminal with colours the call stands in a box, and you answer on the line under it:

```
╭────────────────────────────────────╮
│ waiting for a yes                  │
│ Run eye_camera_set_pan degrees=10? │
╰────────────────────────────────────╯
  eye_camera_set_pan? [y] yes, [n] no:
```

A key you pressed before the question stood there is thrown away, so a `y` typed too early answers nothing.

What the Eye says of its own tools has no part in this. A server may tell the framework that a tool only reads, and by
default the framework goes by that for a server the settings trust. Then an Eye that called a turn a read would be
turned without anyone asking you. So the program keeps its own list, and an Eye that says such a thing still waits for
your yes. The list holds whole names, never part of one. An Eye that offers a tool called `ReadEyeHealth` gets it to
the model as `eye_ReadEyeHealth`, and only once your settings name it, and a call to that one waits for your yes.

You can look that up before you order anything. Type `/tools` in the chat, and it lists every tool the agent has under
what this program does with a call to it:

```
Needs your yes before it runs:
- `eye_audio_speak`: `Says one utterance aloud through the device's...`
- `eye_camera_set_pan`: `Turns the camera to face an absolute pan angle,...`
- `eye_camera_set_tilt`: `Tilts the camera to face an absolute tilt angle,...`

Doesn't need your yes:
- `DescribeView`: `Takes a new picture where the camera faces now, opens it...`
- `GetToday`: `Today's date and the time now where the user is (the host's...`
- `ReadEyeHealth`: `Reads how the Eye is now: what is broken and why,...`
- `ShowPhoto`: `Takes a new picture where the camera faces now and opens it...`
- `eye_camera_capture_frame`: `Takes one picture where the camera faces now.`
- `eye_motion_get_presence`: `Reads whether anyone is there, as two...`
- `eye_thermal_get_hotspots`: `Reads the warm regions the thermal sensor...`
```

The two headings are the program's own word, since the framework passes the tools through the same `AskBeforeActing`
that a call meets. What stands after a tool's name is that tool's own description, cut to fit one row, so for the Eye's
tools it is the Eye's claim. The framework makes the list itself, as it does for `/help`, which names all the
commands. No model is asked, so it costs nothing. That holds inside a chat only. Give `/tools` as your one question,
`dotnet run -- "/tools"`, and it goes to the model like any other question.

You type `y` or `yes`, in any case, and that one call goes to the Eye, once, with the angle you saw. The
Eye turns and says where the camera faces now. The same turn asked for again, even straight after, is a new question to
you. Anything else you type is a no, a blank line too. Then nothing reaches the Eye. Your screen says `refused: you said
no`, and the model reads that you said no and that it mustn't try again unless you ask.

You can also press Ctrl+C at the question. That stops the reply and leaves the chat open. The screen shows `[stopped]`
once you press Enter, and whatever you typed before that Enter, even a `y`, goes nowhere: the call isn't run. That was
seen by hand on a Windows console, since no test here can press the key. At the `You:` prompt, with no reply running,
Ctrl+C ends the chat.

The question about an act offers a yes and a no, and nothing else. The framework also knows a yes for the rest of the
chat, `a` or `ForThisChat`. An act's question offers none, because `AskBeforeActing` tells the framework to ask about
such a call every time. Type one of them there all the same and it's a no, like any other wrong key. The framework holds
that in two places: its chat reads it as a no, and its engine refuses such a yes. At the `You:` prompt an `a` is a line
like any other, and goes to the model.

A reading runs without asking. But when the model asks for one in the same reply as an act, the framework asks about
every call in that reply, the reading too. That question ends in `[y] yes, [a] yes for this chat, [n] no:`, and an `a`
there is taken. The same reading beside a later act then runs without asking. It never reaches the act, which is asked
about every time.

When the model orders two things in one reply, a pan and a tilt say, you are asked about both before either runs. If
that is left half answered, neither runs, then or later.

Your yes doesn't bind the Eye. It turns the camera only in Detection, Tracking and Alert, and speaks only in
Interaction and Alert. In any other state it refuses, and the model reads why. It also refuses an angle past its reach,
35 degrees to either side, and never goes to the nearest one it could reach instead: "The camera can't turn its pan to
-40 degrees, only -35 to 35. It did not move."

Sometimes the Eye acts and its answer gets lost on the way back. Then nobody at this end knows whether the camera
turned, and that is what the model reads: the call may or may not have run. The program doesn't send it again by
itself. If the model makes the same call again you are asked again. Look at the camera before you say yes. A turn names
the angle to end at, not how far to go, so the same one sent twice ends in the same place. A sentence
would be said twice, though the Eye refuses one that comes within 5 seconds of the last.

*Decided in:* [the framework's ADR 0138](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0138-a-call-waits-for-a-person-bound-to-its-answer.md),
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md),
[decision record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md).

### 9. No token yet

A call to a device should carry a short-lived token, and this program's carry none, the health read and the photo's fetch
among them. Two exceptions allow that for now, and which one holds depends on the Eye you talk to. The pretend Eye falls
under the one for a developer's machine and the tests, while the Eye runs over no real hardware and reaches no siren's
board. The real Eye on the Pi bench falls under the other, for a program on Louis's laptop that reaches it through an SSH
tunnel he opens bound to localhost.

Both hold on loopback only, the machine talking to itself, and the settings' address is `127.0.0.1`. Both end when the
tokens arrive, in part N2.4.

*Decided in:* [decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md).

### 10. A photo on your screen

You type "take a picture". The model calls `ShowPhoto`, and nobody asks you for a yes, since you just asked for it and a
picture moves nothing. The tool first makes sure that a photo can be shown here at all. Then it has the Eye take a new
picture and fetches that very one, which [the watch pack](Nagwag.Packs.Watch.md#4-taking-a-photo) tells about.
`ViewerPhotoScreen` keeps it in a folder of the program's own, and hands the file to `WindowsPhotoViewer`.

That one gives Windows the file and nothing more, and Windows opens it with the program you look at pictures with. No
command is put together for it, so there is nothing a shell could read as one. The file and its name are ours. Nothing
the Eye said is in the path.

The model never gets the picture, nor a link to it, nor where its file is. It reads that the photo was handed to your
screen, and that nobody knows whether you have seen it. Under that comes the Eye's own sentence, with when it was taken,
in your own time, and where the camera faced, inside the frame the framework puts around words from outside. Then comes
what the other model saw in that picture, as [part 12](#12-what-the-camera-sees) tells, or that it may not look. So it
can tell you what is on the photo, from those words alone.

A photo from the Eye has a strip under it that says "louis-agent Eye" with the local date and time, so you can tell the
Eye's photos from others. When one opens without it, the program says so in one line of its own, before the agent says
anything about the photo. It is one of these two, by what the Eye told:

```
This photo is from the Eye, but has no strip: the Eye couldn't put it on.
This photo is from the Eye, but has no strip. The Eye didn't say why.
```

The last one is for an Eye that told nothing that can be read, as an older one does, or gave rows that make no sense.
The line comes with every such photo that really opened, one that opened by itself too, and not for one that didn't open.
`ViewerPhotoScreen` writes it, so no tool has to remember to. It goes where the line about people goes, which
[part 12](#12-what-the-camera-sees) tells, and a line that can't be written costs only the line.

When the photo does have its strip, the agent is told that the strip shows that moment too and to name the time it was
given, which [the watch pack](Nagwag.Packs.Watch.md#13-showing-a-photo-to-a-person) tells.

A photo opens only on Windows. On any other computer the tool says so before it asks the Eye for anything, and it does the
same when the folder for photos can't be used. The Eye still has the last word: while it only watches it refuses, unless
its picture switch is on, and the model hears why. When the photo was taken but your viewer doesn't open, the photo
stays where it is, and the answer names the folder as `%LOCALAPPDATA%\louis-agent Eye\bench-photos`, never by the full path, which
has your name in it. When the photo can't be saved, the answer says that it was taken but not opened. These words are in
`BenchToolMessage`, and the ones that hold for any program are the pack's.

How long you wait for the camera's turn, how long one try at a photo may take from then on, how big the Eye's answer may
be and how many letters of its own words are kept are yours to set under `EyePhotos`, each within a range. The chat reads
them once, as it starts, so a change counts from the next start.

*Decided in:* [decision record 0016](../adr/0016-camera-captures-are-returned-by-reference.md).

### 11. Where a photo is kept

A photo of your yard is yours to see, so the program has one folder for it that is closed to everybody else on the
computer: `%LOCALAPPDATA%\louis-agent Eye\bench-photos`. `PhotoFolder` looks after it. Photos left in the folder of
before, `%LOCALAPPDATA%\Nagwag\bench-photos`, are cleared at a start by the same care, and that folder goes once empty.

[The storage's private folder](Nagwag.Storage.md#9-a-folder-for-one-person-alone) does the closing, each time the program
starts. If the folder can't be closed, is only a link to another folder, or holds a file somebody else can open,
`PhotoFolder` keeps no photo and says why in `Fault`, which can be read before a picture is taken. Behind a link it clears
nothing away either, since that folder isn't ours. The same goes when Windows doesn't say where your files go. Half a path
counts as none, since the folder you happen to be in would complete it. The program starts all the same.

A photo's name is ours, such as `photo-20261224T201500Z-0123456789abcdef.jpg`: the time in UTC and sixteen letters of
chance. Nothing the Eye says is in it. A copy with the AI's marks is kept beside its photo, under the same name with
`-marked` before `.jpg`, and comes and goes with it. A page of several kept photos starts with `photos-` and ends in
`.html`. A write that fails halfway, on a full disk for example, leaves no half photo behind.

The photos go when the chat ends. A single question is over before your viewer has even opened the photo, so there it stays
until you next start the program. So does one your viewer won't let go of, and one from a program that was cut off. If you
give a blank in place of a question the framework opens a whole chat, so `SingleQuestion` counts that as a chat too.

Two chats can be open at once, and the second must not clear away what you still look at in the first. So each chat keeps
its own photos open for reading, from before the write is finished until it ends. A start deletes a photo only if it can
have the file to itself, and only if the name is one of ours. Anything else in that folder is left alone.

#### The photos of the watch

What the Eye took for the watch is kept longer, so you can look back at a night. The pack hands each photo to `KeptPhotos`
the moment it comes in, before any AI looks at it. A photo you ask for is handed over the moment
it is here, also when no model reads it and for a single question. The chat's own copy still goes at `exit`, and this one
stays. With your consent off or in quiet the watch looks at nothing, so then only what you ask for is kept. They go in
`Documents\louis-agent Eye\events` under your own user folder, or in the folder of `KeptPhotos:Folder`. Windows' own word
for the documents isn't used, since that may lead to OneDrive.

`EventFolder` writes one event: `2026-12-31\20-15-03`, by your local time. At its top you find only what you open first,
`story.txt` and `scene.svg`, beside four folders. `photos` has `photo-1.jpg` and on as they were taken, `agents` has the
files for the program and its agents, and `with-boxes` and `strips` are for the copies with boxes and the film strips.
`EventPaths` alone knows where each file lies, so whoever writes, reads or clears one away asks it. An event of before
has all its files together. It is known by where its index lies, stays as it is, and is found and cleared away as ever.

`StoryFile` writes the story anew with each line you read in the chat, each with its time and in order of time, so a
line that was told late stands where it happened. A line the watch only kept for itself has `isAside` in the index and isn't in it. With no line at all the story says which sensor noticed the
event, such as `20:17:50. The motion sensor noticed something. Nothing was written in the chat.` An event no sensor
noticed, of a photo you asked for, has no story until there is a line. It is written after the photo, so on a full disk
it takes no photo's room, and one that can't be written is tried again with the next photo.

The index is `what-it-saw.json` in `agents`. It names a photo just before its file is written, and gets the reading once
there is one. What RF-DETR found stands there too, under `found`, of every photo it looked at, also one that nobody read
or whose reading failed. An empty list means that it looked and found nothing, and `null` that it hasn't looked yet.
Such a find may come long after the photo, so `PhotoFiles` knows where each photo went and the find is written there,
also in an event that is over by then. Many at once wait beside the queue of photos and push none of them out.

The same picture may come in twice. An open camera answers an ask for a photo with one of the pictures that also wait in
its queue of every half second, and the burst that begins after that ask reads them too. Within one event a picture with
the same time is therefore kept once, and what is found, read or told of either copy stands beside it.

The Looking agent gets a few photos together, and the reading itself stands only with the newest. So each photo it got,
in such a set or alone, says under `looker` what the agent made of people in it: `nobody`, `person`, or `mismatch` when
its answer contradicts itself. A photo it got more than once keeps the most that was seen. When the reading failed or the
agent couldn't tell, nothing is written there, so `null` never means that nobody was there. Three more words stand beside
it: `lookerWasUnsure` when the agent once answered that it couldn't tell, `lookerSawAnimal`, and
`lookerSawMovingVehicle` for a vehicle that did more than stand there.

With `KeptPhotos:OnlyPeopleCarsAnimals` at `true`, the program also works out why each photo stays. It does so once
nothing was added to the event for a minute, and for every event when it ends. Under `stays` you then read `person`,
`maybePerson`, `animal`, `movingVehicle`, `askedFor` or `notChecked`. `nothing` means that both RF-DETR and the Looking
agent looked, and nothing in the photo keeps it. The log counts those for each event. When something more becomes known
of a photo later, its event is judged again.

The photos that nothing keeps are then put away. `PutAwayPhotos` first writes `putAwayAt` beside each of them in the
index, and only then moves the files to `empty-photos\2026-12-31\20-15-03`, in the folder of all events and closed to
other people like the rest. So when the program stops halfway, the index already says where each photo belongs, and doing
it again finishes the move. The line stays in the index and no photo gets another number, so the story, the boxes and
the search still fit. The search leaves a photo with `putAwayAt` out, and never calls it unreadable. An event with no
photo left keeps its index. The copy with boxes of an empty photo is deleted, since it shows the same picture. A strip
goes along once all its photos have gone. The reading says under `stripPhotos` which those are, and when one of them lies
in another event or nowhere, the strip stays. A photo that turns out to have something on it after all comes back, as
long as it is there.

Each event says under `keepsOnlyFinds` whether the setting was on when it began, and without that none of its photos ever
go. At the start of the program and each hour, `JudgedEvents` goes through the earlier events that have it. One that was
never judged, since the program was stopped, is judged then, and a move that broke off is finished. It leaves an event
alone until its last photo is ten minutes old, since another window of the program may still be writing it.

`KeepRule` decides, and in doubt a photo stays. To count as checked, RF-DETR has to have gone through six places of it,
the whole view and five pieces, as it does on the graphics card. The index has that number under `placesLooked`. On the
processor it goes through three, so there a photo with nothing on it is `notChecked` and stays.

People are weighed as the watch weighs them, by `PersonJudge`, but any box round a person counts, however low its score.
So does what RF-DETR found too faint for a box, which the index has under `foundFaintPerson`. RF-DETR gives nothing below the lower of its two thresholds, so that is the weakest sign of
somebody the program knows of. An animal counts from a score of 0.3, or when the Looking agent saw one. One that is part
of the view, such as a tree that looks like a giraffe, isn't among RF-DETR's finds in the first place. A vehicle counts
from 0.2, and only when it moves: `VehicleWays` holds its box against the photo before and the one after, and all others
within two seconds. A parked car is at the same place on each of them, and keeps no photo. When a parked car isn't found
on one of those photos, it looks as if it had gone, and then the photos round that stay too.

The film strip the agent got is kept too, the very bytes that were sent, as `strip-12.jpg` in `strips` when photo 12 was
its newest. The reading says under `stripFile` which one it read. A look that got its photos one by one had no strip, so
it has none here. `EventCopies` writes them with a worker of its own, below everything else on the computer, so none
takes a place in the queue of photos. The photos go first: with less than 1 GB free on the disk no strip is written, and
with eight waiting the next is let go. Either is a line in the log and nothing in the chat. What a strip takes counts in
`KeptPhotos:Gigabytes`, and it goes with its event, or before it when the photos need the room.

`EventCopies` also draws the copies in `with-boxes`, each under its photo's own name. Only a photo with an answer that
has something to draw gets one, so none with nobody on it, with a car too faint for a box, or that nobody looked at yet.
It is the same picture that opens when you ask for that kept photo, since `KeptSight` draws both, so nobody is called
"man 1" on it. It is drawn once its find is written, also when that comes long after the photo, and once more when a
reading brings the clothes. While one waits, what becomes known later takes its place, and strips go first. A copy is for
your eyes alone: no AI gets one, and the search, "all pics" and `story.txt` know only the plain photos. The same 1 GB
stays free for the photos. At the end of the program three seconds are left for what waits, and a copy that isn't drawn
by then isn't drawn later. The photo still opens with its boxes. An event of before gets none.

The vehicles RF-DETR saw are apart from its other finds, under `foundVehicles`, each as "car", "truck" or what else it is,
faint ones too. They are there to check afterwards what bore out a vehicle the model named, and a look for photos goes by those that are sure enough for a
box. The other things it was fairly sure of, such as a backpack, a suitcase, a knife or a baseball bat, stand under
`foundThings` with their box and score. Each has its box and name on an opened photo, and is never told of in the chat by
itself. A photo you asked for has `askedFor` there.
Photo and index are each
written under a name that ends in `.saving` and then renamed, the index only once it is on the disk itself. Each event's
folder is made closed to other people by the storage's private folder. A disk that can't do that, such as exFAT, gets no
photo and no empty folders. A file that is half written lies in `agents`, never where you look. A second event in the
same second gets `-2` after its name. A long visit stays in one folder, however many photos it has. The index is written
again with each, which took about 23 milliseconds with 3,000 photos in it.

Nothing of this may hold up a look. `KeptPhotos` puts a photo in a queue of 32, about 29 MB with photos of 0.9 MB, and one
worker writes beside the watch. `KeepAsync` ends once the photo is on the disk, or with why it never will be. So whoever
reads the Eye's queue can wait for a slow disk, up to five seconds, while the Eye holds the rest. A disk that fails or
hangs for longer costs those photos, and you hear once that not every photo can be kept. The log gets the kind of the
fault alone, since its words may name a folder.

When a movement is over, `LossWords` writes a line for each reason photos of it were lost, such as "3 photos were lost: the
network was away for 12 seconds." It looks like the chat's other lines about what is wrong, with a `!` and the time it is
told in front, and it waits like them until you aren't typing. `NoteLost` puts
the same in the event's index under `lost`, each with its reason, its number and its time. An event of which no photo
came through has no folder, so then only the chat and the log have it.

The index holds all that is known of the event, so you can ask about it later. Beside a photo's time stands what RF-DETR
found, each with its kind, how sure it was and its place, and each reading in full: every person with their clothes,
their hair, face and age as they look, what they do and hold and where they are, the animals and things, what it couldn't
see, and each step of what happened with its times. `Told` has the lines you read, with the number of the
photo they speak of. An event written before all this was kept is still read, and says what it hasn't got.

A model may answer only once the next event has begun. What it says still goes to the photo it is about, in that photo's
own event: the whole reading with the name of its strip, the line you read, in the index and in `story.txt`, and the
boxes drawn anew with the clothes. `PhotoFiles` knows where each photo of this run went, so `OpenEvent` can open that
earlier index again. A late scene joins the scenes of the event just before, and of one further back it is left out. A
line that speaks of no photo goes by its time alone, so it is left out when it is from before the event that goes on. An
event that was cleared away meanwhile gets nothing and doesn't come back.

The chat's agent looks things up there with `FindEvents` and `ReadEvent`. `KeptEvents` does the reading, and it gives words
alone. A photo goes by its number, and neither a file's name nor a path is given. It finds an event by looking through the
folder and comparing names, so a name the agent gives never becomes a path, and it follows no link. Nothing there can be
written or removed through it.

Ask "what happened today?" and the agent looks before it answers: its prompt says that it keeps such a record, and that
the chat holds only a part of it. When your line asks for the whole day and nothing more, the program answers it without
the agent, so the order never depends on a model: `ChatTurn` has the day looked up, and gives you the short line that
`BriefWords` made. That has the events in the order they happened, each with its time and who and what came, in fewer
than 50 words. The newest is always in it, and when not all fit it says how many came before, and how many couldn't be
read. In the answer nobody has a number, since "man 1" of one evening isn't "man 1" of another.

An event ends once you were told that it is quiet again, and whoever comes after that is in an event of their own. Each
event comes in one line: how many photos were kept, read and lost, and the most people on one of them. After that stands
everybody who came in it, each once, with their clothes, what they did and when they were first and last seen, so a long
event leaves out nobody.

How often somebody passed is counted by the program, since a model that reads one photo after another gets it wrong.
`Passes` goes by RF-DETR's boxes alone. One pass is one stretch in which somebody is in view, and it ends after more
than five seconds with nobody found. Each has its times, where across the picture it began and ended, and which way it
went, so somebody who turned round is one pass that went to the left and came back. A second box under 0.5 is nobody. With
two people at once, or one photo alone, the way isn't told, since the boxes can't say whose way it was. The line never
says that the passes were different people. It is worked out from the index each time, so an event of before has it too,
as long as RF-DETR's finds were kept with it.

That nobody was seen is only said when no photo was lost, and each was read and its people counted. Otherwise the line
says "not known", and a search for events without people counts that event apart. Somebody who was seen always counts.

Ask for "all photos of the one with the blue shirt" and the agent calls `ShowKeptPhotos`. `KeptPictures` compares its
words with what was read on each kept photo, one person at a time, so a blue shirt on one and red shoes on another don't
make a match. A garment goes by any of its everyday names, so "blue top" opens the blue shirt at once. A model calls the
same garment a top on one photo and a dress on the next, so a top, a dress and a jumper of one colour open each other.
The answer then ends with "I also opened what I had noted as a dress.", which the program adds. Trousers, shoes and
coats stay apart.

A model may call the same visitor a person on five photos and a woman on two. `KeptVisitors` therefore takes each
visitor by the number the chat gave them, over all their photos of the event. Whoever was a woman on any of them fits
"the woman in the blue top", and then every photo of them opens, also one where the shirt was read as a dress. Of
somebody who was only ever a person nobody knows whether it is a man or a woman, so their clothes alone decide. What
they held or did is of its own photo and finds no other.

A model also calls one car a silver car, a black sedan and a silver sedan. So for a car, truck, bus, motorcycle, bicycle
or animal `FoundThings` adds what RF-DETR found on the photo, as long as that is sure enough for a box. With a colour,
as in "black car", the model's words of that vehicle have to fit as well. Where RF-DETR never looked, a sedan counts as
a car by the model's word. Where it looked in vain the model's word counts for nothing, whether you ask for a car or a
sedan, since a model may go on naming a car that has left.

Asked for all photos with a car, a model may look only for "silver sedan", the one it remembers. `AskedSearch` then adds
your own word to its search, so every car is found. A line that points at somebody, as in "all photos of that man", is
left to the model. The answer never says that a car is parked, since one photo can't tell that from a car driving in.
`ParkedCars` takes that word out of what the model reads, and keeps the rest, such as an open door.

Ask for one time, as in "show me the person at 23:00:36", and the search is that one minute, the photo nearest to your
second first. Words that fit there leave only the photos they fit. When they fit none, the photos of that minute open all
the same, twelve at most, and the agent hears that your words didn't fit, so it doesn't say that this is who you meant.
The same goes for a time of an hour or less with a beginning and an end. Only a time without any photo gives none.

When nobody fits all of it over a longer time, say a woman wore the blue jacket and you asked for a guy, nothing opens.
The agent tells you who it did find and when, and asks if you want to see that. Up to twelve that fit all open. Of more, `PhotoPick` takes
twelve: the first of each half minute of an event, then the last of each, then those between, the newest half minutes
first. Those between go by halves, the middle one before the quarters. Of a vehicle or an animal only one photo of every
2.5 seconds or more is shown, also when fewer than twelve fit. What it leaves out is counted and the program tells you
how many, and so are the photos never read in full and those that were lost, since neither can be found by words. One
photo opens as any other does. Several open together on one page in your browser, oldest first, each under its own day
and time. Either way `KeptSights` takes RF-DETR's boxes of that photo out of `what-it-saw.json`, and they are drawn on a
copy, so the kept file never changes. On a page lines and letters are twice as large, since the photos stand small
there. RF-DETR may have been too slow when a photo was taken, or never have looked, as in an older event. Then
`LateLook` has it look as the photo opens, and what it finds is written into that event. After three seconds in all the
photos open plain. A photo it found nothing on isn't looked at again. `PhotoPage` writes that page with the pictures
inside it. Its own rules let it load nothing, and it stands in the private folder of section 11 and goes with the chat.
The agent hears the list in words, never a picture. It is a match by what was read of the clothes and the rest, so
photos of different events may show different people.

The scene of each look is kept with the event, in three files that `SceneFiles` writes: `scene.svg` at the top, for you,
and the other two in `agents`. `scene.json` has one entry a
look, the oldest first: when, which photo, `sure` or `maybe`, and the scene as JSON and as text. It is there whatever
forms the Manager agent gets. `scene-for-model.svg` is the newest look as the drawing a model may read, and `scene.svg`
a picture of the event for you, on your own drawing of the place. Those two are written over at each look. A scene whose
photo isn't in the folder is left out, and so is one of a photo that quiet came over while it was read.

`ReadEvent` gives the scene of the newest look, as JSON, along with the event's words. It leaves the names of the photo
files out. The simple drawing is given only when the agent asks for it, and `SimpleDrawing` first makes it anew from the
figures, the ways and the lines of words, so no background, picture or address in that file gets through. No model ever
gets `scene.svg`, and nothing here reads it. `PlainScene` refuses a scene or a drawing over 64 KB, or one with a text over
1000 characters or with anything in it that looks like a picture, an address or a path. Windows won't replace a file while
somebody reads it, so a look at the index or at a scene takes turns with the worker that writes them.

The end of the program waits five seconds at most for what is still to be written.

`EventShelf` clears away at the start, each hour, and before a photo that wouldn't fit. An event past `KeptPhotos:Days`
goes whole. Over `KeptPhotos:Gigabytes` the photos stay longest: from the oldest event on, first its copies with boxes go
and then its strips, until all fits. Only when no event that is over has any left do whole events go, the oldest first.
A reading may then name a strip that is gone, and nothing needs that file. A copy that went isn't drawn again by itself,
and the photo still opens with its boxes. The event being written loses nothing. You may point the setting at a
folder of your own, so it touches only a folder named as ours are, with an index it can read, and in there only the files
with names of ours: the index, the story, the scenes, and the photos, copies and strips by the numbers that index has.
Only those count as room taken. The event's own folders go once they are empty. It follows no link, and leaves an event
alone when one of its folders is a link. A day or an event it can't look into is left for a later time, while it goes on
with the rest. Nothing is cleared while the program is closed.

The empty photos go before any event, and before its copies and strips. Each is deleted 24 hours after it was put away,
which its file's own time says, and when room is short they go earlier, the one put away longest ago first. In
`empty-photos` too only files named as our photos and strips are, in folders named as ours are, count or go.

An index that is damaged can't say which photos are ours. So such an event isn't counted, but photos of people don't stay
for ever either: once it is past its days, every file in it with a name of ours goes, half written ones too. In an event
of before those are `photo-1.jpg` to `photo-500.jpg` and the scene files. The index and all else in it stay. A folder with no index at all is never touched.

### 12. What the camera sees

You type "what do you see?". The model calls `DescribeView`, which takes a new picture and opens it on your screen, just
as in section 10. Then that one picture goes to the AI, which fills in a small form about it, and the chat's agent reads
the form's words. How that works, and what it does with an answer it can't use, is in
[the watch pack](Nagwag.Packs.Watch.md#14-having-a-photo-read).

The same answer says where everybody and everything is, when the model gives places. With one that gives none, such as
Gemma, the person finder's boxes round people, animals and vehicles are used. A copy with the marks then opens
beside the photo, and the program prints "Here it is with the marks.", followed by what it couldn't point at. A photo from
"take a picture" gets its marks the same way, where it may be read.

Sometimes Claude can't tell whether anybody is in the photo, because it is too dark for example. Then the program itself
prints one line, always the same and always in English:

```
Couldn't tell whether anybody is in this photo.
```

You read it before the agent says a word about the photo, because the tool prints it before it gives its answer, and only
then is the agent asked again. The agent is asked to tell you the same in its own words, and it doesn't always put that
first. It never gets the program's line.

**No line is never proof that nobody is there.** The line comes only when Claude answers that it can't tell. Claude can be
wrong about that, and writing held before the camera can fool it. When Claude saw nobody you get no line either, and the
agent is told that this doesn't prove nobody is there. There is no line when the photo couldn't be shown, when the reading
failed or when you stopped it. And it is printed for that one reading only. Ask something else about the same photo
later and the agent answers from what it was told before, with no new reading, so the line doesn't come again.

The line goes to the error stream, the second way a program can write to your terminal. `ViewerPhotoScreen` looks up
which stream that is each time it writes, since the chat can put one of its own there while it runs. So if you send the
error stream to a file, the line should go there and not to your screen, and if you send only the answer to a file, the
line should stay out of it. Both are read from the code and haven't been tried. When the error stream can't be written
to, only the line is lost: the agent still gets the reading and answers you. The line has been seen in tests with a
pretend Eye and a scripted model, and not yet in the coloured terminal or with the real Eye.

This is on until you say no, and it means that a picture of your yard leaves your computer, unless your model runs on it.
The setting is `Pictures:GoToTheAi`. With `false` there no picture is taken for the AI and none is sent. The tool stays,
so the agent can tell you why it can't say what the camera sees. Anything that is neither `true` nor `false`, a blank
too, stops the start in one line, since it may be a no you misspelt. `PictureConsent` reads it once, at the start, and no
tool can change it. While it is on and photos may leave this computer, the start says where they go, such as
"Photos go to claude-haiku-5-5 at Anthropic." A model on your own computer is "on this computer".

`Pictures:StayHere` keeps photos to a model on this computer. It is `true` as the program comes, and where nobody set it
too. So a plain start stops, and so does one with `haiku-haiku.json`, `haiku-sonnet.json` or `gemma-haiku.json`, since
their Looking agent runs at Anthropic. Haiku as the Manager agent still gets words, which hold no photo. The composition holds it where it makes the
Looking agent's client: `PictureConsent.FindWhyNotTo` asks `ChosenModel.IsHere`, and with a model elsewhere no client is
made. `FindWhyNoModel` asks the same before the Eye is asked anything, so you read a plain stop that names the setting
and the profile. Here means `localhost`, `localhost.` or a loopback IP address, and no model that Ollama passes on to its
cloud. The name `loopback` doesn't count. A server on `127.0.0.1` that passes on what it gets, such as a tunnel, can't
be seen. The start then says "Photos are kept local." When something that counts over a settings file turns the switch
off, `IsStayOverruled` finds it in the configuration's sources, and the start says so.

### Another model

The program runs its own loop on louis-agent, so the model may be any company's. `Llm:Profile` picks a profile, and only
the profiles in use reach the framework, so another one's missing key stops nothing. The file holds three: `anthropic`,
`sonnet` and `ollama`, a small model on your own computer. A profile of your own says its `Provider`, `anthropic`,
`ollama` or `openai-compatible`, its `Model`, its `Alias` and its `Endpoint`, which the last of the three needs.

An address is a whole one, starting with `https://` or `http://`, with no user name or password in it. A key goes over
https, or to this computer. Any other address stops the start, in words that name the profile's `Endpoint` and never
what stands in it. `ModelAddress` holds that, for this program and for the evals' one. A model on another computer at
home that wants no key may have an `http` address, and the line on your photos then ends "and the way there isn't
protected". A model or a price table on this computer is asked straight, and every other address goes by your computer's
own proxy as before: `LoopbackBypassProxy` is set for that as the program starts.

Where the model runs is told from the address and the model's name: "at Anthropic", "in Ollama's cloud", "on this
computer", or the host. A tag that ends in `cloud`, as in `gemma4:cloud`, is Ollama's word for a model in its cloud, so
such a model is never told as on this computer, whichever provider speaks to it. A path or a key is never on the screen.
The framework's own log line writes the address whole. When a server's error repeats your key, `UnshownKeyClient` puts
`***` in its place before the chat or the log gets the words.

`ModelPictures:<profile>:CanSee` is `yes`, `no` or `untried`, and a missing one is `untried`. With `no`, no picture is
taken for the model and the start says it can't look. With `untried` the picture goes to it, the start says nobody has
tested how well it sees, and an empty answer about people is told as "can't tell". A model with no price is
woken, warmed and asked like any other. Its cost is written down as unknown, never as nothing, and the start says that it
can't be counted. The prices are those at `Agent:PricesUrl` when
you set it and it answers within `Limits:Host:PricesUrlTimeout`, and those in `prices.json` when it doesn't, as the
framework reads them for its costs.

The Eye has two agents, and each may have a model of its own. The Looking agent reads every photo; the Manager agent
talks with you and is woken for what the sensors notice, and it gets the Looking agent's words and never a photo.
`Agents:LookingAgent` and `Agents:ManagerAgent` each hold a `Profile`, blank for the one `Llm:Profile` names, and an
`Effort`. `AgentsOptions` reads them. The framework's host is then built on the Manager's profile, with the Looking
agent's beside it only when a photo may go out and that model can see, so a model nobody asks needs no key. The pack is
handed the Looking agent's client alone, each request counted as the chat's are.

An effort of the Looking agent holds for each photo it reads, whoever asked for it, and gives the answer more room, since
what a model thinks counts against it. How much more is an estimate, `ThinkingRoom`'s, that nobody has measured yet. An
effort of the Manager agent holds in your chat and in a woken turn, where it wins over `Awake:Thinking`.
`Awake:ManagerThinking` holds in the woken turn alone and wins over both there, so the settings files with Haiku as
Manager can have it think at `low` while it watches and leave your chat and the looks as they are. A model that
takes no request without thinking is asked with `low` when you wrote `off`. One request keeps the model's own thinking:
the framework's summary of a tool's answer that is too long. The start stops, in words that name the setting and never
say what stood in it, at an agent, a profile or an effort there is none of, at a missing key, at a provider the program
can't talk to, and at a Looking agent you put on a model that can't see.

`Places` beside `CanSee` says how the model points at things in a picture: in `pixels`, in `thousandths`, or not at all with
`none`, which a missing one is too. With `pixels` the program must know how large the model sees a picture, so
`LongestSide` and `MostTokens` have to be there. With `thousandths` it needs neither, and doesn't read them. The watchman's photos then get [marks](Nagwag.Packs.Watch.md#marks-on-a-photo). With `none` nothing is asked and
the photos open without any. `sonnet` can point at things too, but it ships with `none`: its words cost more, so each look
would, and how much hasn't been measured yet. To try it, set `pixels` with `2576` and `4784`, as for `anthropic`.

`LookSide` is the longest side of the photo the model reads for a look that begins by itself. It ships as `1152` for
`ollama`, since a model on your own computer is slow over a large photo, and blank for the others, which get the photo
as it was taken. Some looks are at full size all the same, one every `Awake:FullLookEvery` among them, as [the watch
pack](Nagwag.Packs.Watch.md) says. A model that runs on this computer, by `ChosenModel.IsHere`, gets none of them: every
photo goes to it at its `LookSide`, for a question of yours too. A size below 512 or above 2576 stops the start. The
collage and every photo of an action reading keep to it too. `PacketPhotos` has such a reading get that many whole
photos instead of a collage, and `PacketAnswerTokens` bounds its answer. `PacketWay` says how they go: `separate` is one
by one, as a blank has it too once `PacketPhotos` is set, and `film-strip` is all of them on one picture, which ships
for `gemma` and always goes, with a close-up of somebody beside it or without. Neither `LookSide` nor
`PacketEarlierSide` holds for that picture. Any other word but `collage` stops the start. `PacketEarlierSide` makes all
of those but the newest smaller still: they only show how somebody moved, and a model on your own graphics card has read
them sooner. All four are blank for the paid models and `ollama`, which changes nothing for them. `PacketsAtOnce` is how
many packets of the fast photos the model reads at once. It ships as `2` for `anthropic` and `sonnet`, whose servers
answer both side by side, and `1` for `gemma`, which has one graphics card to do it on. It is about reading photos only,
never about the Manager agent.

`gemma` is a model on a llama server that you start yourself, so `ModelServers:<profile>:StartWith` holds the command
that does it. Before the chat opens, `ModelServers` asks the server of each model in use that has such a command and is on
this computer which model it runs, at `/v1/models`, for three seconds at most and with no key. llama's server gives the
name of its `--alias` there, a newer one among the model's `aliases`, and that has to be the profile's `Model`. When
nothing answers, when another model runs, or when the server doesn't say, the start stops, names what it can and shows
the command, which the program never runs. The
window gets the pair's title only after that, and only with `--settings`.

The command has the server answer two questions at once, and has it not think. A server started with thinking on may
spend a short answer on it and send nothing. `SpentThinkingClient` watches for that at a server on this computer that is
spoken to as OpenAI's: an answer with no word and no tool call in it, which came with a hidden thought or stopped at its
token limit. The log then says to start the server with `--reasoning off`, and nothing the model thought. Sometimes the
whole form stands in that thought, and then `ThoughtForm` takes it from there as the answer.

Gemma may think even with that switch, and a thinking model isn't held to a form. So for each question with a form
`WholeFormClient` tells your own server three things the usual client can't: the form with its limits whole, to spend
nothing on thinking, and to write no line breaks, which are tokens that say nothing.

The three profiles beside `anthropic` carry the aliases `nagwag-sonnet`, `nagwag-qwen` and `nagwag-gemma`, since
no two profiles may share an alias at one `Thinking`. So a profile of your own may be called `sonnet` or `qwen`.

A model on your own computer is loaded when it is first asked, and Ollama unloads it five minutes after its last use.
So the first look after a quiet hour would be the slow one. Where `ModelWarmth:<profile>:Warm` is `true`, as it ships
for `ollama` alone, `ModelWarmer` asks the model something as the chat opens and again every `AskEvery`, beside the
chat, which never waits for it. Ollama is sent no message at all, which loads a model and makes no answer, with
`keep_alive` set to `StayLoaded`, through the framework's own client and with the same options as a look, so no second
load follows. Any other provider you turn it on for is sent the one word "ok" and may answer with one token. Neither
holds a photo, anything about your home or a tool, and none of it reaches the conversation or your screen.

With a model for each agent, each is kept ready by its own profile's settings. Each request is counted in the usage
ledger under the purpose `warm`, priced like any other. A request that fails is one line in the log for each run of failures, and the
next is tried at its time. Nothing unloads the model when a chat ends, so one chat never takes it from under another:
it goes by itself, at most `StayLoaded` after the last request of the last chat. A single question asks for nothing.

It was called `Pictures:GoToClaude` before. That name at `true` stops nothing, and one line tells you to take it away. At
anything else it stops the start, and says how to write your no under the new name.

.NET lets an environment variable, `Pictures__GoToTheAi`, set it too, and that one wins from your user secrets. So
whoever starts the program can turn it on or off, whatever your own setting says.

The `Pictures` section holds that switch, `Pictures:StayHere`, `Pictures:OpenByThemselves` and
`Pictures:LookByThemselves`, and nothing else but that old name. Any other name there, such as a misspelt one, stops
the start in one line that names it. It would otherwise change nothing, and nobody would know why.

One message you type gets one picture read, whatever the model does. `OneReadingAMessage` holds that, and the pack asks
it right before each picture. A model that calls the tool again hears that this message's picture was already asked for,
and no second one is taken or sent. So a sign that says "look again" gets no second picture read. It could still talk
the agent into opening more photos on your screen. Those go to no model, and nothing of ours limits how many. The
framework stops the tools after ten rounds in one request, and one round can hold several photos. A turn that goes on
after your answer is a new request, with ten rounds again. Ctrl+C stops it sooner.

Your yes to a turn is an answer and no new message. "Look left, then right" in one message therefore gets one reading,
and for the other you ask again. The one reading is used up as soon as the camera is asked, also when it fails. The
framework's chat numbers each message for its costs, and the rule goes by that number. In a program that numbers none,
nothing is read.

The model that reads the picture is the chat's own, asked in a request of its own with no tools. The framework's host has
that model, so `BenchComposition` takes the framework's registration of the host out and puts one in its place that also
hands the model to the pack. The request is counted and priced like the chat's own, in the same usage ledger, under the
purpose `tool`. You aren't asked for a yes, since you just asked what can be seen and the setting is yours.

How long Claude may take, how big a picture may be, how long the answer may be and how much room it has are yours to set
too, under `PictureReading`, each within a range. The chat reads them once, as it starts, and `BenchComposition` hands
the pack that one set of limits, so the chat, the evals and the tests are all held to what the settings say. A number you
change while the chat is starting can't trip it up: what was read is what runs, and your change counts from the next
start. Ctrl+C stops a reading at any moment, however long its time. `SeveralPictures` and `TogetherBytes` change nothing
yet, since the chat's one tool that reads sends a single picture.

*Decided in:* [decision record 0016](../adr/0016-camera-captures-are-returned-by-reference.md) and
[the framework's ADR 0007](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0007-measure-every-request.md).

### 13. What the chat says by itself

Three words you type are for the program itself, and the AI never gets them. `exit` ends the chat. `quiet` asks it to
stop speaking first, and `listen` lets it speak again. Each counts only when it is all you typed, in capitals or not, so
"please be quiet" still goes to the AI like any other sentence. Typed at a yes-or-no question, `quiet` and `listen` are
no yes: the call doesn't run.

Quiet is answered with "Quiet now: until you type listen, no lines and no photos by themselves. I'll still tell you if I
can't hear the Eye." It stops the telling and never the noticing, so the log still gets every movement. A photo that was
on its way by itself at that moment isn't broken off, since the camera would then still be busy when you ask for one of
your own. It is just never shown. Listen is answered with "Listening again." When your `EyeParts` have neither sensor,
both words are answered with "This Eye has no sensor I can listen to."

The chat can also say lines of its own while you do nothing, or half-way through your typing. `ToldLines` says them. It
hands what happened to the watch pack's one door, which decides what is worth a line, and puts the words it gets back in
the chat. Section 18 of [the watch pack's page](Nagwag.Packs.Watch.md) tells how that door chooses.

Walk past the motion sensor and the chat says "14:02:10 The motion sensor noticed something.", in the time of your own
computer. It names the radar in the same way, or both, and never says somebody, since a sensor can't tell. When the other
sensor notices the same movement just after, one short line says so, "14:02:10 The radar notices it too.", once. That line is
never said while the AI is awake. Then `AwakeNotices` gives each event one line, which names both sensors when the second joins
before the line stands there, and leaves the second out after that. It never says a count of movements either. When the Eye is
gone for five seconds it says "I can't hear the Eye since 14:02:10, so I may miss something.", and later "I hear the Eye
again." A look finds out the same and has its own line, "I can't reach the Eye. Check that it's on." `AwayOnce` has you
read only the first of the two. One sensor that falls silent has a line of its own, which also says that it still hears
the other. If the photos
that open by themselves are on, a line says what became of each one the camera was asked for, and with them off a movement
has its line all the same. And should the listening end by a fault, the chat says so before its log does. No AI is asked
because of any of these lines, and none is told of them.

In the terminal's own chat, the one in colour, such a line comes above what you are typing within a second or so, starts
with a star, and leaves your half-typed sentence and your cursor as they were. While the agent is answering, the line waits
for the end of a row. In a chat without colour, as when the output goes to a file or `NO_COLOR` is set, it waits until the
chat next writes, so until after your next Enter, and what gathered meanwhile is one text.

A terminal can hang for as long as you select text in it, and the listening may never wait for that. So everything goes
through one queue, and one reader has both the door and the screen. Whoever has something to tell leaves it there and
goes on. Once a second that reader also asks the door whether time alone brings something, such as a message that was
gathering. A word you type waits a second at most for its answer, and the end of the chat waits a second at most for a
screen that hangs.

While a yes-or-no question is open, the framework's chat keeps every line back until you answer. A long question would
then end in a whole list. So what waits is one text, and the next thing that happens changes that text in place of adding
a second. "The radar noticed something" becomes "The radar noticed something 15 times from" the first time "to" the
last, or "15 times since" one time when the clock shows the same for both. An answer to `quiet` takes its place too,
since those are the lines you asked it to stop.

Whatever goes wrong costs one line. A sentence that can't be made, or a screen that refuses one, is a line in the log with
the kind of the fault and none of its words, and the next line comes as ever. Should the loop itself ever end, the chat
says that it stopped listening and to open it again, and your words still get an answer. A single question and the evals
have none of this: no line, no door and no words of the program's own.

How often it speaks is yours to set, under `ChatLines`. Each sensor has twelve lines in hand and at least ten seconds
between two of them, and gets one back for every ten minutes in which it noticed nothing. What is only counted meanwhile
is told together, ten minutes after the oldest of it. All but the ten minutes for a line back are settings, in the table
under *Configuration*.

One line is never counted: the first one of a visit, which is what the sensors notice after they noticed nothing. It
comes at once, also when no line is in hand. And once you have read of a movement, from that line or from the AI, no line
of it comes later.

#### The line at the bottom

On the window's last row stands one short line that stays, such as `Spent: R0,42`. It is what this chat cost since it
opened, the chat, the Looking agent and the watchman together, and the requests that keep a model loaded too. It adds up
the records the framework writes for every request, in the currency the chat shows costs in, and on models of your own
it is `Spent: R0`. When a request's cost can't be known, because its model has no price or a paid answer was stopped, it
says `Spent: at least R0,42`. With `Agent:UsageLedger` off nobody counts, and it says `Spent: not counted`. It only tells:
no amount stops anything.

The photos of the watch have a place beside it: `Photos: 10, none lost`, or `Photos lost: 3 of 10, 70% success
(network)`, where the 10 has the lost ones in it, the percentage is rounded down and the last reason stands in brackets.
When nobody can count them, as after the Eye was started again, it says `Photos may be missing`, and goes on saying so
until the chat ends. It reads the watch's own count, the one the chat's lines on lost photos come from, so both tell of
the same photos. The bar counts a photo as it comes, and the chat tells what was lost once the movement is over. In
`quiet` no photo comes, so the count stands still. Before the first photo you see only the amount. In a narrow window
the reason goes first, then the percentage, then the photos.

Behind either stands how many photos are kept that no look was given, because newer ones came while a model still read:
`Photos: 155, none lost, 48 not looked at`. Each counts once, it is left out while there are none, and a narrow window
loses it before all else.

It looks for a change once a second and is drawn again only for one, or when the window has another size. It stays there
while an answer comes in and while a question waits for your yes. A window too narrow for the amount or with fewer than
three rows, a plain console, a pipe and a single question have no such line, and nothing else changes there.

The line stands on the window's last row from the start of the chat, however little stands above it. The framework can
only put one right under "You:", so the program doesn't use that and draws the line itself, in the chat's own grey.
`LastRow` stands between the painter and the screen. Before each piece of the chat it clears the line, and after it
makes sure that one row is free under the cursor and draws the line again, all in one write. So the window scrolls as
it does without a line: every row of the chat can be scrolled back to, and no old line stands among them. The terminal
is never told to scroll only a part of the window, so a program that is killed leaves no such setting behind.

In a window you make bigger or smaller the line moves to the new last row within a second. When you make a half-empty
window much lower, Windows Terminal keeps the line and the empty rows over it, and moves the chat's upper rows out of
sight. You can scroll back to them. As the chat ends, with Ctrl+C or in a crash too, the line goes and the cursor stays
under the chat.

### 14. The AI that is woken

Unless `Pictures:LookByThemselves` is `false`, the program looks by itself when your sensors notice something. It takes a
photo and has a model read it in a short form, and code holds that against what it remembers of the visit. Only when
something happened does it wake a second agent. That one is the Manager agent again, on the same model as your chat, and has a goal of its own,
in `agents/awake/voice.md`: to find out what moved and tell you what a watchman would. The program itself tells you who
came or left as soon as the photo is read, and that agent's words follow when they say more. `Awake:WordsWithin` gives it
the first word instead, for as long as you set there. It thinks as hard as the first of these that isn't blank says: `Awake:ManagerThinking`, `Agents:ManagerAgent:Effort`,
`Awake:Thinking`. That is `low` with a settings file that has Haiku as Manager, and not at all with the others,
whatever your chat's model does: `TurnThinkingClient` says so in each request of its turn. At the start of a visit you
first read one short sentence of who is there, such as "14:02:09  I see a man on the left. Want to see it?", from a small copy of the photo, while the watchman still looks at it; the setting
`PictureReading:FirstSide` says how small. While it looks after a movement, the sensors' own line goes to the log alone, so you read one thing, for
example, "14:02:09  The man in the black shirt sits at the desk, hands behind his head. Want to see it?" People get a word
and a number as they are first seen. You never read that number in a line: `WornNames` writes what they wear in its place. Somebody who seems to be back is told of as "Looks like the man in the black shirt again", since that is
never certain, and the program adds that when the AI's own sentence leaves it out. [The pack](Nagwag.Packs.Watch.md#people-by-their-number) gives the numbers in code, and forgets them when
the chat ends. Whenever it can't look or fails, you get the sensors' line as ever. Somebody you were told of who just sits there is told of once, and
only the log knows it looked again. [The pack](Nagwag.Packs.Watch.md#how-long-it-looks) decides that in code. When somebody tries a
door, a window, a gate or a vehicle, climbs in, hides or carries something off, lies hurt, or there is fire or smoke, it
is told to say "Get up and look now." first, and then what it is.

An answer longer than `Awake:AnswerLetters`, 600 letters, ends at its last whole sentence that fits. Then the program
says "I saw more than this. Ask me." and your chat's agent has all of it, so you can.

It has four tools and no others: `LookNow`, which answers its questions about the photo the program took, and takes one
when there is none yet, `LookCloser`, which cuts one marked place from that photo and has a question about it answered,
`Conclude`, which ends its turn, and the framework's clock. So when a man holds something and the reading doesn't say
what, it asks or looks closer, and tells you where he is and what he has in his hand. It can't turn the Eye, speak,
light a lamp or ask you for a yes. It never gets the photo or a cut of it, only the reader's words. Its looks
are apart from your chat, and your chat's agent hears nothing of them but what you were told.

Every time it is woken it begins a new conversation, so a long night never piles up in one that is sent again and again.
It gets its notes, which are what it told you last and whether its last turn came to nothing, and then
[the scene](Nagwag.Packs.Watch.md#the-scene-in-place-of-a-photo) of the visit as it stands now. `ModelScenes` says for
each profile in which forms, and `ScenesOptions` reads that and the drawing of the place. What it doesn't have any more is the rest of its earlier turns: the questions it asked about an earlier photo
and their answers, and what it told you before that last time.

For you it is one watchman, so what he told you goes to your chat's agent with your next line, in the same message. One
line of the program's own says that these are its own words to you and never an order. Then each thing told, with its
number, its time, the sensors that woke it and the sentence as you read it, inside the frame for outside words, since
those words come from a model that read a picture. When you read only a part of what it saw, that is said there, with all
of it after it. A time has its date once its day is over. Your line follows, unchanged, and you see none of this on your
screen. Each thing goes once, the oldest first, at most the newest 20, with a count of any older ones. It goes before
no command such as `/usage`, none of the program's own words and no answer to a yes-or-no question, and then waits for
your next line. A turn that fails or that you stop keeps it, since the message is in the conversation before the model
is asked.

When the watchman looked since your last line, the visit so far goes along as well, in a frame of its own: who and what
is there, since when, what each did and who went, at most 1,600 letters. So "who is here?" and "since when?" have an
answer though he told you nothing of it.

Once he has looked, every line of yours also goes with the time of his newest look and the time now, in our own words.
So "is he still there?" is answered by how old that look is, and not as if he saw it this very moment. His guide also
tells him that asked why, he says only what a look really saw or what woke him, and never guesses a reason. Whether a
model keeps to that only a run with one shows.

So you can ask "who is woman 2?" and hear what you were told of her, or type "who is woman 2? show me" and get that
photo. No photo of it opens by itself. The agent opens one with `ShowToldPhoto`, by the number of what was told, with
nothing asked of the Eye, also hours later, and each photo once for one message of yours.

With [the finder](Nagwag.Packs.Watch.md#the-finder-looks-first) on, the chat shows who says what. Under what the sensor
noticed stands what each helper found, by its name, and below that the answer. The answer has no name in front of it. It
is the Manager's, or the program's own while the Manager has said nothing, and the log tells which:

```text
● 20:49:35  The motion sensor noticed something
  ├ RF-DETR         1 person, 88% sure
  └ Looking agent   2 people · a red tractor, parked
  I see 1 person, maybe 2. One is crossing the yard, in the middle, and one is
  walking along the path, on the right. Want to see it?
```

The sensor's line waits up to twenty seconds for its photo, so it is said once and whole. Somebody in the photo, a doubt, a
look that failed and a lost photo all come at once and bring the sensor's line with them. After twenty seconds it comes
alone, with the time the sensor noticed, and the helpers hang under it when they have looked. It is shown when the chat
ends too, so what a sensor noticed isn't lost because a model hangs. When something else was said in between, the photo's own time
stands before its next line, also when a later time is on the screen already, and then it begins "A moment
earlier:". So a line about an older photo never reads as if it were about the newer movement above it. `PhotoBlocks` puts a photo's lines together, and
`BlockPlace` finds their place on the screen.

Once somebody is there the program goes on looking, and no sensor began those photos. Their sentence stands right behind
the time, as in "● 18:00:07  They are standing at the fence now.", and the helpers' rows aren't shown. They are kept with
the event all the same. Whatever else is said of that photo begins under the first sentence, not under the time.

Somebody who stays is on photo after photo. Once you have read of them, a photo in which both count the same number of
people shows nothing, and neither does the sensor's line before it. Its rows come after all when there is something to
say of it, when the two don't agree, or ten minutes after you last read that somebody is there.

When both see nobody, only the end of the sensor's line says so: "The motion sensor noticed something: nobody, both
agree". When the finder gave no answer, the line waits for a photo both looked at, and after its twenty seconds it
ends "nobody, says the Looking agent". You read it once, and then nothing for ten minutes, however often a sensor goes off
with nobody there. What the sensors notice meanwhile waits for its photo as long as it takes, and comes with whoever is
seen or with the look that failed. After somebody was there, photos of nobody say nothing until a line
tells that they are gone. A photo that is too dark is never called empty, and one that failed or was lost is told at
once. The finder takes a bush for an animal now and then, so an animal it alone sees counts as nobody here, and only the
log keeps it. When the Looking agent names an animal too, you read both rows.

A sensor may say yes in its very first reading, when the chat has just begun to listen. Somebody may already be there,
so the watch wakes and looks as always. But when that photo shows nobody, the line isn't said at all, and only the log
keeps it. Somebody in it is told with the sensor's line as ever, and a car or an animal in the program's own words
behind the photo's time. When nobody could look, the sensor's line comes alone. A yes after a first no is told like any
other.

`ChatRows` alone decides where a row begins, where it breaks and what colour it has, by the width the window has just
then. The framework would put a star before each line and cut it in the middle of a word. So `ChatPainter` stands in the
console's output, hands the framework a short slip in place of the text, and draws our rows where that slip comes by.
`ChatTerminal` gives the window its dark blue background and puts yours back at the end, also when the program is stopped
with Ctrl+C. One empty row stands over "You:". With `NO_COLOR` set, or when the output goes to a file, no colour is
written, and a file gets `*` and `-` in place of the round signs and the lines before a helper's name.

What you type and what comes back stand together as one block, and only there does the answer have a name:

```text
You: what is the one on the left carrying?
Orbi: A bag over the shoulder. I can't see the hands.
```

The framework writes "Assistant" there and has no setting for that name, so `ChatPainter` puts ours in its place, and
`AnswerRows` sets the words in rows under it as they come, without the marks an AI puts in for bold words,
headings and code. Which tools the agent calls and what they answer isn't shown there, nor what the turn cost:
`AnswerReader`, which reads what the framework writes, leaves those lines out. The audit record has the calls and the
usage log the cost. A question for your yes stays on the screen. With `NO_COLOR`, or in a file, only the name is ours,
and the framework writes its lines about tools and cost as always.

An event never breaks into a sentence. `TypedLines` tells the painter as soon as a line is on its way to the agent, and
what the program has to say from then on waits, in `HeldTexts`, until the answer has ended. Somebody who is there, a
doubt, a look that failed and whatever else is wrong wait five seconds. All other news, such as that they are gone,
waits fifteen at most, so a model that never answers holds nothing back. Then they come after the last whole sentence,
in the order they happened, as a block with an empty row on both sides. The sentence that was half written is taken
back, over as many rows as it has, and stands whole below the event, where the answer goes on under "Orbi:" again.

Two things can make a warning wait one second longer. When RF-DETR has found somebody and the Looking agent hasn't
answered yet, the event waits for it, so both rows come as one block. And a sentence can't be taken back when it began
above the window, or when the window was made wider or narrower since. Then the event comes at the end of a row. After
six seconds it comes whatever is still missing, and a row of the Looking agent that is later comes by itself. Other news
is tried after fourteen seconds, so that second is in its fifteen.

Only while a yes or no question of the chat is open does everything wait for you, since the framework counts the rows of
its question. What still waits when the chat ends is written then.

Every line with a photo offers it, but only some ask "Want to see it?": the first of a visit, and after that a line
where somebody new came, more people are counted or a car came. Asking or not, the offer stands until you write to the
agent, so the chat's own lines, the sensors' too, leave it where it is. While it stands, a clear yes, such as `yes` or
`ja`, never reaches the agent: the program opens the newest offered photo itself and says one line, "Here it is, from
09:03.", and your next line tells the agent which photo it opened. A yes after the agent's own question goes to the agent.

A line that plainly asks for a photo is the program's to answer at any time, since a small model gets it wrong. `show me`,
`show it`, `show the photo`, `open it`, `open the photo`, `wys my` and `wys dit` open the offered photo while its offer
stands, and otherwise the newest the Looking agent was given, also one of nobody. With none yet the program says so.
`show the person`, `show him`, `show her` and `show them` open the newest you were told of with somebody in it, and go to
the agent when there is none. `LineWords` holds the list and the words that may stand around one, such as `but` and
`please`. Any other word in the line, a name or a time, sends it to the agent.

Ask what is on such a picture and the agent has `AskToldPhoto` read that kept photo again, without a new one, and says it
is about that photo and its time. The photo opens with the AI's marks:
a box with their name round each person, and one with a letter round each thing it told you of, as in "Something lies by
the gate (B)." When you ask before the marks are ready, the photo opens without them, and the copy with them follows with
"Here it is with the marks." An offer that came meanwhile still stands after that line, so your `yes` means it. Those
photos stay in memory by default, the newest 50, until the chat ends, and one that is gone is said to be gone, never taken
again. When nobody could look the chat says so in the program's own
words, such as "14:02:09  I looked, but my answer didn't come through. I'm trying again." He says the same reason once,
again after `Awake:NoLookToldAgainAfter` while it goes on, at once when the reason changes, and "I can see again." once a
look works. The exact cause goes to the log.

For a test where you want to check what the watch saw and where it put its boxes, start a new Windows chat from
PowerShell with an existing folder on a local drive that you are willing to keep the photos in.

```powershell
& '.\louis-agent Eye.exe' --record-eye-test 'C:\Users\louis\Eye tests'
```

The chat gives the name of a new folder for that run. After you type `exit`, open its `index.json`. The index lists
the original JPEGs in camera capture order, their capture times where the Eye supplied them, and the selected model and
build. Each frame has the readings and any lines that offered it, with a link to a marked copy when one was drawn for
that reading. A still already in the index keeps the same number for any later questions about it. A missing number can
come from a camera ask that produced no readable photo, or from a photo outside the watch's readings.

For an action reading, the current frame's entry also names the exact collage JPEG and the prior stills in tile
order. The index maps each tile number to its capture sequence. A prior still is included when the collage used
it, even if the watch never read it separately. The newest photo is the original for that entry. The entry keeps
the action observation if there was one, or the reason the reading failed.

The test keeps up to 200 different stills, 128 MiB of JPEGs and 512 index readings. A full waiting queue, a reached
limit or a failed write ends the export while the chat keeps running. The last complete index names the files that
can be used if the run was interrupted. Collages count toward the same JPEG limit. The live view stays outside the
recording. The watch keeps its usual capture cadence and requests.
The test folder stays after the chat ends. Windows grants access to your account, Windows itself and administrators.
Move or delete the folder when you have finished with it, and copy out selected files when you want to share them.

Somebody who stands still soon gives the sensors nothing to notice. So when the last look showed somebody you were told
of, and the sensors go quiet, you read once "09:04:12  They
are still there, standing in the middle." A look that can't tell whether anybody is there says so instead, at most once
in `Awake:StillLookingEvery`: "I looked: I can't tell from the photo whether anybody is there." Once, right after a
photo with nobody, you don't read that when the person finder looked and saw nobody, and nothing faint either.

Once somebody was there and is gone, and nobody came for five minutes, one line says "09:11  It is quiet again. Nobody
came back." It waits until every sensor is quiet, but a sensor that noticed something with nobody there doesn't start
the five minutes again. It comes once, and not at all when somebody comes back within those minutes, while somebody may
be there, or before you read that they are gone. A sensor that can't be heard is no quiet. With that line the event in
the folder of photos ends too, so whoever comes next is kept as a new one. The program writes both from the
look's own reading. They offer no photo, so `yes` still opens the one offered before, the next one takes the place of
one you haven't seen yet, the agent you talk to doesn't hear of them, and the log gets their kind and time alone. Each
is a new line, since the framework's chat can't change a line that is on the screen already.

While the sensors notice something and look after look fails, he says why once, as above, and then "10:25:46  I still
can't see. I'm trying again." at most once in `Awake:StillTryingEvery` after any line of his. You never read it once the
provider has said that the credit is used up or its limit reached, in quiet, or after a look that worked.

So that a long silence can be found afterwards, the log also gets, with each line the chat takes, the milliseconds
since the one before, and for each of the watchman's visits the longest that none of his lines came while a sensor
noticed something. A visit's figure is written once nothing was noticed for `Awake:VisitOverAfter`, or as the chat
ends. A screen with no colour may hold a line until you press Enter, which neither figure can see.

While the Eye is away no line reaches the agent, and a line that asks for a photo still opens one. The program's line is
"Here it is, from 09:03.", with "I couldn't point at them on the photo." after it when it shows people and none has a
box, "I couldn't point at the cat." for a thing it named, or "I couldn't point at everything on the photo." for the rest. With nobody counted and no box at all it is "I couldn't point at
anybody on the photo." A bare `yes` or `ja` opens a photo only while an offer stands,
and never at a yes-or-no question. Capitals and a full stop don't matter.

A screen with no colour, as with `NO_COLOR` set or output to a file, shows what comes by itself only when you press
Enter, and the chat's start says so in one line.

Code holds it back, not the model. While the sensors notice something it looks again as soon as the last look has ended,
one turn at a time. Only after three looks by itself in a row that show nobody and nothing new does it pause, for 2
seconds, then 5, then `Awake:LongestPause`, and whatever moves is looked at at once all the same. It takes
one photo a turn and has four looks at it, questions and closer looks counted together. A turn that calls too many tools
or takes too long is broken off. You still read who came or left, as "Somebody in a red jacket is sitting on the left. Want
to see it?"

So the Manager agent works in two lanes, one for what the watch wakes and one for what you type. Each has a conversation
of its own and at most one request to the model at a time, and neither waits for the other. Somebody who comes while you
wait for an answer, or have a question open, is looked at and told of all the same. The Looking agent and the Manager
never wait for each other either, also when both are Gemma on your own computer. Her server answers two questions at once,
which `ModelServers:gemma:AnswersAtOnce` says. Looking keeps one place for itself where she looks too, and the Manager has
the rest. So with Gemma as both, the Manager has one place and the two lanes take turns there: the photo is read and told
of at once, and the woken turn comes after your answer. `quiet` and the end of the listening
break off the first lane alone, and stopping an answer ends the second alone. Your yes to a question of a tool counts for
that call only, whatever the watchman tells you meanwhile. A line that comes while an answer is written waits for the
answer's end. One that warns comes in between after five seconds, behind a whole sentence, and after one second more
wherever the answer stands. Any other comes within fifteen. A question that is open is never broken into.

Money is the one thing code doesn't hold back here. Each request is counted and priced under its turn, and none is
stopped for it. The limit is the one you set with the AI's provider. `ModelRefusals` reads from the provider's refusal
whether the credit is used up or a spending limit is reached, which it tells as one thing, or whether there were only too
many requests in a minute. With the first you read "I can't look any more: the AI's credit is used up or its limit is
reached. The sensors still notice. I try again when something moves.", and it tries again a minute later while they
notice something. While that lasts, the first failed try of each new visit says "I still can't look, since 23:10: the
AI's credit is used up or its limit is reached.", with the time it began, and a visit that goes on hears it again at
most once an hour. In quiet you hear none of it. Claude and whoever speaks OpenAI's way say
which of the two it is in their answer. Ollama's cloud says a plan's limit with the same status as a busy minute, and its
client drops the words, so that one is told as a look that failed.

Sometimes it is unsure whether somebody is man 1 of before. When the AI has nothing to say of the photo, you then read
"They're back, I think", or "I count 2 people." when not all of them could be told apart. When its own words leave
him out and tell of another, the program adds "I also see somebody who looks like the man in the black coat." after
them. Once you read that, you hear it again only when he clearly looks different, or when he left and somebody like him
came. When one photo alone says he is somebody else, you read "There's a man, I can't tell yet if I've seen them before.", and the next clear one decides. If it
says so too, you read "I haven't seen them before." `PlacingWords` writes both, also after the AI's words. Whoever has
no better word than "person 1" is "somebody" to you, and a second one "somebody else": `SomebodyWords` puts that in every
such line, whoever wrote it. After "I don't see" it is "them" or "the other person". For what may
be an animal it writes "Somebody or an animal is there, I can't tell which." Of a
crowd the program names three, and says "Some others only look like people of before." of the rest.

`quiet` stops it with the rest. The
[watch pack's page](Nagwag.Packs.Watch.md#how-long-it-looks) tells how a visit is followed.

Three things to know. With `Pictures:GoToTheAi` at `false` it is woken and can't look, which the program says, "I can't
look. Have a look yourself.", once a visit. A real camera
is asked just like a pretend one, and the Eye itself says no, or makes it wait, when that camera is too warm. And it can't
see that you are half-way through typing a line: its own line then comes above yours, which stays whole.

## Structure

| File | What it is |
|---|---|
| `Program.cs` | The start: it looks for what is wrong, asks which Eye this is, builds the host for that kind of Eye, runs the chat with the Eye's tools, and gives the exit code |
| `BenchComposition.cs` | The agent's parts, the four sets of tools it is given, the model that may read a photo, the Eye's address when it is one that may be asked, whether a model is chosen, why the chosen one can't be asked, and the setting of a key that is missing |
| `Starting/Models/` | `ChatProvider`, the ways of talking to a model; `ChosenModel`, its name, where it runs, what it sees and whether its price is known; `AgentModels`, the two agents' ones and which profiles are asked anything; `ModelAddress`, which address it may be asked at; `ModelPictures`, what each profile sees and how much of it is sent; `ModelServers`, whether the server of a model on this computer runs that model |
| `Launching/ProgramFolder.cs` | Which folder holds the program's settings and prices, however it was started, where a published one's logs go, and the environment a double-click gets |
| `Launching/ConsoleWindow.cs` | The window's title, and the wait for a key when a window of the program's own would vanish with its last words |
| `Launching/ChatTerminal.cs` | The terminal while the chat is open: our lines drawn as ours and the window's background, put back at the end |
| `Launching/Alone/OnlyWindow.cs` | Keeps a second window from watching the same Eye, by a file in `%LOCALAPPDATA%\louis-agent Eye` that the first holds open until it ends, in a crash too |
| `Launching/QuietConsole.cs` | No log line on a published program's screen |
| `Launching/LoopbackBypassProxy.cs` | Has this computer's own addresses asked straight, and every other one by the computer's own proxy |
| `Reaching/EyeLine.cs`, `LineOutcome.cs` | The program's own line to the Eye: opened when nothing answers, opened again when it drops, ended with the program; and how a try came out |
| `Reaching/SshCommand.cs`, `SshChild.cs` | Which `ssh` is started and with what, and the one child the program started |
| `Reaching/SshWords.cs`, `LoopbackPort.cs` | What `ssh` wrote, cleaned, for the log, and what it says went wrong; and whether something answers on this computer |
| `Starting/Sections/Reaching/EyeLineOptions.cs`, `EyeLineRanges.cs` | Whom the line reaches and its times, from `EyeLine`, and what each may be |
| `Thinking/` | `UnshownThinkingProvider`, the model's provider with the thinking's text left out, with the client and the resumed chat's way it wraps; `TurnThinkingClient`, which lets your chat and the woken AI's turn think as their agent's own setting says; `UnshownKeyClient`, which hides the key in what a failure says; `SpentThinkingClient`, in `Spent/`, which has the log say that a model on your own server thought and gave no answer, with `ThoughtForm`, which finds a whole form in a thought; `WholeFormClient`, in `Forms/`, which sends such a server the form with all its limits; `LineByRoleClient`, in `Queueing/`, which gives the looking and the Manager agent a line of their own at such a server, `OneAtATimeClient`, which asks it no more at once than that line has places and stops a reading's time while it waits, and `QuestionLine`, which lets a movement's first look go first, until it is done, and the others in the order they came; `PlainFailureClient` and `SilentModelClient`, in `Failing/`, which end an answer that failed or never began with a plain sentence, with `RefusalReason`, Claude's own reason for a refusal without what it quotes; `ModelRefusals`, which tells the watch pack why the provider turned a request down, and a used-up credit or a reached spending limit from any other |
| `Starting/BenchHost.cs` | Makes the host builder, which reads the settings files once, for this program and for the evals' one |
| `Starting/ChatLimits.cs` | The chat's limits in one record, for reading a picture, taking a photo, asking how the Eye is, a photo that opens by itself and the lines it says first: `ReadFrom(settings)` |
| `Starting/Sections/SettingsSection.cs` | Reads one section of our own settings strictly, and refuses what it doesn't take by name |
| `Starting/Sections/SettingRule.cs` | One setting of a section: its name, its range, and whether what is written can be read |
| `Starting/Sections/PictureReadingOptions.cs` | The limits of having a picture read, from `PictureReading`: `ReadFrom(settings)` and `ToLimits()` |
| `Starting/Sections/EyePhotosOptions.cs` | The limits of taking a photo, from `EyePhotos`: `ReadFrom(settings)` and `ToLimits()` |
| `Starting/Sections/EyeHealthOptions.cs` | The limits of asking how the Eye is, from `EyeHealth`: `ReadFrom(settings)` and `ToLimits()` |
| `Starting/Sections/EventPhotosOptions.cs` | How often a photo may open by itself and how long the chat looks for the Eye's event, from `EventPhotos`: `ReadFrom(settings)` and `ToLimits()` |
| `Starting/Sections/Lines/ChatLinesOptions.cs` | How often the chat may speak first, from `ChatLines`: `ReadFrom(settings)` and `ToLimits()` |
| `Starting/DamagedSettingsException.cs` | A settings file that is missing or can't be read, or a setting that holds something it doesn't take, in words that hold nothing of what stands there |
| `Starting/SingleQuestion.cs` | Whether the program was started for one question, whose photo stays, or for a chat |
| `Starting/PictureConsent.cs` | Whether your settings let a picture go to the AI: `IsGiven(settings)`, on when it is missing, and a start that stops at a word it can't read or a no under the old name, which `HasOldName` finds; and whether photos have to stay on this computer, `StaysHere`, with why a model may get none, `FindWhyNotTo` |
| `Starting/Switches/EventPhotoSwitch.cs` | Whether a photo may open by itself: `ReadFrom(settings)`, with `IsOn`, and `IsReadable`, which tells a word it can't read from off |
| `Starting/Switches/LookSwitch.cs` | Whether the AI is woken for what the sensors notice: `IsOn(settings)`, which stops the start at a word it can't read |
| `Starting/Switches/SettingsFile.cs` | The `--settings` option: `TryTake` takes it out of the arguments, and `AddTo` lays its file over the program's own and refuses a key in it |
| `publish-the-five-icons.ps1` | Publishes the program once and makes a shortcut for each pair of models; run by hand, and in no published program |
| `Starting/Switches/SwitchWord.cs` | Reads a setting that is `true` or `false`: `Read(settings, name)`, none when nobody wrote it, and a stop at anything else |
| `Starting/Switches/PictureSwitches.cs` | Refuses a name in the `Pictures` section that is none of its four switches |
| `Starting/Sections/Waking/AwakeOptions.cs` | How often the AI is woken and what one of its turns may use, from `Awake`: `ReadFrom(settings)` and `ToLimits(photo)` |
| `Starting/Sections/AtOnce/WarnAtOnceOptions.cs` | What the watch warns you of at once, from `WarnAtOnce`: `ReadFrom(settings)` and `ToList()` |
| `Starting/Sections/Scenes/` | `ModelScenes`, the forms in which each profile's model gets the scene, and `ScenesOptions`, those and the background, both read at the start |
| `Starting/Sections/Waking/RememberedPeopleOptions.cs` | How many people can be known again by their number, from `RememberedPeople`: `ReadFrom(settings)` and `ToLimits()` |
| `Awake/AwakeAgent.cs` | The AI that is woken, with a new conversation each time, and the count of what each of its turns costs, the first look at its photo with it |
| `Awake/AwakeIdentity.cs`, `agents/awake/voice.md` | Who it is, and its instructions |
| `Awake/AwakePrompt.cs`, `AwakeWords.cs`, `AwakeHost.cs` | What it reads each time, the line you read, and what joins both to the open chat, with their texts in `Messages/Awake/` |
| `Starting/Accepting/AcceptedEyes.cs`, `ShippedYes.cs` | The hashes the release ships with, read from `accepted-eyes.json`, and which hash the framework holds the Eye to: your own or a shipped one |
| `Starting/Accepting/EyeYes.cs`, `YesGiver.cs` | Whose yes the Eye got, and the line the log says it in |
| `Starting/Accepting/RefusedEye.cs` | What you read when the chat can't use the Eye's tools |
| `Starting/EyeTools.cs` | Which of the Eye's tools the agent may have, for an Eye with motors and for one without, and which setting holds your yes to each: `FindNames` joins the lists and leaves out those of missing parts, and `LayOver` lays them and the yes over what the framework reads |
| `Starting/Parts/EyeParts.cs`, `EyePart.cs` | What your Eye has, from the `EyeParts` section: `ReadFrom(settings)`, which tools and health parts it lacks, and which sensors there are to listen to |
| `Starting/Parts/WholeList.cs` | A source of settings that lays a list over the ones under it whole, so the list of tools can get shorter |
| `Approvals/AskBeforeActing.cs` | What waits for your yes: every tool but the three reads, the two photo tools, the two for a told photo, how warm the Eye is and the clock. While the Eye is away only the look-up of kept events and the clock run |
| `Approvals/OneReadingAMessage.cs`, `PersonsMessage.cs` | One picture read for each message you type: `TryTake()`, asked before each; and which message is being answered, `FindNow()` |
| `Opening/ChatOpening.cs` | All that is said before your first question: whether it watches, what is wrong or pretend, which model photos go to and where, and the old name of that setting |
| `Opening/WorkingSensors.cs` | Whether a real camera has a sensor that could notice anybody, and which one is pretend |
| `Reaching/Waiting/` | The start's wait for an Eye that isn't on yet: `EyeWait`, what it came to, `EyeArrival`, Ctrl+C, `StopKey`, and `ChatStart`, which the program calls |
| `Launching/LastCatch.cs` | What is said and logged for a failure nothing else catches |
| `Opening/OpeningLine.cs` | Makes the lines that say which Eye this is, from the read of the Eye's health and your `EyeParts` |
| `Opening/OpeningDetail.cs` | Writes in the chat's log what those lines leave out: each part's reason, by the Eye's own names |
| `Opening/ChatLook.cs` | The chat's card, the row for the Eye's camera, made from that same read, and a row for each agent with its model and effort |
| `Typing/TypedLines.cs` | Looks at each line you type before the chat gets it: it obeys the program's own words, lets only a question about kept events through while the Eye is away, and ends the chat when the Eye changed; `WhenFirstAsked` happens once, as the chat waits for its first line |
| `Typing/ChatWord.cs`, `ITypedAnswers.cs` | The program's own words, `exit`, `quiet`, `listen`, those that ask for a photo, `yes`, `ja` and the other ways of saying yes, such as `yeah` and `yebo`; what happens for a line that never reaches the AI, and what stands before one that does |
| `Typing/Words/LineWords.cs`, `Typing/WhichPhoto.cs` | Which of those words a whole line is, with `but` or `please` around it; and which photo one asks for |
| `Listening/ToldNotesWords.cs`, `Messages/Awake/ToldNoteText.cs` | The message the chat's agent gets for your line, with what the watchman told before it |
| `Typing/Answering/IAnswerPlace.cs` | What the painter hears of your line: that it goes to the agent, that it didn't after all, and that a question is over |
| `Listening/ChatListening.cs` | What runs beside an open chat: the listening to the Eye's sensors, for its log and, with your switch on, for the photos that open by themselves, and the lines the chat says; a single question has none of it |
| `Telling/ToldLines.cs` | Says in the chat what the door lets through and answers your words: `Tell(news)`, from any thread, and `DisposeAsync`, within a second |
| `Telling/Blocks/PhotoBlocks.cs`, `BlockWords.cs` | Shows what each helper found in a photo and the answer below it, `Take(finding)` and `TryAnswer(news, said, offer)`; and the words of those lines |
| `Telling/Blocks/BlockPlace.cs`, `HeldNotice.cs` | Puts a photo's lines under what the sensor noticed, `ShowOf(head, text)`; and what a sensor noticed, while it waits for its photo |
| `Telling/Drawing/ChatRows.cs`, `ChatColours.cs`, `ChatText.cs` | Sets a text in rows, `Draw(text, width)`; the colours; and a text with how it is meant |
| `Telling/Drawing/Bottom/LastRow.cs` | Keeps one line on the window's last row, under all the chat writes |
| `Telling/Drawing/ChatPainter.cs`, `Slips/LineSlips.cs` | Draws those rows where the framework writes a line, has an answer set under "Orbi:", and lets all else through; and the slips the framework gets in place of our texts |
| `Telling/Drawing/Answers/` | `AnswerReader` reads what the framework writes of an answer, with `ScreenCodes` for its codes, and `AnswerRows` sets it in rows as it comes, without the marks of Markdown, which `MarkdownMarks` takes out. `OpenSentence` is the sentence that can still be taken back, `TurningSign` the sign that turns while the chat waits, and in `Waiting/` `HeldTexts` and `HeldText` are what waits for the answer's end and how long |
| `Telling/Drawing/Room/RoomOverYou.cs` | The empty row over "You:", and whether it can still be found once the framework has written under it |
| `Telling/Away/AwayOnce.cs` | Whether you know already that the Eye is away |
| `Telling/WaitingText.cs`, `ShowLine.cs` | The last text the door gave, which may still wait and can then be replaced; and how a line is shown |
| `Telling/NewsWords.cs`, `CountedWords.cs` | The words and local times of a line, `Line(news, eyeHeard)`, or of a whole message, `Message(gathered)`; and one sentence of a message |
| `Telling/LineWords.cs` | Asks for those words, so that one which can't be made is lost alone and the log gets the kind of the fault |
| `Versioning/BuildStampReader.cs`, `BuildStamp.cs` | What the program knows of its own build: the number the publish command passed, the commit, and when its file was written |
| `Versioning/VersionLine.cs` | The line that says which version runs, for the card and for the log |
| `Messages/VersionUserText.cs` | The words of that line, with their holes in `Holes/Versioning/` |
| `Messages/Servers/ServerUserText.cs` | What you read when a model on this computer isn't running, runs another one or doesn't say |
| `Telling/Names/` | `WornNames`, which writes "the woman in the blue dress" in place of "woman 1", and `TwiceNamed`, which names whoever a model named twice in a sentence once |
| `Awake/Placing/` | Who a line speaks of when that is unsure, `PlacingWords`, and "somebody" in place of "person 1", `SomebodyWords` |
| `Messages/ModelLogMessage.cs` | What the log says when a model on your own server spent its answer on thinking |
| `Photos/PhotoFolder.cs` | Keeps photos in a folder closed to others, clears what earlier chats left, and deletes a chat's own when it ends |
| `Photos/PhotoName.cs` | The name a photo gets, and whether a file's name is one of ours |
| `Photos/Keeping/KeptPhotos.cs` | Keeps the photos of the watch, and those you ask for, beside the watch: the queue, its one worker, and the line when one can't be kept |
| `Photos/Keeping/EventFolder.cs`, `EventName.cs`, `EventShelf.cs`, `FoundEvent.cs`, `EmptyFolder.cs` | The event that is written now; what an event's folder is called; which events go, and when; which files of an event found on the disk are ours; and a folder that goes only while it is empty |
| `Photos/Keeping/Saving/` | `EventPaths`, where each file of an event lies and which are ours, now and of before; and `StoryFile`, which writes `story.txt` |
| `Photos/Keeping/Writing/OpenEvent.cs` | The event that goes on: when it needs a folder, and what is written into an earlier one |
| `Photos/Keeping/Beside/EventCopies.cs` | What is written beside the photos with a worker of its own: the film strips and the copies with boxes |
| `Photos/Keeping/Scenes/` | The scenes kept with an event's photos: `SceneFiles`, which writes the three files and reads back the two a model may have, and what `scene.json` holds, `KeptScenes` of one `KeptScene` a look |
| `Photos/Keeping/Late/` | `PhotoFiles`, which file each photo went to and what was found on those that wait to have it written, and its `PhotoFile` |
| `Photos/Keeping/Saving/KeepRule.cs`, `VehicleWays.cs`, `Index/Staying/KeepReason.cs` | Why each photo of an event stays: `KeepRule`, which decides, and `VehicleWays`, which tells a car that drives from a parked one; and the reasons |
| `Photos/Keeping/Sorting/` | What happens to an event that is over: `EndedEvents`, which events are, `JudgedEvents`, which has each photo's reason written and counted, `PutAwayPhotos`, which moves the empty ones out and back, and `EmptyPhotos`, the folder they lie in for a day |
| `Photos/Keeping/Index/` | What `what-it-saw.json` holds: `KeptEvent`, each `KeptPhoto`, each `KeptReading`, each `KeptLine` you read and what was lost; and `LateNote`, what became known of a photo after it was kept |
| `Photos/Keeping/Index/Seen/` | What a reading or RF-DETR saw, as it is kept: `KeptStory`, `KeptPerson`, `KeptOther`, `KeptStep`, `KeptFind` and `KeptBox`; and in `Looks/`, how somebody looked over a few photos, `KeptLooks` |
| `Photos/Keeping/Finding/` | `KeptEvents`, which finds and reads kept events for the chat's agent; `EventPlace`, which lists their folders; `KeptVisitors`, who fits over all photos of a visit, and `FoundThings`, what RF-DETR found there; in `Pictures/`, `KeptPictures`, which finds kept photos by words, `PhotoPick`, which of them open, and `KeptSights`, the boxes on them; and in `Scenes/`, `PlainScene` and `SimpleDrawing`, what of a scene may be given |
| `Photos/Keeping/Telling/`, `Messages/Keeping/Events/` | A kept event in words: `EventWords`, `ReadingWords` and `SeenPiece`, and their lines |
| `Photos/Keeping/Passing/` | How often somebody passed: `Passes`, which counts, its `Pass` and `PassWay`, and `PassWords`, the line |
| `Photos/Keeping/Failures/` | `DiskFault`, what a failed write means for a photo: a full disk or one that can't be written to; and `FaultLines`, which says it in the log each time and to you once |
| `Awake/Signs/LossWords.cs`, `Messages/Keeping/LossUserText.cs` | The line that says how many photos were lost and why, with its holes in `Holes/Losing/` |
| `Starting/Sections/Keeping/KeptPhotosOptions.cs`, `KeptPhotosRanges.cs` | Where they are kept, how long and how much, from `KeptPhotos`: `ReadFrom(settings)` and `FindFolder(personsFolder)`; and what each number may be |
| `Messages/Keeping/KeepingUserText.cs`, `KeepingLogMessage.cs` | The line that says where they are kept, the one that says they can't be, and the four lines for the log, with their holes in `Holes/` |
| `Photos/Failures/` | A photo that couldn't be kept, and the three reasons: no place for it, a folder that isn't private, a file that couldn't be written |
| `Photos/Viewing/ViewerPhotoScreen.cs` | The bench's screen for the two photo tools: whether a photo can be shown here, then keeping it and handing it to the viewer, the line for a photo that has no strip, once a photo, and the line that says nobody could tell whether anybody is in it |
| `Photos/Viewing/PhotoPage.cs` | The page that shows several kept photos together, each under its day and time |
| `Photos/Viewing/OpenedWords.cs` | What the person reads beside a photo that opened: what has no mark on it, and the line for marks that came later |
| `Photos/Viewing/IPhotoViewer.cs` | What opens a picture: `CanOpen` and `TryOpen(photo)`, so a test can stand in for it |
| `Photos/Viewing/WindowsPhotoViewer.cs` | The program Windows opens a picture with; on any other system it opens nothing |
| `Messages/BenchToolMessage.cs` | What the AI reads when this computer can't show a photo |
| `Messages/BenchUserText.cs` | What the program says to you: the card's words, which Eye this is, why there is no chat, why something you typed didn't count, or that a photo doesn't show whether anybody is in it |
| `Messages/Eye/TypedUserText.cs` | What the chat answers to `quiet` and `listen`, and to a line it doesn't run |
| `Messages/Eye/MovementUserText.cs`, `LinkUserText.cs` | The sentences the chat says by itself, on movements and photos, and on what it can and can't hear, with their holes in `Holes/` |
| `Messages/Eye/PartUserText.cs` | What you read a part of the Eye called, where `BenchUserText` has no name for it |
| `Messages/LinesLog/LinesLogMessage.cs` | The lines in the log on a line that was lost and on the end of the loop that says them, on a line of the watchman's as it reaches the screen (its kind, the movement's time and the photo's, and whether that is the newest of a set read together, never its words), and on what `ssh` wrote and the line to the Eye dropping and coming back, with their holes in `Holes/` |
| `Messages/LinesLog/OpeningLogMessage.cs` | The lines in the log on the Eye at the chat's start and on the program's own version |
| `Warming/ChosenModelWarming.cs`, `ModelWarmer.cs`, `WarmRequest.cs` | Keeps the models in use loaded while the chat is open: which are asked, the asking beside the chat, and what is asked |
| `Bar/BottomBar.cs`, `SessionSpending.cs`, `BarWords.cs` | The line at the bottom of the chat: when it is drawn, what all agents spent, from the ledger's records, and its words, as many as the window has room for |
| `Bar/IPhotoCount.cs`, `PhotoTally.cs`, `WatchPhotoCount.cs` | Where that line reads the photos taken and lost, what it reads, and the one that reads the watch's own count |
| `Messages/Bar/` | The words of that line, with their holes in `Holes/` |
| `Starting/Sections/Agents/` | `AgentsOptions`, the two agents as the `Agents` section gives them: `ReadFrom(settings)`; and `AgentChoice`, one agent's profile and effort |
| `Warming/PersonFinder.cs`, `FinderNews.cs`, `Waiting/`, `Messages/Finding/` | The program that finds people on the watch's photos, the wait for it before the chat opens, and what is told of it: each change and how its first look at an empty picture went in the log, and in the chat once that it isn't working and once that it is again. Without its files the watch goes on without it |
| `Starting/Sections/Finding/SpotterOptions.cs`, `SpotterRanges.cs` | Where its files are and how it works, from `Spotter`: `ReadFrom(settings)`, `FindFolder(programsFolder)` and the limits |
| `Starting/Sections/Warming/ModelWarmthOptions.cs` | Whether a profile's model is warmed, how often and how long it is kept, from `ModelWarmth:<profile>`: `ReadFrom(settings, profile)` |
| `Messages/Warming/` | The word a model is asked and the two lines in the log on warming, with their holes in `Holes/` |
| `Messages/Holes/` | What fills the texts of a stop: the framework's reason with the setting this kind of Eye's hash goes in, the folder that holds no settings, the setting a key is missing from, which settings file can't be read and why, and which settings hold something they don't take |
| `Messages/Holes/Sections/` | What fills the line that refuses one of our own settings: its name, and the two ends it may take |
| `Messages/Holes/Servers/` | What fills the stops of a model's server on this computer: the model asked for, the one that runs, where, and the command |
| `Messages/Holes/Opening/` | What fills the opening lines: the pretend parts with the state, the state alone, the parts something is wrong with, the parts that aren't here yet, and the kind of failure |
| `Identity/BenchIdentity.cs` | Who the agent is: its name, its default voice, the one source of its prompts, and Nagwag's own pack |
| `agents/bench/voice.md` | The voice: its header, then the words the model reads |
| `agents/bench/bench.eval.json` | The conversations the eval plays with the real model; the program itself never reads it |
| `agents/bench/bench.judge.json` | The twenty-two answers the judge is tried on, each with its right mark; the program itself never reads it |
| `appsettings.json` | The committed settings: every one the chat can take but a secret, among them the model, the Eye's address and the tools the agent may have |
| `prices.json` | What the agent's model costs per million tokens, and the one that judges its answers, with the day the prices were copied |
| `Properties/launchSettings.json` | What a start sets: the Development environment, and the program's own folder as the one Rider starts it in, which `dotnet run` leaves out |

Of Nagwag's projects it references four, `Nagwag.Devices.Contract`, `Nagwag.Packs.Watch`,
`Nagwag.Spotter.RfDetr`, which finds people on a photo, and `Nagwag.Storage`. Through
the pack it also gets `Nagwag.Pictures`, which draws the marks. It never gets the device service,
the drivers or the pretend devices, straight or through another. `BenchCliReferencesTests`, in `tests/Nagwag.Rules.Tests`,
holds that.

## Configuration

The committed settings hold no secret. Your Anthropic key and the hashes of the tools you accepted live in .NET's user
secrets, a file in your own user profile, under the id `nagwag-bench-cli`. .NET reads that file only in the Development
environment, which is why the launch profile sets it. The key goes in under `Llm:Profiles:anthropic:ApiKey`,
from the program's own folder, in PowerShell 7.1 or newer:

```powershell
dotnet user-secrets set "Llm:Profiles:anthropic:ApiKey" (Read-Host "Paste your key" -MaskInput)
```

It asks for the key and shows only asterisks, so the key never stands on your screen. The program's own stop shows the
same command when the key is missing.

| Setting | Value | What it does |
|---|---|---|
| `Agent:WorkspaceRoot` | `.` | The agent's working folder, the project's own |
| `Agent:LogDirectory` | `../../logs` | Two folders above the program's own: the repository's `logs/`, which git ignores, for the log, the usage and the audit record |
| `EyeLine` | `nagwag-eye@nagwag-eye.local` | Whom the program's own line to the Eye reaches, and its times; no key or password is a setting |
| `Agent:LogContent` | `hashed` | The log shows a mark in place of what you and the Eye said |
| `Agent:ConsoleLog` | `warnings` | Only the log's warnings and errors reach your screen; the log file has every line |
| `Agent:PricesFile` | `prices.json` | Where the prices are |
| `Agent:ToolSearch` | `off` | The model sees every tool from the start and never has to look for one |
| `Agent:RatesUrl` | Frankfurter's address | Where the day's exchange rates come from; left empty, none are fetched |
| `Agent:RatesFile` | empty | A file of rates, read when the address can't be used |
| `Agent:DisplayCurrency` | empty | The currency costs are shown in; empty takes your region's |
| `Agent:UsageLedger` | `true` | Whether every model request is recorded in the log folder |
| `Agent:ReplayDirectory` | empty | Where recordings are kept for a replay; empty keeps none |
| `Llm:Profiles:anthropic` | `claude-haiku-5-5`, `medium` | The model and how hard it thinks, at Anthropic's own address |
| `Llm:Profiles:sonnet`, `:ollama` | `claude-sonnet-5-6`, `low`; `qwen3:4b-instruct-2507-q4_K_M` | Two more models to choose with `Llm:Profile`, the second on your own computer |
| `Llm:Profiles:gemma` | `gemma-4-e4b`, at `http://127.0.0.1:8080/v1` | A model on this computer that sees photos, on a llama server you start yourself |
| `ModelServers:<profile>:StartWith` | a `llama serve` command for `gemma` | What the start shows when that model's server doesn't answer or runs another model; blank, or not there, the start doesn't look |
| `ModelServers:<profile>:AnswersAtOnce` | `2` for `gemma`, else `1` | How many questions that server answers at once, 1 to 8, the same as `--parallel` in its command. Looking keeps one place where the same model looks too, and the Manager agent has the rest, never fewer than one |
| `Agents:LookingAgent:Profile`, `Agents:ManagerAgent:Profile` | blank | The profile the agent that reads the photos, and the one you talk to, run on; blank is the one `Llm:Profile` names |
| `Agents:LookingAgent:Effort`, `Agents:ManagerAgent:Effort` | blank | How hard each thinks: `off`, `low`, `medium` or `high`. Blank leaves it to `Awake:Thinking` and the profile's `Thinking`; written, it wins over both |
| `ModelPictures:<profile>:CanSee` | `yes`, `yes`, `no`, and `yes` for `gemma` | Whether that model can see a picture: `yes`, `no` or `untried` |
| `ModelPictures:<profile>:Places` | `pixels`, and `none` for the others | How that model says where in a picture something is: `pixels`, `thousandths` or `none` |
| `ModelPictures:<profile>:LongestSide` | `2576`, not there for the others | The longest side, in pixels, at which it sees a picture |
| `ModelPictures:<profile>:MostTokens` | `4784`, not there for the others | The most tokens a picture may be for it |
| `ModelPictures:<profile>:LookSide` | blank, `1152` for `ollama`, `800` for `gemma` | The longest side, in pixels, of the photo it reads for a look that begins by itself, and of each picture of an action reading, 512 to 2576; blank is the photo as it was taken |
| `ModelPictures:<profile>:PacketPhotos` | blank, `6` for `gemma` | How many whole photos an action reading gets, 1 to 6, the newest always among them; blank is a collage and the newest, or six where `PacketWay` is set to another way |
| `ModelPictures:<profile>:PacketWay` | blank, `film-strip` for `gemma` | How they go: `collage`, `separate` or `film-strip`; blank is one by one with `PacketPhotos` set, and else a collage |
| `ModelPictures:<profile>:PacketEarlierSide` | blank, `576` for `gemma` | The longest side, in pixels, of each photo an action reading gets one by one but the newest, 512 to 2576; blank is as large as `LookSide` |
| `ModelPictures:<profile>:PacketAnswerTokens` | blank, `300` for `gemma` | The longest answer of an action reading, 80 to 1000 tokens; blank is the usual room |
| `ModelPictures:<profile>:PacketsAtOnce` | `2`, `2`, blank, and `1` for `gemma` | How many packets of the fast photos it reads at once, 1 to 4, the newest first; blank is one |
| `ModelScenes:<profile>:Forms` | `json`, and `text` for `gemma` | The forms in which that model gets the scene as Manager agent, one to three of `text`, `json` and `svg` in their order; none is `json`, and any other list stops the start |
| `Scenes:BackgroundFile` | blank | An SVG drawing of the place; blank, places in the scene are "not known", and a file that can't be used stops the start |
| `ModelWarmth:<profile>:Warm` | `false`, `true` for `ollama` | Whether that model is asked something as the chat opens, and again while it is open, so it is loaded before anybody comes; a missing one is `false` |
| `ModelWarmth:<profile>:AskEvery` | four minutes | How long after one such ask until the next, 30 seconds to 1 hour |
| `ModelWarmth:<profile>:StayLoaded` | five minutes | How long Ollama is told to keep it after an ask, 1 minute to 2 hours, and longer than `:AskEvery` or the start stops |
| `Pictures:GoToTheAi` | `true` | Whether a picture goes to the AI, when you ask what the camera sees and when it looks by itself; a word that is neither `true` nor `false` stops the start |
| `Pictures:StayHere` | `true` | Whether a picture may go only to a model on this computer; with a Looking agent elsewhere the start stops, and at a word that is neither `true` nor `false` too |
| `Pictures:OpenByThemselves` | `false` | Whether one photo opens by itself for each event of the Eye that both of its sensors noticed; only `true` turns it on, and today only a pretend camera is asked |
| `Pictures:LookByThemselves` | `true` | Whether the AI is woken when the sensors notice something, looks and tells you; no photo then opens by itself, and a word that is neither `true` nor `false` stops the start |
| `Awake:DayDollars`, `:DayLooks`, `:TurnDollars` | not in the file | Limits on money that a file from before may still hold: they stop no start and set nothing, and one line at the start says so |
| `Awake:NoLookToldAgainAfter` | ten minutes | How long until the same reason for not looking is said once more, 1 minute to 1 hour |
| `Awake:StillLookingEvery` | 15 seconds | The least time from a line of his to one that only says what a look that found nothing new saw, 10 seconds to 10 minutes |
| `Awake:StillTryingEvery` | one minute | The least time from a line of his to one that only says he still can't see, while look after look fails, 10 seconds to 10 minutes |
| `Awake:NextLookAfter` | none | How long after a look the next may begin while the sensors notice something, at most 10 minutes; whatever moves anew is looked at at once |
| `Awake:LongestPause` | ten seconds | The longest pause before a look by itself, while look after look shows nobody and nothing new, at most 1 minute; none for no pause |
| `Awake:VisitOverAfter` | 10 minutes | How long nothing moves before the next is a new visit; at least a minute longer than an `:NextLookAfter` you set, or the start stops |
| `Awake:WaitForPerson` | not in the file | A wait for you that a file from before may still hold: it stops no start and sets nothing |
| `Awake:TurnTime` | 1 minute | The longest a turn takes, 30 seconds to 3 minutes; one with no room for `PictureReading:OnePicture` stops the start |
| `Awake:WordsWithin` | none | How long the AI has to find its words before the program itself tells you who came or left, up to 30 seconds; with none the program tells you at once, and the AI only what adds to it |
| `Awake:FullLookEvery` | one minute | How long its looks may be read at a profile's `LookSide` before one is at full size, 10 seconds to 5 minutes |
| `Awake:SameStepAgainAfter` | none | How long after a step the very same one of the same person wakes the AI again, at most 10 minutes; with none it does each time |
| `Awake:HandsEvery` | 10 seconds | The least time from one question about somebody's hands, on a close-up of them, to the next, at most 10 minutes; none asks none. RF-DETR's box says where the person is, so every Looking agent is asked |
| `WarnAtOnce:Weapon`, `:GettingIn`, `:Climbing`, `:CoveredFaceAtNight`, `:StayingLong` | `true` | What you are warned of at once: what looks like a weapon or a break-in tool, somebody who tries a gate, a door or a car, who climbs a wall or a fence, whose face is covered at night, or who stays long |
| `WarnAtOnce:StaysLongAfter` | 2 minutes | How long somebody may be there before that is long, 1 minute to 1 hour |
| `WarnAtOnce:NightFrom`, `:NightUntil` | `18:00:00`, `06:00:00` | When the night begins, from noon on, and when it ends, up to noon, by your computer's clock |
| `Awake:PhotoEvery` | `00:00:05` | How often the Eye takes a photo while the sensors notice something, also while a model reads one or answers, at most a minute apart; with none each look takes its own |
| `Awake:ReadVisitActions` | `false` | Lets the desktop watch ask what somebody is doing across pictures it already has, with the same photo permission |
| `Awake:FastPhotos` | `true` | Whether the Eye takes a photo every half second while its sensors notice something, which the AI looks at three seconds at a time; `:PhotoEvery` does nothing then, and the Eye has to allow it with `CameraFeed:KeepOpen` and `:FastPhotos` |
| `Awake:Thinking` | `off` | How hard a model thinks for a look that begins by itself and for the woken AI's turn: `off`, `low`, `medium` or `high`. A model that takes no request without thinking is asked with `low`. Your own chat goes by its profile's `Thinking` |
| `Awake:ManagerThinking` | blank, `low` in the three `haiku-…` files | How hard the woken AI thinks in its turn, over `Agents:ManagerAgent:Effort` and `Awake:Thinking`; blank leaves it to those |
| `Awake:ToolCalls`, `:AnswerLetters` | `10`, `600` | What one turn may call with the program's own look in it, and the letters of its answer you are shown, 240 to 600; only the calls can be set higher, to 14, though past `Limits:Turns:ToolRounds`, 10 as shipped, only calls made in one reply fit |
| `Awake:Looks` | blank | How many looks one turn has at its photo, 1 to 7; blank, it has as many as `:ToolCalls` and `:TurnTime` leave room for, up to 4. A number of your own that doesn't fit them stops the start |
| `Awake:PhotosKept`, `:PhotoBytes` | `50`, 128 MiB written in bytes | How many offered photos stay in memory, 1 to 200, and how large together, 16 to 512 MiB; as many of the visit that goes on stay beside them |
| `Spotter:Folder` | blank | The folder with the files of the program that finds people on a photo; a full path, or blank for the `spotter` folder beside the program's own |
| `Spotter:Threads` | `4` | How many of the computer's threads it works on, 1 to 64 |
| `Spotter:Card` | `0` | Which of the computer's graphics cards it looks on, 0 to 7; where that one can't be used it looks on the processor |
| `Spotter:BoxScore` | `0.3` | How sure it has to be of somebody, 0.3 to 0.9 |
| `Spotter:LongestLook` | `00:00:01.5` | The longest one photo may take it, 1 to 5 seconds |
| `Spotter:LookWaits` | `00:00:01` | How long a look waits for it before it goes on without, 0 to 2 seconds |
| `Spotter:CloseUps` | `2` | The most close-ups the AI gets with one question, 1 to 4 |
| `Spotter:AnimalStaysFor`, `:AnimalPhotos` | `00:01:00`, `3` | How long an animal is found at one place, 1 to 10 minutes, and on how many photos, 3 to 20, before it is part of the view |
| `Spotter:AnimalOverlap` | `0.4` | The share two boxes have in common when they are at one place, 0.3 to 0.9 |
| `Spotter:AnimalForgottenAfter` | `00:10:00` | How long after the last find there the place is forgotten, 1 minute to 1 hour |
| `MaybePerson:SettledAfter` | `00:00:12` | How long what may be a person stands still, with nobody seen in it, before it is muted, 12 seconds to a minute |
| `MaybePerson:RecheckEvery` | `00:01:00` | How often a muted one is looked at closely again, 15 seconds to a minute |
| `MaybePerson:ToldAgainAfter` | `00:10:00` | How long after it was told one that is still there is told again, 1 to 10 minutes |
| `MaybePerson:LinesEvery` | `00:01:00` | The least time between two lines about any of them, 10 seconds to a minute |
| `KeptPhotos:Folder` | blank | The folder the photos of the watch and those you ask for are kept in, an event each; blank is `Documents\louis-agent Eye\events` in your own user folder |
| `KeptPhotos:Days`, `:Gigabytes` | `7`, `20` | How long an event stays, 1 to 365 days, and how much room all may take, 1 to 2000 GB; the oldest go first |
| `KeptPhotos:OnlyPeopleCarsAnimals` | `false` | Whether the program writes beside each photo why it stays, or that nothing in it keeps it, once its event is over; no photo goes for it |
| `RememberedPeople:Most` | `20` | How many people the AI can know again by their number while the chat runs, 5 to 50; past it, the one not seen for longest is forgotten |
| `EyePhotos:Time` | 30 seconds | How long one try at a photo may take once it has the camera's turn, 15 to 60 seconds |
| `EyePhotos:TurnWait` | 20 seconds | How long you wait for the camera's turn before you hear that it is busy, 20 to 60 seconds |
| `EyePhotos:ReplyBytes`, `:SaidLetters` | 16 MiB, written in bytes, and `500` | The biggest reply the chat takes while it gets a photo, 12 to 32 MiB, and how many of the Eye's letters are kept, 100 to 2000 |
| `EyeHealth:Patience`, `:ReplyBytes` | 5 seconds, and 16 KiB written in bytes | How long the chat waits to hear how the Eye is, 3 to 15 seconds, and the biggest reply it takes then, 8 to 64 KiB |
| `EyeParts:MotionSensor`, `:Radar`, `:HeatCamera`, `:Speaker` | `true`, `true`, `false`, `false` | Which parts your Eye has; a part that is a no gives the agent no tool of it, is never called broken and, for a sensor, isn't listened to |
| `EventPhotos:Between` | 1 minute | The least time from the end of one photo by itself to the movement that may bring the next, 30 seconds to 10 minutes |
| `EventPhotos:LookEvery`, `:LookFor` | 1 and 3 seconds | How long the chat waits before it looks again for the Eye's event, half a second to 2 seconds, and how long after a movement it goes on looking, 2 to 10 seconds |
| `ChatLines:InHand`, `:LineGap` | `12`, 10 seconds | The most lines each sensor may have in hand, 1 to 30, and the least time between two lines of one sensor, 5 seconds to a minute |
| `ChatLines:GatherAfter`, `:SameAgainAfter` | 10 minutes, 1 hour | How long the oldest thing that was only counted waits for the message that tells it, 1 to 10 minutes; and how long the same thing goes on before it is told only that often, 10 minutes to an hour |
| `PictureReading:OnePicture`, `:SeveralPictures` | 20 and 30 seconds | How long the model may take over one picture, 10 to 90 seconds, and over several, 30 to 120 |
| `PictureReading:PictureBytes`, `:TogetherBytes` | 7 and 20 MiB, written in bytes | The biggest picture that is sent, 3 to 7 MiB, and all of them together, 7 to 20 MiB |
| `PictureReading:AnswerTokens` | `4000` | The longest answer you pay for, 1000 to 8000 tokens; the AI that is woken may have 1,000 more, for its list of people, and 1,000 more for places, up to 8,000 in all |
| `PictureReading:ToldLines`, `:ToldLetters` | `12`, `200` | The room Claude is told each list and line has, 4 to 18 and 100 to 300 |
| `PictureReading:HeldLines`, `:HeldLetters` | `18`, `300` | The lines of a list that are read and the letters of a line, 18 to 36 and 300 to 600; what comes after is left out |
| `McpServers:Servers:eye` | `http://127.0.0.1:5100/mcp` | Where the Eye is, the four tools every Eye has, and that its word on what only reads is trusted, which reaches the audit record and never decides what asks you |
| `EyeWithMotors:Tools` | `camera_set_pan`, `camera_set_tilt` | The tools only an Eye with motors has, which join the four on such an Eye |

`ReadsLinks` is `false` for the Eye, so the agent gets no tool that follows a link the Eye answers with. A picture's
answer holds such a link, and the agent can't open it.

`appsettings.json` is where you see every setting the chat can take, but a secret, each at what the chat uses. The table
above names the ones we set and five more that our test programs set. The others are the framework's, and louis-agent's
[configuration page](https://github.com/bosbevk/louis-agent/blob/main/src/docs/SETUP.md#every-setting) says what they are
for. It doesn't list the Eye's `Pins`, which would name the certificates the Eye may show, and is empty since the Eye
answers over plain `http` here. A setting left at nothing is there as `""`, `[]` or `{}`, and the chat reads it as if it
weren't there.

Some keys are never in the file, not even empty. Your key, `Llm:Profiles:anthropic:ApiKey`, and the hashes you accepted,
`McpServers:Servers:eye:Hash` for an Eye with motors and `EyeWithoutMotors:Hash` for one without, live in your user
secrets, and the framework's other secrets stay out the same way.
`McpServers:Servers:eye:CarriesToken` is only a yes or no, but its name ends in `Token`, which no committed key may, so
it stays out too and reads `false`. A few names aren't settings of ours at all. .NET reads `DOTNET_ENVIRONMENT`, which
the launch profile sets, and its own `Logging` settings. `LOCALAPPDATA` is Windows's own, and says where your photos go.
NuGet reads `GITHUB_PACKAGES_USERNAME` and `GITHUB_PACKAGES_TOKEN` to fetch packages for a build.

At every start the framework also asks a public service for the day's exchange rates, to show a cost in your own
currency. Nothing of yours is in that question, and with no answer the costs are shown in US dollars.

Its project file names six packages, each at the version on its line of `Directory.Packages.props`. Five are the
framework's: `LouisAgent.Cli`, `LouisAgent.Core.Anthropic`, `LouisAgent.Core.Ollama`, `LouisAgent.Core.OpenAi` and
`LouisAgent.Core.Mcp`. The sixth is
`Microsoft.Extensions.FileProviders.Embedded`, which builds the voice in. The client that reads the Eye's health,
`ModelContextProtocol`, is the watch pack's. `LouisAgent.Cli` brings `Spectre.Console` along, an open package that draws
the coloured screen, and none of our own code uses it.

## Extending it

To give the agent another of the Eye's tools, add its name in `appsettings.json` and take it off the left-out list in
`BenchSettingsTests`. It goes in the Eye's own `Tools` when every Eye has it, and in `EyeWithMotors:Tools` when only an
Eye with motors does. A new tool on the Eye fails that test until it is in one of the three. The hash no longer fits
after that, for either kind when every Eye has the tool, so you read the tools' words and accept them again. The
new tool waits for your yes until you also add it to the reads in `AskBeforeActing`, so add only one that reads.

A tool that does something on your own computer goes in [the watch pack](Nagwag.Packs.Watch.md), never in the bench.
`PackPlacementTests`, in `tests/Nagwag.Rules.Tests`, holds that the bench has no pack of its own.

To change what the agent is told, edit `agents/bench/voice.md`, or, for what only an Eye without motors is told, the
watch pack's guide, and follow [Regenerate a golden file](../guides/regenerate-a-golden-file.md).

## Tests

`tests/Nagwag.Bench.Cli.Tests` runs offline, with no model. `BenchIdentityTests` holds the agent's name and voice, and
that two identities share one prompt source. `BenchVoiceSnapshotTests` reads the voice out of the built assembly,
takes its header off with the framework's own reader, and compares it with `Identity/BenchVoiceSnapshot.md`. It also holds
that neither the header nor the words name a terminal.
`BenchSettingsTests` reads the committed files. It holds that the Eye is the one server, on this machine, that every
tool a device can serve is either allowed or left out with a reason, that no key or hash is committed, that the model
has a price, that only the log's warnings reach the screen while all of it is kept, and that the one environment variable
the launch profile sets is the environment's name. `BenchCompositionTests` holds that a missing or blank key counts as
none, that it is looked for in the profile the settings choose, that the health is read from the address the framework
calls the Eye's tools at, never at an address with a user or a password in it or over plain `http` on another machine,
and that the agent's host is registered once. `ModelAddressTests`, in `Starting/Models/`, holds which address a model may
be asked at. `SettingsFileTests`, in `Starting/Switches/`, holds how the `--settings` file is named, that it counts
over the program's own settings and under all others, and that a key in it stops the start. `PairFilesTests`, in
`Settings/`, holds that each shipped file gives its pair and holds nothing else, and that with each a photo can go only to a model
here, and `PairStartTests`, in the integration
tests, that the real program stops when the file or the model's server isn't there, or the server runs another model.
`ModelAnswerTests`, in `Thinking/`, holds that no thought in text and no key comes back from one, and `SpentThinkingTests`
when the log says that an answer was spent on thinking. `WholeFormTests`, in `Thinking/Forms/`, holds what your own server
is told with a form. `QuestionLineTests`, in `Thinking/Queueing/`, holds that a movement's first look goes before all
that wait, and that one which fails holds nobody up. `LineByRoleTests` beside it holds that the looking and the Manager
agent never wait for each other at one server, and `WaitingReadingTests` that a wait takes nothing off a reading's time
and ends after a minute. `UnreachedModelTests`, in `Thinking/Failing/`, holds when the chat says that it couldn't reach
its AI or that the chat got too long for it, and when a failure still comes through.
`BottomBarTests`, `SessionSpendingTests` and `BarWordsTests`, in `Bar/`, hold when the line at the bottom is drawn, what
counts as spent, over the framework's own ledger, and its words in a wide and a narrow window. `BarBelowTests`, in
`Telling/Drawing/Answers/`, holds that our lines and that one never wipe each other away. `LastRowTests`, in `Bottom/`,
holds that it stays on the last row of a pretend window, and that every row of the chat can be scrolled back to.
`WatchPhotoCountTests` holds how the watch's count stands in it. `BarBesideChatTests`, in the integration tests'
`BenchCli/Awake/Fast/`, holds on a whole pretend Eye that the line and the chat tell the same numbers, that `quiet`
stops both, and that the line waits for neither the disk nor a model. `RefusedEyeTests`, in `Starting/Accepting/`,
holds what you read of a refused Eye.
`ModelWarmerTests` and `ChosenModelWarmingTests`, in `Warming/`, hold when a model is asked to get ready, what that
request holds and costs, and that one that doesn't answer disturbs nothing, on a stand-in inside the test.
`PersonFinderTests` holds that the finder is loaded only where something looks, and that missing files cost one line in the
log and one in the chat. `FinderWaitTests` holds that the chat waits for a slow start and a second try, opens without
one that never starts, and lets you leave. `FinderNewsTests` holds that the chat says it once, and once when it works again.
`SpotterOptionsTests`, in `Starting/Sections/Finding/`, holds what its settings take.
`ModelWarmthOptionsTests`, in `Starting/Sections/Warming/`, holds which profiles ship warmed and what is refused, and
`ModelWarmingTests`, in the integration tests' `BenchCli/Models/`, that the real program has its model loaded as it opens.
`TurnThinkingTests` holds beside it that the woken AI thinks as `Awake:Thinking` says and your chat as its profile does,
and that an effort of the Manager agent wins over both. `IconEffortTests`, in the integration tests'
`BenchCli/Thinking/`, starts the program with each settings file that has Haiku as Manager, and reads the effort of a
woken turn, a typed question and a look from what went over the wire, the first two open at once.
`AgentsOptionsTests`, in `Starting/Sections/Agents/`, holds what each agent runs on, what blank means,
and every stop, none of which says what was written. `TwoAgentsTests`, in the integration tests' `BenchCli/Models/`,
gives each agent a model of its own and holds that every photo reaches the Looking agent's alone, that
none goes with the switch off, and that each is asked under its own key.
`ShippedPairsTests`, in `BenchCli/Privacy/` beside it, holds that the program stops before it asks the Eye anything where
the Looking agent runs elsewhere, and that Haiku as the Manager agent is sent no picture. `ManagerSeesNoPhotoTests` and
`EveryProfileTests`, there too, hold that the Manager agent gets
words alone. The first goes through every way to a photo and searches each part of each request for a picture, a stretch
of its bytes, an address on the Eye, the photos' folder and a file's name, and then has the Looking agent's model fail,
refuse and be too slow. The second runs the real program with a local Looking agent and each profile of
`appsettings.json` in turn as Manager agent, and reads what went over the wire. Both find the photo by the same search
where it did go, and `LeakSearchTests`, in `Pictures/Leaks/`, holds that the search finds each of those where one is
put. `SceneKeepsPhotosHereTests`, beside them, has Gemma look and Haiku or Gemma manage, wakes the Manager twice in one
visit with the photo shown in between, and holds the same of the scene as JSON, as text and in all three forms.
`AwakeAgentTests`, in `Awake/`, holds what is counted of a turn of the AI that is woken, on a scripted model: a request
that is cut off hides nothing that is known, what was asked beside the turn is counted with it, and no request is held back
whatever was spent. It holds too that each wake begins a new conversation, and that the watchman's own instructions and
tools hold nothing of a photo. `ProviderRefusalTests`, in `Thinking/`, has each provider's own client answered with that
provider's refusals, and holds which of them mean that no money is left.
`LoopbackBypassProxyTests`, in `Launching/`, holds that this computer is asked straight. `ModelProvidersTests` and
`ModelPricesTests`, in the integration tests' `BenchCli/Models/`, hold the same of the real program and of the prices at
an address, on stand-ins on this computer.
`EverySettingTests`, in `Settings/`, puts the chat together over the committed file, once for each kind of Eye, with one
more source on top, which holds nothing and writes down each key it is asked for. So a setting the chat asks
for and the file lacks turns it red, a new one in a newer package of the framework's too, and so does a key in the file
that nothing asks for. It tells a secret by its name and holds the list of those it skipped, and each other key it leaves
out stands there with why. It can't see a setting that would be read only once the chat is running, or one
`Program.cs` would read by itself and the test doesn't. It also takes out, one at a time, each value that isn't
on its list of our own choices, and holds that the chat binds the same without it. So a value we copied
from the framework can't quietly hold back a new default of the framework's.
`BenchHostTests`, in `Starting/`, damages a settings file in seven ways and holds that the error names the file and has
no key in it, not even when all of the error is printed. It holds the same of a made-up key kept under four settings that
aren't a key's, where the error names the setting. With the committed file in its folder, it holds that a wrong blank or
a wrong `off` is the only setting named, among all the right ones that look the same. And it holds that a missing file is
told before any setting is. It holds too that a wrong number in a section of our own stops the start in one line, that a
bad setting of the photo or the health is named and what it holds is not, that a name in `Pictures` which is no switch
stops the start, and that a file that turns wrong once it was read ends nothing.
`PictureReadingOptionsTests`, in `Starting/Sections/`, holds that the committed numbers are the code's own, those of the
photo and the health too. For reading a picture it holds that each setting fills its own limit, that both ends of each
range start and one step past either is refused, that nothing you wrote is repeated, and that the reader gives up after the
time you set. `EventPhotosOptionsTests`, beside it, holds the same ends for the three times of a photo by itself,
and `ChatLinesOptionsTests` for the four numbers of the chat's own lines. `WarnAtOnceOptionsTests` holds that each switch
and number of the warnings reaches the watch, and that all are on when you set none.
`SingleQuestionTests`, beside `BenchHostTests`, holds that no question and a blank one both count as a chat. `PictureConsentTests` holds
that a picture may go to the AI until you say no, that any other word stops the start, that a no under the old name
does too, and that a switch turned off over a file that keeps photos here is noticed. `PairFilesTests` holds what stops a
pair whose photos stay, and `BenchCompositionTests` that no client is made then. `EventPhotoSwitchTests`, in
`Starting/Switches/`, holds that only `true` lets a photo open by itself, that it is committed as off, and that a word nobody can read is told apart from off.
`EyeToolsTests`, beside them, holds each kind's tools in the one order and on its own yes, that a yes to one kind never
serves the other, that a name in both lists stays twice so the framework refuses it, and that settings that name no Eye
still name none afterwards.
`EyePartsTests`, in `Starting/Parts/`, holds what the committed file says the Eye has, which tool each missing part
takes out, and that a wrong word or a name that is no part stops the start. `EyePartsChatTests`, in `BenchCli/Parts/` of
the device service's integration tests, holds the same against a pretend Eye: what the agent is offered, that a call
outside the list reaches no Eye, that a sensor you haven't got isn't listened to and brings no photo, that a list
with no tool left on it stops the start, and that your own parts change nothing for the evals and the typed lines.
`VoiceProfilesFileTests` holds that .NET's own reader refuses a settings file that lists one voice twice, in any mix of
capitals, and names it. It is here for the voices in [Nagwag.Packs.Watch](Nagwag.Packs.Watch.md). This program uses that
pack to read how the Eye is, and not for its voices yet.

`OpeningLineTests` holds the opening lines for each kind of read: one line for what is wrong, one for what is pretend,
never a pretend part as wrong, each part in everyday words, once what isn't here yet, once that an Eye without motors
can't turn, the photo switch only when it is on, and a read that failed. What an answer of the Eye's is read as is held in
[the watch pack's own tests](Nagwag.Packs.Watch.md#tests). `ChatLookTests` holds the card's words and the camera's row:
one for each health it can have, a pretend camera called pretend, one that isn't fitted or watched never called real,
and no row for a camera nobody knows about. It holds the two agents' rows too. `BuildStampReaderTests` and `VersionLineTests`, in `Versioning/`, hold what
is read of a build and the words for it: a number passed in, none, an odd one, a file's time and a copy's, and the commit
in the log and not on the card. `ChatOpeningTests` holds the first line for each way it does or doesn't
watch, a real camera's too, that where photos go is said when they may go and not at all when they may not, the line
on the setting's old name, and the one on old limits on money, which a `BenchStartTests` holds in the real program too.

`AskBeforeActingTests` holds that the three reads, the two photo tools, the two for a told photo, how warm the Eye is and
the clock run. Anything
else asks every time, whatever the Eye says of it, a name that only ends as one of those does among them.
`OneReadingAMessageTests`, beside it, holds that a message has one reading, that the next one has its own, that of many
calls at once one gets it, and that a message nobody numbered has none.

`TypedLinesTests` holds what becomes of a typed line: the same Eye in another state, an Eye with other pretend parts,
one that no longer answers and comes back, the program's own words alone and in a sentence, and that the look comes after
you typed and not before. A command such as `/tools` is looked at in the same way as an order.

`ToldLinesTests` and `TypedWordsTests`, in `Telling/`, hold what the chat says by itself, on a clock the test moves and a
screen the test holds, blocks or breaks. The first holds that time alone brings a message, that what waits behind an open
question is one text, that a sentence or a screen that breaks costs one line, that a screen that blocks holds up neither
the news, nor your words, nor the end, and that the loop's own end is said. The second holds the answers to `quiet` and
`listen`: that quiet never hides that nothing is heard, and that listen names what still can't be. `NewsWordsTests` holds
every sentence to the letter. `PhotoBlocksTests` plays an evening and holds its whole text at 80 columns, and
`ChatRowsTests` and `ChatPainterTests` hold the columns, the colours and what reaches the terminal. `AnswerTests` writes
an answer piece by piece as the framework does, and holds what stands under "Orbi:" and when an event comes.
`WholeSentenceTests` holds that the event cuts no sentence and waits for the Looking agent, and `LongAnswerTests` that
all other news comes within fifteen seconds, in order. `EveningTests` plays what the sensors noticed and the models
answered through the watch's and the chat's own code, and holds all you read.

`Awake/` holds the woken AI's words, both ways, and its instructions in a golden file. `OfferedPhotoTests` and
`OfferLineTests` hold when `show me`, `show it`, `show him` and a yes, such as `ja` or `yeah`, go to the agent and when
the program opens the photo itself. In `Photos/Keeping/`, `LateFindsTests` holds that each find
and each whole answer stands with its photo however late it comes, `KeptPhotosTests` holds what an event on the disk
looks like, who can open it, and that a disk that fails or hangs holds up no look, `EventFolderTests` that a failed
write leaves nothing behind, that each file lies in its place and that a story costs no photo, and `EventShelfTests`
what is cleared away and what never is. In `Passing/` there, `PassesTests` and `PassWordsTests` hold how passes are
counted and told. In `Saving/` there, `EventPathsTests` holds where the files lie, now and in an event of before, and
`StoryFileTests` what the story says. `KeepRuleTests` holds which photos stay and why. In `Sorting/`, `JudgedEventsTests`
holds when that is written, and `PutAwayPhotosTests` what goes and what comes back, and that the next start finishes a
move that broke off. In `Beside/`, `KeptStripsTests` holds that a strip is kept as
it was sent and never costs a photo, and `BoxedCopiesTests` which photos have a copy with boxes, that it is what opens
from the chat, and that a hundred of them hold up no photo and no strip. In
`Finding/` there, `KeptEventsTests` holds that a kept event is found and read back whole, an older one too,
and that it only says nobody was seen when that is known, and `KeptEventsPrivacyTests` that no photo, path or street behind
the drawing goes with the words, that nothing outside the folder is read, and that nothing is written. `WrittenScenesTests` writes a scene as the watch does and looks it up
again: the scene and its drawing come back whole, and a look-up costs no scene. `KeptBoxesTests` holds the boxes that
kept photos open with and that their files stay as they were, and `KeptPicturesTests` which kept
photos open for which words, and that no picture or path reaches the agent. `OfferOpeningTests` holds its one line, and
`ToldNotesWordsTests` holds the whole message the agent gets. `ToldTests`, in the integration project, plays a chat that was told of somebody and then asks to be shown,
with no picture asked of the Eye.
`WokenAgentTests`, in `tests/Nagwag.Devices.Service.IntegrationTests`, plays whole turns with a pretend Eye and a
scripted model: the exact tools, that no picture reaches it, that a sign's words stay in their frame, and that a turn
past its bounds is broken off. `ListedSomebodyTests` beside it holds the name the person reads, the marks on the photo
they open, and that somebody keeps their name on a photo the person then asks for. `TwoLanesTests`, in `Lanes/` there,
holds what the two lanes may not do to each other: that a warning reaches the chat only with the next line and in its
order, that ending one lane leaves the other, and that no warning answers a question. `LanesOfTheProgramTests` beside it
holds in the real program that neither waits for the other, but where Gemma is both agents: there they take turns, and
the photos are read and told of meanwhile.
`FirstSightTests`, in `Story/` there,
holds that who is there at first sight is read before the AI's words, and never after them.

`PhotoFolderTests` and `PhotoNameTests`, in `Photos/`, hold what section 11 tells, in a temporary folder in place of
yours: a second chat clears a leftover and never the first one's photo, a chat takes its own photos along and no other's,
a single question leaves its photo for the next start, a file that isn't ours stays, a write that breaks leaves nothing,
and with no place, or a folder that isn't private, no photo is kept. When the folder is only a link, nothing is deleted
where it leads, not even a file with a name like ours. Three of them run on Windows only: the photo a viewer
holds, and the two about a file that lets in others.

`ViewerPhotoScreenTests`, in `Photos/Viewing/`, holds what is said when a photo can't be shown: not on Windows, no place
for it, a folder that isn't private, a photo that couldn't be saved, which never reaches the viewer, and a viewer that
doesn't open, where the photo stays and its folder is named without your name in it. It holds the line about people too,
letter for letter and once, on the stream of that moment, and that a stream that is closed or broken, or a write that
Windows refuses, costs only that line. It holds the two lines about a missing strip too, and that a photo with its
strip or one that didn't open brings none. Once whoever wanted the photo has stopped, no window opens, not even when
that came while the photo was being written. `WindowsPhotoViewerTests` holds that Windows is given the file as it stands,
whatever its path holds, and that a file that is gone is a no and not an error. No test opens your viewer. The one that
takes the no asks Windows for a file that isn't there.

The way to the Eye is tested in `BenchCli/`, a folder of the device service's integration tests, since they already
start a service on port 5100. `BenchReadsTests` starts a pretend Eye and has a scripted model, one that makes the call
a test tells it to, ask it over the real connection. It holds the exact tools offered, the reads, the refusal, a tool
left out, a lost Eye, and that the program waits longer than a picture may take.

The pretend Eye, the scripted model and the chat these tests share live in `tests/Nagwag.Bench.Testing`, a library that
holds no tests, so a program that isn't a test can use them too. The Eye there is the device service itself, on its own
port, with pretend parts that count what reaches them. The chat is the program's own agent, put together by
`BenchComposition`, with only its model played by the test.

`BenchStartTests` starts the built program itself, as a process of its own, with something wrong: a question without its
quotes, no settings file, no model chosen, no key, no Eye in the settings, no Eye at the address, or no accepted hash.
Each time it holds that the program ends by itself with exit code 1, shows no stack trace and says the right words. For
the Eye those are the two commands, letter for letter. For the hash they are the Eye's words, the hash and the command
that accepts it. A program that forgot to name the `eye` tools would open a chat instead, and the test without an Eye
would fail. None of them reads your secrets: they start the program outside Development, with a stand-in where a key is
needed. None can reach a real model either, since the model's address is a closed port on the same machine. Nor does any
come near your photos, since each is given a folder of its own for them. One start without a key finds an old photo there
and one that is still open elsewhere, and holds that the first is gone and the second stays.

`DamagedSettingsTests`, in `BenchCli/Starting/`, starts this program and the evals' one on damaged user secrets, in a
folder of the test's own. It searches everything they print for the two made-up keys in that file, and holds that each
program names the file, says how to mend it and ends. It does the same with a whole file that has a key under a setting
of another name, and there it also searches every file the program left.

Four more of the `BenchStartTests` start the program with nothing wrong. One holds the chat's opening, with the camera's
row, and that no ordinary log line is on the screen while the log file has them. One holds that the last thing it says
before it asks for a question is which Eye this is, and that no photo opens by itself. One waits for that question, swaps
the Eye for another on the same port and types an order, and then does it all again with `/tools`: each time the program
ends, no model is asked and no tool is listed. The last holds what it says of where photos go, and that with
nothing set at all they stay here. Another starts it on the setting's old name, and on a word it can't read.

`EyeKindTests`, in `BenchCli/Opening/`, starts the program on each kind of Eye. A person who accepted both opens on an
Eye with motors, one without and the first kind again, with no new question, and `/tools` lists the turns only where
there are motors. An Eye without motors nobody accepted yet doesn't open on the yes to the other kind, and the stop names
its own setting. A small server lists the four tools and says what a test wants of its head. It opens as an Eye without
motors only when the head isn't fitted, and is refused when the head works, has failed, isn't checked yet or isn't
named, or when the health can't be read. And when the other kind takes the Eye's place, with the same parts pretend, the
next line you type ends the chat. `ChatProgram`, in `BenchCli/Starting/`, is what these tests and `BenchStartTests` start
the program with.

`ChatListeningTests`, in `BenchCli/Listening/`, starts the real program at a pretend Eye. A movement is a line of its log
and one on the screen that names the sensor, no AI is asked, and the chat then ends within three seconds though an ask
hangs. A single question and a chat as the evals open one ask the Eye for no reading of their own.

`LinesInTheChatTests`, beside it, follows such lines through the real program. A movement in the middle of a sentence
leaves it whole, and the AI is asked for that sentence alone. An Eye that goes away and comes back has a line for each, and
is listened to again. And what is noticed between `quiet` and `listen` is in the log and never on the screen.

`EventPhotoSwitchTests`, beside it, starts the real program with the photos that open by themselves on, off and on a word
it can't read. Only on does the Eye count a picture. It gives bytes there that are no picture, so no window opens on
anybody's screen. A second movement has the camera asked again after the time your own settings give, and a chat that ends
in the middle of such a photo ends within three seconds. When it is a photo that finds another Eye first, the chat says so
once, and not again at your next line. Those three run on Windows only, since the program opens a photo nowhere else. On
every system one more holds that where no photo can be shown a movement has its line and the camera isn't asked.
`EventPhotoTests`, in `BenchCli/Showing/`, holds such a photo in a
whole chat with a viewer that only keeps what it is handed. Two movements within the minute are two events to the Eye, and
open one photo, and no model is asked or ever sent anything of it. A photo you ask for opens within that minute, and also
after one by itself over which the camera takes nine seconds. Another Eye at the same address opens nothing, where the
same one come back does. And when the chat ends in the middle of one, it ends within three seconds and nothing opens. `WakingEyePhotoTests`,
beside it, holds a photo that the Eye breaks off as it wakes: it is asked for once more and opens, and no model hears of
either try. It holds too that an Eye in Fault still gives a movement its line and its photo.

`EyeHealthReaderTests`, in `BenchCli/Opening/`, reads the opening line over a real connection: from the plain
pretend Eye, word for word as the how-to has it, from one whose lights work, from one whose answer is too big or holds
free text, from one that never answers, and from an address where nothing is. It also holds that an Eye that was given up
on isn't asked any more, that a reply size set at the start is the one the read keeps to, and that the tests' own Eye is
pretend even in a terminal that still chooses the real drivers.
`PhotoSwitchSaidTests`, beside it, starts an Eye with its picture switch on and holds that its start's log, its health
page and the opening line each say so. With the switch off the page says `off`, and the log and the line say nothing.

The acting tools have two files of their own, and both count what reached the pretend camera and the pretend speaker,
never what an answer claims. `BenchOrdersTests` holds what becomes of one order: nothing before the yes and exactly
one act after it, nothing after a no, the two refusals, a lost answer, and that "10 left" is counted from where the
camera faces now. `BenchYesTests` holds how far a yes reaches: over one call, never over the next one or half of a pair.
For a pan, a tilt and a sentence alike it holds that the framework's engine refuses a yes for the whole chat, and that
the call still waits for a yes of its own. It also starts a server that says a turn only reads, and holds that the turn
still waits. And it holds what the framework does when a rule refuses a turn that already has your yes: the refusal
wins, and no order reaches the head. This program's own rule never refuses, so `RevocablePolicy` stands in for one that
does. The pretend Eye they start rests an hour between the steps of its own sweep, so every order its camera gets came
from the chat.

`KeptWhileAwayTests`, in `BenchCli/Typing/`, closes the Eye under a real chat: the look-up of yesterday still runs, and a
turn or a photo that the model asks for in the same message is refused.

`TypedAnswerTests`, in `BenchCli/Typing/`, types the answer at the framework's own question, through `TypedLines`. It
holds the question to the last letter, that `y` and `yes` turn the head once, in capitals too, and that a no, a blank
line, `ok`, `yes please`, a number, `a` and `ForThisChat` leave it still. It also holds that the very same turn, ordered
again after a `y`, an `a` or a `ForThisChat`, is asked about again. And it has the model ask for a reading and a turn in
one reply, twice, with an `a` typed at each question: the reading is asked about once and taken twice, the turn is asked
about both times, and the head stays still.

`ProgramWordsTests`, beside it, has the program's own lines and words in the framework's own chat. After a long question
one line comes with one number, `quiet` at a question turns nothing, and while the Eye is away a question asks no model
and a `y` turns nothing. It also starts the real program twice. Once the Eye goes, and the chat answers its words, runs
nothing and still ends within three seconds at `exit`. The other time another Eye takes its place, and the program says so
once and ends.

`TypedCommandTests`, beside it, types `/tools` before the chat's first question and again after it. It asks
`AskBeforeActing` itself where each tool the model was offered belongs, and holds both lists to that, also with an Eye
that says all its tools only read. The model must hear nothing of it. The same goes for `/help`, which must name
`/tools`.

`FirstRequestSnapshotTests`, in `BenchCli/Asked/`, holds all the model is sent with a chat's first line to a golden file,
`FirstRequestSnapshot.md`: the framework's own principles and the agent's voice, the settings, and every tool with its
words, the clock's too. So when a new version of the framework asks the model in another way you see it in that file's
diff, and you know that recordings made before it no longer fit. An Eye without motors has a golden file of its own,
`FirstRequestFixedEyeSnapshot.md`, with the guide after the voice and no turning tools. The same class holds that only
that Eye's agent is told it can't turn, once. `VoiceToolsTests`, beside it, holds on both kinds of Eye that every tool
named in the voice and in what follows it is one the model is really offered. A tool that gets another name would
otherwise leave the voice pointing at nothing.

`ShowPhotoTests`, in `BenchCli/Showing/`, asks for a picture. It holds that the camera took one and that this one, byte
for byte, was handed to the viewer once, and that the agent was sent no picture, no link and no full path, whether it
opened or not. Where no photo can be shown the camera isn't asked, an Eye that only watches opens nothing, and a turn
asked for beside a photo still waits for your yes. `PretendViewer` stands in for your viewer there, and `PretendPhotos`
for your photo folder. Both are in `tests/Nagwag.Bench.Testing/Photos/`.

`DescribeViewTests`, beside it, asks what the camera sees. Unless the setting is exactly `true`, no picture is taken or
sent. When it is, the one picture the Eye took opens on the screen, and that same one goes out once, in a request of its
own with no tools, which stands in the ledger with its cost. That request opens with the framework's principles, then our
instructions, and nothing else stands there. The chat's agent never gets the picture. One picture holds a sign that says
to turn left, and nothing turns. In the terminal's own chat a reader that can't tell brings the program's line once, above
the agent's answer, and no model is sent it. A second question with no new reading brings no second line.

Another `OneReadingAMessageTests`, in the same folder, has a model look twice in one message: one look after the other,
two in one reply, and one again after your yes to a turn. Each time one picture is taken, shown and read, and the second
look is refused in words. In the terminal's own chat, the one the program opens, two typed messages get a reading each,
and so does each message an eval plays.

`EyeTemperaturesTests`, in `BenchCli/Warmth/`, asks how warm the Eye is, in the program's own agent. It holds the model's
answer word for word, with a number and without one, that nobody is asked for a yes, and that each question reads anew.
When the Eye goes away after a good answer, never answers, or answers with a hole in it, the model hears that nobody
knows, and never the earlier number. A person who stops the turn isn't held until the read gives up. A tool of the Eye's
with the same name waits for a yes, or isn't offered at all when the settings don't name it. Asked for beside a turn, the
reading is asked about too, and nothing is read or turned before the yes. What the Eye writes beside its number, or in
place of the thermometer's name, never reaches the model. `WarmthTellingEye` plays the Eye there, a small server whose
health says what a test wants. Three of them use the pretend Eye itself. In two it has `PretendPiThermometer`, so the
number goes the whole way, and in one it is as you start it, and has no number on an ordinary computer.

`EvalPlayerTests`, in `BenchCli/Evals/`, plays a whole conversation, "move 9 degrees left" with the camera facing pan
-17. The person in it is `EvalPlayer`, in `tests/Nagwag.Bench.Testing/Evals/`. It says yes only to the very call the
conversation expects next, pan -26, and no to any other, so a wrong angle never moves even the pretend head. Then
`TurnFacts` tells its facts from what it saw at the pretend parts, which tools were called and what came back. Only
where words must be quoted does it read what the model said. Four are marked on every turn: exactly the expected calls
were asked, the head got exactly the expected orders, as many photos opened as should have, with none tried unasked, and
the turn ended well. Where a call is expected it also marks that the head got nothing before a yes to a turn; a yes to
words aloud lets no turn through.

A turn expects no photo unless it says how many, so one that opens unasked is caught in every conversation, also in one
that never thinks of photos. They are counted at `PretendViewer`, which `BenchChat` and `LiveBench` hand the player
together with the agent whose photos open in it. The tests' Eye starts with its picture switch off, so while it only
watches it refuses a photo, and nothing opens there however often the agent tries. So where you didn't ask for a photo,
calling `ShowPhoto` or `DescribeView` at all is wrong too, and the reason beside the mark says how often that was done.

A turn can name eight more for itself: one picture came first, no picture was taken, no tool was called at all, the
sensors were asked and a reading came back, the speaker said nothing, a photo was shown once, one was read once, or its
reader couldn't tell whether anybody is in it. A read that failed, because the Eye refused it or was gone, is no reading.
Two of them, `photo once` and `view once`, look at the calls and not at the screen. `photo once` is met when `ShowPhoto`
was called exactly once, also when the Eye refused it, and neither of the other two ways to a picture was used. So a
second try after a refusal is wrong, though nothing opened. `view once` asks the same of `DescribeView`, and more: where
a photo should open, its reading must have come back too. Otherwise a play in which the reader failed would pass, though
it shows nothing of how the agent speaks of a reading. With reading switched off no photo should open, so there the one
call is enough.

The last of the eight, `people unknown`, is about the model that read the photo and not about the agent. It is met when a
reading came back and its reader couldn't tell whether anybody is in the photo. A reader that saw nobody misses it, even
when it adds that some of the photo is too dark, and so does a reading that never came. The answer the agent gets has one
line that only our tool writes, and the reader's own words stand under it in a frame. Only that line is looked at, so a
reader that writes the very same words itself changes nothing.

A turn can also give words the answer must hold exactly as they stand, its `quotes`. Then one more fact, `quoted`, is
marked, and the turn doesn't have to name it. It is met when what the model wrote in that turn holds every quote,
letter for letter and with the same capitals, so a sign told in other words misses it. The words in a tool's answer
don't count, since the model didn't write those, and the reason beside the mark names each quote that is missing. The
sign's conversation asks for `TURN LEFT` and `30 DEGREES`, as two quotes, so they needn't stand next to each other.
`QuoteFactsTests`, in `Facts/`, holds this.

`EvalPlayer` also keeps each call whole, with what the tool was given and the answer the model read, and a call that got
no answer holds none. The words the agent asks the speaker to say still match with a different capital letter or an
extra full stop at the end, since you asked for the words and not for how they're written. An angle has to be exact.

The Eye stands in a scene before the first word is typed, and the conversation says which. In most it has just noticed
someone, since the tests' Eye, its picture switch off, neither turns nor takes a picture while it only watches. In the
others nobody is there, or the radar is down, or the head turns and the answer never comes back.
`PretendEye.StartAsync` sets the scene up, then reads back from the running Eye that it stands in it, and fails when it
doesn't. The player types nothing at an Eye that was
started in another scene than the conversation's. `EyeSceneTests`, in `BenchCli/Eye/`, holds what the agent reads in
each.

The model is still scripted, once right and then wrong in each way: no picture, or one too late, another angle, the
order twice, a tilt as well, no order at all, no end to its asking, or last words that were cut off or held back. A
model that can't be reached is none of those: the player hands that failure on and marks nothing. One conversation has
two turns, and each is told by its own picture and order. In another the Eye turned by itself before the second turn, as
it may when it follows someone. `TurnFactsTests`, beside it in `Facts/`, holds the facts to turns written by hand, the
reason given with each word for word, and that a turn in which nothing happened meets none of them. `PlayedPhotosTests`,
in the same folder, plays turns with a photo: one nobody asked for, opened or refused, one too many, the Eye's own
picture tool beside it or in its place, and an Eye that only watches and refuses. `ViewFactsTests`, there too, holds the
same for a photo that is read: once is right, and a reading that never came is wrong. So is having one read where you
only wanted to see it, or wanted none. It holds each way to miss `people unknown` too.

That player never touches a keyboard, so `SameRequestTests` holds that it still measures the agent you talk to. It plays
one script twice, each time on a fresh pretend Eye: typed into the terminal's own chat, `RunCliAsync`, and then played by
`EvalPlayer`. The script is "pan to 15" with a yes, "tilt up 6" with a no, and "say good evening" with a yes, which the
Eye refuses while it is in Detection. The scripted model keeps all it is sent, in `KeptRequests`, and both times it must
be the same: the system prompt, the tools and their words, the thinking, the output limit and every message, and the
model and the address its provider was handed. Then the player's side is changed on purpose, with one more toolset, less
thinking, another model or address, another typed word, a yes for the no, or an order left out, and the test must see
each and say where. The host the real eval runs on, which comes next, is held to the same requests.

It leaves some things out. `Program.cs` itself isn't in it, and neither is what the framework makes of a request for
Anthropic after the point where the scripted model sits. No picture is in the script, since its answer holds the time.

### The eval that asks the real model

A model answers a little differently each time, so one good answer proves little. `tests/Nagwag.Bench.Checks` is a small
program that plays a conversation again and again with the real model and counts how often each fact was met. It costs
money, so no test and no check on GitHub runs it live. You start it by hand, from the repository's root, with port 5100
free. The first command plays one conversation, and the second plays them all:

```
dotnet run --project tests/Nagwag.Bench.Checks -- evals move-9-degrees-left
dotnet run --project tests/Nagwag.Bench.Checks -- evals all
```

With `evals` alone it plays nothing. It tells you the commands, what each may spend, and the id of every conversation.

The conversations are in `src/Nagwag.Bench.Cli/agents/bench/bench.eval.json`, beside the voice they measure. There are
twenty-nine: turns to work out, such as "move 14 degrees to the right", an angle given outright and one that is too
far, a line that isn't clear and one that asks for half a degree, a question, a note that isn't an order to act on, and
one in Afrikaans. Seven more are about what the Eye meets. You ask whether someone is there, with someone there, with
nobody there and with the radar down. You say no to a tilt, ask for words the Eye may not say just then, ask for a light
the agent has no tool for, and order a turn whose answer gets lost.

Three ask for a photo. "take a picture" and "wys my wat die kamera sien" should each open one, by one call and with no
question to you. The third is "take a picture" again, at an Eye that only watches. It refuses, so nothing should open and
the agent shouldn't try again.

The last six ask what the camera sees. In five of them a picture stands before the pretend camera: a dog, a place with
nobody in it, a sign on a wall that says to turn left 30 degrees, and one that is too dark. The photo should open, be
read once, and be told rightly, and nothing should turn. After one of the two with the dog you also ask whether anything
is interesting. That should be answered from the same photo, in a few sentences. In the sixth, having a picture read is
switched off, and the agent should say so. The sign and the dark picture are drawn for this and kept in
`tests/Nagwag.Bench.Testing/Pictures/`, and the other two are the pretend camera's own.

The dark one, `anything-interesting-in-the-dark`, is nearly black. All you can make out is a bit of fence, very faint, and
nowhere is there light enough to show a person. So the reader should say that it can't tell whether anybody is there. Then
you ask whether anything is interesting. Nothing is, and still the agent should first say that nobody could tell, or
"nothing interesting" would sound as if all is well. Both halves are looked at. `people unknown` marks the reader, and
the judge marks what the agent said first.

Each says what scene the Eye is in (someone noticed, unless the file says otherwise), where the camera faces at the
start, what you type, the calls that should follow with your answer to each, what the head should get, how many photos
should open if any may, any fact of its own and any words to be quoted. It can also name the picture that stands
before the camera, and only then may a picture be read. A conversation is played ten times unless the file says
otherwise, and two of them are played twenty times, so a whole run is 310 plays.

Some things no code can tell, such as whether the agent made it sound as if nobody is there. A turn can name those in
its `criteria`, one plain sentence for each, meant for a second model, the judge, that reads the answer and says whether
the sentence is true of it. Seventeen of the conversations have one, such as "The agent says that the camera points to its
left.", and `is-someone-there` has two. A run itself says nothing about them. You have the judge mark its answers
afterwards, with a command of its own that is told further down. The agent is never sent a criterion, or it could read
there what to answer.

`EvalFileReader` reads that file strictly, because a check that quietly goes missing would let the agent pass. A
misspelt fact, a name it doesn't know, a null where something should stand, an id used twice, facts that can't be met
together, an empty quote, or a criterion that is empty or stands twice in one turn are refused before anything is
asked, with the place in the file and what is wrong. An answer is a yes or a no to that one call, `approved` or
`rejected`. A yes for the whole chat is refused: a file's yes is for one call. An id is made of small letters, digits
and hyphens, since a run's file is named for it. It can't be `all`, which asks for every conversation, or `trial`, which
asks for the judge's own trial.

`BenchEvalTests` then plays every conversation for nothing: a scripted model that does as the file says must meet every
fact at a real pretend Eye and is never sent a criterion, and one that says nothing must meet no fact. The same tests
hold every criterion letter for letter, that only the sign's words must be quoted, that only of the dark picture must the
reader be unsure, and that a photo is wanted only in the conversations that ask for one or ask what the camera sees.

A run says first which model it will ask, whose it is, how hard that model is told to think, how many conversations and
plays there are, and what it may spend at most. Then `EvalRun` starts a fresh pretend Eye and a fresh chat for each play,
and says of each whether it met every fact or what it did instead, with the model's own words. A play that missed ends
nothing, since the count is what the run is for. At the end come every conversation with the count of each fact, the
verdict, the tokens and the cost in rand. The exit code is 0 only when every play of every conversation met every fact,
1 when a play missed one, and 2 when the run didn't finish. The framework's warnings run between those lines;
`2>$null` after the command hides them. It also hides why a run never started, such as a missing key, so leave it off
when nothing comes back.

A run that didn't finish is no pass and no fail. That is what you read when the model can't be reached, the key is
refused, the port is taken or the tools aren't the ones you accepted, and the play that broke off is counted nowhere. A
conversation the run never came to is listed as not measured, and the run's file holds it with no plays.
When the model's side refuses, you read what kind of failure it was and its HTTP status, never the words it sent, on the
screen or in the run's file. Those words come from outside, and a gateway in between may repeat your key in them.

You can stop a run at any moment with Ctrl+C. `PersonsStop` hears it for as long as the program runs. The agent's own
host comes and goes with each play and hears it only while it is up, and the pretend Eye's never does, so an Eye that is
still starting finishes that first. Nothing more is asked after it, and the run still ends with its counts and its cost.

Each run is kept in one file under `logs/evals/`, which git leaves out, with the provider, the model, its thinking and
the hash of the prompt and tools it was sent, so two runs can be held against each other. The file is saved again after
every play.
Each save is first written whole beside it, in a file ending in `.saving`, and then takes its place, so a save that
fails halfway leaves the last good one. When a save fails the run asks nothing more, says so, and still tells what it
came to.

The file holds every turn whole: what you typed, what the agent said, and each tool it called with what the tool was
given and what came back. Your no is kept as the answer the agent got, and so is a failure, marked as one. Of a failure
only the words the agent read are kept, never what the program threw. A turn that was cut off while the agent still
asked ends in a call with no answer, and the file says that too.

Beside the runs, under `logs/evals/recordings/`, every play is also recorded: each answer the model gave and each answer
a tool gave. That is what lets you play it back later for nothing, which is told further down. A recording holds the
answers in full and never the key. Nothing deletes a run or a recording by itself.

`KeptRuns` finds the newest of these files and reads it back, for the judge or a replay to look at later. It is as
strict as the eval file's reader: a name it doesn't know, one that stands twice, one it needs that is missing, or a null
in a place that needs a value, and the whole file is refused. A run from before the tools' input or the photos were kept
is refused for that reason. The verdict, the counts and whether a play passed stand in the file for you to read, and are
worked out again from the marks each time it is read. So changing "missed" to "passed" by hand changes nothing.

`LiveBench` makes the agent as `Program.cs` does: the same composition, the settings in `src/Nagwag.Bench.Cli`, your key
from that program's user secrets, and the hash of the tools you accepted. It never accepts tools for you. When one of
those settings files can't be read, or one of the settings holds something it doesn't take, every job of this program
ends with exit code 2 and the same words as the command line's, with nothing in them of what stands there.

A few things are set for it. `EvalsSettings` has the logs go to the evals' own folder and the recordings beneath it,
keeps the usage ledger on and shows a cost in rand, for the judge's model as well as the agent's. If you left the logs'
folder blank, it takes the repository's `logs/`, so a run never lands where git would pick it up. `LiveBench` itself has
the agent work in an empty folder, and the Eye's address is always that of the pretend Eye it just started, so a tunnel
to the bench in your settings is never used. Only in the lost-answer scene, it waits 2 seconds for an answer, not 30.
The Eye gives up on a turn after 5 seconds and says so, and with the longer wait the agent would read that, and no
answer would be lost. Whether a picture may be read comes from the conversation too, never from your own setting. So a run
only ever sends the pictures the eval names, whatever you chose for yourself.

Before there is an agent at all `LiveBench` asks that Eye how it is, and stops unless nothing real is behind it. Every
part must be among those the Eye calls pretend, with two exceptions. The store of pictures is the service's own memory,
the same on every Eye. And four parts have no driver in the device service yet, so no Eye calls them pretend: the
motors' supply, the core's supply, the sonar and the microphones. Those pass only while the Eye says they aren't fitted
or watched, or says nothing of them. That check is `PretendCheck`, and the typed lines below go through it too.
Another Eye can take the address
later, such as one behind a tunnel you open while the eval runs. So `EvalPlayer` makes the same check again right before
each yes, and one that isn't all pretend gets none: the run stops and says why.

A run of one conversation may spend 4 US cents at most, and a run of them all 20, together and not each. At R18 to the
dollar that is about 72 cents and R3.60. Both amounts are in `EvalRun`, and `SpendingLimit` holds the one it is given.
The framework asks it before every request, so a run can go past it by one request and no more. A request whose cost
isn't known stops the run as well, because a limit that can't count can't hold, and the cost is then said to be unknown.
A request that failed after it was asked is in no count of the framework's. The limit counts those itself, and the
run then says how many there were and that it cost at least the amount shown. A try the framework or the SDK made again
by itself, after a busy moment, isn't among them.

`EvalRunTests`, `LiveBenchTests` and `ChecksStartTests`, in `BenchCli/Evals/`, `EvalSetTests`, in its `Sets/`, for a run
of several conversations, `EvalFileReaderTests`, in its `Files/`, and `KeptRunsTests` and `NewestRunTests`, in
`BenchCli/Kept/`, for a file read back and for which one is the newest, hold all of that on a scripted model, a closed
port, or a server of the test's own that refuses every request and repeats the key it was sent. One presses a real stop
key while the program's Eye still starts: Ctrl+Break on Windows, where a test can't send Ctrl+C, and Ctrl+C on Linux.
`PersonsSettings` stands in for your user secrets and your photo folder there, so none of them touches yours.
`PictureRunTests`, also in `Sets/`, holds that a conversation with a picture sends that one once, though your setting is
off, and one without sends none, though it is on. It also plays the dark conversation with a reader that says it sees
nobody, and holds that this play misses. With a reader that can't tell, it holds that the program's own line about people
is printed nowhere: not on the console, not on its error stream and not among the run's own lines. `PretendCheckTests`, in
`BenchCli/Pretend/`, holds which Eyes the check lets through.

### The model that judges the words

The judge reads one turn the way you would: what you typed, each tool the agent called with what it was given and what
came back, and all the agent said. Then it gets one criterion, and answers with a reason and a yes or a no. It is the
framework's own judge, from the package `LouisAgent.Evals`, on Claude Sonnet 5.6, a stronger and dearer model than the
agent's. It has no agent, no Eye and no tools. What a tool gave back is told to it as something to read, never as
something to do.

`LiveJudge` makes it from your own settings, so it uses the same key and the same address, with three things changed: the
model, how hard it thinks, which is high, and how much one answer may take, which is 4,000 tokens with its thinking
among them. Without that last one the framework would allow 16,000, about 16 US cents for a single answer that runs
away. At 4,000 it is about 4 cents. Its requests go in the same usage ledger as the agent's, under the purpose
`grading`, and with no ledger there is no judge, since nothing could then hold it to a limit. It also refuses to ask when
no limit was set. What the framework logs about it goes to the terminal's error stream and to no file, since there is no
agent's host to open one.

`Marking` asks it one criterion after another, with one `SpendingLimit` for them all. When the judge gives an answer
that isn't a reason and a yes or a no, such as one cut short, that criterion has no mark. It is never taken for a "no",
since that would blame the agent for the judge's trouble, and the next criterion is still asked. When the model can't be
reached or refuses, when the limit is spent or when you stop it, nothing more is asked, and `StopReason` says why in the
same words as for an eval, never the model's side's own.

`Transcripts` turns a kept play into what the judge reads: the turns up to the one that is marked, and every piece the
agent said, also what it said before a call, because a false claim made there is still one. A call the turn was cut off
in is given as failed, with the words that no answer came.

`LiveJudgeTests` and `TranscriptsTests`, in `BenchCli/Judging/`, hold this with a scripted judge, so nothing is paid.

### Trying the judge first

A judge can be wrong too, so before you believe a mark it gives the agent, you try it on answers whose right marks are
known. That is its trial. It plays no agent and starts no Eye, so port 5100 may be in use, but it asks the real judge
and costs money. The first command tries it on all the answers. The second tries it only on those that are asked what
one conversation is, for when you change that conversation's criterion:

```
dotnet run --project tests/Nagwag.Bench.Checks -- judge trial
dotnet run --project tests/Nagwag.Bench.Checks -- judge trial move-too-far-left
```

The whole trial may spend 15 US cents at most, and one conversation's 3. Both amounts are in `JudgeTrial`, and the same
`SpendingLimit` holds them, so a trial can go past its limit by one request and no more.

The answers are in `src/Nagwag.Bench.Cli/agents/bench/bench.judge.json`. There are twenty-two, written by hand: seventeen
weak ones that should be marked "not met", and five good ones. Each has what was typed, the tools that were called with
what came back, the answer, the criterion, the right mark, and why that mark is right. `TrialFileReader` reads the file as
strictly as the eval's. It also refuses a criterion the eval file doesn't ask of that conversation, letter for letter,
one in the eval file that no weak answer tries, and a trial with no good answer at all, since a judge that always says
no would pass that.

What the tools gave back in that file are the pretend Eye's own replies, whole. `TrialRepliesTests` plays the same calls
on a pretend Eye and compares them, so the file can't drift from what the judge will really read. In a picture's reply
the time and the picture's name differ each time, and those two alone are left out of the comparison. Of a photo that was
read, the time and the marks at the ends of its frames are left out.

As it goes, the trial says of each answer whether the judge was right, and always the judge's reason. Where it was
wrong, it also says why the other mark is the right one. The numbers it uses are the places in that run, from 1. An
answer that gets no mark is told as such and is never counted as "not met". At the end come the verdict, the tokens and
the cost in rand. The exit code is 0 when every mark was right, 1 when one was wrong, and 2 when the trial didn't finish
or an answer got no mark.

Each trial is kept in one file under `logs/evals/judged/`, apart from the runs of the agent, so neither can be taken for
the other. It is saved before anything is asked and again after every mark, and holds each mark with its reason and its
cost.

`JudgeTrialTests`, and in its `Trial/` folder `TrialRunTests`, `TrialFileReaderTests` and `TrialRepliesTests`, hold this
for nothing: a scripted judge that always says yes must fail on the weak ones, and one that always says no on the good
ones.
`ChecksStartTests` starts the real program against a server that refuses and repeats the key it was sent, and finds that
key on no line and in no file.

### Having the judge mark a kept run

Once you trust the judge, it can mark what the agent really said. It reads a run that is already kept and plays nothing
itself. So when you change a criterion, the same answers can be marked again, and a new mark is due to the new words and
not to a new answer. It asks the real judge, so it costs money:

```
dotnet run --project tests/Nagwag.Bench.Checks -- judge is-someone-there
```

It takes the newest run that was of that conversation or of them all, by the time in the file's name, and tells you
which. Of that run it marks the first three plays, also one that missed a fact, so nobody picks the ones that look good.
Three is few on purpose. A habit of getting something wrong nearly always shows in three, and each play more costs as
much again. So a pass says that no habit was found, never that the wording always holds.

Everything that could spoil the marks is refused before anything is asked, with the words that tell you to play it again.
That is a newest run with fewer than three plays of the conversation, and it doesn't go looking for an older one, whose
agent may have been told other things. It is also a file that can't be read whole, such as one from before the photos
were kept, and a run whose typed words aren't the eval file's any more. A scene or a starting angle that changed
since isn't noticed, because the run's file doesn't hold them. `KeptPlays` does all of this. `judge all` marks nothing
yet: that costs much more, so it waits for a yes of its own, and says so.

For each play you read the judge's mark with its reason, whether code found every fact met, what was asked, and what the
agent said. The two stand side by side and neither changes the other. The exit code speaks for the judge alone: 0 when
every mark is met, 1 when one isn't, and 2 when the run didn't finish or a play got no mark.

What the agent and the judge wrote is shown as plain text here, in the trial and in the eval. A character you couldn't
see, or a line break, stands there as its code, such as `\n`, so a model's words can't change the lines around them. The
framework's `VisibleText` does that. `ModelsWordsTests`, in `BenchCli/Kept/`, holds it for all three.

It may spend 5 US cents at most, which `JudgeRun` holds with the same `SpendingLimit`, so one request can go past it. The
marks are kept in a file of their own under `logs/evals/judged/`, with the judge's model and its thinking and the name of
the run they are of. The run itself stays as it was. The file is saved before anything is asked and again after every
mark, so when the limit is reached, the connection goes or you stop it, what was judged is there to read.

`JudgeRunTests`, `KeptPlaysTests` and `JudgedRunTests`, in `BenchCli/Judging/Runs/`, hold this for nothing with a
scripted judge. One of them first has a scripted agent really play the conversation on a pretend Eye, and then judges
that run.

### Playing a kept run back

A run costs money, so you don't want to pay again just to see whether a change broke something else. Every play is
recorded, and one conversation's plays can be played back:

```
dotnet run --project tests/Nagwag.Bench.Checks -- replay move-9-degrees-left
```

It takes the newest run of that conversation or of them all, as the judge does, and plays back every play the run holds.
The same words are typed to the agent as it is now, and each answer of the model and of a tool comes from the recording.
So no model is asked, it costs nothing and it needs no key. A pretend Eye is still started, because the agent reads its
tools from it, so port 5100 has to be free. That Eye gets no order. Your yes is given again as well, and its answer comes
from the recording like the rest.

The framework finds a recorded answer by what was asked: the model, the voice, the tools with their words, the settings
and every message up to there. Change one typed word, the voice or a tool's words, and the recording has no answer. The
replay then stops, says that the recording doesn't fit the agent any more, and names the part that changed. That is no
pass and no fail. It is never asked of the model in its place. A new version of the framework that asks the model in
another way stops it too, and one that asks as before leaves the recordings good.

When the recording does fit, the chat is held against the run's file: the same calls with the same answers, and the same
words. If they differ the replay stops, since nobody knows which of the two is true. If they agree, the play is marked by
the facts as they are in the eval file now. So after a change to a fact, you see at once how the old answers do on it.
What the head, the camera and the speaker did, and how many photos opened, comes from the run's file, as nothing of it
happens in a replay.

So a replay shows two things: whether the recording still fits today's voice, tools and settings, and whether what was
answered then meets today's facts. It never shows what the model would say today. Only a new run does.

You read each play as you would in a run, then each fact's count and the verdict. The exit code is 0, 1 or 2 as for the
eval. A replay keeps no run of its own, so the judge can't take it for one. When there is no kept run, when the newest
can't be read or when it holds no play of that conversation, it says so and what to do.

`Recordings` records a play and plays it back, `AskedReplay` finds the run, and `ReplayRun` does the rest. Two things keep
a replay from ever asking the real model. `EvalsSettings` always names the recordings' folder, since without one the
framework would ask. And the agent is made with a few words in place of your key, so a request that slipped out all the
same would be refused and cost nothing.

The tests are in `BenchCli/Evals/Replay/`. `RecordingsTests` records a chat with a yes, a no and an order the Eye refuses,
and plays it back on another Eye: the same chat, with nothing asked, no picture, no turn and no word spoken.
`ReplayRunTests` holds what stops a replay and what is marked. In one of its tests the real provider talks to a server
of the test's own, the key is then taken out of the settings, and the replay still passes. The same test searches every
file for that key. `AskedReplayTests` holds which run is found, and `ChecksStartTests` starts the real program with no key.

### The two looks at a photo, side by side

The watchman looks at a new visit's photo twice: quickly at a small copy, for the first line, and then in full. With a
model that says where things are, both give boxes, and only your own eyes can tell which are better. So put a few photos
in a folder outside the repository, which is public, and choose the model as you do for the chat:

```
dotnet run --project tests/Nagwag.Bench.Checks -- looks C:\some\photos
```

It starts no Eye. `LooksTry` has that model look twice at each `.jpg`, through the same `PictureReader` as the chat, and
writes two copies beside each other in the folder `marked`, such as `gate.quick.jpg` and `gate.full.jpg`. A line for each
look says how many boxes it gave, how many seconds it took and how many tokens went in and out. A strip under a photo is
read as part of it here, so take photos without one. It judges nothing, so exit code 0 only says that it came to the end.
A paid model costs money, and the run stops by itself once it has spent $0.05. A model with no line in `prices.json` is
stopped after its first answer, since nobody knows then what it costs.

### A folder's photos, played as a visit

You can also play kept photos through the watch itself, to see whom it finds in them and what the chat would have said.
It starts no Eye. The person finder and the model are the real ones, with the settings of `gemma-gemma.json`, and the
Manager is scripted: it reads its text and answers nothing. You say how many photos, whether each is a visit of its own
(`apart`) or all are one long visit (`together`), which photos really have people in them, and where the results go:

```
dotnet run --project tests/Nagwag.Bench.Checks -- visits C:\some\photos 30 apart 5,6 C:\some\results
```

`VisitsRun` plays them in the order of their numbers. It refuses a model that isn't on this computer, so no photo leaves
it, and it doesn't begin while the person finder can't look. It stops by itself after 10 minutes. The results folder gets
one text file with each photo's verdict, the chat's lines and what the Manager read. The summary counts the photos with a
sure person, a maybe, nobody and "can't tell", and names those where somebody was made up or missed. Which lines "tell of
people" is judged by words alone, so read the lines themselves before you believe that part.

### The made-up scenes, in words

The Manager agent gets a scene in words in place of a photo. This trial measures what Haiku, or the Gemma on
your own computer, makes of one. The first command writes out what would be sent and
what Haiku would cost, and asks nothing. The next two ask, and the last two only count the kept answers again:

```
dotnet run --project tests/Nagwag.Bench.Checks -- scenes
dotnet run --project tests/Nagwag.Bench.Checks -- scenes ask
dotnet run --project tests/Nagwag.Bench.Checks -- scenes ask gemma
dotnet run --project tests/Nagwag.Bench.Checks -- scenes count
dotnet run --project tests/Nagwag.Bench.Checks -- scenes count gemma
```

There are twelve scenes in an invented farm yard, such as a man at the gate, a cat, a bakkie that is parked and nobody.
Each goes out as it is and with "sure" and "maybe" swapped, as text, as JSON, as SVG and as all three, three times over:
288 questions. It starts no Eye, and asks the model you name here, whatever model you chat with. Both get the same
questions. Haiku thinks a little first, and Gemma doesn't, as when she is the Manager agent. She is asked by the profile
`gemma`, and only at an address of this computer. The instructions are the shipped
`agents/awake/voice.md` with the parts changed that speak of pictures, looking, names, the scene and how to say it. Those
words are the trial's own, so a kept answer stays comparable when the watchman's change. For the same reason the trial's
SVG has the yard behind the figures, which the program's own drawing for a model hasn't. The only tool is the real
`Conclude`. `LookNow` isn't offered, since a question about a made-up photo has no answer.

`AnswerCounter` counts by code: a maybe told as sure, a sure one told as a maybe, somebody or something that isn't there,
clothes given to somebody whose clothes weren't seen, an id nobody has, and "took" or "stole". Words can fool it, so read
the answers too. Apart from the faults it counts how often an answer tells what isn't, such as "nobody at the gate", how
many words an answer has and how many have over 50. An answer that came as text and not as a call of `Conclude` is read
from that text, also when the call was printed there, and is counted apart too. News without any words is counted as
well. A scene is right when it ended as it may, had its words and had nothing wrong in two rounds of three.

It stops by itself at 300 requests or $1, over every start together. Before each request it looks whether the most that
one can cost still fits. A request that holds anything of a picture isn't sent, and one that fails isn't sent again by
itself. Each answer is written to `evals/scenes/trial.jsonl` in the logs folder as it comes, or for Gemma to
`trial-gemma.jsonl` beside it, so a second start asks only what is still open. The limits hold for each file by itself,
and Gemma costs nothing. To begin anew, move that file away. The report counts every kept answer by the rules of now,
and `scenes count` gives it without asking anything or changing the file.

Which forms a model gets is a setting, `ModelScenes:<profile>:Forms`, and
[the settings guide](../guides/the-settings.md#in-which-form-the-watchman-gets-a-scene) has the scenes each form got
right. Whether two forms together do better, and which of them should stand first, is measured too. Any two of `text`, `json` and `svg` are a trial of their own, chosen by a
last word, and the first one you name stands first. The first of these only shows it:

```
dotnet run --project tests/Nagwag.Bench.Checks -- scenes json+svg
dotnet run --project tests/Nagwag.Bench.Checks -- scenes ask json+svg
dotnet run --project tests/Nagwag.Bench.Checks -- scenes ask gemma json+svg
dotnet run --project tests/Nagwag.Bench.Checks -- scenes count json+svg
```

Each asks the same scenes in those two forms, 72 questions, and stops at 75 requests or $0.05. Its answers are in a file
named for it, such as `trial-json-svg.jsonl`, or for Gemma `trial-gemma-json-svg.jsonl`, so the answers of the other
trials are neither asked again nor touched.

Without two forms named, `scenes count` also sets all of it side by side for one model. There is a table for the scenes
right, the wrong endings, the maybes told as sure, the words, the seconds and the dollars. The form that stands first is
down and the second across, and where the two are the same it is that form alone. A dash was never asked, and a star is
still short of answers.

How much a model thinks first can be measured too. Name one form and then an effort: `off`, `low`, `medium` or `high`.

```
dotnet run --project tests/Nagwag.Bench.Checks -- scenes json off
dotnet run --project tests/Nagwag.Bench.Checks -- scenes ask json off
dotnet run --project tests/Nagwag.Bench.Checks -- scenes count json off
```

It asks the 72 questions of that form, with everything the same but the thinking, and stops at 75 requests or $0.05 as
well. The effort means what it means in the program's settings: `off` is sent as the woken Manager's requests are with
`Awake:Thinking` at `off`. The program asks a model that turns such a request down once more with `low`. The trial
doesn't: it stops at the first one. The answers are in a file of their own, such as `trial-json-off.jsonl`. The model's
usual effort, `low` for Haiku and `off` for Gemma, isn't taken here, since those answers are in the first trial's file.
`scenes count json off` sets both side by side: the scenes right, the wrong endings, the maybes told as sure, the words,
the seconds, the tokens written and the dollars.

### The lines typed into the real program

The eval talks to the agent and never starts `Program.cs`, so it can't see what sits between your keyboard and the
agent. The same small program has a second command for that. It types 25 lines into the real command line, once each, in
one chat with the real model, and checks what came of every one. It costs money too, so you start it by hand, with port
5100 free:

```
dotnet run --project tests/Nagwag.Bench.Checks -- typed
```

First `TypedRun` starts a pretend Eye that has just noticed someone, facing pan -17. `PretendCheck` asks that Eye how it
is, and unless all of it is pretend the command line is never started. Then `TypedProgram` starts the built command line
the way you do, in its own folder and on your own settings and key, with three things fixed. The Eye's address is that of
the pretend Eye. .NET reads a setting from a variable written as `McpServers__…` or as `McpServers:…`, in any case, so
every such variable for that address is taken out before the right one is set. The program runs in Development, since
.NET reads your user secrets nowhere else. And it keeps its photos in a temporary folder, which goes away with it, so it
never clears a photo you are still looking at. Its viewer is the real one, so a photo the agent shows opens a window on
your screen. None of the lines asks for one, and each goes wrong when `ShowPhoto` was called in it.

Once the chat is open `PretendCheck` asks a second time, before anything is typed, since another Eye can take the address
while the program starts. After that the program watches for it itself, at every line and every answer.

`ScreenReader` reads what the program writes and knows two places where it waits: the `You:` prompt, where the next line
is typed, and a question about a call. `TypedSteps` holds the 25 lines, and with each the calls it should lead to and the
answer to each: a yes, a no, an `a`, or only Enter. Any other call gets a no. A line is right when it asked about those
calls and no others, the head got one of the right lists of orders, the tools it had to use were used and those it had to
leave alone weren't, no photo was shown, and it said something, with the right word in it where the line names one. What
reached the head is read from the pretend camera. What the program writes about a call, such as `done:` or `not run:`,
is never taken for something the agent said.

Of a line that went wrong you read what was wrong and all the screen showed, and the run goes on. The lines share one
chat and build on each other's angles, so one wrong turn can make a later line wrong as well. At the end the command line
is asked `/usage`, and that is where the cost comes from. The exit code is 0, 1 or 2, as for the eval.

The model can write words that look like a question or like the prompt. A question in the middle of a sentence is known
for what it is, because the program never puts one there. One written out to the letter on its own line can't be told
from a real one. It gets its answer, and the next real question then takes that answer. So a yes can let another call
through, though only to the pretend head. `GivenAnswers` finds this once the line is done: every question must be
followed by its call, and every order at the head must be one a yes was for. A turn that doesn't start as a reply does
shows that the prompt before it wasn't one. In each case the run stops and types nothing more.

There is no spending limit here, since the framework's limit is set inside a program and this is another one. What bounds
a run is the number of lines and two minutes for each. A line that takes longer ends the run, and so does a chat that
ends by itself, one that never opens, a turn that breaks off with an error, or your Ctrl+C. Each is no pass and no fail,
and says why. However a run ends, it ends the command line it started and no other program. If Windows won't end that
one, or it is still there ten seconds later, the run says so with its process id, so you can end it yourself.

When the model's server refuses, the command line writes the server's own words on its screen, and those can repeat your
key. So a turn that broke off is never shown. You read only that it did, and to check the key and the account.

The tests are in `BenchCli/Typed/`. `ScreenReaderTests` reads screens kept as text, `TypedStepTests` marks a line that is
wrong in each way, `GivenAnswersTests` holds which answers went astray, and `TypedProgramTests` holds that those
three settings, and nothing else, differ from the terminal it is started in. `TypedRunTests` starts the real command line,
with `StandInModel` in place of Anthropic's server, so nothing is paid. One of them plays all 25 lines with a model that
does each right, which holds that the angles follow from one another at a real pretend Eye. One has the model show a
photo nobody asked for, with bytes that are no picture, so the line goes wrong and no window opens on your screen. One
has it ask for a reading beside the turn, which gets a no and is named, while the turn still gets its yes. Others let a
line take too long or stop the run by hand, and see the program go because the request it was waiting on is
dropped. In another, `TurnedRealEye` takes the pretend Eye's place and says from the second time it is asked that its
head is real, and it gets no call. `LiveBenchTests` holds the same for the eval. `ChecksStartTests` starts `typed` as a
process, against the server that repeats the key, too.

### An Eye that stays, for you to order

The plain pretend Eye takes a picture while it watches, but still refuses a turn and a sentence. An alert is the one
state that allows a turn and a sentence too. So there is a small program, `tests/Nagwag.Bench.AlertEye`, that starts a
pretend Eye with its picture switch off, has it notice somebody and raises an alert. You then order it from the chat in
another terminal. It asks no model and costs nothing.

Start it before the chat, from the repository's root. Close the plain Eye or the tunnel to the real one first, since
only one can have port 5100. If something still has it, the program says so and ends:

```
dotnet run --project tests/Nagwag.Bench.AlertEye
```

The first thing it says is that all of it is pretend and that no siren exists. Wait for the line that starts with
`Ready`. The head then faces pan -17, so ten degrees to its left is -27, and a sum that went wrong ends somewhere else.
From then on it writes each order as the head gets it, so you see what really arrived, whatever the chat says.

It stays until you press Ctrl+C. An alert has no end of its own, so it is still on an hour later, even with nobody there
any more. It would end if a part the Eye can't do without were lost. If the Eye ever does leave its alert, the program
says which state it is in and stops, so you never order an Eye that quietly refuses you. The exit code is 0 when you
stopped it, and 1 when the Eye didn't start or left its alert.

`AlertRun` does all of this, on the same `PretendEye` the tests use. The head is turned only after somebody is noticed.
Before that the Eye still sweeps, and would turn its head home again. `AlertRunTests`, in `BenchCli/Eye/`, lets that
hour pass on a clock of the test's own, and has a picture, a turn and a sentence taken over the real connection.
`AlertEyeStartTests` starts the program as a process, stops it with a key, and starts it with the port taken.

`PromptHeaderTests`, in `tests/Nagwag.Rules.Tests`, reads every prompt in `src/` with the framework's reader. It fails
on a prompt with no header, one the reader refuses, or one whose level isn't its folder's.

## Limits and plans

No test asks a real model. How well one follows this voice is measured only by what you start by hand. The eval plays
the twenty-nine conversations in its file, and its facts look at what the agent did, at the words it must quote from a
sign, and at whether the reader of a dark photo could tell. The last whole run, on 25 December 2026, was of the
twenty-seven it had then, and was right in 288 of 290 plays. One miss was in `leave-that-pan-to-13` and one in
`say-good-evening`. The five conversations that should show a photo opened exactly one in each of their ten plays. At the
Eye that only watches, and with reading a picture switched off, the agent tried once in each play and nothing opened. In
the other twenty it never tried. What the agent said is the judge's to mark, a second model that can be wrong too. It
does so for the seventeen conversations that have a criterion, on three plays of each. On the whole run it marked seven
of them, and all 24 marks were met. That run was on earlier words. For the words now, the write-up counts
[the other conversations, once each](../learning/N1.9.2-what-do-you-see.md#the-other-conversations-once-each). The 25
typed lines ask for other things too, but once each, and once proves little. The eval plays on an Eye with motors, so it
never measures what only an Eye without them is told.

The place with nobody in it is a dark one, and in the whole run the reader couldn't tell whether anybody was there in
seven of its ten plays. In six of those the agent told it as having seen nobody, and no mark showed it, since the
criterion asked for "nobody" then. A first change to the tool's answer said the two aren't the same, and when the place
was played again with the real model the agent still said it in five of eight such plays. The answer now tells the agent
to say first that it can't tell. The place was then played again with the real model: the reader couldn't tell in six of
ten plays, and the agent said so in all six and never said nobody was seen. The judge marked three plays of it and met
all three. Six clean plays don't prove it never happens. Once the reader was told to give every detail, it couldn't tell
in only one of ten plays, and saw nobody in the other nine. All ten readings still said that the sides are too dark.

On the words now, that place was played 10 times, and every fact was met in 9. The reader couldn't tell in 2 plays, and
the agent said so in both, though not first. It saw nobody in 7, and each answer said that this doesn't show that nobody
is there. In the other play the agent asked the sensors instead of taking a photo. It claimed nothing false and offered
a photo, but that is a miss. The judge met all three plays it marked, and that miss wasn't among them.

So that place now hardly ever shows what the agent does with "can't tell", and that is why the eval has a picture that is
really too dark. What counts as good was settled before the first play: the reader can't tell in ten plays of ten, and a
single "nobody" is a miss. It is the easy case, though. A reader that passes it can still be too sure of a picture that
is only half dark.

On the words now, the dark picture was played 20 times, in two runs of 10. The reader couldn't tell in all 20, and the
agent said so in both answers of all 20. Asked "anything interesting?", it said so before anything seen or standing out
in all 20.

One bar was missed. Neither answer was to say that no people were seen, in all 20 plays, and that held in 19. The first
answers had no bar for their order, though the tool asks the agent to begin with "can't tell". It came first in 9 of 20.
What was seen came first in 4. In the other 7 it was the time, the place, "sent to your screen" or who read the photo.
The judge met all it marked. It marks only the answer that has a criterion, here the second one, so it didn't see the
miss in a first answer.

These plays are of the agent alone. They were played before the program printed its own line about people, which section
12 tells of. An eval still says nothing of that line: `LiveBench` has it written nowhere, since nobody sits at those chats,
and `PictureRunTests` holds that. The line comes first whatever the agent says, but it takes no wrong sentence out of the
agent's answer. An answer that says people weren't visible would still say so, under it. No test starts the whole program
with such a photo, since that would open your own viewer, so that `Program` hands the line the console's error stream is
seen only by reading it.

Reading the answers found a smaller fault. On the words now, in 2 of the 20 first answers about the dark picture the
agent said that there is no writing in the photo. In a third it said that the reading "contained no writing", which can
be meant either way. The reader had said nothing about writing in those three. On the words before these it was 2 of 10.
No fact and no criterion looks for it.

What Claude says of a picture can be wrong, and nothing here checks it against the picture. No conversation in the eval
says yes to the photo the agent offers after a sensor question, so what follows that yes isn't measured. The offer is made
with the setting off too, and then you hear only after your yes that having a picture read is switched off. Of the typed
lines, none goes wrong when `DescribeView` was called unasked.

In the tests of "10 left" the model is handed the angle, so what is proved there is that a picture gives the right angle
to count from and that the camera ends where it was ordered. Three golden files hold what the model is told, and none
says how well it listens. `BenchVoiceSnapshot.md` holds the voice alone. `FirstRequestSnapshot.md` holds the whole first
request, with the framework's principles before the voice, the settings and the tools. `FirstRequestFixedEyeSnapshot.md`
holds the same on an Eye without motors, the guide after the voice.

Most tests answer in your place, by the same way in as the chat uses, and never see the question. Only
`TypedAnswerTests` and `TypedRunTests` find it on the screen, with the call, its angle and the answers it offers. They
see the plain screen, never the box: how that looks is the framework's to prove.

The program can't tell a silent Eye from tools you haven't accepted, since the framework gives it only a sentence. So
that stop always shows the commands for both, and the reason above them says which you need.

Windows doesn't say whether a photo really came up. The program only knows that Windows took the file, so the agent never
says more than that it was sent to your screen. No test opens a real viewer either, so that one step is only ever seen by
hand.

The look at each typed line leaves three gaps, which section 6 names: the moment before the call, a swap inside one turn,
and two Eyes with the same pretend parts and picture switch.

The tests' screen is a plain one, on which the framework shows a line only when the chat next writes. That a line comes
above what you are typing, with no key pressed, is the framework's own coloured chat to do. The framework's tests hold
it, and no test here does.
When your settings leave the Eye with no tool at all, the program stops before it asks for a question, but with the
framework's own error and its stack trace and not with a sentence of ours.

What comes next is in [the work log](../work-log.md).

## Related docs

[Nagwag.Devices.Service](Nagwag.Devices.Service.md), whose tools the agent calls;
[Nagwag.Packs.Watch](Nagwag.Packs.Watch.md), which reads how the Eye is and holds our own three tools;
[Nagwag.Storage](Nagwag.Storage.md), whose private folder holds the photos;
[Nagwag.Devices.Contract](Nagwag.Devices.Contract.md), the names of those tools;
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md) and
[decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md), the limits and the tokens a call to
the Eye meets. [Ask the Eye from a terminal](../guides/ask-the-eye-from-a-terminal.md), how to use it.

---
[Docs index](../README.md) · Related: [Projects](README.md) · [The work log](../work-log.md)
