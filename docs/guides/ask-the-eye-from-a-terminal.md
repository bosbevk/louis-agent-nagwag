# Ask the Eye from a terminal

> **How-to.** Ask and order the Eye, Nagwag's camera device, in plain words from a PowerShell terminal on Windows.
> **Elsewhere:** how the program works is in [Nagwag.Bench.Cli](../projects/Nagwag.Bench.Cli.md), and what the Eye
> allows is in [Nagwag.Devices.Service](../projects/Nagwag.Devices.Service.md).

![Ask the Eye from a terminal at a glance: your Anthropic key is kept once, a pretend Eye is started, a question or an order is typed in plain words, anything that acts waits for your yes, and each answer shows its cost](diagrams/ask-the-eye-from-a-terminal.svg)

You type something like "do you notice anything?" or "move 10 degrees left", and a small agent turns it into calls to
the Eye. A reading needs nothing more from you. Anything that acts in the world waits for your yes, every time. The page
goes in the order you'd do it: your key, a pretend Eye, the first start, asking, ordering, checking, and ending. Asking
what the camera sees needs a setting of your own, which has its own part after the photos.

![The steps: keep your key once, start a pretend Eye, start the program, do what it says if it stops, ask or order, answer y or n when a call would act, read the answer and its cost, and type exit](diagrams/ask-the-eye-from-a-terminal-flow.svg)

## What you need, once

You need this repository on your machine, building. Its packages come partly from the framework's feed, which asks for
a GitHub username and token. [`nuget.config`](../../nuget.config) says which two environment variables hold them.

You also need an Anthropic key, and PowerShell 7.1 or newer to keep it with the command below. That is the version
[that added `-MaskInput`](https://learn.microsoft.com/powershell/module/microsoft.powershell.utility/read-host#-maskinput),
so the older Windows PowerShell 5.1 can't run it. `$PSVersionTable.PSVersion` shows which one you're in.

Every setting the chat can take, but a secret, stands in `src/Nagwag.Bench.Cli/appsettings.json`, at what the chat uses.
What you set in your user secrets wins over it. The [chat's own page](../projects/Nagwag.Bench.Cli.md#configuration) says
which keys are never in it.

If the program says a settings file can't be read, mend or delete that file first. `dotnet user-secrets` prints what
stands in a file it can't read, every key in it.

Keep the key in .NET's user secrets, from the program's own folder:

```powershell
cd src/Nagwag.Bench.Cli
dotnet user-secrets set "Llm:Profiles:anthropic:ApiKey" (Read-Host "Paste your key" -MaskInput)
```

It asks for the key, and what you paste shows as asterisks. So the key doesn't stay on the screen, where it would be
copied along when you paste the terminal's text somewhere. The command line holds no key either, so there's none in it
for PowerShell's history file to keep.

That store is a file outside the repository, under `%APPDATA%\Microsoft\UserSecrets`. It is
[not encrypted](https://learn.microsoft.com/aspnet/core/security/app-secrets), and each Windows user has their own.
Never paste the key, or the GitHub token, into a chat or a file. Never edit `secrets.json`, the file in that store, by
hand either. One lost quote can make it a file .NET can't read, so set a key with the command alone.

## Start the pretend Eye

Open a second terminal at the repository's root, and leave it running:

```powershell
dotnet run --project src/Nagwag.Devices.Service -- --Device:Area=front-yard
```

This is the plain pretend Eye. Its sensors never notice anyone, so it only watches: it stays in Watching, the state it
rests in. You can ask what its sensors notice and, once you [say yes to the heat camera](#say-yes-to-a-part), whether
anything is warm. You can ask for a picture too, since
[its photo switch](set-the-camera-on-the-bench.md#allow-a-picture-while-the-eye-watches) is on by default. It refuses a
turn and a sentence, even after you've said yes. That is the Eye working as it should.

An Eye can also have no motors, as the real one on the bench has none. For a pretend one of that kind, add
`--Composition:Head=None` to the command. It rests in Watching too, and it lists no turning tools at all.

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

**An Eye without motors has a yes of its own.** It lists fewer tools, so its words make another hash. The program
asks the Eye's health which kind it is, and keeps that yes under `EyeWithoutMotors:Hash`:

```powershell
dotnet user-secrets set "EyeWithoutMotors:Hash" "<the hash>"
dotnet run
```

The stop shows the right name in its command. The log lines above it still show the name of the Eye with motors, so go
by the stop. You accept each kind once, and then you can swap between them without being asked again.

One thing to look for is `only reads yes` beside speech, or beside pan or tilt where the Eye has them. Those act, so an
Eye that says they only read is a sign that something is wrong. Don't accept that hash. The program doesn't take the
Eye's word for it either. Of the Eye's tools it lets only the three readings run without your yes, the sensors, the warm
places and the picture, whatever the Eye says of them.

If it stops like this again later, the words changed, or
[you changed which parts your Eye has](#say-yes-to-a-part). Read them again before you set the new hash: which tool
changed, what it can now do, and which limits it names. A committed copy of what each kind of pretend Eye lists is kept
with its tests, so the latest changes show there:

```powershell
git log -p -3 -- tests/Nagwag.Devices.Service.Tests/Hosting/DeviceListingSnapshot.json `
  tests/Nagwag.Devices.Service.Tests/Hosting/WithoutMotors/FixedEyeListingSnapshot.json
```

## Say yes to a part

The chat goes by what your Eye really has. As it comes, that is a motion sensor and a radar, and no heat camera or
speaker yet. So it offers the AI no tool to speak and none to read the heat camera. To try either on the pretend Eye,
say yes to it first.

If the program says a settings file can't be read, mend or delete that file before you go on. `dotnet user-secrets`
prints what stands in a file it can't read, your key with it. Stop the chat, then in `src/Nagwag.Bench.Cli`:

```powershell
dotnet user-secrets set "EyeParts:Speaker" true
dotnet user-secrets set "EyeParts:HeatCamera" true
dotnet run
```

Set only the one you want. The list of tools is longer now, so the program stops once more for you to read and accept
it, as in [the first start](#start-the-program-the-first-time). It does that again each time you change a part. To go
back, remove your setting with `dotnet user-secrets remove "EyeParts:Speaker"`, or `"EyeParts:HeatCamera"`.

## Ask it something

The chat opens with a card: the name louis-agent Eye, what it is for, and the version of louis-agent it runs on. Under
it stands one row about the Eye's camera. On the plain pretend Eye it reads:

```text
  Camera   ok   pretend
```

First comes the health the Eye reports for its camera, then whether that camera is `real` or `pretend`. A camera that
isn't fitted, or that nobody watches, is never called real: its row ends after its health. When the program couldn't read
that, or the Eye can't see its camera now, there is no row.

Just above `You:` come a few more lines, a sentence to a line. They say which Eye you have, and that no photo will open
by itself. On the plain pretend Eye they should read:

```text
Not ok: infrared_lights (protection_lockout).
Pretend on this Eye: camera_module, head_position, radar, heat_sensor, thermal_sensor, infrared_lights, speaker, board_link.
An order to one of those does nothing real.
The Eye is in watching.
Not here yet: heat camera, speaker.
Its photo switch is on, so you can ask for a photo while it watches.
Photos don't open by themselves here: that switch is off.
```

"Not ok: infrared_lights (protection_lockout)" is normal here. The pretend Eye's settings name no folder for the
lights' protection history, and without that history it keeps its lights locked out. When the Eye can't see one of its
parts now, the next line starts with "It can't see:" and names that part and the watching that fails.

"Not here yet" names what your settings say the Eye hasn't got. It goes away for a part you
[say yes to](#say-yes-to-a-part). A part you haven't got is never called broken. A pretend one is still named as pretend.

The last line is there so you don't sit waiting for a photo. [The switch](#let-a-photo-open-by-itself) is yours. If it
holds a word the program can't read, two lines say so instead, and the switch counts as off:

```text
Photos don't open by themselves here: I can't read that switch, Pictures:OpenByThemselves.
Only the word true turns it on.
```

On an Eye without motors `head_position` is left out of its pretend parts. After "Not here yet" comes "This Eye has no
motors, so it can't turn." With motors or without, while
[the photo switch](set-the-camera-on-the-bench.md#allow-a-picture-while-the-eye-watches) is on, the next line is
"Its photo switch is on, so you can ask for a photo while it watches." These lines are for you alone, and the agent
never sees them. On an Eye without motors the agent is told that it can't turn too, in words of our own, as
*Order it about* says.

### When it can't read which parts are pretend

Sometimes you get this instead, with another word in the brackets:

```text
I couldn't read which parts of this Eye are pretend (HttpRequestException).
Don't count its answers as the bench's.
Not here yet: heat camera, speaker.
```

The program asked the Eye how it is, and got no answer it could use within five seconds,
[unless set](the-settings.md#the-chats-numbers). The word in the brackets is
.NET's name for what went wrong. You'll mostly see one of these three:

| In the brackets | What it usually means |
|---|---|
| `HttpRequestException` | No Eye is there, its reply is too big, or a server answers that offers no resources |
| `JsonException` | It answered something this program doesn't know, such as an Eye from another commit |
| `TimeoutException` | It took longer than five seconds, unless set |

If the Eye still doesn't answer a moment later, no chat opens, and you get the stop under *When it stops*.

The line itself isn't a stop, so the chat can still open. But nobody has told you whether an order would move something
real. So end the chat before you order anything. Look at the Eye's own terminal, check that the Eye and the program are
from the same commit, and start the program again.

### When the Eye changes under you

Each time you type a line, the program first checks the Eye against how it was when the chat opened. It asks three
things: is it the same kind of Eye, with motors or without, are the same parts pretend, and does its photo switch stand
the same? A line with nothing on it, and [the program's own words](#quiet-listen-and-exit), skip the check.

When the Eye can't be read just then, the chat stays open. What you typed didn't run, and if a question was waiting for
your yes, it counts as no:

```text
I can't hear the Eye right now, so what you typed didn't run, and a waiting question counts as no. Try it again in a moment.
```

The check can hold a line for up to five seconds, unless set, before it says that.

When another Eye answers, the chat ends and what you typed doesn't run:

```text
Another Eye answers now, so I've stopped listening. Start the program again, and it says which Eye you have.

This chat is over. What you just typed was not run.
```

A chat that opened without reading the Eye's health has nothing to compare with. It goes on while the health still can't
be read. Once it can, the chat ends:

```text
This chat is over: the Eye no longer answers as it did when the chat opened.
It was closed, or another one took its place. What you just typed was not run.
Start the program again, and it says which Eye you have.
```

It can't tell two pretend Eyes of one kind apart while their photo switches stand the same, since both name the same
parts. The one with an alert on further down has its switch off, so it differs from the plain one. Start the plain one
with `--Bench:PicturesInWatching=false` and they are such a pair. So start the program again whenever you swap Eyes,
even if the chat would go on.

### Quiet, listen and exit

Three words are for the program itself. Type one alone on a line, in capitals or not, and the AI never gets it. A
sentence with the word in it, such as `be quiet`, goes to the AI like any other. So does a word you put on the command as
your one question.

`quiet` stops what the chat does by itself: its own lines about the sensors, and photos opening by themselves. It
answers:

```text
Quiet now: until you type listen, no lines and no photos by themselves. I'll still tell you if I can't hear the Eye.
```

It doesn't stop the noticing, so [the log](#what-it-costs-and-where-the-logs-are) goes on as before. It doesn't stop you
asking for a photo either. And it never keeps from you that nothing is noticed any more: the Eye can't be heard, neither
can both sensors or the only one you have, or the listening has ended.

`listen` brings the lines and photos back, and answers `Listening again.` On an Eye with neither sensor, both words
answer `This Eye has no sensor I can listen to.` `exit` ends the chat, even when the Eye is away.

At a question that waits for your yes, `quiet` and `listen` do their work and count as a no.

### Type your question

Now type what you want to know, one line at a time:

```text
do you notice anything?
is anything warm?
how warm are you?
take a picture
what do you see?
```

The plain Eye answers the first three and takes the picture, and *See a photo* below says what you get. An Eye with
motors may say that it is still turning, and then you ask again. The second one needs
[the heat camera](#say-yes-to-a-part), so without it the agent has nothing to read. The last one needs *Let Claude say
what the camera sees*, further down.

Ask how warm it is, and you get the temperature of the chip in the Eye's small computer, with how many seconds ago it
was read. It isn't the room's or the air's. The chat still says that nothing judges the number, so the agent is told not
to call it high or fine. An Eye with a real camera does go by it, and slows or stops its photos when it is high, but the
chat doesn't say so yet. An Eye you started on your own PC has no Pi under it, so there you hear that it can't be read,
which doesn't mean that it is hot or cool.

To ask one question without a chat, put it on the command:

```powershell
dotnet run -- "Do you notice anything?"
```

Keep the quotes, around an order too. Without them only the first word would be asked, so the program stops and shows
you the quoted form.

### See what it can do

Type `/tools` in the chat, and you get every tool the agent has, under what the program does with a call to it:

```text
Needs your yes before it runs:
- `eye_camera_set_pan`: `Turns the camera to face an absolute pan angle,...`
- `eye_camera_set_tilt`: `Tilts the camera to face an absolute tilt angle,...`

Doesn't need your yes:
- `DescribeView`: `Takes a new picture where the camera faces now, opens it on...`
- `GetToday`: `Today's date and the time now where the user is (the host's...`
- `ReadEyeTemperatures`: `Reads how warm the chip in the Eye's small...`
- `ShowPhoto`: `Takes a new picture where the camera faces now and opens it...`
- `eye_camera_capture_frame`: `Takes one picture where the camera faces now.`
- `eye_motion_get_presence`: `Reads whether anyone is there, as two...`
```

The two headings are the program's own word. The names that start with `eye_` are the Eye's tools, and what stands after
one is what the Eye says of it. Three tools take a picture: `ShowPhoto` and `DescribeView` show it to you, and
`eye_camera_capture_frame` doesn't. No model is asked, so it costs nothing, and `/help` lists the other commands. Type
them in a chat: as the one question on the command line, `/tools` goes to the model like any other.

That list is of an Eye with motors, as it comes. With the speaker on, `eye_audio_speak` needs your yes too. With the heat
camera on, `eye_thermal_get_hotspots` joins the ones that don't. An Eye without motors lists neither turning tool, so the
agent has no way to turn it.

## Start an Eye with an alert on

To have the head turn or hear a sentence, you need an Eye in another state. An alert is the one state that takes a
picture, a turn and a sentence, and a small program holds a pretend Eye there for you. It costs nothing. For the
sentence, [say yes to the speaker](#say-yes-to-a-part) first.

Start it before the chat. Close the program, and stop the plain Eye with Ctrl+C, since only one Eye can use port 5100. A
tunnel to a real Eye on that port has to be closed too, or your orders would go to that Eye. Then, at the repository's
root:

```powershell
dotnet run --project tests/Nagwag.Bench.AlertEye
```

It says first that all of it is pretend, and that no siren exists here. Wait for the line that starts with
`Ready, facing pan -17, tilt 0.` Then start the program again in the other terminal, with `dotnet run`. Before you
order anything, read the line above `You:` and see that it names every part as pretend.

Keep an eye on the Eye's own terminal too. It prints each order its head gets, such as
`Order 1 to the head: pan -27, tilt 0.`, so you see what really arrived, whatever the chat says.

The Eye stays until you press Ctrl+C there, so take all the time you want. If it ever leaves its alert by itself, it says
which state it is in and stops.

## See a photo

```text
take a picture
```

You get no question, since you just asked for it. The Eye takes a new picture, and it opens on your screen in the program
Windows opens a `.jpg` with. It opens over the terminal, so click back on the chat before you type again. The agent says
when the photo was taken, in UTC, and which way the camera faced, or that the camera can't turn. Asked only for a
photo, it never gets the picture, so it can't tell you what is in it. From a pretend Eye you see one of its stored
night pictures, not your own yard.

The photo is gone after the chat. While the chat is open it is in `%LOCALAPPDATA%\Nagwag\bench-photos`, a folder closed
to other people on this computer, though its administrators can open it. When you type `exit`, the program deletes that
chat's photos. If you want to keep one, save a copy from the viewer first.

Three kinds can stay behind until you next start the program: the photo of a single question on the command line, one
your viewer still holds, and those of a chat that was cut off. If you never start it again, they stay. What Windows
itself keeps, such as a small copy or a line in its recent files, hasn't been looked at yet.

When no photo comes, the agent tells you why:

| What it tells you | What to do |
|---|---|
| The Eye isn't allowed to take a picture in its state, such as Watching | For Watching, its [photo switch](set-the-camera-on-the-bench.md#allow-a-picture-while-the-eye-watches) is off or opens nothing, and the Eye's health says which. Or use the Eye with an alert on |
| It was cut off, because the Eye's state changed while it was taken | The program has already asked twice. Ask again yourself |
| Photos open only on Windows | Ask from a Windows computer. No picture was taken |
| The photo folder can't be closed to others | A file in that folder may let somebody else in, or the folder is only a link to another. Look there first. No picture was taken |
| The photo was saved, but your viewer didn't open | Open it yourself in the folder it names, before you end the chat |

## Let a photo open by itself

The chat can put a photo on your screen without you asking. It does so when both sensors, the motion sensor and the
radar, noticed one movement. No AI is asked for it, and none hears of it.

You don't get a photo for every movement. The Eye opens one event for each visit, and one event brings one photo at
most. After the camera was asked, a new movement has to wait a minute, however that photo turned out. You can change
that minute under [`EventPhotos`](the-settings.md#the-chats-numbers). The photo is kept and deleted like the ones you
ask for.

It takes both sensors. With `EyeParts:MotionSensor` or `EyeParts:Radar` set to `false`, none opens. With both set to
`false` the chat listens to nothing at all. When the switch is on and a sensor isn't there, the opening says so:

```text
Photos don't open by themselves here: that takes the motion sensor and the radar.
```

For now this works only beside an Eye that says its camera is a pretend one. With a real camera none opens, whatever
the switch says. The plain pretend Eye's sensors never notice anyone, so it opens none either.

The switch is off as it comes. To turn it on, stop the chat, then in `src/Nagwag.Bench.Cli`:

```powershell
dotnet user-secrets set "Pictures:OpenByThemselves" true
dotnet run
```

Only the word `true` turns it on. The program reads it once, as it starts. With both sensors it then says nothing about
photos opening by themselves. To turn it off again, stop the chat, remove it and start again:

```powershell
dotnet user-secrets remove "Pictures:OpenByThemselves"
dotnet run
```

An environment variable, `Pictures__OpenByThemselves`, sets it too, and it wins over your user secrets. So whoever
starts the program can turn it on that way. If the line saying it is off doesn't come back after you removed your own
setting, that variable is set somewhere.

A misspelt name under `Pictures` stops the start, and the stop names it. Otherwise your switch would stay off and you
wouldn't know why.

The chat's log file tells how each one went, in a line such as `The photo by itself for the movement of …: opened.`,
with the time in place of the dots. When the camera wasn't asked, the line says why. A movement that comes too soon
after a photo gets no line about one.

## Let Claude say what the camera sees

`what do you see?` asks for more than a photo. It needs a setting of yours, `Pictures:GoToClaude`, which is off until you
turn it on. While it is off, missing or holding anything but `true`, the program takes no photo for this question and
sends none. The agent tells you that reading a picture is switched off.

To turn it on, stop the chat, then in `src/Nagwag.Bench.Cli`:

```powershell
dotnet user-secrets set "Pictures:GoToClaude" true
dotnet run
```

The program reads the setting once, as it starts. Under the line about the Eye it then says:

```text
Pictures:GoToClaude is on: when you ask what the camera sees, one new picture goes to Claude.
```

To turn it off again, stop the chat, remove it and start again. The program goes back to the `false` of its own
`appsettings.json`, and says nothing about pictures going to Claude:

```powershell
dotnet user-secrets remove "Pictures:GoToClaude"
dotnet run
```

An environment variable, `Pictures__GoToClaude`, sets it too, and it wins over your user secrets. So whoever starts the
program can turn it on that way. If the line about pictures still shows after you removed your own setting, that variable
is set somewhere.

You can also get there without asking to see anything. Ask only whether someone is there, and the agent says what the
sensors notice. Then it asks in one short sentence whether you want a photo taken and read. Say yes and it takes one.
With the setting off, you hear only after your yes that having a picture read is switched off.

**One message, one reading.** Each message you type gets one new picture read at most. The program holds that, not the
AI. "Look left, then right" in one message gets one reading, and a yes to a turn adds none. Ask again for the next look.
The one reading is used up once the camera is asked, also when it fails.

**What leaves the house.** With the setting on, the new photo goes to Claude, the model the chat already uses, in a call
of its own. That call holds the picture, fixed instructions and the question "What do these pictures show?". It holds
none of what you typed, and has no tools. The chat's own agent gets only the words Claude wrote back, inside a frame that
marks them as somebody else's, and never the picture. The picture still opens on your screen, and if it can't be shown
it isn't sent. The extra call costs money, and the ledger counts it beside the chat's own. A photo of your yard shows
whoever stands in it, so think of that before you turn this on for a real Eye.

Ask what it sees, and you hear every detail the model could see. When the picture shows it clearly, that is a man, a
woman or a child, and about how old they look. You also hear what people wear and do, vehicles with their number plates,
and any writing word for word. Of a very long text you may hear only the start, and that there is more. A full page held
before the camera can still cost the whole reading, and then the agent says that what the photo shows isn't known.

Ask whether anything is interesting, and the agent is told to say only what stands out. It should then offer you the
rest, naming the photo's time, all in at most three short sentences. A question about a photo just read should take no
new one. What is there now is never to be answered from an old photo.

The model can be wrong about what it sees, and the answer says so. It is told never to say who somebody is, or that it
is the same person as in another photo. When it sees nobody, the answer adds that this doesn't prove nobody is there.
When the photo can't be read, the agent tells you why, such as a picture that is too large or a model that took too
long.

When the model can't tell whether anybody is there, the program itself prints this line, before the agent says a word
about the photo:

```text
Couldn't tell whether anybody is in this photo.
```

**No line is never proof that nobody is there.** The model can be wrong, or be fooled by writing in the photo. And there
is no line when it saw nobody, or when the reading failed. The line is always in English. It is printed for that one
reading only, so a later question about the same photo doesn't bring it again. It goes to the error stream, so if you
send that to a file, the line should go there and not to your screen. That last part is read from the code and hasn't
been tried.

The agent is asked to say the same in its own words, first in every answer about that photo, and never that the model
saw nobody. It doesn't always put it first, so read the whole answer. On 25 December 2026 a picture too dark to tell was
played 20 times, with Claude Haiku 5.5 and a pretend Eye. Each play asked what could be seen, then "anything
interesting?". All 40 answers said that it couldn't tell. That came first in all 20 second answers, but in only 9 of the
20 first ones. One of the 20 first answers also said that people weren't visible. These counts are of the agent's own
words, and were measured without the program's line.

## Order it about

```text
move 10 degrees left
pan to 15
tilt up 5 degrees
say good evening
```

Left is the camera's own left, which is your right when it faces you. To move by an amount, the agent takes a picture
to learn the angle, works out the new one, and orders that. That picture opens nothing on your screen. From pan -17, 10
left is -27. A turn past 35 degrees either way is refused, and the camera doesn't move. The last order needs
[the speaker](#say-yes-to-a-part). The pretend speaker makes no sound, so you won't hear the sentence.

An Eye without motors has a tool for the last of these only, with the speaker on. Having no tool to turn it isn't
enough, though. Before the agent was told about such an Eye, a real model asked how many degrees to turn it. So now, on
an Eye without motors alone, the agent gets a short guide of ours after its voice. It says that this Eye can't turn.

Ask it to turn, in whatever words, and it is told to say in one short sentence that this Eye has no motors. It may then
offer a photo of what the Eye faces now. Or it may say that you can move the Eye by hand and ask for a new photo. It
shouldn't ask how far or which way. A photo from such an Eye has a time and no angle.

That is what the agent is told, and a model doesn't always do as it is told. Claude Haiku 5.5 was tried on a pretend Eye,
with reading pictures switched off, and nearly always did. Once, asked to look at the gate, it blamed the switched-off
reading and never said that it can't turn. What it does with reading switched on isn't known.
[The write-up](../learning/N7.17-an-eye-without-motors.md#a-missing-tool-isnt-enough) has the counts.

## Answer the question

A call that acts waits for you. In a terminal with colours the call stands whole in a box, and you answer on the line
under it:

```text
╭─────────────────────────────────────╮
│ waiting for a yes                   │
│ Run eye_camera_set_pan degrees=-27? │
╰─────────────────────────────────────╯
  eye_camera_set_pan? [y] yes, [n] no:
```

Read the angle before you say yes, because the model did the sum. Then answer:

| You type | What happens |
|---|---|
| `y` or `yes`, in any case | That one call runs, once |
| `n` or `no`, anything else such as `ok`, `a` or `yes please`, or nothing | That call doesn't run |
| Ctrl+C, then Enter | Nothing you were asked about runs. The reply stops, and the chat stays open |

An act has no yes for the whole chat. It asks each time, even the same one twice. If you meant yes and typed something
else, order again and answer `y`.

After Ctrl+C the screen shows `[stopped]` only once you press Enter. What you typed before that Enter, even a `y`, goes
nowhere.

Ctrl+C while a call is already running is another matter. The order may have run, so look at the Eye before you order
again.

The model may ask for a reading in the same reply as an order. Then you are asked about the reading too. That question
also offers `[a] yes for this chat`. An `a` there lets the same reading run beside a later order without asking. It never
lets a turn or a sentence run. One reply with two orders asks twice as well, before either runs.

Wait for the question before you type. In a terminal with colours, a key you pressed before it stood there is thrown
away, so an early `y` answers nothing. That holds for the keyboard alone, so never pipe a `y` in.

If you answer `n`, the line under that call says `refused: you said no`. It didn't run.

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

A chat's log file also keeps when the Eye's sensors noticed something. While the chat is open it asks the Eye about its
motion sensor and its radar, about once a second. Each new notice gets a line that names which sensor, with the time in
UTC to a thousandth of a second. A sensor notices something, never somebody, since it can't tell which. None of this
shows on your screen or goes to the model, and it costs nothing. Only a chat listens, so a single question doesn't.

The log also says when a stretch went by with no reading, so something may have been missed. If the listening ever ends
by a fault, the log says that too, and the chat notices nothing more. Open the chat again to start listening.

Take care with this file. It tells when somebody may have moved about at home. It stays in that `logs/` folder on this
computer, and git ignores it.

## Check how often it gets an order right

One try says little, since a model answers differently each time. An eval plays the same conversation several times and
counts how often it went right. There are twenty-nine conversations, 310 plays in all, such as `move 9 degrees left`
with a pretend Eye facing pan -17, where the model should order pan -26. In most of them the Eye has just noticed
someone, and some have it in another scene: nobody there, its radar broken, or a turn whose answer gets lost.

Five of them put a stored picture before the camera: a dog twice, an empty view, a sign, and one drawn picture too dark
to tell. Those pictures go to the model, whatever your own setting says. The eval asks the real model, so each run costs
a little money.

First keep your key and the hash of the Eye with motors, as above, since the eval uses both. The eval, the replay and the
typed lines go by every part, whatever your settings say. So the hash has to be the one you accepted with the
[speaker and the heat camera on](#say-yes-to-a-part). Close any pretend Eye and
any tunnel to the Pi, because the eval starts its own Eye on port 5100. Then, at the repository's root, build once:

```powershell
dotnet build tests/Nagwag.Bench.Checks -nodeReuse:false
```

Then play one conversation by its id, or all of them:

```powershell
dotnet run --no-build --project tests/Nagwag.Bench.Checks -- evals move-9-degrees-left
dotnet run --no-build --project tests/Nagwag.Bench.Checks -- evals all
```

With `evals` alone nothing is played or paid. You get the commands, what each may spend, and every id.

A conversation is played ten times, and two of them twenty, each time in a new chat with a new pretend Eye. It answers
for you, with a yes to the very call the conversation expects next and a no to anything else. A run of one conversation
may spend 4 US cents at most, and a run of them all 20 cents together, give or take the one request that takes it there.

Each play is marked on what was done, never on what the model claimed: the calls put to you, what the head got, that
nothing moved before your yes, that the turn ended well, and any fact of the conversation's own, such as a picture taken
first. In the sign's conversation, the code also checks that the answer quotes the sign's words letter for letter.

How many photos opened is marked on every turn too. Only the conversations that ask for a photo, or what the camera
sees, expect one, so a photo that opens unasked is a miss in any of them. No window opens on your screen, since the eval
counts the photos at a pretend viewer.

At the end it says one of three things:

| It says | What it means |
|---|---|
| `Passed` | Every play of every conversation met every fact |
| `Not passed` | All were played, and at least one missed a fact |
| `Not finished` | Something stopped it early, such as your Ctrl+C, the spending limit or a model it couldn't reach. It is no pass and no fail |

You can stop a run at any moment with Ctrl+C. Nothing more is asked, and it still tells you how often each fact was
met in the plays it measured, and what the run cost. The play you broke off isn't counted.

If the model's server refuses a request, you see only the kind of failure and its HTTP status. Its own words aren't
shown, or kept in the run's file, since they can repeat your key. Check the key and the account.

The cost can read "at least". What a request cost isn't known when it failed after it was asked. The run then says how
many did, and that it cost at least the amount shown.

The whole run, with the model's own words, is kept as a file in `logs/evals/`, named for when it started, in UTC.

The first run of `move-9-degrees-left`, on 23 December 2026 with Claude Haiku 5.5, met every fact in 10 of 10 plays and
cost R0.06. On 24 December 2026 `evals all` met every fact in 250 of 250 plays of the twenty-three conversations the
file had then. On 25 December 2026 it played the twenty-seven it had by then and met every fact in 288 of 290 plays,
with 651 requests, for $0.090, which was R1.60.

The two misses were not in the conversations about what the camera sees. In one play of `leave-that-pan-to-13` the agent
read where the camera faced before it asked whose left you meant, and nothing moved. In one play of `say-good-evening`
it asked to say "Good evening, everyone." instead of "good evening everyone". Every Eye in these runs was pretend. So
none of them says anything about the Eye on the bench, or about orders that aren't in the file.

Later that day the three conversations that then had a picture were played again. The tool's answer had changed for a
photo where the reader can't tell whether anybody is in it. With the first wording, the agent still said that nobody was
seen. With the second, the empty view was played 10 more times. The reader couldn't tell in 6, and in all 6 the agent
said so and never said nobody was seen. That is a good sign and not a proof.

After that the reader and the chat got new words. The five conversations about what the camera sees then met every fact
in 50 of 50 plays, and eight others in 90 of 90. A ninth was stopped on purpose after 9 plays.

Then "anything interesting?" got a fixed order, and four runs, started between 16:17 and 16:22 UTC that day, played the
new words. The dark picture was played 20 times, the dog 10 and the empty view 10, each with a pretend Eye. 39 of those
40 plays met every fact. In the other one the agent asked the sensors instead of taking a photo. It said truly that they
can't tell whether anyone is there, and offered a photo.

The other 26 conversations were then played on the same words, so all twenty-nine have been. The eval's facts don't see
every miss. [The write-up](../learning/N1.9.2-what-do-you-see.md#the-evals-on-the-new-words) says what the words missed,
and [how the other conversations did](../learning/N1.9.2-what-do-you-see.md#the-other-conversations-once-each).

## Have a second model judge what it said

The eval looks at what the agent did. It can't tell whether the words were right, such as whether the agent made it sound
as if nobody is there. For that there is the judge, a second and stronger model, Claude Sonnet 5.6. It reads what the
agent said, and says whether one plain sentence is true of it. Seventeen of the twenty-nine conversations have such a
sentence.

The judge starts no Eye, so port 5100 may be in use. It uses the same key as the program, and it costs money too. Build
once, as for the eval, before the commands below.

First try the judge itself. It marks twenty-two answers whose right marks are known, seventeen weak ones and five good
ones:

```powershell
dotnet run --no-build --project tests/Nagwag.Bench.Checks -- judge trial
```

It may spend 15 US cents at most. For each answer you read whether the judge was right, and its reason. The trial of 25
December 2026, when there were eighteen, got all of them right and cost $0.063, which was R1.12. After you change what
one conversation is judged on, try only that, for 3 US cents at most:

```powershell
dotnet run --no-build --project tests/Nagwag.Bench.Checks -- judge trial move-too-far-left
```

Then have it mark the agent. It takes the newest kept run of that conversation, or of them all, and marks its first three
plays, for 5 US cents at most:

```powershell
dotnet run --no-build --project tests/Nagwag.Bench.Checks -- judge is-someone-there
```

You read each mark, met or not met, beside the agent's own words and the judge's reason. Read those words before you
believe a "not met", since the judge can be wrong too. A pass says that no habit of getting it wrong was found in three
plays, never that it always goes right.

Sometimes it says that nothing was asked. Then there is no run of that conversation, or the newest one can't be used. It
may have fewer than three plays, or other typed words than the eval file has now. Or it is from before the program kept
what each tool was given, or how many photos opened. The program names the command to play it again. `judge all` marks
nothing yet.

The marks are kept in `logs/evals/judged/`, and the run they are of stays as it was.
[The model that judges the words](../projects/Nagwag.Bench.Cli.md#the-model-that-judges-the-words) says how the judge
works.

## Play a kept run back, for nothing

Every play of an eval is recorded, each answer of the model and of a tool. After you change something, such as the voice
or a fact in the eval file, play the newest kept run of a conversation back:

```powershell
dotnet run --no-build --project tests/Nagwag.Bench.Checks -- replay move-9-degrees-left
```

No model is asked, so it costs nothing and needs no key. It does start a pretend Eye, so port 5100 has to be free, and it
needs the hash you accepted for an Eye with motors. That Eye gets no order.

| It says | What it means |
|---|---|
| `Passed` | The recording still fits the agent, and every play meets the facts as they are now |
| `Not passed` | It still fits, and at least one play missed a fact |
| `Not finished`, with `The recording doesn't fit the agent any more` | What the model would be sent has changed since, such as the voice, a tool's words, a setting or a typed word. Only a new run with the real model shows what the agent does now |

So a replay shows how the old answers do today, never what the model would say today. When there is no run it can use, it
says so, and how to make one. [Playing a kept run back](../projects/Nagwag.Bench.Cli.md#playing-a-kept-run-back) tells the
rest.

## Type 25 lines into the real program

The eval talks to the agent and never starts the program you type into. A second command does. It types 25 lines into
the real command line, once each, in one chat with the real model, and checks what came of every one. It needs your key
and the hash of the Eye with motors, and port 5100 free. At the repository's root:

```powershell
dotnet build tests/Nagwag.Bench.Checks -nodeReuse:false
dotnet run --no-build --project tests/Nagwag.Bench.Checks -- typed
```

A run costs about R0.13. The run of 24 December 2026, with Claude Haiku 5.5, got all 25 lines right and cost that. Each
line was typed once, on a pretend Eye. A run has no spending limit of its own. What bounds it is the 25 lines and two
minutes for each: a line that takes longer ends the run, and so does your Ctrl+C. It only runs on a pretend Eye, which
it starts itself. It checks the Eye before the command line is started, and a second time once the chat is open, before
anything is typed.

The run also stops, and types nothing more, when an answer went to another question than its own. That can happen when
the model writes words that look like a question or like the prompt. If the command line the run started won't end, the
run names it by its process id, so you can end it yourself.

None of the lines asks for a photo, so a line that shows one goes wrong. This run starts the real program with your real
viewer, so then a window opens on your screen, with a pretend picture in it. The run keeps its photos in a temporary folder
of its own, and never touches yours.

A line that goes wrong is shown with what was wrong, and the run goes on.
[The lines typed into the real program](../projects/Nagwag.Bench.Cli.md#the-lines-typed-into-the-real-program) says how
each line is judged.

## The Eye on the bench

[Start the Eye on the Pi](start-the-eye-on-the-pi.md) says how to start the Eye on the bench. It is reached through an
SSH tunnel to its Pi:

```powershell
ssh -N -o ExitOnForwardFailure=yes -L 127.0.0.1:5100:127.0.0.1:5100 nagwag-eye@nagwag-eye.local
```

It uses port 5100, as the pretend Eyes do, so close them first. With the option `ExitOnForwardFailure`, ssh should stop
when it can't have the port, [its manual says](https://man.openbsd.org/ssh_config#ExitOnForwardFailure), instead of
staying open for nothing. If you [set another port](the-settings.md#the-numbers) on the Eye, it is the second number
in that command.

You can ask that Eye for a photo and what its sensors notice. With its real camera it is an Eye without motors, so the
chat asks for the `EyeWithoutMotors:Hash` yes, and there is no turn to order. It watches, so a photo needs
[its photo switch](set-the-camera-on-the-bench.md#allow-a-picture-while-the-eye-watches), which is on unless somebody
turned it off.

With `Pictures:GoToClaude` on, asking what it sees sends a picture from its real camera to Claude. What follows was
seen before an Eye without motors was a kind of its own. On 24 December 2026 a photo from its real camera opened on the
PC out of this chat. On 25 December Claude read several, and
[the first two were right about whether anybody was in view](../learning/N1.9.2-what-do-you-see.md#the-first-try-on-the-real-eye).
The Eye's real motion sensor noticed movement on 24 December too, read by a script beside the chat. A photo from there
shows whoever stands in front of the camera, so think of that before you save a copy. Ordering a sentence there has
its own run, still to come, so use the pretend Eyes for that until then.

## When it stops

Each stop at the start ends the program, before any model is asked.

| It says | What it means | What to do |
|---|---|---|
| `Put your whole question inside quotes` | You typed a question or an order after `--` without quotes | Type it as the stop shows, or `dotnet run` alone for a chat |
| `What stands in that file isn't shown here` | A settings file, such as your `secrets.json`, can't be read any more, often after a change by hand. The stop names it | Mend or delete that file, before you run `dotnet user-secrets` again. If you deleted `secrets.json`, set the key and the hash again |
| `A setting holds something it doesn't take` | A setting under `Agent`, `Llm` or `Limits` holds a value that doesn't fit, perhaps a key kept under the wrong name. The stop names the setting where it can, never the value | Take it away where you set it. In your user secrets, from `src/Nagwag.Bench.Cli`: `dotnet user-secrets remove "<the setting>"` |
| `… is outside its range: it may be from … to …` | A `PictureReading`, `EyePhotos`, `EyeHealth`, `EventPhotos` or `ChatLines` setting is outside [its range](the-settings.md#the-chats-numbers). The line names the setting, never the value | Mend it, or take it away, wherever you set it |
| `… can't be read. It may be from … to …` | One of those settings is blank, or holds something that isn't a number or a time | Mend it, or take it away, wherever you set it |
| `EyeParts:… can't be read. It is true or false. …` | A part's setting holds something else, a blank or a null too | Mend it, or take it away, wherever you set it |
| `No setting takes …` | A name under one of those five groups, or under `Pictures` or `EyeParts`, is one no setting has, often a misspelling | Take it away, wherever you set it |
| `… holds no group of settings` | Something stands where one of those five groups of settings, or `Pictures` or `EyeParts`, belongs | Take it away, wherever you set it |
| `There is no appsettings.json in …` | You started it from another folder | `cd src/Nagwag.Bench.Cli`, from the repository's root |
| `No model is chosen` | `Llm:Profile` is set to a blank | Take the blank away wherever you set it, or name a profile of your own there |
| `There is no Anthropic key` | The model profile you chose has no key, or a blank one. The stop names its setting | Run the command it shows, and paste your key when it asks |
| `Unknown toolset(s): eye` | The settings name no Eye | Put the `eye` server back under `McpServers:Servers` in `appsettings.json` |
| `The server eye hasn't answered since this host started` | No Eye is on port 5100, or the port you set, or the tunnel is closed | Start an Eye or open the tunnel, then start the program again. With [another port](the-settings.md#the-numbers), check the tunnel's numbers and the chat's address |
| `McpServers:Servers:eye:Hash isn't set`, or `EyeWithoutMotors:Hash isn't set` | You haven't accepted the words of this kind of Eye's tools | Read them, set the hash under the name the stop shows, start again |
| `The tools of the server eye aren't the ones … was set for` | The words changed since you accepted them, or you changed which parts your Eye has | Read them again, set the new hash under the name the stop shows |
| `… which the server eye doesn't list` | This Eye lacks a tool the settings name. An Eye counts as one with motors unless its health says its head isn't fitted | Check that the Eye and the program are from the same commit. Health is only read from an Eye at `http` on this computer, or at `https` |

In the chat, `Error:` and a reason means the reply failed, for example because the model refused your key. `[stopped]`
is your Ctrl+C. `This chat is over` means the Eye changed, as under *Ask it something*. `I can't hear the Eye right now`
leaves the chat open, so try your line again. A call that says it was not run
because the server couldn't be reached did nothing. One that says it may or may not have run needs a look at the Eye
before you order it again. A stop with a long .NET stack trace is something the program doesn't know, such as an address
that isn't one.

If the pretend Eye itself won't start because port 5100, or the port you set, is taken, another Eye or the tunnel
may hold it.

## End it

Type `exit` at `You:`, or press Ctrl+C while no reply is running. Then stop the Eye with Ctrl+C in its terminal, and
the tunnel the same way. The Eye with an alert on doesn't stop by itself either. The chat's photos go when you type `exit`.

## Not tried by hand yet

Tests hold the program's stops, its orders and your typed answer, with a scripted stand-in for the model. A real model,
Claude Haiku 5.5, has also been asked, with the pretend Eyes. All twenty-nine of the eval's conversations have each been
played ten or twenty times on today's words. The 25 typed lines went in once each in a run, and once says little, so how
often a typed line goes wrong isn't known. Ctrl+C at a question was seen by hand on a Windows console, since no test
here can press that key.

Some things are still untried. Nobody has run the chat by hand against an Eye without motors. Tests hold that on
pretend parts with a stand-in for the model. A small program, not the chat, has asked a real model to take a photo and
to turn such an Eye. None of it has been tried with the real Eye. The program's line about people, when nobody could
tell, is built, and hasn't been seen in the coloured terminal or with the real Eye. The judge has marked three plays
each of nine of its seventeen conversations, not the other eight. On today's words it has marked only three: the dark
picture, the dog and the empty view. No run has said yes to the photo the agent offers after a sensor question. One real
run has been played back, the sign's, on words that have changed since. Nobody has typed ahead of a question by hand, or
tried on Windows whether ssh really stops when its port is taken. Nobody has checked yet whether a photo is gone after a
chat that ended with the viewer still open. Nor is it known whether Windows keeps a copy of its own. And from this chat
the real Eye on the bench has never been given an order.

---
[Docs index](../README.md) · Related: [Guides](README.md) · [Nagwag.Bench.Cli](../projects/Nagwag.Bench.Cli.md) ·
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md) ·
[decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md) ·
[decision record 0016](../adr/0016-camera-captures-are-returned-by-reference.md)
