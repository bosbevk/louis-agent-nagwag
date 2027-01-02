# Change the Eye's settings

> **How-to.** Change a number the Eye or its chat works by, and see that it runs with it. **Elsewhere:** starting and
> stopping the Eye is in [Start the Eye on the Pi](start-the-eye-on-the-pi.md). The camera's still settings are in
> [Set the camera's settings on the bench](set-the-camera-on-the-bench.md).

![The settings at a glance: your own numbers for the Eye go in a file on its Pi, they say such things as how long a photo is kept, a number outside its range stops the start, going back takes a new window, and the chat has numbers of its own](diagrams/the-settings.svg)

Some of what the Eye does goes by a number you can change, such as how long it keeps a photo. It reads its numbers once,
as it starts, so a change counts after a restart. The chat you ask it from has a few
[numbers of its own](#the-chats-numbers), and a list of [what your Eye has](#what-your-eye-has).

`appsettings.json`, in the Eye's folder, lists every setting, at its default where it has one. Don't change your
numbers there on the Pi, since a new version replaces the whole folder. Put them in the Eye's own file,
`/etc/nagwag/eye.env`, which a new version leaves alone.

## The numbers

| Setting | What it says | Default | Allowed |
|---|---|---|---|
| `Photos:MaxAge` | How long a photo is kept before it is gone | `00:10:00`, ten minutes | `00:01:00` to `01:00:00` |
| `Photos:MaxFrames` | The most photos kept at once. The oldest close-up goes first, then the oldest of all | `20` | `2` to `100` |
| `Photos:MaxBytes` | The most memory all the kept photos take together, in bytes | `16777216`, which is 16 MiB | `16777216` to `33554432`, which is 32 MiB |
| `Speech:MaxCharacters` | The longest text the Eye says at once, in characters | `200` | `20` to `200` |
| `Speech:Deadline` | How long it may speak before it is cut off | `00:00:15`, fifteen seconds | `00:00:05` to `00:00:15` |
| `Speech:Cooldown` | How long it rests after it has spoken | `00:00:05`, five seconds | `00:00:01` to `00:01:00` |
| `Speech:VolumePercent` | How loud it speaks, in percent | `70` | `10` to `70` |
| `Controller:NewVisitAfter` | With the radar out, how long after somebody was last written down the next one can have an event of their own | `00:02:00`, two minutes | `00:00:10` to `00:02:00` |
| `Controller:FailedReadsToTell` | How many reads of the sensors must fail in a row before the Eye says so | `3` | `1` to `3` |
| `Controller:ClearPeriod` | How long the Eye waits after a visit or an alarm before it watches again | `00:00:30`, thirty seconds | `00:00:05` to `00:00:30` |
| `Controller:RecoveryObserveTime` | How long it keeps looking where it was, after a visit or an alarm, before its head turns home | `00:00:03`, three seconds | `00:00:01` to `00:00:03` |
| `Health:RefreshPeriod` | How often every part is checked | `00:00:30`, thirty seconds | `00:00:05` to `00:00:30` |
| `PresenceSensors:UnreadableNoteGap` | The least time between two log lines that say the same wire couldn't be read | `00:01:00`, one minute | `00:00:10` to `01:00:00` |
| `Retries:BoardFirstWait` | The first wait before the lost link to the siren's board is tried again. Each wait after it is twice as long | `00:00:01`, one second | `00:00:00.5000000` to `00:00:01` |
| `Retries:BoardLongestWait` | The longest wait between two of those tries | `00:00:04`, four seconds | `00:00:01` to `00:00:04` |
| `Retries:WorkTriesAgain` | How often the camera's own work, such as turning to look around, is tried again after it fails, before it is left until something changes | `3` | `3` to `6` |
| `Retries:CameraLookPeriod` | How often a camera that failed is looked at, to see whether it is time to try it again | `00:00:01`, one second | `00:00:00.2500000` to `00:00:01` |
| `Retries:LongestPinRelease` | How long the program waits, as it ends, for the board's wires to be let go | `00:00:02`, two seconds | `00:00:02` to `00:00:05` |
| `Connection:Port` | The port on the Eye's own computer where it answers | `5100` | `1024` to `65535` |
| `Controller:PresenceSamplePeriod` | How often the radar and the motion sensor are read | `00:00:00.500`, half a second | `00:00:00.5000000` only |
| `Controller:CorroborationWindow` | How long both sensors must be quiet before somebody counts as gone | `00:00:10`, ten seconds | `00:00:10` only |
| `Presence:ReadDeadline` | How long one read of the radar and the motion sensor may take | `00:00:01`, one second | `00:00:01` only |
| `Health:CheckDeadline` | How long one part's check may take before it counts as failed | `00:00:05`, five seconds | `00:00:05` only |
| `PresenceSensors:LinesPeriod` | How often the wires of the radar and the motion sensor are looked at | `00:00:00.100`, a tenth of a second | `00:00:00.1000000` only |
| `PresenceSensors:LinkSilenceBound` | How long the radar's link may bring nothing before it is opened afresh | `00:00:06`, six seconds | `00:00:06` only |
| `PresenceSensors:FaultsToLatch` | How many faults it takes before the motion sensor is given up until the next start | `3` | `3` only |
| `PresenceSensors:FaultWindow` | The time those faults are counted in | `1.00:00:00`, one day | `1.00:00:00` only |
| `PresenceSensors:ReopenFirstDelay` | The first wait before the radar's lost link is tried again. Each wait after it is twice as long | `00:00:00.500`, half a second | `00:00:00.5000000` only |
| `PresenceSensors:ReopenMaxDelay` | The longest wait between two of those tries | `00:00:10`, ten seconds | `00:00:10` only |

The Eye keeps its latest photos in memory, so that whoever asked for one can read it. When a new one doesn't fit, by
count or by memory, the oldest goes. A restart empties them all.

**A longer `Photos:MaxAge` means pictures of people stay in the Eye longer, and can be read longer.** A higher count or
more memory means more of them stay.

`Photos:MaxBytes` stops at 32 MiB, which is about 60 photos of the usual half a megabyte. The photos share the Eye's
512 MB with everything else it does, and more hasn't been measured on the Pi.

**If you change `Speech:MaxCharacters`, the chat asks you to accept the Eye's tools again.** The number is part of what
the Eye says about speaking, so the chat stops with "The tools of the server eye aren't the ones …" until you have read
those words and accepted them. The Eye's speaker is still a pretend one, so today you hear nothing at any volume.

**A shorter `Controller:NewVisitAfter` gives more people an event of their own while the radar is out.** An event is the
Eye's note that somebody was noticed. In made-up nights, about 7 in 10 people had one at two minutes, and about 9 in 10
at thirty seconds. The price is more events, about 46 a night instead of 27, and some of them are the same person again.
Now and then somebody who would have had one at two minutes has none, since somebody just before them had it. With the
radar working, the number makes hardly any difference. It can't be longer than two minutes, since the Eye would then
notice less.

A lower `Controller:FailedReadsToTell` only makes the Eye say sooner that it can't read its sensors. It can't be higher
than `3`, since the Eye would then say later that something is wrong.

A shorter `Controller:ClearPeriod` brings the Eye back to watching sooner after a visit. In made-up nights at five, ten
and twenty seconds, the same people had an event as at thirty. That's because the Eye also notes who comes while it
waits.

A shorter `Health:RefreshPeriod` checks the parts more often, so the Eye finds sooner that a sensor has come back. Where
checks fail now and then, it also changes who has an event. In made-up nights more people had one, though some who had
one at thirty seconds had none.

**Some numbers can't be changed yet.** `Controller:PresenceSamplePeriod`, `Controller:CorroborationWindow`,
`Presence:ReadDeadline` and `Health:CheckDeadline` decide together when somebody counts as gone and when a sensor counts
as broken. Another number for one of them could make the Eye notice less, or say later that something is wrong. Reading
the sensors faster wouldn't help either. In made-up nights it mostly gave slightly fewer events. The
`PresenceSensors` numbers marked `only` are held too. In made-up nights with a failing sensor or wire, other values made
the Eye notice less somewhere, even where they helped elsewhere.

A shorter `PresenceSensors:UnreadableNoteGap` only makes the log say more often that a wire can't be read. With a longer
one, a wire that heals and fails again inside the gap writes no second line. The Eye's health still shows it while it
fails.

`Retries:WorkTriesAgain` counts the tries after the first, so `3` means four in all. Above `3`, the Eye says later that
it has given this work up for now. At `6` the rests between tries add up to about 19 seconds instead of 7, not counting
the tries themselves. Each failed try is still in the log at once, and the Eye notices no less.

**If you change `Connection:Port`, change what reaches for it.** In
[the tunnel's command](ask-the-eye-from-a-terminal.md#the-eye-on-the-bench), the second number is the Eye's port. The
first number and the chat's `McpServers:Servers:eye:Address` must match each other. They change only if the near end
moves too, or if there is no tunnel. The Eye answers its own computer alone, whatever the port. A port something else
uses stops the start.

`Logging:Console:MaxQueueLength` is how many log lines may wait when nobody reads them, 2500 unless set. You may set
fewer. More is quietly held to 2500, and zero or less stops the start.

The other settings in `appsettings.json` are told in
[the device service's page](../projects/Nagwag.Devices.Service.md#configuration). A password or a key is never a
setting, so none goes in either file. The Eye holds none today.

## The zone the camera hangs in

`Device:TimeZone` is the zone the camera hangs in, by its IANA name, such as `Africa/Johannesburg`, and it sets the time
on a photo's strip. Left empty, or with a name the computer doesn't know, the Eye starts, and its log says
once that photos come without their strip.

## Change one

Do this by day, with nothing armed, and at a time when you can start the Eye yourself. A mistake in the file can leave
it stopped.

![The steps: write your line in the Eye's file, load the file in the window you start the Eye from, start it there, and see that it runs, or mend what the refusal names](diagrams/the-settings-flow.svg)

1. **On the Pi, open the Eye's file.**

   ```bash
   sudo mkdir -p /etc/nagwag
   sudo nano /etc/nagwag/eye.env
   ```

2. **Write one line for each number.** The name is the setting's, with two underscores where the table has a colon.
   The part before them, here `Photos`, is the setting's group. Put no space around the `=`. If the number already has
   a line, change that one.

   ```text
   Photos__MaxAge=00:05:00
   ```

3. **In the window you start the Eye from, load the file.** If the Eye is running, stop it first, with Ctrl+C in its
   window. The Eye doesn't read the file by itself, and another window doesn't have what you loaded here.

   ```bash
   set -a; . /etc/nagwag/eye.env; set +a
   env | grep __
   ```

   The second line shows what you loaded, so look for your number there. If the window says `command not found`, most
   likely a line in the file has a space beside its `=`.

4. **Start the Eye in that window**, by [the Pi guide's start line](start-the-eye-on-the-pi.md#the-steps). Leave your
   setting out of that line, since the start line wins over the file.

5. **See that it runs**, by [the log and one question](start-the-eye-on-the-pi.md#see-that-it-runs). Then find the line
   that starts `Not at their default:`. It names every setting of the Eye's own that isn't at its default, by name and
   never by number, with a colon where you wrote two underscores. Yours should be in it. If it isn't, and you didn't
   write the default itself, its name is misspelt.

## Write a time with all three parts

A time is hours, minutes and seconds, so `00:05:00` is five minutes. With fewer parts,
[.NET reads something else](https://learn.microsoft.com/dotnet/api/system.timespan.parse): `1:00` is one hour, not one
minute, and a bare `30` is thirty days.

A day goes before the time, with a point, so one day is `1.00:00:00`. Don't write `24:00:00` for it, since .NET reads
that as twenty-four days.

A bare `30` is more than `Photos:MaxAge` allows, so the Eye refuses it. `1:00` is allowed, so the Eye starts and
keeps your photos for an hour without a word.

## If it won't start

The window fills with an error. One line in it says what is wrong, such as this one for a photo kept two hours:

```text
Photos:MaxAge is outside its range: it may be from 00:01:00 to 01:00:00.
```

| What it says | What to do |
|---|---|
| `… is outside its range: it may be from … to …` | Write a number inside the range it names |
| `… is outside its range: for now it may only be …` | Take the line out, since only the default is allowed |
| `No setting takes …, so the device service did not start` | The name is misspelt, or this version doesn't have it. Correct it, or take the line out |
| `… can't be read, so the device service did not start. …` | It doesn't repeat what you wrote. Write the value as the table above shows it: a time in three parts, a count or bytes in digits alone |

Mend the file, then load it and start the Eye again.

One mistake doesn't stop the Eye: a misspelt group. With `Photo__MaxAge` nothing reads the line and the Eye runs on its
default. The sign is that `Photos:MaxAge` is missing from the start's `Not at their default:` line.

## Go back

**To a default**, take the line out of the file and start the Eye from a new window. The old window still remembers the
value it loaded.

**To an older version of the Eye**, first take out the lines it doesn't know, and use a new window for it too. A version
that has the group refuses to start on a name it doesn't have. A version with no such group ignores the line and keeps
its own number, without saying so. A version from before the `Photos` settings does that with every `Photos__`
line.

## The chat's numbers

The [chat](ask-the-eye-from-a-terminal.md) on your computer has numbers of its own, for getting a photo from the Eye,
reading the Eye's health, having the AI read a picture,
[opening a photo by itself](ask-the-eye-from-a-terminal.md#let-a-photo-open-by-itself) and how often it speaks first.
It reads them once, as it starts. They never go in the Eye's `eye.env`.

| Setting | What it says | Default | Allowed |
|---|---|---|---|
| `PictureReading:OnePicture` | How long the AI may take to read one picture, from when it begins on it. The watchman's first look of a turn gets 5 seconds more, for its list of people, and 5 more when the AI says where things are. A slow AI on your own computer needs more | `00:00:20`, twenty seconds | `00:00:10` to `00:01:30` |
| `PictureReading:SeveralPictures` | How long the AI may take over several pictures at once. The chat sends one at a time today | `00:00:30`, thirty seconds | `00:00:30` to `00:02:00` |
| `PictureReading:PictureBytes` | The biggest picture that is sent to the AI, in bytes | `7340032`, which is 7 MiB | `3145728` to `7340032`, which is 3 to 7 MiB |
| `PictureReading:TogetherBytes` | The most all the pictures of one question may take together, in bytes. It does nothing while one is sent | `20971520`, which is 20 MiB | `7340032` to `20971520`, which is 7 to 20 MiB |
| `PictureReading:AnswerTokens` | The longest answer you pay for, in tokens. With too few, a busy picture's answer breaks off and isn't used. The watchman's first look gets 1000 more for its list of people, and 1500 more when the AI says where things are, never above 8000 in all. A photo you ask for gets both when the AI says where things are | `4000` | `1000` to `8000` |
| `PictureReading:ToldLines` | The short lines the AI is told each of its two lists may have | `12` | `4` to `18` |
| `PictureReading:ToldLetters` | The letters the AI is told one line may have | `200` | `100` to `300` |
| `PictureReading:HeldLines` | How many lines of each list are read. Lines after them are left out, and the reading says that a part was lost | `18` | `18` to `36` |
| `PictureReading:HeldLetters` | How many letters of a line are read. A longer one loses its end, and the reading says that a part was lost | `300` | `300` to `600` |
| `PictureReading:FirstSide` | The longest side, in pixels, of the small copy the watchman reads at once when somebody comes, so you hear who is there before he has looked properly. A smaller one is read sooner and costs less, and may miss somebody far off | `1152` | `512` to `2576` |
| `EyePhotos:Time` | How long one try at a photo may take once it is its turn at the camera, from reaching the Eye to having the whole picture | `00:00:30`, thirty seconds | `00:00:15` to `00:01:00` |
| `EyePhotos:TurnWait` | How long your photo waits for its turn at the camera before you hear that the camera is busy | `00:00:20`, twenty seconds | `00:00:20` to `00:01:00` |
| `EyePhotos:ReplyBytes` | The largest single answer the chat takes from the Eye while getting a photo, in bytes | `16777216`, which is 16 MiB | `12582912` to `33554432`, which is 12 to 32 MiB |
| `EyePhotos:SaidLetters` | How many letters of the Eye's own words about a photo are kept | `500` | `100` to `2000` |
| `EyeHealth:Patience` | How long the chat waits for the Eye's health, each time it asks | `00:00:05`, five seconds | `00:00:03` to `00:00:15` |
| `EyeHealth:ReplyBytes` | The largest answer the chat takes when it asks for the Eye's health, in bytes | `16384`, which is 16 KiB | `8192` to `65536`, which is 8 to 64 KiB |
| `EventPhotos:Between` | The least rest between two photos that open by themselves | `00:01:00`, one minute | `00:00:30` to `00:10:00` |
| `EventPhotos:LookEvery` | How often the chat looks whether the Eye has opened its event | `00:00:01`, one second | `00:00:00.5000000` to `00:00:02` |
| `EventPhotos:LookFor` | How long the chat goes on looking, from the movement | `00:00:03`, three seconds | `00:00:02` to `00:00:10` |
| `ChatLines:InHand` | The most lines each sensor may have in hand. A line spends one, and ten minutes in which that sensor notices nothing give one back | `12` | `1` to `30` |
| `ChatLines:LineGap` | The least time before the same sensor may have another line | `00:00:10`, ten seconds | `00:00:05` to `00:01:00` |
| `ChatLines:GatherAfter` | How long the oldest thing that was only counted waits for the message that tells it | `00:10:00`, ten minutes | `00:01:00` to `00:10:00` |
| `ChatLines:SameAgainAfter` | How long makes a run of the same thing, and how often the chat then tells it | `01:00:00`, one hour | `00:10:00` to `01:00:00` |
| `Awake:NextLookAfter` | How long after a look the next may begin, while the sensors notice something. None means at once | `00:00:00` | `00:00:00` to `00:10:00` |
| `Awake:LongestPause` | The longest he waits before he looks again by himself, while photo after photo shows nobody and nothing new. The first pause is 2 seconds, the next 5, and then this long. Whatever moves is looked at at once all the same. None means no pause | `00:00:10`, ten seconds | `00:00:00` to `00:01:00` |
| `Awake:NoLookToldAgainAfter` | How long until he says the same reason once more for why he couldn't look, while it goes on. Another reason he says at once | `00:10:00`, ten minutes | `00:01:00` to `01:00:00` |
| `Awake:StillLookingEvery` | The least time from one of his lines to one that only says what he saw when nothing was new | `00:00:15`, 15 seconds | `00:00:10` to `00:10:00` |
| `Awake:StillTryingEvery` | The least time from one of his lines to one that only says he still can't see and is trying again, while look after look fails | `00:01:00`, one minute | `00:00:10` to `00:10:00` |
| `Awake:VisitOverAfter` | How long nothing is noticed before whoever comes next is a new visit. The event in the folder of photos ends earlier when you are told that it is quiet again. With an `Awake:NextLookAfter` it has to be at least a minute longer than that, or the program doesn't start | `00:10:00`, ten minutes | `00:02:00` to `00:30:00` |
| `Awake:TurnTime` | The longest one turn may take. It has to be 30 seconds, as much more as `PictureReading:OnePicture` is past 20 seconds, and five more for each look after the first. A longer one costs you time: the next look begins only when this one has ended. The first line about somebody new never waits for it | `00:01:00`, one minute | `00:00:30` to `00:03:00` |
| `Awake:WordsWithin` | How long the AI has to find its words before the program itself tells you who came or left. None means the program tells you at once, and the AI adds only what says more | `00:00:00` | `00:00:00` to `00:00:30` |
| `Awake:FullLookEvery` | How long the AI's looks may be read from a smaller photo before one is at full size. It counts only for an AI with a `LookSide` that doesn't run on this computer | `00:01:00`, one minute | `00:00:10` to `00:05:00` |
| `Awake:SameStepAgainAfter` | How long after somebody did a thing the very same thing of theirs wakes the AI again. None means each time, so whoever walks up and down is looked at anew each time | `00:00:00` | `00:00:00` to `00:10:00` |
| `Awake:HandsEvery` | The least time from one close look at somebody's hands to the next. Each takes the AI about a second more. None means it never looks closer. The program that finds people on a photo says where they are, so it works with every AI that looks | `00:00:10`, ten seconds | `00:00:00` to `00:10:00` |
| `Awake:PhotoEvery` | How often the Eye takes a photo while the sensors notice something, also while the AI reads one or answers. Three seconds, `00:00:03`, shows more of what happens, and keeps the camera warmer. None means one photo at a time: the next comes once the AI is done with the last, and nobody looks while the Manager agent answers. A warm Eye takes fewer whatever this says | `00:00:05` | `00:00:00` to `00:01:00` |
| `Awake:ToolCalls` | The most tools one turn may call, a refused call among them. It has to be one more than its looks. Past `Limits:Turns:ToolRounds`, only calls made in one reply fit | `10` | `2` to `14` |
| `Awake:Looks` | How many looks one turn has at its one photo, to ask about what isn't clear. Left blank, it has as many as its time and calls have room for, up to four. A number of your own that doesn't fit stops the start | blank, as many as fit, up to four | `1` to `7` |
| `Awake:AnswerLetters` | The most letters of its answer you see. A longer one ends at a whole sentence and says "I saw more than this. Ask me." | `600` | `240` to `600` |
| `Awake:PhotosKept` | How many offered photos stay in memory while the chat runs, the newest ones. As many more of the visit that goes on stay beside them | `50` | `1` to `200` |
| `Awake:PhotoBytes` | How large each of those two sets may be together, in bytes | `134217728`, which is 128 MiB | `16777216` to `536870912`, which is 16 to 512 MiB |
| `Spotter:Threads` | How many of your computer's threads the program that finds people on a photo works on. More is quicker, and leaves less for the rest | `4` | `1` to `64` |
| `Spotter:Card` | Which of your computer's graphics cards it looks on, counted from 0. Where that card can't be used, it looks on the processor, and the chat says so | `0` | `0` to `7` |
| `Spotter:BoxScore` | How sure it has to be of somebody, from 0 to 1. A lower one finds more people, and more that aren't there | `0.3` | `0.3` to `0.9` |
| `Spotter:LongestLook` | The longest it may take over one photo | `00:00:01.5`, a second and a half | `00:00:01` to `00:00:05` |
| `Spotter:LookWaits` | How long a look of the AI waits for it. After that the AI looks alone | `00:00:01`, one second | `00:00:00` to `00:00:02` |
| `Spotter:CloseUps` | The most close-ups of what it found that the AI gets with one photo. Each makes the look dearer and slower | `2` | `1` to `4` |
| `Spotter:AnimalStaysFor` | How long an animal has to be found at the same place before it is part of the view and doesn't count until it moves. A tree that looks like one is left out this way. A person always counts | `00:01:00`, one minute | `00:01:00` to `00:10:00` |
| `Spotter:AnimalPhotos` | On how many photos it has to be found there too | `3` | `3` to `20` |
| `Spotter:AnimalOverlap` | How much two finds have to cover each other to be at the same place, from 0 to 1. A lower one takes in more round the place | `0.4` | `0.3` to `0.9` |
| `Spotter:AnimalForgottenAfter` | How long after the last find at a place the place is forgotten | `00:10:00`, ten minutes | `00:01:00` to `01:00:00` |
| `MaybePerson:SettledAfter` | How long something that may be a person has to stand still, with the AI seeing nobody in it, before the chat stops telling of it | `00:00:12`, 12 seconds | `00:00:12` to `00:01:00` |
| `MaybePerson:RecheckEvery` | How often such a thing gets a close look again | `00:01:00`, one minute | `00:00:15` to `00:01:00` |
| `MaybePerson:ToldAgainAfter` | How long after you read of it one that is still there is told again | `00:10:00`, ten minutes | `00:01:00` to `00:10:00` |
| `MaybePerson:LinesEvery` | The least time between two lines that say maybe | `00:01:00`, one minute | `00:00:10` to `00:01:00` |
| `WarnAtOnce:StaysLongAfter` | How long somebody may be there before you are warned that they stay long | `00:02:00`, two minutes | `00:01:00` to `01:00:00` |
| `WarnAtOnce:NightFrom` | When the night begins, by your computer's clock. A covered face is warned of at night only | `18:00:00` | `12:00:00` to `23:59:00` |
| `WarnAtOnce:NightUntil` | When the night ends | `06:00:00` | `00:00:00` to `12:00:00` |
| `KeptPhotos:Days` | How many days an event's photos stay [on your PC](#the-photos-kept-on-your-pc) | `7` | `1` to `365` |
| `KeptPhotos:Gigabytes` | How much room all those events may take together, in gigabytes | `20` | `1` to `2000` |
| `RememberedPeople:Most` | How many people the AI can know again by their number, such as man 1, while the chat runs. Past it, the one not seen for longest is forgotten | `20` | `5` to `50` |
| `EyeLine:EyePort` | The port the Eye's service listens on, on the Eye itself | `5100` | `1` to `65535` |
| `EyeLine:Patience` | How long the chat waits for the line to the Eye at its start | `00:00:20`, 20 seconds | `00:00:05` to `00:01:00` |
| `EyeLine:ConnectTime` | How long ssh may take to connect | `00:00:10`, ten seconds | `00:00:03` to `00:00:30` |
| `EyeLine:AliveEvery` | How often ssh checks that the line still lives | `00:00:10`, ten seconds | `00:00:05` to `00:01:00` |
| `EyeLine:AliveMisses` | How many of those checks may stay unanswered before the line ends | `3` | `1` to `10` |
| `EyeLine:RetryAfter` | How long the chat waits before it opens a lost line again, the first time | `00:00:02`, two seconds | `00:00:01` to `00:00:30` |
| `EyeLine:RetryAtMost` | The longest that wait grows to | `00:01:00`, one minute | `00:00:30` to `00:10:00` |
| `EyeLine:StartRetryAtMost` | The longest wait between two tries while the chat waits at its start for an Eye that isn't on; the first is `RetryAfter` | `00:00:30`, 30 seconds | `00:00:05` to `00:05:00` |
| `ModelPictures:gemma:PacketPhotos` | How many photos `gemma` reads to say what somebody is doing. The newest in a row go, together on one film strip while `PacketWay` is `film-strip` | `6` | `1` to `6` |
| `ModelPictures:gemma:PacketEarlierSide` | The longest side, in pixels, of each of those photos but the newest, which keeps the size of `LookSide`. Smaller ones are read sooner, and show well enough how somebody moved. Blank is as large as the newest | `576` | `512` to `2576` |
| `ModelPictures:gemma:PacketAnswerTokens` | The longest answer of `gemma` about what somebody is doing, in tokens. What is cut off counts as far as it came | `300` | `80` to `1000` |
| `ModelPictures:gemma:PacketsAtOnce` | How many packets of fast photos `gemma` reads at once, the newest first. On one graphics card two at once make each answer nearly twice as late | `1` | `1` to `4` |

The `Spotter` rows are for a program on your own computer that looks for people before the AI does. Close-ups of
what it finds go to the AI along with the photo. The chat shows what each of the two saw. When only one of them sees
somebody, you read that there may be a person, and the four `MaybePerson` rows say how often. Its files belong in a
folder `spotter` beside the program's own, or where `Spotter:Folder` says, as a full path. Without them the chat says
once that the person finder isn't working, and the watch goes on without it.

`ModelPictures:gemma:PacketWay` is `film-strip`: `gemma` gets those photos as one picture, a strip of film with the
number, date and time over each photo, which it reads sooner than six pictures. It always gets a strip, whether the
person finder found somebody, found nobody, was too late, failed or isn't there. Only when a strip can't be drawn, such
as from a broken newest photo, do they go one by one. On a strip with no close-up beside it `gemma` can miss people, and
the log says of each such strip why it had none. With `separate` the photos always go one by one. `PacketEarlierSide`
holds only for photos that go one by one. With `collage` it gets what the paid models get. Their own `PacketWay` is blank.

The last three belong to a model, so any other profile may have them too, under its own name. The first two are blank for
the others: such a model gets one collage and the newest photo, and the usual room for its answer. Both do nothing while
`Awake:ReadVisitActions` and `Awake:FastPhotos` are both `false`. The second ships as `true`, for the five pairs below too.
`PacketsAtOnce` works with `Awake:FastPhotos` only. It is `2` for `anthropic` and `sonnet`, which run in the cloud, and
one where it is blank.

`Awake:ReadVisitActions` is `false` by default. Set it to `true` to let the desktop watch ask what somebody is doing
using up to six earlier captures from the same visit and the current photo. It uses photos already taken and the
same permission to send them to the model. How large they go is
[each model's own](#whether-the-ai-marks-your-photos) too.

`Awake:FastPhotos` is `true` by default. The Eye then takes a photo every half second while the sensors notice
something. The AI looks at them three seconds at a time, and each is kept on your PC as it comes in. `Awake:PhotoEvery`
does nothing then. The Eye has to allow it as well, with `CameraFeed:KeepOpen` and `CameraFeed:FastPhotos` in its own
settings. When it doesn't, or is too warm or runs an older program, the chat says why once and goes on with single
photos. At `false` the Eye gives single photos only, as often as `Awake:PhotoEvery` says.

Either sensor is enough for these photos. When only one of them notices something, each new movement has them for a
minute, and an hour has 15 minutes of that at most. The chat says so when they are used up. While both notice something
the Eye goes on for as long as they do. These numbers are in the Eye's own code, and no setting changes them.

The watch warns you at once of five things, and each has a switch that is `true` by default. `WarnAtOnce:Weapon` is for
what looks like a weapon or a break-in tool, `WarnAtOnce:GettingIn` for somebody who tries a gate, a door or a car,
`WarnAtOnce:Climbing` for somebody who climbs a wall or a fence, `WarnAtOnce:CoveredFaceAtNight` for a covered face at
night, once two looks in a row show it, and `WarnAtOnce:StayingLong` for somebody who stays longer than
`WarnAtOnce:StaysLongAfter`. Set one to `false` and that warning stops. You still read who came and what they do. In doubt you are warned, so somebody of your own who opens
the door gives a warning too. The same warning about one person comes once in a visit.

### What looking may cost

No setting here limits money. You set that limit where you pay for the AI, in your account with its provider, and it then
holds for everything that uses your key. The program counts what each request costs and never stops for it. When the
provider says that the credit is used up or its limit is reached, the chat says so and the sensors go on. It tries
again every minute while they notice something, and says when it can look again. Until then each new visit gets one line
that says since when it can't look, and a visit that goes on gets it again once an hour. Ollama's cloud is the one
exception we know of: when a plan's own limit is reached there, its answer looks like that of a busy minute, so you read
that the look failed, and it tries again after ten seconds.

A settings file from before may still hold `Awake:DayDollars`, `Awake:DayLooks` or `Awake:TurnDollars`. The chat starts
as usual and takes no notice of them, whatever they say. One line at its start names the ones it found and says that they
are no longer a limit. Take them out and the line goes. An `Awake:WaitForPerson` in such a file sets nothing
either, since the watch never waits for you.

### Keep a number of your own

Keep your own number in the chat's user secrets, from the program's folder:

```powershell
cd src/Nagwag.Bench.Cli
dotnet user-secrets set "PictureReading:OnePicture" "00:00:25"
```

If the chat says a settings file can't be read, mend or delete that file first, since `dotnet user-secrets` prints what
stands in a file it can't read, every key in it. For one window only, set the variable where you start the chat, with two
underscores for the colon. It wins over your user secrets:

```powershell
$env:PictureReading__OnePicture = "00:00:25"
```

A wrong value stops the chat's start with a line that names the setting and what it may be, and never repeats the value.
[The chat's guide](ask-the-eye-from-a-terminal.md#when-it-stops) lists those lines. To go back to a default, remove the
secret with `dotnet user-secrets remove "PictureReading:OnePicture"`, or the variable with
`Remove-Item Env:PictureReading__OnePicture`.

## Whether the AI marks your photos

Some AIs can say where in a picture something is. The photo you open then has marks on it. Each profile in
`Llm:Profiles` says so for its own model, so `anthropic` stands below for the profile you use. They are set the same way
as the chat's numbers.

| Setting | What it says | Default |
|---|---|---|
| `ModelPictures:anthropic:Places` | How that AI says where things are: `pixels`, `thousandths`, or `none` when it doesn't. Left out it is `none` | `pixels`, and `none` for `sonnet`, `ollama` and `gemma` |
| `ModelPictures:anthropic:LongestSide` | The longest side, in pixels, at which that AI sees a picture, a number above 0. It has to be there with `pixels` | `2576` |
| `ModelPictures:anthropic:MostTokens` | The most tokens a picture may be for that AI, a number above 0. It has to be there with `pixels` | `4784` |
| `ModelPictures:anthropic:LookSide` | The longest side, in pixels, of the photo that AI reads for a look that begins by itself, 512 to 2576. A smaller photo is read sooner, but somebody small or far may be missed in it, so some looks are at full size all the same, and so is a photo you ask about. An AI on this computer gets every photo at this size instead. A collage and the photos of an action keep to it too, and the photo on your disk stays whole. Blank is the photo as it was taken | blank, `1152` for `ollama` and `800` for `gemma` |

The two sizes belong to one AI. When you change the model of a profile, give it that model's own two sizes, or set
`Places` to `none`. `sonnet` can mark photos too, but it costs more a look, and how much isn't measured yet. So its
`Places` is `none` until you set it to `pixels` with both sizes, which are the same as above.

Some AIs count in thousandths of the photo's width and height instead, whatever size it has. A Qwen 3.5 model did so on
the few photos we tried. For such an AI set `Places` to `thousandths`. It needs neither size, and any left there are not
used. When you don't know how an AI counts, leave `none`: with the wrong word a box can stand in the wrong place.

With `Places` at `none` a look costs a little less, and the AI isn't asked where things are. The boxes on your photos are
then the ones RF-DETR found, round people, animals and vehicles. Without RF-DETR your photos have no marks.

## A model that is ready before anybody comes

A model on your own computer has to be loaded before it can look, and that made the first look take far longer than the
later ones. Ollama unloads a model five minutes after its last use. So the chat asks such a model something tiny as it
opens, and again from time to time while it is open. You see nothing of it. Each profile says so for its own model, so
`ollama` stands below for the profile you use. You set them the same way as the chat's numbers.

| Setting | What it says | Default | Allowed |
|---|---|---|---|
| `ModelWarmth:ollama:Warm` | Whether the model is kept loaded while the chat is open. Left out it is `false` | `true` for `ollama`, `false` for `anthropic`, `sonnet` and `gemma` | `true` or `false` |
| `ModelWarmth:ollama:AskEvery` | How long the chat waits from one such ask to the next | `00:04:00` | `00:00:30` to `01:00:00` |
| `ModelWarmth:ollama:StayLoaded` | How long Ollama is told to keep the model after an ask. It has to be longer than `AskEvery` | `00:05:00` | `00:01:00` to `02:00:00` |

After you close the last chat the model stays loaded a little longer and then goes by itself, at most `StayLoaded` after
the last thing any chat asked it: with the numbers above, within five minutes. Nothing unloads it sooner, so closing one
window never takes it from another. If two chats use two different models on your computer and your graphics card can't
hold both, Ollama swaps them each time one is asked. Set `Warm` to `false` for one of them then.

A profile of your own is only kept ready when you say so, since the chat can't tell by itself that its model is on your
computer. Turning `Warm` on for a model that costs money makes it cost money while nobody is there: each ask is a small
request, counted like any other. When nobody gave the model's price, its cost is written down as unknown.

## Which model each agent runs on

Two agents work for you. The Looking agent reads every photo and says what is on it. The Manager agent is the one you
talk to; it is also the watchman that tells you what the looks came to, and it gets the Looking agent's words, never a
photo. Each has a model and an effort of its own, and you set them the same way as the chat's numbers.

| Setting | What it says | Default | Allowed |
|---|---|---|---|
| `Agents:LookingAgent:Profile` | The model that reads the photos | blank, the one `Llm:Profile` names | a name under `Llm:Profiles` whose model can see: `anthropic` (Haiku), `sonnet`, `gemma`, or one of your own |
| `Agents:LookingAgent:Effort` | How hard it thinks over a photo, whoever asked for it | blank | `off`, `low`, `medium` or `high` |
| `Agents:ManagerAgent:Profile` | The model you talk to | blank, the one `Llm:Profile` names | a name under `Llm:Profiles` |
| `Agents:ManagerAgent:Effort` | How hard it thinks, in the chat and as the watchman | blank | `off`, `low`, `medium` or `high` |
| `Awake:ManagerThinking` | How hard it thinks as the watchman alone, whatever the row above says | blank, `low` in the three `haiku-…` files | `off`, `low`, `medium` or `high` |

With all five blank nothing changes: both agents run on the model of `Llm:Profile`. An effort you write wins over
`Awake:Thinking` and over the model's own `Thinking`; left blank, those two go on as before. What you choose for the
Manager never changes the Looking agent. A model that can't stop thinking takes `off` as the least it can do. More
thinking makes a look slower and cost more, and how much isn't measured yet.

So Haiku can think a little while it watches and more when you type something. With the `haiku-…` files the watchman
thinks at `low`, your chat goes by the model's own `Thinking`, which is `medium`, and a look by itself goes by
`Awake:Thinking`, which is `off`. Over 24 invented scenes, the watchman's Haiku took 2.2 seconds an answer at `low` and
1.6 at `off`, and told a maybe as sure once instead of seven times.

To have Sonnet look, thinking a little, and Haiku manage, from the program's folder. Your photos then go to Anthropic, so
the chat starts only with [`Pictures:StayHere`](#where-your-photos-go) at `false`:

```powershell
dotnet user-secrets set "Agents:LookingAgent:Profile" "sonnet"
dotnet user-secrets set "Agents:LookingAgent:Effort" "low"
dotnet user-secrets set "Agents:ManagerAgent:Profile" "anthropic"
dotnet user-secrets set "Agents:ManagerAgent:Effort" "off"
```

Each profile has its own key, so `sonnet` wants one too, under `Llm:Profiles:sonnet:ApiKey`, even if it's the same as
the other's. [The chat's guide](ask-the-eye-from-a-terminal.md#pick-another-model) shows how to set it. As it opens, the
chat shows a row for each agent with its model and its effort, and says where your photos go. It doesn't start on an
agent, a model or an effort it doesn't know, without a key one of them needs, or with a Looking agent you put on a model
that can't see. It names the setting then, and never repeats what you wrote there.

### In which form the watchman gets a scene

The watchman never gets a photo. The program tells it instead who and what is there, what happened and what is new. That
is the scene, and it can go as text, as JSON or as a simple drawing in SVG. All three say the same, but each model reads
one better than another, so you choose it for each profile.

| Setting | What it says | Default | Allowed |
|---|---|---|---|
| `ModelScenes:anthropic:Forms` | The forms in which that AI gets the scene, in this order | `json`, and `text` for `gemma` | a list of one to three of `text`, `json` and `svg`, each once |
| `Scenes:BackgroundFile` | Your drawing of the place, an SVG file. With it the scene can say where somebody stands and what is next to them | blank, and those are "not known" | the whole path of a plain SVG file |

A profile with no list gets `json`. The start stops at a list or a drawing it can't use, and names the setting. What a
drawing may hold is [in the pack's page](../projects/Nagwag.Packs.Watch.md#the-scene-in-place-of-a-photo).

.NET lays lists over each other place by place. So a list of one that you write over a list of two would still have the
second one of before. The program doesn't start on such a list, and names the setting: make both the same length, or
take one of them away.

The watchman never gets your drawing of the place itself, whatever forms you choose, only the words that follow from
it, such as "Stands on: gravel". Your own copy of the scene, [beside the kept
photos](ask-the-eye-from-a-terminal.md#look-back-at-what-the-watchman-saw), does have it.

The defaults come from asking Haiku and Gemma about the same 24 invented scenes in each form, and in two forms
together. These are the scenes each got right, out of 24. The form that stands first is down, and the second across.
Where the two are the same, it is that form alone.

| First form | Haiku: `text` | Haiku: `json` | Haiku: `svg` | Gemma: `text` | Gemma: `json` | Gemma: `svg` |
|---|---|---|---|---|---|---|
| `text` | 22 | 23 | 22 | 12 | 10 | 12 |
| `json` | 23 | 24 | 22 | 8 | 10 | 11 |
| `svg` | 21 | 23 | 24 | 10 | 10 | 9 |

With all three together Haiku got 22 right, and Gemma 7. So more forms are no better, and Haiku manages better than
Gemma. Sonnet and the Ollama model weren't asked: their `json` is what a profile gets when nobody measured it. The
drawings asked about here had the yard behind the figures, which the watchman's own drawing leaves out.

### One program, a settings file for each pair

To try several pairs side by side, give each a small file of its own and name it at the start. Five lie beside the
program: `haiku-sonnet.json`, `haiku-haiku.json`, `haiku-gemma.json`, `gemma-haiku.json` and `gemma-gemma.json`. The
Manager agent's model comes first, the Looking agent's second. Only the two that end in `-gemma` start as the program
comes: with the other three photos would leave this computer, and `Pictures:StayHere` stops that.

```powershell
& '.\louis-agent Eye.exe' --settings haiku-gemma.json
```

The window's title then shows the pair, such as `claude-haiku-5-5 : gemma-4-e4b - louis-agent Eye`. Without
`--settings` the title stays "louis-agent Eye". What the file holds
counts over `appsettings.json`, and everything it doesn't name stays as it was. Your user secrets, the variables and the
command line count over the file, so an agent's profile set in one of those wins over every pair. A file of your own
needs only what differs. Name it as it lies beside the program, or by its whole path. A file that isn't there or can't
be read stops the start, which says so. So does a key in one, told by the setting's name or by a value that starts with
`sk-`. The chat names the setting without showing the key: keys stay in your user secrets.

From a checkout, `pwsh -File src/Nagwag.Bench.Cli/publish-the-five-icons.ps1` publishes the program once, into
`Documents\louis-agent-eye\program-next`, and puts a shortcut for each pair on your desktop. It leaves your other
program folders alone. The settings files in `program-next` are replaced by the new ones each time, and only two
things in them are carried over: the folder you set in `KeptPhotos:Folder`, and `KeptPhotos:OnlyPeopleCarsAnimals` when
you switched it on. Yours are copied first, to a `settings-before-…` folder in there
that the script names, so take your other changes over from it.

### A model on this computer, with llama.cpp

The `gemma` profile talks to a llama server you start yourself. While that server isn't running, the chat doesn't start.
It says so and shows the command that starts it, which it never runs itself. The chat also asks the server which model it
runs. When that isn't the one in `Model`, it names both, shows the command and doesn't start, so the window's title never
names the wrong one. Every photo goes to it at its `LookSide`, one you ask about too.

Your photos stay on this computer. `Pictures:StayHere` holds that: it is `true` as the program comes, and the chat then
doesn't start when the Looking agent's model is anywhere else, such as a cloud
profile in your user secrets or an address on your home network. Only `localhost` and this computer's own numbers, such
as `127.0.0.1`, count as here. What the chat can't see is a program at such an address that passes the photos on, such as
a tunnel or a relaying server. So have only a model's own server listen there.

To try another model, change these together:

| Setting | What it says | Default |
|---|---|---|
| `Llm:Profiles:gemma:Model` | The name the server gives the model, its `--alias` | `gemma-4-e4b` |
| `Llm:Profiles:gemma:Alias` | Your own short word for it, in lower case | `nagwag-gemma` |
| `Llm:Profiles:gemma:Endpoint` | Where the server answers, with `/v1` at the end | `http://127.0.0.1:8080/v1` |
| `ModelServers:gemma:StartWith` | The command the chat shows when nothing answers there, or another model does. Left blank, the chat doesn't look | the whole `llama serve` line |
| `ModelServers:gemma:AnswersAtOnce` | How many questions the server answers at once, 1 to 8. Keep it the same as `--parallel` in the command | `2` |

Its photo size is `ModelPictures:gemma:LookSide`, [above](#whether-the-ai-marks-your-photos), and the number of photos
and the length of its answer are in [the chat's numbers](#the-chats-numbers). For the cost
to be told, `prices.json` needs a line with the new model's name, all zeros.

How many tokens one photo may take is the server's own setting, not the chat's: `--image-max-tokens`, 280 in the command
as it comes. [The server's page](https://github.com/ggml-org/llama.cpp/tree/master/tools/server) says it counts only for
models that take photos of any size. More tokens show more detail and take longer. After a change, start the server
again and write the same number in `StartWith`.

The command lets the server answer two questions at once, with `--parallel 2`, so a photo doesn't wait for a long answer
of the Manager agent. `--ctx-size 32768` is the room for both together, 16384 tokens each. On an RX 7600 card, one photo
with a short answer took 0.93 seconds alone and 1.77 seconds with two at once, and the server used 4.4 GB of the card's
memory.

With Gemma as the Manager agent too, three things can ask it something: a look at a photo, the watch when somebody came,
and you. Looking keeps one of the two places for itself, and photos are read there one at a time. The other place is the
Manager agent's, where the watch and you take turns. So a photo never waits for an answer. With Haiku as the Looking agent
both places are the Manager agent's, and with Haiku as the Manager agent only the looks go to Gemma.

A chat with Gemma that grows past its 16384 tokens can't go on. It then says "This chat got too long for my AI. Close me
and start me again for a new chat." A photo that is being read beside it isn't touched.

Thinking must stay off, with `--reasoning off`: with it on, nearly every short answer came back empty. When that happens
the log says "the model spent its answer on thinking; start it with --reasoning off".

The command ends with `--spec-type draft-mtp --spec-draft-n-max 2`. With them a small helper model guesses the next two
words or parts of words, and Gemma only checks them. The helper is 60 MB and llama.cpp downloads it by itself from the
same place as Gemma. On an RX 7600 card, text went from 54.9 to 87.8 tokens a second, and a photo with a short answer
from 54.9 to 101.3. If the server won't start on your PC, leave these two flags off and you have the old speed.

## Where your photos go

The chat's `Pictures` settings are yes or no too, and you keep your own the same way as above. The chat says at its start
which model your photos go to and where that model runs, or "Photos are kept local." with `Pictures:StayHere` on. When
your user secrets, a variable or an argument turns that one off over a settings file that has it on, the start says so.

| Setting | What it says | Default | Allowed |
|---|---|---|---|
| `Pictures:GoToTheAi` | Whether a photo may go to the AI, when you ask what the camera sees, ask for a photo, or it looks by itself | `true` | `true` or `false` |
| `Pictures:StayHere` | Whether photos may go only to a model on this computer. With any other Looking agent the chat then doesn't start | `true` | `true` or `false` |
| `Pictures:LookByThemselves` | Whether the AI looks by itself when your sensors notice something, and tells you what it is. Each look costs a little | `true` | `true` or `false` |
| `Awake:Thinking` | How hard a model thinks for a look that begins by itself, and for the AI that look wakes. More thinking makes his lines later. The chat you type in goes by its model's own `Thinking`. An `Effort` you wrote for the agent wins over both, and `Awake:ManagerThinking` over all of them for the AI that is woken | `off` | `off`, `low`, `medium` or `high` |
| `Pictures:OpenByThemselves` | Whether a photo opens on your screen by itself. It does so only with `Pictures:LookByThemselves` at `false` and a pretend camera | `false` | `true` or `false` |

To keep every photo from the AI, from the program's folder:

```powershell
dotnet user-secrets set "Pictures:GoToTheAi" false
```

The first three stop the chat's start at anything that is neither `true` nor `false`. `Pictures:GoToTheAi` was called
`Pictures:GoToClaude` before. If you still have that name at `true`, the chat only tells you to take it away. At anything
else it doesn't start, and says how to write your no under the new name.

### The photos kept on your PC

Each photo the Eye takes for the watch is kept on your PC the moment it comes in, before any AI looks at it, a folder for
each event. So is each photo you ask for. When some don't make it to your disk, the chat says how many and why.
[Look back at what the watchman saw](ask-the-eye-from-a-terminal.md#look-back-at-what-the-watchman-saw) tells what is in
such a folder. An event goes once it is older than `KeptPhotos:Days`. When all of them together would take more than
`KeptPhotos:Gigabytes`, the copies with boxes and the strips of the oldest events go first. You can still ask for such a
photo, and it opens with its boxes. Only when that isn't enough do whole events go, the oldest first. Both are among
[the chat's numbers](#the-chats-numbers). Clearing only happens while the program runs.

They are kept in `Documents\louis-agent Eye\events` in your own user folder. Write another folder in `KeptPhotos:Folder`
to have them there. Half a path counts from the program's folder. A folder that is there already keeps its own rights,
and each event in it is closed to other people. So the disk must be one that keeps rights, such as NTFS. On an exFAT
disk, as many USB sticks are, no photo is kept and the chat says so once.

`KeptPhotos:OnlyPeopleCarsAnimals` is `false` by default. Set it to `true` to keep only the photos with a person, an
animal or a moving car on them. A minute after the last news of an event, and when the program ends, each empty photo
moves to `empty-photos` in the same folder, under the same day and time. There you can still look through them for a day,
and then they are deleted. They count in `KeptPhotos:Gigabytes`, and when room is short they go before any event does. To
keep one, copy it out of there. `what-it-saw.json` in the event's folder keeps the line of each photo, with under `stays`
why it stays and under `putAwayAt` when it was put away. Events from before you turned this on keep all their photos, and
when you turn it off no more photos go, but those put away already are still deleted after their day.

RF-DETR has to have gone through an empty photo with the whole view and five pieces, as it does on
[the graphics card](#the-chats-numbers). On the processor it looks at two pieces, so there every photo with nothing on it
counts as not checked and stays. A photo stays for a person, and also for the weakest sign of one, for an animal, for a car that
comes, drives or goes, when you asked for it, and when it wasn't checked. A parked car keeps none, and neither does an
animal that has been at the same place for a minute, until it moves. `nothing` is for a photo that RF-DETR and the
Looking agent both looked at, with none of this on it.

## What your Eye has

The chat's `EyeParts` settings say what your Eye really has. They are yes or no, not numbers, and you keep your own the
same way as above. Whether it has motors the Eye says itself, so there is no setting for that.

| Setting | What it says | Default | Allowed |
|---|---|---|---|
| `EyeParts:MotionSensor` | Whether the Eye has a motion sensor | `true` | `true` or `false` |
| `EyeParts:Radar` | Whether it has a radar | `true` | `true` or `false` |
| `EyeParts:HeatCamera` | Whether it has a heat camera | `false` | `true` or `false` |
| `EyeParts:Speaker` | Whether it has a speaker | `false` | `true` or `false` |

For a part that is `false` the AI isn't offered its tools, the opening says "Not here yet: …", and a sensor isn't
listened to. The presence tool serves both sensors, so it goes only with both `false`; with one sensor no photo opens by
itself, and with none the chat listens to nothing.

---
[Docs index](../README.md) · Related: [Guides](README.md) · [Ask the Eye from a terminal](ask-the-eye-from-a-terminal.md) ·
[Nagwag.Devices.Service](../projects/Nagwag.Devices.Service.md#configuration) ·
[Start the Eye on the Pi](start-the-eye-on-the-pi.md)
