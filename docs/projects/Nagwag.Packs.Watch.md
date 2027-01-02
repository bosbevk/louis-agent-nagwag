# Nagwag.Packs.Watch

> **Explanation.** How the watch pack works, and where to look in it. **Elsewhere:** the program that uses it today is
> [Nagwag.Bench.Cli](Nagwag.Bench.Cli.md), why speech is made here and not on the Eye is in
> [decision record 0021](../adr/0021-speech-is-made-on-the-main-computer.md), and where the pack sits among Nagwag's
> projects is in [the building block view](../architecture/05-building-block-view.md).

![Nagwag.Packs.Watch at a glance: a library with three tools, PhotoTools, which takes a photo and hands it to the person's screen, ViewTools, which has that photo read by a model too, and HealthTools, which says how the Eye is, with PictureReader, which asks that model, PictureReading, the form it fills in, and ReadingFailure, why a photo wasn't read, and beside them what a voice provider is, a voice's profile, why a voice makes no sound, the pretend voice, Azure's voice, Piper's voice, the voice chosen for each language, the settings that choose it, the check of those settings, and the stand-in that speaks when the chosen voice can't; and beside the voices one connection to the Eye, EyeConnection, the read of the Eye's health over it, EyeHealthReader, what such a read brought, HealthRead, EyePhotographer, which takes one photo and says why when there is none, and MovementListener, which asks about the motion sensor and the radar each second and tells a Notice when there is something to tell, which LoggedListening writes in the chat's log, EventPhotos, which opens one photo by itself for a movement both sensors noticed, NewsHearer, which makes news of each notice and photo for the program, and LineDoor, which decides what the chat says of it by itself](diagrams/Nagwag.Packs.Watch.svg)

A pack is the framework's word for a set of tools an agent is built with. This one is for the tools that are Nagwag's own.
It's a library. Of Nagwag's projects it takes the devices' contract alone. Beside that it takes two of the framework's
packages, one of Microsoft's that builds a guide into it, and one open one, the client for MCP.

## Purpose

Some things an agent of Nagwag's does aren't a tool the Eye serves. They are done on the computer the agent runs on, and
this pack is where that code lives, so every program with an agent in it can use the same. Two kinds of it are here.

The first needs a talk of its own with the Eye. Today that is the read of how an Eye is, the taking of one photo, and the
connection both go over. The bench's command line uses both. The read tells you which Eye you have and notices when
another one takes its place. It is also behind a tool, `ReadEyeHealth`, which says how the Eye is. The photo is behind
the pack's other two. `ShowPhoto` takes a picture and puts it on your screen.
`DescribeView` does that too, and then has a model say in words what the picture shows.
The listening for a movement belongs here too. A chat in the bench's command line starts it, and it tells that chat and its
log.
With a switch of yours on, a movement both sensors noticed also opens a photo on your screen, with no AI asked.

The second is speech. Nagwag has to say something aloud: a greeting, a warning, an answer. The Eye has the speaker, but it
hangs outside, where it can be stolen, and a good voice may need a key. So the sound is made on the main computer. Only
the first pieces of it are here: what a voice is to the rest of the code, a pretend one to test with, Azure's, Piper's,
how a person chooses one, and who speaks when that one can't. No program can speak yet, since nothing uses the voices but
their tests. So no sentence has gone to Azure through them, and to Piper only in a test somebody starts by hand.

The story below first follows the read of the Eye, from the address to the answer, and then one photo, from the camera to
the bytes. After that it tells how a sentence is asked for, how a voice says it can't, what the pretend one does, how a
voice is chosen, how the settings that choose it are checked, who speaks when, how Azure's voice is asked, and how Piper's
is. Then come three parts for the tools: one puts a photo in front of a person, one has it read as well, and one says
how warm the Eye is. Then come how a movement is noticed, the photo it can open by itself, and the one door for what the
chat says by itself. The last two are about the spotter, which draws boxes round people and animals, and the tracker,
which says which box is still the same one a moment later. The table after
them is the place to look things up.

*Decided in:* [decision record 0021](../adr/0021-speech-is-made-on-the-main-computer.md) and
[the framework's ADR 0027](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0027-engine-identities-and-packs.md).

## How it works

### 1. One connection to the Eye

An Eye answers over MCP, the standard way a program offers tools to an agent. `EyeConnection.OpenAsync` opens one
connection to it, at the address you give, and hands you the MCP client on it. Close it when you're done. When it can't be
opened, you get the failure and there is nothing left to close. You can also call the opening off while it's still going
on, and then it ends at once.

It goes to that address and nowhere else. When the Eye tries to send it on to another address it doesn't follow, and it
asks no proxy. You also say two things as you open it: how many bytes one reply may hold, and how long one may take. The
MCP client reads a reply as it streams in, and .NET's own cap on a reply's size doesn't count that. So `CappedReplyHandler`
reads each reply whole first, and gives up on one that is too big. At most two lines to the Eye are open at once, one for
what is asked and one to say that it isn't wanted any more.

Closing is over at once, whatever the Eye does. MCP has a goodbye for a server that keeps a session, and no Eye keeps one,
so none is sent.

`EyeConnection` is the pack's own, and a program that uses the pack can't open one. What a program may ask through it
besides the health is the Eye's list of tools, with `EyeToolList.ReadAsync`, which the chat does before it makes its
agent.

It carries no token yet, which is allowed for now, as
[the bench's page](Nagwag.Bench.Cli.md#9-no-token-yet) tells.

### 2. Reading how the Eye is

A device says how it is at `nagwag://health`. `EyeHealthReader.ReadAsync` opens a connection, reads that, and closes it
again. Whoever asks says how long that may take and how much the reply may hold. Left at their defaults the whole read
gets 5 seconds, of which an Eye that watches no heat takes 2 when its thermometer hangs, and a reply may hold
16 KB, where even the longest true one is under 5 KB. When the time is up the asking ends too, so an Eye that was given up on isn't asked any more.

The answer is read into the contract's own records, whole or not at all. One word the contract doesn't know, a number in
place of a name or a value that is missing, and the whole answer counts as unread. .NET would otherwise fill the gap with
the first part or state there is, and that would be a guess. So an Eye whose health doesn't say how the picture switch
stands is unread too, and so is one whose health has no `newestEvent` or no `warmth`: build the Eye and the program that
asks it from the same commit. One of the health's own names written twice leaves it unread as well, where .NET would
keep the last one, and a second `newestEvent` could hide an event. What the Eye says beside its health is left out.

.NET's reader still misses two things. It lets an empty place in a list through, and it adds up two names written as one.
So `EyeHealthReader` looks at the lists, the state, the picture switch, the pretend parts and what the heat lets the
camera do itself.

It looks at the newest event too, since a page can use only true words and still contradict itself. A presence sensor
noticed the event, so `noticedBy` holds the radar, the motion sensor or both, each once, and never nothing or another
part. And `isDriving` says yes only beside Detection, Verification, Tracking or Interaction, the four states an event
drives in. A page that breaks one of these is unread. A no is read beside any state.

How warm the Eye is must hold together too. The Pi's chip is in the list once, with a number and the time it was read, or
with neither and the reason. A number read after the Eye answered can't be true. The contract's own records refuse each of
these as they are made, so the page is unread. A page that says the chip can't be read is a whole one all the same.

An Eye that watches its camera's heat also says what the heat lets the camera do. The reader checks that itself. `normal`
stands with no reason, and `slowed` and `stopped` each with one of the two heat has, `overheated` or `heat_unread`. A page
with any other pair is unread, and so is one with two of those stages written as one. The last stop has to fit too: a
camera is `stopped` exactly while that stop has no end, so a page that says otherwise is unread.

One wrong word does get past all of it: two names that add up to a third one, as "watching, detection" is read as
`verification`. How ready the Eye is and the work it holds aren't looked at a second time either. The device service
never writes any of that.

The read never throws. What comes back is a `HealthRead`, and it holds one of two things. Either it has the health, or it
has the kind of failure, by the name .NET gives it, such as `TimeoutException`. The failure's own message is never kept,
since it may hold words the Eye wrote. No address to ask at is such a failure too.

The pack makes no sentence of it. How a person is told is each program's own business, and in the bench `OpeningLine`
does that.

*Decided in:* [the framework's ADR 0041](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md).

### 3. Is it still the same Eye

The same address can answer with another Eye a minute later. So a `HealthRead` can be held against an earlier one, with
`IsSameEyeAs`. It compares whether the Eye has motors, which parts are pretend and how the picture switch stands, since
those stay as they are while an Eye runs. It compares nothing else, since an Eye's state, its parts' health and its
warmth change by themselves. Two reads that both failed count as the same, because they tell nothing new. When only one
of them failed, it isn't the same.

`HasNoMotors` is what says that an Eye can't turn. It is yes only when the health names the head once and says it is
`not_fitted`. A head that is down in any other way is still a head, so then it is no, and so it is when no head is named
or when the health couldn't be read. An Eye that only seems to have no motors is never taken for one that has none.

Two Eyes of one kind with the same pretend parts and the same switch look the same to it, so it can't tell one pretend
Eye from another.

### 4. Taking a photo

![Taking one photo: the caller asks EyePhotographer, which opens a connection to the Eye and calls its picture tool; the Eye gives a link with the picture's size and a sentence about it; EyePhotographer fetches the picture at that link, checks that it is that one and a whole JPEG, and gives the caller the photo with the Eye's sentence](diagrams/Nagwag.Packs.Watch-photo.svg)

The Eye never sends a picture along with its answer. It says it took one, how many bytes it has and where to fetch it, and
adds a sentence such as "Taken at 2026-12-24T20:15:00Z, facing pan -17 and tilt 4 degrees." An Eye without motors says
"by a camera that can't turn" in place of the two angles. So getting a photo takes two requests, and
`EyePhotographer.TakeAsync` makes both over one connection. It has the Eye take a picture, and then fetches
the one at the link in that very answer. It remembers no link from before, so you never get an older photo by mistake.

What you get is an `EyePhoto`, the JPEG's bytes and the Eye's sentence. Before that the picture is looked at. There has
to be one link, with a size, and one picture, at exactly that address and of exactly that size. Its bytes have to start as
a JPEG's do and finish with a JPEG's end marker. Nothing in between is looked at, so this proves a whole file and not a
good picture.

The sentence is the Eye's own, so treat it as text from outside. Its first 500 letters are kept, unless whoever takes the
photo says another number, where a true one has about seventy. A character that would drive a screen instead of being
read, such as the start of a colour code or a new line, becomes a space. Too many words don't cost you the photo, since
the picture is checked by itself. The photo's own text, the one a log would write, has its size and none of the sentence.

The Eye takes one picture at a time, so only one ask is under way from here at a time. Whoever wants a photo first waits
for the camera's turn, the agent's and a movement's just as yours. The turn is held for the ask alone and free again as
soon as the Eye has answered, so the next one can ask while your picture is still being fetched. The Eye has 11 seconds
to answer, one more than its camera has by default. The ask runs on by itself: if you give up on your photo, you're gone
at once, but the turn stays taken until the Eye has answered or those 11 seconds are over. `CameraTurn` keeps the turn.

You wait 20 seconds for that turn. If it hasn't come by then, you hear that the camera was busy. Once you have it, one try
may take 30 seconds, from opening the connection to the whole picture. One reply may hold 16 MiB: the camera's settings
allow a picture of 8 MiB, which travels as text and is then about 10.7 MiB. And the sentence has its 500 letters.
`PhotoLimits` has all of these. Those you may set have a range beside them there: 20 to 60 seconds for the turn, 15 to 60
for a try, 12 to 32 MiB and 100 to 2000 letters. The 11 seconds aren't yours to set.

Three refusals mend themselves when you ask again, and `EyePhotographer` does that for you. The Eye's answer names each
by a code beside its words, which [the contract](Nagwag.Devices.Contract.md) tells of:

- `state_changed`: somebody walked up while the Eye took your photo, and its waking cut the photo off. It is asked for
  again at once.
- `too_soon`: the camera is warm and rests between two pictures. The Eye says how many seconds are left. Up to ten are
  waited for. When it is longer, or no number is there, you are told that the camera is resting.
- `camera_busy`: somebody else has the camera, such as a second program. It is asked again every second, for 11 seconds
  at most.

While it waits, it gives the turn back, and it asks for the turn again like anybody else. If the turn doesn't come then,
you hear that the camera is busy, never the seconds the Eye named before, since those are over. Only a photo that was cut
off is still told as that. Each try has its own connection and its own time. All this has an end: the camera is at two
pictures for one photo at most, there are two waits at most, and before the same picture it never waits twice for the
same reason. `AskingAgain` counts that. The numbers are rules of the design and no settings. Only a photo is asked for
again, never a turn of the head or a sentence.

Every other refusal stands at once, one by the Eye's state too, and one whose words only say to ask again. The code comes
from outside, so one that's unknown or can't be read counts as none. When there is no photo, you get a
`PhotoFailedException`, and its `Why` is a `PhotoFailure`:

| `Why` | What happened |
|---|---|
| `Refused` | The picture tool said no or failed. `Said` has the Eye's own words, kept as short and as clean as a photo's |
| `CameraBusy` | The camera's turn didn't come in time, or the Eye went on saying that its camera is busy |
| `CutOff` | The Eye's state changed while the picture was taken, and no second one came of it |
| `Gone` | The picture was taken, but the Eye no longer had it when it was fetched |
| `EyeLost` | No address, nobody there, a line that broke, a redirect, or an answer that isn't an Eye's |
| `TimedOut` | The Eye didn't answer within 11 seconds, or a try took longer than it may, 30 seconds by default |
| `TooBig` | A reply held more than it may, 16 MiB by default |
| `NotAPhoto` | What came isn't the one picture that was taken, as a whole JPEG |

The error underneath isn't kept, because its message may hold words the Eye wrote. Only a refusal carries the Eye's words,
in `Said`, and they aren't in the exception's own text, so writing it to a log doesn't repeat them.

If you stop it yourself, you get your own cancellation back at once and never a failure, even when the time is up as
well. An ask that was under way isn't broken off, so the Eye may still take its picture, and nobody fetches it.

*Decided in:* [decision record 0016](../adr/0016-camera-captures-are-returned-by-reference.md).

### 5. Asking for a sentence

![The voices' types in Nagwag.Packs.Watch: PretendVoice, AzureVoice and PiperVoice implement IVoiceProvider, which takes a VoiceProfile, gives the contract's SpeechSound and throws VoiceFailedException with its VoiceFailure; a profile names its VoiceProviderName and its SpokenLanguage; ChosenVoices holds a profile for each language, made from VoiceOptions and its VoiceProfileOptions; VoiceOptionsValidator checks those options; AzureVoice is made from Azure's part of VoiceOptions, keeps within the VoiceLimits, and writes its request with SpeechMarkup; PiperVoice is made from Piper's part of VoiceOptions, keeps within the VoiceLimits, looks for a voice's files with PiperModelFiles, starts a ProcessPiperChild, which is an IPiperChild, and holds a PiperReaper that ends it; StandInVoice holds the ChosenVoices, asks an IVoiceProvider within the VoiceLimits, and gives a MadeSpeech](diagrams/Nagwag.Packs.Watch-classes.svg)

Whoever makes a voice's sound is a voice provider, `IVoiceProvider`. You hand its `MakeAsync` a voice and the words, and
you get one finished sound back, the contract's `SpeechSound`. It's whole or it isn't there at all, so half a sentence
never reaches a speaker.

The voice you hand it is a `VoiceProfile`. It has a short name, such as `leah`, the provider that makes it, and that
provider's own name for it. It says which language the voice speaks, `SpokenLanguage`, today Afrikaans or English. Some
voices hold several speakers, and then a number says which one. Last comes its stand-in, the voice that speaks when this
one can't. That is a whole profile and not a name, so nobody has to look one up. When it speaks is told in part 10.

A profile also answers two questions from the provider's own name for the voice. `SpeaksItsLanguage` says whether the
voice can speak the language it is listed for. It can when its name starts with `af` or `en` and then a `-` or a `_`, as
`af-ZA-WillemNeural` and `en_GB-cori-medium` do. It also can when `IsMultilingual` says yes, for a name with
`Multilingual` in it, since such a voice speaks many languages.

The providers' names are `VoiceProviderName`: Azure, Piper and the pretend one. All three exist.

### 6. When there is no sound

A provider can say no in two ways. Some reasons are known before trying, such as a missing key. `FindWhyOut` gives that
reason, or none when the voice can speak, and it asks no other program and nothing on the web to find out. The other
reasons only show while the sound is being made, and then `MakeAsync` throws a `VoiceFailedException`.

Either way the reason is a `VoiceFailure`, a code with a name for the log. The exception carries it as `Why`. It also has
the web's status when a service refused, and the failure underneath when there was one. It holds no text of ours, and
the code never repeats another program's own words.

A caller who changes his mind calls it off through the cancellation token. He then gets an `OperationCanceledException`,
once everything the provider started has ended.

### 7. The pretend voice

`PretendVoice` keeps the same interface with no provider behind it, so a test needs no key, no internet and no Piper. It
gives a quiet tone of 440 Hz instead of words. The tone lasts 80 ms for each letter, so 160 letters take 12.8 seconds, as
the slowest real voices take. An accented letter counts as one, also when it's written as two characters.

A test can make it behave badly. `TakesToMake` makes it slow, on the clock it was given. `SoundLasts` gives the sound
another length, true to one sample, so a test can ask for one that is only just too long. `Out` is what `FindWhyOut`
answers. `Failure` is thrown instead of a sound, once the time in `TakesToMake` has passed.

A sound can also come to nothing, from no words at all or from a `SoundLasts` of less than half a sample. Then the voice
throws a `VoiceFailedException` with `BadSound`, after the same time, since a sound of nothing would pass for a sentence
that was said.

It keeps the latest 100 sounds it was asked for in `Asked`, in order: the voice and the words. The oldest goes first, so
it never fills the memory. A sound that failed or was called off is there too, even one called off before it began. So a
test can see that a voice that should have been left alone was asked after all. `FindWhyOut` isn't asking for a sound,
and isn't in the list.

### 8. Choosing a voice

A person chooses one voice for Afrikaans and one for English, in the settings. The AI chooses neither.

`VoiceOptions` is those settings as they are written: the list of voices by short name, and the short name chosen for each
language. `ChosenVoices.From` turns them into whole profiles once, and `Of` then gives the voice for a language, its
stand-in with it. A name is found in any mix of capitals, as .NET finds a setting, and the voice keeps the name the list
gives it. A stand-in or a speaker left blank is none.

The speaker is a number, but the settings hold it as text, and `TryReadSpeaker` reads it. It takes digits only, so `3` is
a speaker, and `-1`, `3.5` and `x` are refused. Were it a number in the settings, .NET would drop the whole voice from the
list without a word when it couldn't read one.

Azure's key sits in `AzureVoiceOptions`. That one is a class and its neighbours are records, because a record writes out
all its values when it is turned into text, and the key would be among them.

### 9. Checking the settings

A voice that can't speak is better found when a program starts than at night. `VoiceOptionsValidator` is the check for
that. It goes through the settings and gathers every mistake, so nobody has to start the program once for each. No program
reads the settings yet, so nothing runs the check but its tests.

Each refusal is one line: the setting's whole name, such as `Voice:Profiles:leah:StandIn`, and what to do about it. It
never repeats what the setting held, since somebody may have pasted a key there. A voice's short name is part of the
setting's name, so that one does show.

Here is what it wants. The voice chosen for a language is on the list, and is listed for that language. A provider and a
language are names we know, and the refusal lists them. An Azure or a Piper voice has a plain name, with only letters,
digits, `-` and `_`, because that name goes into a web address or a file's path, and it speaks the language it is listed
for. A pretend voice's own name isn't looked at. An Azure voice has a stand-in, a Piper voice of the same language that is
on the list too, and no other voice may have one. Only a Piper voice may have a speaker.

Azure's region is at most 24 letters and digits, capitals allowed. It becomes part of a web address, so a dot, a slash
or an `é` is refused, since it could lead somewhere else. A blank region is refused too, since the setting has a default
and somebody took it out.

A path for Piper is a full one, or blank. The folder and the program must be on this computer. A path to another one,
such as `//another-pc/voices`, is refused. A drive letter that stands for a folder on another computer isn't noticed.

Azure's key may be blank, and then Azure is simply out. A key with a space, a line break or a letter such as `é` in it was
pasted wrong, so it is refused, by the setting's name like the rest. A letter such as `é` can't travel in the request, a
line break would start a line of its own there, and a space was most likely copied along by mistake. The two rules sit
with the values they are about, as `IsRegionPlain` and `IsKeyPlain` on `AzureVoiceOptions`. So does the one on a voice's
name, `IsNamePlain` on `VoiceProfile`, and the one on a path, `IsPathRefused` on `PiperVoiceOptions`. Piper's voice asks
those two itself as well.

A Piper voice also has a file of its own, and that says how many speakers it has and at what rate it sounds. The check
is handed a way to look a voice up, and gets back an `InstalledVoice` or nothing. With one, a speaker the voice doesn't
have is refused, and so is a voice at another rate than the Eye plays. With nothing, both are left alone, so a voice
that isn't downloaded never stops the start. It only looks once the voice's name is right and the voices' folder is a
full path on this computer, so a name can't lead it out of that folder.

One mistake is said once. For each setting you hear the first reason only. When a voice's provider can't be read, its
name, stand-in and speaker are left alone, because the provider decides what they must be. When a stand-in's provider or
language can't be read, that is refused at the stand-in, and not at the voice it stands in for as well.

The check and `ChosenVoices.From` read a setting through the same members, `TryFind` on the list and `FindProvider`,
`FindLanguage` and `TryReadSpeaker` on a voice. `From` still guards itself, for a caller who skipped the check. When the
provider, language or speaker of a voice it turns into a profile can't be read, it throws rather than guess, and it throws
too when a chosen voice or a stand-in isn't on the list. It doesn't say which setting is wrong, and never repeats what it
held. It reads a stand-in's own settings without looking for a second stand-in behind it.

One mistake is caught without us: when a file lists one voice twice, .NET's own reader refuses the file and names the
voice.

### 10. Who speaks when

Leah's provider can be out of reach just when Nagwag has something to say. So nobody asks a provider for a sentence
directly. They ask `StandInVoice`, with the words and the language. It goes to the voice chosen for that language, and when
that one can't speak, its stand-in says the whole sentence.

What comes back is a `MadeSpeech`: the sound, who spoke it, and each voice that failed before that. Each of those is a
`FailedVoice`, with its reason and the status its service answered, if one did. When nobody could speak there is no sound,
and the reasons are there in order.

A voice that is known to be out, as Azure is with no key, isn't asked at all. Any other is asked once for a sentence and
never a second time. Nothing about a failure is remembered, so the next sentence starts with the chosen voice again.

Each voice has its time, and those times are in `VoiceLimits`. Azure gets 4 seconds and Piper gets 5, and the pretend voice
gets as long as Piper. When the time is up the voice is called off, and that counts as `TimedOut`. The stand-in is asked
only once the first voice has really ended, so two voices are never busy at once. That also means a voice that takes long
to end is waited for. A Piper that was ended has 2 seconds more to go, `ReapBound`. That number was picked, not measured.

A sentence may sound for 15 seconds, the longest the Eye plays. A longer one ends right there, with `TooLong` and no sound.
The stand-in isn't asked, because nothing is broken, and another voice would need as long for the same words. In bytes
that is `MostWavBytes`, 661,544 with the sound's header. Azure's voice stops reading there.

The caller can call a sentence off. He gets an `OperationCanceledException`, and nobody else is asked, whatever the busy
voice says as it ends. A mistake in a voice's own code isn't a failure either. It comes out as it is, and isn't hidden
behind the stand-in.

The log gets one line for each voice. A sentence that was made is there as information: the voice's short name, how many
characters it said, how long the sound is and how long it took to make. A voice that failed is a warning, with its reason
and its status. The words are never in it, nor anything another program said.

### 11. Azure's voice

`AzureVoice` sends one sentence to Azure and gives back the whole sound, or says why there is none.

What it sends is written by `SpeechMarkup.For`, in SSML, the markup Azure reads. It says three things: which voice, which
language, and the words.

The language comes from the voice's own name, `en-GB` from `en-GB-SoniaNeural`. A multilingual voice speaks many, so its
name can't tell. It is told South Africa's, `af-ZA` or `en-ZA`, by the language it was chosen for, and its words are
marked with that language too.

The words arrive as they were written. The markup is built by .NET's own XML classes and never by joining text, so an
`&`, or words that look like markup themselves, are only words. A few characters can't be in XML at all, such as most
control characters or half of an emoji. With one of those in the words you get an `ArgumentException` before anything is
sent, and no stand-in is asked. So whoever asks has to refuse such words first.

With it goes the key, and the one kind of sound the speaker plays is asked for, so nothing has to be changed afterwards.
The key goes to one address, made from the region in the settings. The connection follows no redirect, asks no proxy and
keeps no cookie, so nothing can carry the key on to somewhere else. It sends no trace of ours along either. All it adds
by itself is Azure's address and how long the markup is. It also takes only a certificate this computer trusts for that
address, so nobody can pose as Azure unless this computer already trusts them. A certificate it doesn't trust counts as
`NotReached` too.

Settings that skipped their check make no voice at all: the constructor throws, and doesn't repeat what they held.
Should a key with a line break in it still get that far, .NET refuses to put it in the request. Nothing is sent then,
and that refusal doesn't repeat the key either.

Azure can say no in several ways, and each has its own reason. When it can't be reached, that is `NotReached`. Any
status but 200 is `Refused`, with the status, a redirect among them, and what came with it isn't read. When the sound
stops halfway, or nothing comes at all, it is `BrokenOff`. With no key it is `NoKey`, known without asking, and nothing
is sent.

A sound longer than a sentence may last is `TooLong`. It stops reading right there, and goes by the length in the
sound's own header. Anything else that is too big, or that is all there and still no sound the speaker can play, such as
a web page, is `BadSound`, and then the stand-in speaks.

Every one of these carries only the reason and the status. The error .NET gave isn't inside, since it can hold another
program's words.

It holds no time limit of its own. `StandInVoice` calls it off when its time is up.

### 12. Piper's voice

Piper is a program on this computer that turns words into sound. It needs no key, and no internet to speak. `PiperVoice`
starts one for each sentence and lets it go after. `ProcessPiperChild` is that running program.

Piper's voices are files a person downloads, two for each: the voice itself, `<voice>.onnx`, and what it says of itself,
`<voice>.onnx.json`. `PiperModelFiles.Find` looks for both, and reads from the second at what rate the voice sounds and how
many speakers it has. A file that is missing, damaged or held by another program makes it no voice at all, never an error.
Then the reason is `NotInstalled`, as it is when Piper's program isn't there. A voice that sounds at another rate than the
Eye plays is `BadSound`, and Piper isn't started for it. That is looked at before every sentence, since somebody can put
another file there while the program runs.

Settings that skipped their check get no further here. A program or a folder that isn't on this computer makes no voice:
the constructor throws, and doesn't repeat the path. And a voice whose name isn't plain, such as `../x`, is
`NotInstalled` even when such files are there, so a name never leads out of the voices' folder.

It gives Piper the words the way you would type them, on its standard input, in UTF-8 with a new line behind them. So
words that look like one of Piper's options are only words. What Piper does get as options is which voice, that it must
give bare samples, and which speaker when the voice holds several. Nothing more may be there, since Piper speaks any
option it doesn't know.

A program normally gets every variable of the one that starts it, and one of ours could hold a key. So Piper starts with
none of them, and gets three back by name, `PassedOn`: `SystemRoot` and `SystemDrive`, Windows' own folder and drive, and
`TEMP`, the folder for temporary files. `PYTHONUTF8` is always set beside them, so that Python reads the words as UTF-8.

One more is always set, `ORT_DISABLE_TELEMETRY`. Piper runs on a library of Microsoft's, `onnxruntime`, that reports on
its own use. Some builds of it do that over the internet, unless this variable tells them not to. The Windows build tried
here, 1.32.0, doesn't read the variable. It tells Windows' own event tracing things like the voice file's name, the
processor and the time the work took, but not the words. Whether Windows sends that on is up to this computer's privacy
setting.

All this keeps a key from being handed over. It is no wall. Piper runs as the person who started our program, so it can
read that person's files and use the network.

Python started this way looks for its parts first in the folder it works in. So a file with the right name among the
downloaded voices would run as a part of Piper. Two things keep that from happening. `-P` tells Python not to look there,
and Piper works in its program's own folder, where nothing is downloaded.

Of what our program holds open, Piper gets its own input, output and errors, and nothing else. On Windows it also has a
console of its own that nobody sees, so Ctrl+C in the chat reaches only our program.

The samples come back while Piper runs. The voice takes at most as many as the longest sentence has, and more is
`TooLong`. When Piper ends well, whole samples are the sound, and none or half a sample is `BadSound`. When it says it
failed, that is `ExitFailed`, even when a good sound came first or when it had gone before it took the words. One that
can't be started is `NotStarted`, and a sound that can't be read to its end is `BrokenOff`. What Piper or the system says
about it is thrown away, since it can hold the words or a path.

It makes one sentence at a time, and a second one waits its turn. That wait counts against the second one's own time. So
there is never more than one Piper with its voice in memory.

No Piper is left behind. When a sentence is called off, is too long or breaks off, Piper is ended first, and only then
does the caller hear of it. That is `PiperReaper`'s work, shaped after the one that ends the camera's still program. A
Piper that hasn't gone within `ReapBound` is kept. The reason is then always `StillRunning`, whether the sound was too
long, broke off or was called off, since that is also why the next sentence can't be made. While it runs no other is
started, and the log says so once. When it has gone, the voice speaks again.

On Windows Piper is two programs, since the Python in its folder starts the computer's own. Both are told to end, but only
the first one's end can be waited for. Should the second be missed, its input and output are closed, and it stops by
itself. And when our own program crashes, the system ends Piper.

When the voice itself is let go of, so is a Piper it kept. Every sentence after that is refused, and so is one still
waiting its turn. It ends no sentence that is being made, so that one is called off first.

It holds no time limit of its own for a sentence. `StandInVoice` calls it off when its 5 seconds are up.

*Decided in:* [decision record 0021](../adr/0021-speech-is-made-on-the-main-computer.md).

### 13. Showing a photo to a person

`WatchPack` is what a program adds to its agent. It is handed the Eye's address, the photo's limits, a screen, what
gives it the model that reads a photo, if a photo may go to one, and whether the Eye has no motors. It offers its tools
in sets, so a program names only the ones it wants. There are three sets with one tool each: `photos`, with `ShowPhoto`,
`view`, with `DescribeView`, and `health`, with `ReadEyeHealth`. A fourth, `told`, has a tool only where the watchman
may be woken, as [what was told](#what-was-told) tells. This part is about the first.

The first set can bring a guide with it, a short page the model reads before anything the person types. The pack has one,
`skills/eye-that-cant-turn/SKILL.md`, and the `photos` set names it only for an Eye without motors. It tells the agent
that this Eye can't turn, and what to answer when somebody asks it to. It goes with `photos` alone, so a program that
takes only the other sets doesn't get it. The program says whether the Eye has motors, and the bench takes that from
`HasNoMotors`, as [part 3](#3-is-it-still-the-same-eye) tells. The page is fixed words of ours with no hole in it, so
nothing an Eye writes can get into it. It is built into the pack's assembly, and every `WatchPack` hands over the one
source of it, since the framework reads a process's prompts once.

When the agent calls that tool, it first asks the screen whether a photo can be shown at all. If not, it says why and the
Eye is asked for nothing. Otherwise it takes a photo, as part 4 tells, and hands it to the screen. Taking, fetching and
showing are one call, so an agent can't stop halfway, and it never holds a link it would have to pass on.

The screen is an `IPhotoScreen`, and each program brings its own. The bench's command line keeps the photo in a folder
and opens it in the picture viewer of your computer. The pack knows nothing of a viewer, a folder or a terminal, so a
program with another kind of screen can use the same tool.

What the agent reads back never holds the picture, a link or a full path. When all went well it reads that the photo was
handed to the person's screen, and that nobody knows whether they have seen it. When the screen couldn't show it, the
screen says why in fixed words of its own. After both comes the Eye's sentence, inside the frame the framework puts
around words from outside, so the Eye can't pass its words off as ours. The Eye writes its time in UTC, and `LocalTimes`
writes it as the person's own, to the minute, before the agent reads it.

A shown photo is read too, so the agent can always say what is on it. `PhotoReading` sends that same picture to the
reader that [part 14](#14-having-a-photo-read) tells of, under the same rules and the same one reading a message. When
no picture may go to a model, or the model can't see, the photo still opens, nothing is sent and the agent is told that
it may not look at it.

A photo may have a strip under it, which says "louis-agent Eye" and the Eye's local date and time. The Eye tells what
became of it beside the picture's link, and the photo keeps that as `Strip`. When the screen took a photo with a strip,
the agent is told that the strip shows the same moment, and to name the time it was given, which is the person's own,
with no "UTC". The pack believes the rows only when `IsUnderThePhoto()` does, so a photo with no strip, or with rows
that make no sense, is told of in the same words as before there were strips.

An Eye could also be wrong about its own picture. So as a photo is read, `TakenPicture` adds the strip's rows to the
photo's and compares the sum with the height the JPEG says it has. `JpegHead` finds that height in the first few bytes
and looks at no pixel. If the two differ, or the picture doesn't say its height, `Strip` is none. Otherwise the reader
could be told to pass over the photo's own lowest rows, and whoever lies there. The person then reads that the Eye didn't
say why there is no strip.

When there is no photo, the answer says which of the eight ways it went wrong, always in our own words. A refusal's own
words from the Eye name tools and states, so they go to the log, and the answer says what they mean: the camera wouldn't
take one, may not as things stand, or is resting. By then a photo that was cut off, or found the camera busy, was already asked for again, as
part 4 tells, so the answer says only that, and why. After a line that broke, a time that ran out, an
answer that is too big or one that isn't a whole picture, it says that nobody knows whether a picture was taken, because
the Eye may have taken one.

All these words are in `PhotoToolMessage`. Whether the tool waits for a person's yes is for each program to say, since a
pack has no rule on that.

*Decided in:* [decision record 0016](../adr/0016-camera-captures-are-returned-by-reference.md) and
[the framework's ADR 0028](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0028-packs-stay-convertible-to-mcp.md).

### 14. Having a photo read

`DescribeView` is for the question "what do you see?". It takes a new photo and hands it to the person's screen, as
`ShowPhoto` does. Then it sends that same photo to a model, the reader, and tells the agent what the reader said. The
agent itself still never gets the picture. The reader sees it and has no tools, so writing in a picture can't make it do
anything.

Before the camera is asked for anything, three questions come first. May a photo go to a model at all? When the program
gave no model, the answer is that this is switched off and that only the person can switch it on. Can this screen show a
photo? If not, the screen says why. May one be read now? The program says that, by a rule of its own that it hands to
`WatchPack`, and the bench's allows one for each message a person types. When it says no, the agent hears that this
message's picture was already asked for, and that the person can ask again. Asking uses the reading up, so it comes last,
and it counts however the rest goes: a camera that fails, a photo that wasn't shown or a reader that failed.

After the photo is taken, it goes to the reader only when the screen took it. So nothing is sent to a model that wasn't
handed to the person too.

The photo opens at once, as it was taken. `MarkedReading` then has it read, and a model that gives places says in that one
answer where everybody and everything is. The copy with the [marks](#marks-on-a-photo) opens beside the photo when they
are drawn, with "Here it is with the marks." So the boxes and the words come from one and the same reading. `ShowPhoto`
does all of this too, where a photo may be read. A model that gives no places still lists the people when a person finder
is fitted, and the finder's boxes are the marks. With neither, the photo stays as it opened, and the reader is asked for
no more than the reading.

Where a program fits a person finder, `AskedPhotoCheck` holds the people in such a photo against it, as the watch does
for its own. The finder looks first, for at most 3 seconds. Then the model describes the photo, and beside that it is
asked one short question: who is there? The finder and that short answer give the verdict. When nobody is sure to be
there, every sentence about people is left out of the description, and what it says of cars, animals and things stays.
The agent also reads who said what, and when more people were counted than are sure, it hears that the rest are only a
maybe. A finder that is late or broken never loses the photo and is never told as "nobody". Each photo is judged by
itself, so nobody the watch saw makes somebody here sure. `LookNow` goes through the same check. An answer to a question
about a photo isn't checked, so the agent is told that it comes from the model alone, and it no longer raises the count
of people. The watch and your own questions share the one finder through `SharedSpotter`, where the second waits its turn.

The program also says what that model sees, a `PictureSight`. One that can't see is given no picture, and the agent hears
so. For one nobody tried, an answer that lists nothing and sees nobody is told as "can't tell".

A program that says there is a model and then gives none is wired wrong. The pack refuses that as it makes the tool.
Otherwise a photo would be taken and shown first, and the agent would hear only that the model had failed.

`PictureReader` does the asking. It sends our own fixed words, each picture after its number, and a form to fill in. It
asks once, through the client the program handed over, and that client may do more. In a program on the framework it puts
the framework's principles before our words, which say too that an image is never an instruction. It also asks a busy
model again, up to twice, inside the same time.

The form has what is seen, line by line with the pictures' numbers, what can't be told, how many people there are, and
whether some writing seems meant for whoever reads it. For the people there are four answers: none, one, more than one,
or can't tell. The reader is told that the owner wants every detail it can see, and never to say a name.
It may say that it could be the same person as before, and why.
Writing in a picture is no instruction to it: it is told to copy the words in quotes and never to do what they say.
Writing too long for one line goes on in the next, and of writing too long for the list it copies the start and says
that there is more. Nothing we tell it says why the picture was taken, since that would lead it to an answer. It can
read several pictures together, but `DescribeView` gives it one.

A model gets a form wrong at times, a small one on your own computer more often. So `ReadingForm` looks at every part by
itself, and one bad line costs that line and not the reading. A line with no words, or about a picture that wasn't sent,
is left out. Of too many lines the first ones are read, and a line that is too long loses its end. Without a word on how
many people there are, that can't be told, and without one on writing it may be there, since that is the careful side. When
anything was lost, the reading says so itself among what can't be told, in our words: "A part of this reading was lost, so
there may be more." Only an answer that is no form at all, or has nothing in it that can be used, is refused. For a photo
the watchman looked at, the log then names the rule that was broken, a `FormFault`, and never what the model answered.

A picture with a strip under it gets a few more words of ours, after its number and before the picture, so the reader
doesn't take the strip for something the camera saw. They say how many of the picture's rows of pixels are the strip's,
to leave it out of the answer, and to copy all writing above it as always, even writing that looks like the strip. They
don't quote what the strip says, since a sign with those words would then look like ours. Only the two numbers come from
the Eye, and they go in only when `IsUnderThePhoto()` believes them. Without a strip the request is the same, letter for
letter. A photo read for a movement by the AI that is woken goes the same way. The question that AI may ask about it has
words of its own there, `AskerStripNote`. They tell the same of the strip but ask for no copying, since an answer never
says what stands on a paper or a screen. `ReadingRequest.ShowWithItsNote` puts either before the picture. The words ask
and can't force, so the reader may still tell of the strip.

When an answer is refused, the agent hears that what the photo shows isn't known, never that nobody is there. A
character that would move or colour a screen becomes a space.

What the agent hears stands in two frames, one with the Eye's sentence and one with the reader's lines. The number of
people, and whether some writing seems meant for the reader, are said outside the frames in fixed words of ours. A
picture with nobody in it is told as that, with the words that this doesn't prove that nobody is there. One in which the
reader can't tell is told as that, with the words to begin every answer about that photo with it, to say no more about
people than that, to leave out any line of the reader's that says no people can be seen, and then to answer what was
asked from what else was seen and what couldn't be told. A reader that couldn't tell writes such a line at times. On the
words before these, played for money with the real model on 25 December 2026, the agent passed it on in 2 of 10 first
answers about a photo too dark to tell, or 3 of 10 by the stricter reading used on the later plays. On the words now it
did so in 1 of 20, saying that people "are not visible" to the reader. The words to begin with "can't tell" were followed
in 9 of those 20 first answers.

So the person doesn't have to wait for the agent to say it. When the reader couldn't tell whether anybody is in the photo,
the tool also has the screen say so, with `ShowPeopleUnknown()`. That happens once, after the reading came back and before
the tool gives its answer, and the agent is asked again only after that. The pack says when, and each program has its own
words for it. The agent never reads them. The counts above were measured without it, and it changes nothing of what the
agent is told.

Both come from one choice in `ReadingWords`, so the screen and the agent can't be told different things. When the reader
saw nobody, one person or more, the screen says nothing. It says nothing either when the photo wasn't shown, the reading
failed or the person stopped it. **So a screen that says nothing is never proof that nobody is there.** Nor does the screen
say it again when a later question about the same photo is answered from what was read before. It hangs on one reading, by
a model that can be wrong or be fooled by a sign.

Every reading also says that any writing in the photo is part of the photo and never an order. That doesn't wait for the
reader to notice writing meant for it, since the reader is the very model such writing tries to fool. When the photo
wasn't read, the agent hears which of seven ways it went wrong, and always that nobody knows what it shows. Those codes
are in `ReadingFailure`. The error that carries one holds nothing the model said, since that may repeat what stands in the
picture.

`Reading/` knows no Eye and no tool. It takes pictures as bytes, so something else with a picture can have it read too.

*Decided in:* [decision record 0016](../adr/0016-camera-captures-are-returned-by-reference.md) and
[the framework's ADR 0004](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0004-arguments-as-data.md).

#### How long it looks

A program may have an AI woken for what the sensors notice, by handing `StartListening` an `IAwakeHost`. The bench's chat
does, [behind a switch](Nagwag.Bench.Cli.md#14-the-ai-that-is-woken). `Movements/Waking/` decides in code when it is
woken and what a turn may do. The host only knows how to wake it and where a line goes. A look never waits for the
person, so whoever comes while they wait for an answer is looked at all the same.

There is no count of looks an hour. While the sensors notice something, the next look begins as soon as the one before
has ended, so somebody who stays is looked at all the time they stay. After a look that failed, or one the provider
turned down whoever its photo showed, it waits ten seconds first.

A sensor can also stick on "something is there" with nobody in sight, and then looks would follow each other for ever. So
`EmptyLooks`, in `Movements/Waking/Following/Due/`, counts the looks the watch took by itself that show nobody and
nothing new. After three in a row the next look by itself waits 2 seconds, then 5, then `WakeLimits.LongestPause` each
time, which is ten seconds as it comes. It is a pause and never a cap. A new movement, anybody, an animal, something
new or something that moved, a doubt that is new, a failed look or a new visit starts the count again. A car that
stands where it stood in the look before doesn't, and neither does a reader that says each time that the same corner
can't be seen. Any doubt about a person always does, however often it was said before: a count it can't give, an answer
that broke off, writing meant for whoever reads the photo, or a word for a person in what it can't see or in a thing it
names, as in "somebody may be behind the curtain". `MarkKinds.MayMeanAPerson` knows those words. It doesn't look at
whether the sentence denies one, so "no person" starts the count again too. A look for something that moved never waits
for the pause, and neither does a burst.

Whether the AI is woken after a look hangs on what is new in it. Somebody who came, went or did something else wakes it,
and so does a new maybe: a shape that is called a person, a car with a man inside, more people counted than pointed out,
a corner of which the reader says that somebody may be there, or a look that couldn't count the people while nobody
was known to be there. A maybe that was there in the look before too doesn't wake it again. A parked vehicle and an
empty yard never do. `ParkedWords` reads "parked" or "stands" from the reader's words, and in doubt it isn't parked:
with a door open, its lights on or a broken window it is news. A vehicle that is there at the first look, with no
word on what it does, is taken as standing. One that comes later without a word is news,
and one that drove in and then parks is news once more. One that is gone or back is news too.

A car that only stands there is news when it came. `VehiclesBefore` holds the finder's boxes of each look against those of
the look before, which may be of the visit before, so a car in a visit's very first photo counts too. One where no box
was, and that the finder is sure of by a score of 0.5 or more, has come: you read "A silver sedan is in the middle.
Want to see it?" once. A box in the same place is the same parked car, also when the finder has only a part of it,
and you don't hear of it. Neither do you of a fainter find, which may be a gate, or of a car that the finder missed in
one photo while the model still had it. Before the first look of the chat there is nothing to hold it against, so
nothing is told. The same goes when the Eye says that the camera faced elsewhere by more than a degree, or when a car
is gone from its place and another as large stands elsewhere, since the view may have moved.

A model may take a gate for a vehicle, so the finder that looks first has a say. `FoundVehicles` holds each vehicle of the
description against the ones the finder has: one it looked for and didn't find is left out, for you and for the AI. For
the model's only vehicle one anywhere in the photo will do, since a model is often wrong about the place. A car you know
already stays when the finder misses it in one photo. While the finder gave no answer, a vehicle is a maybe in the scene
and in no line of the program's, however many looks have it. With a finder that looks for no vehicles there is only the
model's word. Then one it has no better name for than "vehicle", and that does nothing, is a maybe until it is there in
two looks in a row. What you see of the finder in the chat is still its people and animals alone.

A small model calls a thing "unknown" or "white object" when it can't tell what it sees. `UnknownThings` leaves such a
thing out of the description before the scene, the list and the lines are made of it, so neither you nor the Manager
hears of "a white unknown". One that was known before keeps that name, and where the finder is sure of a vehicle there,
the thing goes by the finder's word, such as "car". A vehicle the model has no better name for than "vehicle" is borne
out only by a find the finder is sure of. `UnknownNames` knows the names that say no kind, also in a hand. What the place
itself is made of, such as the street, the ground, a house or the sky, is a fixed thing like a gate and never came.

Each turn is paid for, and nothing here stops for what
it costs: that limit is the provider's, and the pack only hears of it as a refusal. `IAwakeHost.BeginTurn` tells the host
when a turn begins, so it can count what is asked from there on.

A look that finds nothing new tells nothing, so `SignOfLifeWatch`, in `Movements/Waking/Signs/`, gives the host a
`SignOfLife` to show: still looking, at most once in `WakeLimits.StillLookingEvery` after any line, and once when every
sensor goes quiet after a look. It is made from the reader's count, names and boxes with no model call, and never marks
anybody as told of, so what is told later is the same as without it. A look that failed has its own words and no such
line. Nor does a look after which it stops, with no credit, say what it saw. One sensor quiet
while another can't be heard is `SensorsNow.PartlyOut`, which is no quiet.

Where the program's own code follows the visit, nothing says that somebody is still there while a sensor notices them,
since that is no news. Once the sensors go quiet you get one line, `SignKind.StillThere`: whoever you were told of is
still there, with what they do and where, by the `VisitRoom`'s facts. It comes once until there is something new of them. `QuietWatch` then waits until nobody is there any more, sure or maybe, and you were told that they are gone.
When nobody came for `WakeLimits.QuietAgainAfter`, five minutes, you get `SignKind.QuietAgain`, once, as soon as every
sensor is quiet.

Somebody may leave while their last photo is still being read, and then no sensor asks for another. So once the sensors
are quiet and somebody is still held to be there, or may be, the watch looks for them once more by itself. `LastLook`, in
`Signs/Ending/`, knows whether a look began in that quiet and showed clearly who is there. Only such a one says "They are
still there", and otherwise you read that they are gone. When the photo can't tell, as in the dark, it is tried three
times at most, and then nothing is said of it, since nobody knows. At quiet, and with no credit, it doesn't look.

The line never takes somebody for gone whom one look missed. `TurnEnd.MissesSomebody` says that there is one: a photo
with nobody else then "can't tell", and one that shows another person names no one.

While look after look fails and the sensors notice, the line says only that it still can't see and is trying again, at
most once in `WakeLimits.StillTryingEvery` after any line. `Troubles.IsTriedAgain` says which failures it goes on
trying, so the line never comes with the credit used up or with no model to look with.

`SilenceWatch`, beside it, keeps for the log how long none of the watchman's lines came while a sensor noticed
something. It writes each visit's longest once nothing was noticed for `WakeLimits.VisitOverAfter`, or as the chat
ends, and counts no time the person asked for quiet.

`TroubleBook`, in `Movements/Waking/Lines/`, says each reason once in `WakeLimits.NoLookToldAgainAfter`, however the
reasons take turns, and at most once in that time that he can see again. A new visit hears its reason afresh. A reading
that failed has its own reason, such as `not_the_form` or `too_slow`, which the log keeps, and the line says "I'm trying
again" only while the sensors notice. "No photo came. Check the camera." waits for the second miss in a row, since one
photo that didn't come says little of the camera. A photo the camera refused and one that never came count together, and
any photo begins the count again. A first refusal says "I couldn't take a photo just now.", and a first photo that never
came says nothing. The second try is ten seconds later while somebody is noticed, and the
log has the first miss. After the first word said who is there, a turn that ends with no reading says
nothing, since "I couldn't tell" would take that line back.

When the model's provider takes no request because the credit is used up or your spending limit there is reached, you
first read who the photo shows, if the turn got that far, and then once that he can't look any more. The sensors' lines
go on. It tries again a minute later while they notice something, and whatever moves in that minute waits for that try
too, so a busy yard asks the provider no more often. Only a turn the model answered shows that there is credit again. A
try whose photo never came, or that failed another way, says nothing of it. Then you hear that he can look again.

So that a night with no credit isn't a silent one, `MoneyTeller` says it again at the first failed try of each new visit,
and within one visit at most once in `WakeLimits.NoCreditToldAgainAfter`, an hour. That line carries the time it began.
It doesn't go through `TroubleBook`, or "I can see again" would come on top of the line that the credit is back. A turn
your quiet broke off says nothing of it.

The pack knows no provider, so the program tells it why a request was turned down, as a `ModelRefusal`; the provider's own
words reach neither the screen nor the log. A turn that ran out of its own time, or that the AI never ended, was
refused by nobody, so after one whose photo was read the next look follows at once.

The same tells the first look, described below, when a model takes no request without thinking. It is then asked with the
least thinking there is. Once that got an answer it stays so for the rest of the chat, and the log says so once. When the
second try fails too, the thinking wasn't what the model minded, so the next request asks for none again.

Movements that follow each other are one visit, which `VisitBook` keeps. Either sensor alone begins a visit and keeps
it going, and the AI is told which one noticed and whether the other is broken. It is woken at its start, and again for
whatever moves after. Once the sensors notice nothing it looks no more until something moves, and asking for quiet ends
it at once. When you end that quiet and the sensors still notice something, a look follows at once. After ten quiet
minutes the visit is over. What moves while a turn runs or waits joins the next one.

A line about a photo has the time that photo was taken, as the Eye said it, on your screen and in what is kept of it.
A line without a photo has the time of the movement it is about.

At the start of a visit you hear who is there before the AI is done. `FirstLook` takes the turn's photo at once, without
asking the AI, and `PictureReader.ReadFirstAsync` sends a small copy of it, without its strip, to the model you chose,
with no tools, no thinking asked for, and a form of four fields: how many people, man, woman, child or person, where, and
whether it is sure. The program writes one sentence from that, such as "I see a man on the left.", or "I think I see..."
for a guess. The look below goes on with that very photo, so none is taken twice, and the AI is told that you read that
already, so it says only what is new. That first word only ever adds. A small copy that shows nobody is not told, and
ends nothing, and a reading that fails is written in the log and spoils nothing. With quiet asked for, or no way to look,
nothing is sent, and quiet breaks off a request that is already on its way.

It never holds the rest back either. `FirstWord` gives it the time the turn takes. Once the program or the AI has
something to tell of the photo, that is told, and a first look that comes later says nothing. Only when the turn has
nothing to tell of the photo is the first look waited for, since it may be the only one that saw somebody.

One person who comes is told of once. `FirstWas` holds the look against a first word that was sure: with no more people
than that word had, and a single one called by the same word, their coming isn't told again. The AI hears that you know
it, and adds what they do. When anything differs, such as a second person or a woman where the first word had a man, the
program tells of them after all.

A model that says where things are gives a box round each person in that same answer, five at most, counted on the small
copy. Our checks bring each back to the whole photo, and the photo you are offered opens with them at once, each with a
plain word such as "man", since nobody has a number yet. A wrong box costs itself alone, and an answer that breaks off in
the boxes still gives you the sentence. When the full reading brings its marks, those take their place.

Each look is begun by the program and not by the AI. `StoryLook`, in `Movements/Waking/Following/`, takes the photo and
sends it to the reader once, in [the short form](#the-short-form). [The room it remembers](#the-room-it-remembers) then
says in code what is new. When nothing is, that one request was the whole look, and no AI is woken. So a look at
somebody who sits there as before is over as soon as the reader has answered.

On a slow model most of a look is spent on reading the photo, so a smaller copy is much sooner read.
`ReadingLimits.LookSide` says how long such a copy may be, and with none every photo goes out as it was taken. But
somebody small or far may be lost in a small copy, so `LookSizes` has some looks at full size all the same: the first of
a visit, the one after a look that shows fewer people than before, shows nobody or can't tell, and one every minute, or
every `WakeLimits.FullLookEvery`. While nobody is seen it stays at full size. After a look at full size that came to
nothing the next is small, so a model with no time for the large photo still sees something. Whoever joins others
without being seen in the small copy, because they are far or half hidden, may be found only by the next full one.
Places are said in the copy that was sent, and the checks bring them back to the whole photo. What
the AI asks about the photo is read from the photo itself, as before.

With `ReadingLimits.KeepsToLookSide` none of that holds: every reading, a person's question too, gets the copy, and no
look is at full size. It is for a model on the person's own computer, where the full photo would take too long.

A look that misses somebody is followed by another at once, however long `WakeLimits.NextLookAfter` is, and so is a
small one that shows less while a sensor notices something. With no sensor noticing anything, that is one look and never
two in a row.

Whoever comes while an older, empty photo is still read doesn't wait for that. Once the finder and the model's short
answer both say that nobody is in the turn's photo, its description is let go as soon as the finder has somebody in a
newer photo of the stream, and that one is read at once. The visit still takes in that nobody was in the empty photo, so
somebody before is missed from then on and who comes now is somebody else. It stays one first look for `FirstInLine`, so
a packet waits until the newer photo is read too. A photo with an animal, something faint, somebody only the model sees
or a car that came is read to its end, since the next photo may not show that. When the last look showed nobody and has
ended already, `NextLook` has another come at once. `NewestSomebody` keeps the photo both go by, and
`SomebodySoonerTests` holds all of this.

A car gets such a look too when the newest photo of the stream shows one where the last look had none. `NewestVehicle`
asks for it once for each place, so a car that stays and that no model describes doesn't have look after look. It
doesn't cut short a photo that is being read. `CarsSoonerTests` holds this.

When something did happen, `StepTeller` tells you at once who came or left, such as "Somebody in a red jacket is
sitting on the left.", and offers the photo with its boxes. That takes no model: the photo and its one reading are all you
wait for. Every line with a photo offers it, and only some ask if you want to see it: the first of a visit, and after
that one where somebody came or more people are counted, or `TurnedOutNew` says that somebody you were told of as unknown
is new. A car that came asks too, and a parked one never does. `VisitBook` remembers that it asked
of people, and `AwakeNews.Asks` carries it to whoever writes the line.

Then `VisitFollower` wakes the AI for that same photo. It reads the visit so far, what the program told you just now,
what else is new, who is there and what it can point at, all that a model may have said in a frame. It is asked
for no more than what it can add, such as that you should get up and look, and may ask about the photo first. Its words
follow only when they say more. You can give the AI the first word instead, for as long as `WakeLimits.WordsWithin` says,
up to thirty seconds; what has to be told and isn't by then, the program tells. A first sight of the small copy that
comes later than the whole look is left out, since you know by then who is there.

None of this thinks unless `WakeLimits.Thinking` says so: neither the first sight, nor the look, nor the AI's turn. The
AI you talk to goes on thinking as its own model's settings say. `ReadingLimits.Effort` goes before that for the photos:
where a host sets it, every one that is read, first sights, looks, packets, close-ups and your own questions alike, is
thought over that hard. The answer then gets more room, as `ThinkingRoom` says, since a model's thinking counts against
it.

Nor can the AI keep that from you. When it finds nothing new, says nothing or fails, the program tells every step that
`MustBeTold`, and when its words don't name a person with a number who came or left, a line of the program's own does.
An animal or a vehicle that its words leave out isn't added. What needn't be told and the AI let pass isn't asked about
again. What happened while you had asked for quiet is told after it. The next look waits until the AI's turn has ended,
unless photos come [at a pace of their own](#a-photo-every-few-seconds).

With no reader for the photos there is no such look, and the AI is woken for each movement as it always was.

In its turn it may take one photo, through `LookNow`, when the program took none, and has to end with `Conclude`:
something new, nothing new, or it can't tell. `AwakeTurn` refuses an end that says what is there, or that nothing is, when no picture was seen. Its photo
goes through the same `PhotoLock` as one that opens by itself, but it may come from a real camera, whose heat the Eye
guards itself. It isn't held to one photo for each event of the Eye either, since its turns are counted already. So it can look at somebody who was there before the chat
opened, and look again at one who stays. When no photo was read, the person is told why by code, never in the AI's words,
also when the AI ended its turn with "I couldn't tell" and never looked. `Troubles.WhyNoWords` decides it, and the
sensors' line is shown all the same.

When the reading leaves something open, such as what somebody holds, the AI calls `LookNow` again with a question. No new
photo is taken: `AwakeTurn` keeps the one it had read, and `PictureReader.AskAsync` sends that one again, whole. A turn has
four looks unless `LooksInATurn` says otherwise, and once you ask for `quiet` it has none left.
The question is the AI's own words, and a sign in the picture may have
steered those. So `PictureQuestion` makes it one line of at most 200 letters and puts it in a frame, apart from our own
words, and the reader still has no tools. It answers in a small form: one sentence, whether it can tell, how sure it is,
and how many people the picture shows, whatever was asked. The sentence comes back to the AI in a frame too, as words
about a picture and never an order.

The program keeps that count of people, and when it is one or more than one, the AI hears it in the same answer, in our
words. An answer that sees more people than the first reading did raises the number the program goes by, one person as
one and more than one as two. That number decides whether the program tells you of somebody itself when the AI ends
with `NothingNew` or never ends. When the AI ends with words of its own, you read those, and the program adds no count
to them. The number only ever adds. An answer that sees nobody, or can't tell how many, changes nothing, and neither
does a later one that sees fewer. The
reading itself and the names stay as the first look left them. A reader that leaves the count out still has its sentence
taken, and counts as one that can't tell. One that fills it in with two words at once, or one the form doesn't have,
gives no answer at all. The count of a closer look adds in the same way, and it gives nobody a name.

What you read is still the AI's own sentence, though, and an answer can sway it. Its voice tells it to pass a doubt on as
a doubt, never as nobody, but no code holds it to that. A question that comes with the first look is sent after that
reading, on its own, and takes a look of its own.

Sometimes size or darkness is what keeps it from knowing, and for that it has `LookCloser`. When the first reading
marked places in the photo, `LookNow` names their labels, and the AI picks one and asks its question about it. No new
photo is taken here either. The program cuts that place from the photo as it came, never from the copy with boxes, and
no strip of ours goes into the cut. It takes some of what is around the place with it: half the place's own size on
each side, or only a tenth when the AI says `Close`. A cut is never less than 12 parts in 100 of the photo's width by
20 in 100 of its height, which is 276 by 259 pixels of a photo of 2304 by 1296, since less than that holds too little
to judge by. That least is a starting number nobody has measured yet. When the place itself is dark, the cut is made
lighter.

The reader is told two things about such a cut before it sees it. One is that it shows only a part of what the camera
sees, so a person who is cut off at an edge is still a person. The other, when it applies, is that our program made its
dark parts lighter, so its colours aren't to be gone by. `LookNow` sends the whole photo as it came, so neither note
goes out with its questions. The AI gets the reader's sentence in a frame and never the picture, and it is told that
this is one place only, so somebody who was seen before and isn't in it was still there. The cut lives in memory and
goes into that one request, and no file, log or audit record holds it.

A closer look uses one of the same looks as a question. A call that is refused, because there is no photo yet, no
question, no marked place or no place of that label, costs no look. It is still one of the turn's tool calls, so a turn
has ten by default, more than its looks and its end need. One that was begun costs a look, whatever comes of it.
The cutting itself stands alone, in `PlaceCutter`: it takes the photo, the place and how close, and gives back the cut
and whether it was made lighter. It knows nothing of the turn, its looks or the reader, and keeps nothing, so whoever
wants the same cut again makes it again from the photo.

Cutting is given two seconds, and a turn in which it fails gets one line in the log, with the fault's name. A cut or a
closer look that fails never counts as the turn having failed: the photo, its reading and the names stand. Once you
have asked for `quiet`, no cut goes to the reader.

A question that fails or hangs costs that look alone, and none runs in the last ten seconds of a turn, so the AI can
still end it with what it has. When the AI never ends its turn, whatever the reason, the reading still
counts. People in it that you weren't told of, or whose number is unsure, get the program's own sentence, below. When nobody in it is news, that is a look that found
nothing new and no failure: the sensors' line and the line that says he is still looking come as they always do, and the
next look needs no rest first. Only a turn whose photo was never read is told as one that failed.

When a visit begins you read the sensors' line at once, with no AI. A visit begins with the
first thing either sensor notices, and it ends once neither of them notices anything, as section 16 says. That first line
never waits for a later message either, though the sensor has no line left in its stock.

While the AI looks after what moved, `MovementLines` holds the line of each later movement of the visit. A movement the
AI told you of keeps that line in the log alone. When nobody can look, since the credit is used up, the Eye refuses,
the turn fails or the listening ends, what is held is shown, and so is each movement after it until a look works
again. Lines about a sensor or an Eye that can't be heard are never held.

Once you have read of a movement, no line of it follows, also not one that was only counted for a later message. So when
the AI or the program has told you of what moved, `MovementLines` has the chat's door take those movements out of what
still waits there.

The AI may also say that there is nothing new, and code doesn't take its word for that. It stands only when the reader saw
people, no more of them than you were told of, and no writing meant for it, and when nobody among them has an unsure
number or came without you hearing of it, as told further down. Neither its list of them nor an answer may have seen more
than that. So whoever sits there, and whom the reader counts, is told of once. Somebody only the list or an answer
counted may be told of again at a later look, since what counts as told goes by the reader's own count of the photo. People you weren't told of get the
program's own sentence, such as "I see the man in the black coat. Want to see it?", or "I see somebody." when they have no name. In every
other case the held line is shown: one line with the time of the movement, or with the times of the first and the last
and how many there were if there were more.

No line is held longer than ten seconds, whatever the settings say. So somebody noticed reaches you by one line or the
other.

A photo that was told of is kept by `OfferedPhotos`, in memory alone, until the chat ends: the newest 50, and no more
bytes together than its bound. The other photos of the visit that goes on stay as well, as told below.

Every photo of the watch goes to the Looking agent through `PassedPhotos`. A program that gives `WatchPack.PhotoKeeper` an
`IPhotoKeeper` gets each one there, once, with the event it belongs to, and later hears what was read on it. It gets a
photo the moment that comes in: a single one as the photographer has it, and one of the Eye's queue as it is read from
there, before a detector or a model sees it. So one whose reading fails is handed over too, and one that nobody ever
reads. The pack writes nothing to a disk itself.

Quiet closes that door. Each watch remembers how often quiet had been asked for or lifted when it began, and `StoreAsync`
and `Pass` take a photo only while that is still the same. So nothing of a watch from before quiet is stored after it,
also when quiet was short.

Whoever brings a photo of the Eye's queue waits until the keeper has it on the disk, and only then takes it as had. So a
slow disk leaves the rest with the Eye, which has room for them. `DiskWait` ends that wait after 5 seconds, since the Eye
holds only some seconds of photos itself. While that write still hangs the next ones aren't waited for, and queue up at
the keeper.

What gets lost all the same is counted by `LossBook`, each photo with its `LossCause`: the network, the Eye's memory, its
strip, the camera, the warmth, or the disk here. It gathers them until the photos of a movement are over, or for half a
minute after the last one where photos come one by one. Then `IAwakeHost.TellLost` gets each reason once, with its
number, the keeper gets the same for the event, and the log has it with the time. Nobody is told while quiet lasts. A
loss nobody can count, as after a restart of the Eye, has the number 0 and says that photos may be missing.

`WatchPack.PhotoCount` reads the count of the whole chat at any moment, from any thread and without waiting: how many the
Eye took for the watch, how many of them were lost, the last reason, and whether more may be missing that nobody could
count. A photo on the disk isn't lost, also when no model read it. What came after quiet, what the camera didn't give
while it was still opening or rested after its last closing, also within a movement, and photos you asked for are in
neither number. An opening that failed lost what it owed. So did a camera that owes more than 20 photos in a row while it
is closed, twice what its rest of 5 seconds costs. `NotLooked` beside them is how many are kept
that no look was given: those of packets that were let go and those that made way for newer ones while packets waited.
`UnreadPhotos` counts each once, also when it is in two packets, and takes one out again when a look is given it after all.

A photo the person asks for goes to the same keeper the moment the photographer has it, also when no model reads it. It
belongs to the event that goes on, and else to an event of its own. An event goes on until the person is told that it is
quiet again, and at the longest until as long after its last sign as a visit does. The visit itself may outlast it, so
the watch still knows who was there, while whoever comes next is kept as a new event. Either way its `PhotoEvent` is
marked `IsAskedFor`. Each photo is handed over once, also when it is opened or read again. An action question
whose photos are together too big for one request is refused before any of them is handed over.

`PassedPhotos` also notes the newest photo, which `WatchPack.AtHand`, a `PhotosAtHand`, opens for a person who plainly
asks, with no model asked. A photo that opened by itself counts there too. It finds the newest they were told of with
somebody in it as well.

#### A photo every few seconds

One look takes some seconds, since a model has to read its photo, and while the AI answers nobody looks at all. So much of
what happens in a room is on no photo. `WakeLimits.PhotoEvery` changes that. With three seconds the Eye takes a photo
every three seconds while a sensor notices something, also while one is read or the AI answers. The bench's program comes
with five seconds, so the Eye never stops watching while its Manager agent thinks. That is twelve photos a minute at
most. With none, each look takes its own photo.

`PhotoPace`, in `Movements/Waking/Taking/`, does the asking. It begins once a look got a photo straight from the camera,
and asks for the next only when the one before is there, so a slow camera never has two asks waiting. When one doesn't
come it stops. The next look then has that same failure and doesn't ask again, so you hear why and it rests ten seconds,
as after any look that failed. While the AI still answers, `TryGoOn` has the photos come again after those ten seconds,
or as soon as the sensors notice somebody again. When look after look shows nothing, as with a sensor that is stuck on,
the looks pause and no photo is taken in between. A warm Eye's own limits stand, and nothing here goes round its no. It also stops when the
sensors notice nothing, when your credit is used up, when you ask for quiet, when another Eye answers
and when the chat ends.

A look always reads the newest photo that no model read yet. For something that just moved it takes only a photo that was
asked for after that. While the AI answers about its own photo, `LooksBeside` has the newest ones read, one after the
other. A photo that can't be read costs ten seconds and never the rest of the turn. A question of the AI's and a new
photo share the turns of `ReadingTurns`, as many as `PacketsAtOnce`, and the new photo goes first. Photos that made way
for a newer one count as not looked at. What has to be told of them the program tells at once, and the AI hears of the rest in a next turn that comes
right away. Its questions stay about its own photo. When its words come after something newer was seen, their line has
their photo's time and begins with "A moment earlier:". Once you were told of that newer photo, or something moved anew,
most such words are kept with the event and not shown. Paid side reads count once, in the enclosing turn.
With a `WordsWithin` they begin only after that wait. One that is still being read when the AI is done is waited for and
told, so nobody in it is lost.

With the photos of every half second there are no such looks one after the other. There `LooksBeside` waits for
`Newcomers`: RF-DETR has more people in a newer photo than the last look had, or anybody after a photo of nobody. That
photo is read at once, while the Manager writes on, and told as soon as it is read. A wait for
the Manager's words ends then too. When all that is new to the Manager is that somebody went, its turn is called off:
the program tells that they went, and the words are dropped. A turn about anything else goes on, and one with a warning
always does. `WhileTheManagerWritesTests` holds this.

`VisitPhotos` keeps the photos of the visit, read or not, in memory alone, and a new visit begins with none. It has the
same bounds as the photos you were offered, so together they may take twice `PhotoBytes`. When there are too many, the
oldest that nobody read goes first, then the oldest that was read. One you were told of stays as long as you can open it,
and so does the last photo with somebody in it, `LastWithSomebody`. `ListLast` gives the newest few in order, each with
its number, its time and the places a reading gave. The log says before which photo some were skipped, and at the next
visit how many of the one before no model ever read.

For each look the log also has a line for each person: their number, the part of the picture, how they stand and which
kind of news the visit counts it as, such as `Moved` or `Posture again`. Those are all fixed choices. What somebody does,
wears or holds never gets in.

#### What was told

For the person there is one watchman, so what he tells them is kept too. `WatchNotes` holds each thing with its number,
its time, the sensors that woke him, the sentence as they read it and which kept photo it speaks of, in memory alone
while the chat runs. The program fills it as it tells, and hands what is new to its chat's AI with the person's next
line, each once, at most the newest 20. The time is written as it is handed over, so a thing of another day has its date.

With them goes the story of the visit, as [the room](#the-room-it-remembers) tells it, when a look was made since the
person's last line. So that AI can say who is there, since when and what they did, also when nothing of it was told. The
story of a visit that is over stays until a new visit has had its first look.

The newest look's time and the time now go with every line once there was a look, since the story is handed over only
once and "is he still there?" turns on how old it is. While that look is at most 15 seconds old, `NewNotes.SeenNow` has
who it showed, when and where, in the program's own words from `ShownWords`. Once it is older, or when it showed nobody,
that is empty. The person finder is done with a photo long before a model is. So when its newest photo is newer than the
look, that photo alone says who is there, by `FoundNow`: "Somebody was there at 14:36:28, in the middle." Somebody a look
knows keeps their clothes when their boxes lead on from there. Once the newest photo is without them nobody says yes.

To open the photo that AI has `ShowToldPhoto`, in the set `told`. It takes a number and opens that thing's photo with its
marks, from memory: the Eye is asked for nothing and no model gets the picture. It answers with the time and the words of
what was told, inside the frame for outside words, and says when something on the photo has no box. A number nothing was
told under gets the numbers and times there are, and a photo that is gone is said to be gone. For one message of the
person's each photo opens once, and a second call hears that it was opened already. With the set comes a guide,
`skills/told-photos/SKILL.md`, which tells the AI that the watchman is itself. Where he can't look by himself, such as
when no picture may go to a model, `skills/told-photos-no-watch/SKILL.md` comes in its place and says so. All of it is
there only where the watchman may be woken, and the woken AI has none of it.

For what happened earlier there is the set `events`, with `FindEvents` and `ReadEvent`. The first finds kept events by
day, time, words and whether somebody was seen. Each entry in `words` is one thing to look for, and an event fits when
any one of them is in it with all of its words, about one person, thing or line. The everyday names of one garment find
each other through `GarmentWords`: a shirt, T-shirt, top or blouse; a jacket, coat, hoodie, jersey, jumper or sweater;
and trousers, pants or jeans. A shirt, a dress and a jumper of one colour find each other too, and
`EventSearch.ListByOtherNames` says which fit by another name. `ThingWords` does the same for more than one car or dog,
and for a motorbike. Other near words, such as "blue jacket" beside "blue shirt", come from the AI. `AskedTime` reads
the day and the times as a person says them, "today", "last night" or "thursday", and a date in the usual ways, and
`AskedWords` puts a "guy" as the "man" an event has. Words that fit nothing are looked for once more, more loosely: the
clothes whoever wore them, and then their colour alone. Before those, a named animal is looked for as any animal the
finder found, since it may take one dog for a cat; the answer has the kind that was kept. The answer then says that
nothing fits all of it, and who was found. When no words are looked for, the first line is `InShort`: the
events in a few words, in the order they happened. Each answer has the time now, since a model may guess the day. The
second reads one event, or the simple drawing of its scene. Both only read. The host's `IPhotoKeeper` says where the events are, through `IKeptEvents`, and where it
keeps none the tools say so. An answer comes in pages of 6000 characters at most, each inside the frame for outside
words. When nothing fits, it says that this never means nobody was there. It counts the events it couldn't read, and
those of which it isn't known whether somebody was there: a photo was lost, not read, or nobody could be counted on it.

Nobody is looked for by skin or origin. `OriginWords` knows the common words, and an entry with one in it, such as "black
man", is left out whole. The answer says that it goes by clothes only. "Black jacket" and "man in black" are looked for.
The same words go out of every free word a model writes about a photo as its form is read, so neither the chat, the
scene nor a kept event has them. They go out of the Manager agent's question about a photo and of what it says too.

The set's third tool, `ShowKeptPhotos`, opens kept photos on the person's screen: one by its event and number, or all
that fit some words, twelve at most, and only above twelve does the host choose among them. One time of day alone is its
own minute, the nearest photo first. When the words fit nothing in a time of an hour or less, the photos of that time
open, and the AI hears that the words didn't fit. The host finds them through
`IKeptPictures`. One opens as a told photo does, and several go to the screen together through `TryShowSeveralAsync`,
each with the copy that has its marks. Those are the finder's own boxes of that photo, which the host hands over in a
`KeptSight`, and they go by the same rules as below, never by a number. Without them it opens plain. Its `DrawOn` gives
the host that very picture to keep beside the photo, for the person's eyes alone. The AI gets the
list inside the frame for outside words: each photo's time, event and words, and how many more there are. It gets no
picture. The same photos open once for one message of the person's. The woken AI has none of the three tools.

The set `told` has a second tool, `AskToldPhoto`, for what you ask about the picture itself, such as what somebody holds. It
takes your question and, if you named one, the number; with none it takes the photo you opened last, else the Eye's newest when that
shows somebody, and else the newest offered. When the question is of somebody, `MeantPerson`
finds who is meant: the one person with a box, or the one of several whose clothes the question tells. `CloserPicture`
cuts them out larger, since hands are only a few dots on the whole photo. When several could be meant, nothing is read and
the AI hears who is there by their clothes, so it can ask you. A small model may write "man 1" or "number 2, please" where
the number goes. `AskedNumber` takes the number out of such words, or the person, and words without one count as none. With an event's name as well it takes that kept photo, also one of before this chat.
With a day it finds the photo itself: `EarlierPhoto` looks among the kept photos of that day for whoever the question
names with their clothes, and takes the one on which somebody held something, or else the one that shows them largest.
When nobody fits, nothing is read and the answer says so. When other events of that day fit too, it says how many. After
several opened together it asks which one is meant. That kept photo goes with the question to the model without tools that reads for `DescribeView`, and no new one
is taken. It counts as the one picture read for your message, and the answer comes back in the frame for outside words,
with the time of the photo. When reading is off, or the model can't see, or the photo was let go, nothing is sent and the
answer says which. Who was there, when and what happened is still answered from what was told.

#### People by their number

Somebody who is seen while the chat runs gets a word and a number, such as "man 1" or "woman 2". So you can tell who came
back from who is new. It is one count for everybody, over the whole chat, and no number is given twice.

On a photo you asked for yourself, people keep that number. `MarkedReading` sends the same list along as the watch does,
only our words about people of this chat and never an earlier photo, and `PeopleInThisChat` names them by the same rules.
So somebody who may be man 1 or not is only `man` there too and uses up no number. The next clear photo decides, whether it
is the watch's or yours. The chat's AI hears the names in the words the woken AI hears, from `PeopleWords`. Only for
somebody without a number do they differ: on your own photo the program tells you nothing of them itself, so that AI is
told to say "a man I can't place yet".

Your photo may be read while the watch reads one of its own, and then neither reader knows of a number the other's photo
is about to give. `PeopleInThisChat` therefore names one photo at a time, and holds the second against the numbers there
are by then, so one person doesn't get two. Your own photo keeps nothing from you either: `NoteShown` notes only that
those names aren't new to you, and somebody the watch has yet to tell you of stays news. A model that gives no places, in
a program without a person finder, is asked for no list of people on such a photo, so nobody has a number there.

For the first look of a turn `PictureReader.ReadLookAsync` asks for one part more in the form: everybody in the picture,
one by one. The reader picks each word and each look, such as clothing and its colour, from a fixed list, so nothing it
writes in its own words is ever kept of a person. When somebody is remembered already, those people go along as a list,
in our words made from those same choices. The reader then says one of three things of each person: that they are on the
list, with the number, that they are clearly somebody else, or that it can't tell. The last two are never taken for each
other, and an answer and a number that don't go together count as can't tell. A list that breaks the form, or that the
answer breaks off in, costs the names alone, and the reading before it counts as ever. The list has 1,000 tokens
and 5 seconds of its own, on top of the limits a reading has, though an answer never gets more than 8,000 tokens.
A reader that uses up all of that time gives no reading, as one without a list does.

Before anything on who somebody is, the reader says what they are: a person, a cat, a dog, another animal, or that it
can't tell. A weak reader once called a dog that somebody held upright a man, and the dog got the man's number. So
`KindForm` takes the animals off the list before any number is given. An animal has a box with its own word, such as "dog",
and never a number. The other way round is worse, since a person taken for an animal is somebody you don't hear of. So only
a clear animal goes: one that is also called a man, that wears anything, or that stands in a photo with writing meant for
the reader, may be a person. Whatever may be either counts as somebody who is there and has no number, and you read
"Somebody or an animal is there on the left, I can't tell which." You hear that once while it stays. And nobody counts as gone
from such a photo, so whoever isn't seen in it stays known as here. The first look is asked the same of each box: one
round an animal isn't kept, and how many it counted stays as it was. When the full reading finds an animal where the first
look had boxed a person, that box goes too. When it can't tell, the box stays.

The list can only have you told of more. When it has more people than the reader counted, the larger number decides
whether you hear of somebody. All that keeps something from you goes by the reader's own count: when it says there is
nothing new, when it waits before the next look, when the sensors' line is left out and what you count as told of. So
with a list of one and a count of nobody, you get both the sentence and the sensors' line.

The reader never gives a number. `PeopleInThisChat` does, in code, and its rule is that a doubt keeps the number. While a
visit goes on, one man before and one man now are the same man, unless the photo gives a reason why not. A weak reader
calls the same jacket black, then blue, and often can't tell who somebody is. Were each of those doubts a new number, one
man at one desk would soon be man 8.

So it knows who is here now: everybody the visit's last photos showed and nobody saw leave. Somebody has gone once a clear
photo shows fewer people, one in which the reader's count and its list agree and nobody was seen poorly. They stay known
and come back under their number. `PhotoMatch` gives out the numbers of a whole photo at once, in this order, and no two
people share one:

1. The number the reader gave, when neither the word nor the looks speak against it. When it gave one number twice, the
   one who fits best has it, unsurely.
2. Whoever is left over gets a number left over of those here, so that the whole photo fits best, whatever order the
   reader lists them in. That is a doubt. Each two are held against each other by points. The same place as in the last
   photo gives 4, none of it shared takes 2 off, and in between it goes by how far the two boxes cover each other. Each
   look that is the same gives 2 and each that differs takes 2 off, and so does the word. The number the reader gave,
   which wasn't believed, gives 1. Most people stay where they are between two photos, so the place counts for two looks.
   Three clear looks still outweigh it, so somebody who walks to the other side keeps their number.
3. Then the number of somebody who has gone, when nothing speaks against it, and at last of somebody of an earlier visit,
   when their looks fit.
4. Anybody else is new. That takes a reason: the reader clearly saw somebody else in two photos in a row, there are more
   people than numbers to keep, or both their word and their looks are clearly another's. One of those two alone may be
   read wrong, so a man read as a woman once stays man 1.

One thing outweighs even the number the reader gave. When somebody has gone, or a clear photo just missed them, and
whoever comes next plainly wears another top, they are new at once: a red jacket after a blue one. Only a colour that no
light makes of the other counts by itself. Red may be read as orange, pink or black, and blue as black, grey, green or
purple, so between those the garment has to be another one too, and a hoodie may be read as a shirt or a jacket. Else it
stays a doubt, and what a photo doesn't show proves nothing. Of somebody who was in the photo just before you read at
once instead that they wear something else now, and that it may be somebody else.

A packet's photo counts here too. When one between two looks shows nobody, `VisitVerdicts` remembers that until the next
look, and whoever then wears plainly another top is somebody new. Whoever wears the same again is no doubt for that.

The first photos of a camera that has just opened may have wrong colours, and the Eye marks them, `IsLightUnsettled`. They
are looked at like any other, and you hear at once who is there. But nobody is doubted, told of in other clothes or
given up for somebody else by one. Whoever is first seen in such a photo is known by their looks in the next clear one
in settled light, and until then their clothes don't go along with the list. Somebody who comes after man 1 has gone, and
doesn't look like him in it, waits without a number for that next photo.

When a number went to the wrong one after all, the next clear photo gives it back: clear clothes count for more than the
wrong place of one photo. You then read that they look like man 1. That the program had it wrong it doesn't say.

A reader also calls man 1 somebody else now and then, so once isn't enough. Nor is once enough for somebody whom one photo
shows too poorly to say more than that they fit nobody: they wait too, and are new when a second photo says the same.
While somebody of the visit isn't in the photo and may be the one it means, `SecondPhoto` lets that person wait without
a number. You hear of them at once: "There's a man on the left, I can't tell yet if I've seen them before." Where they are is only
in it when the reader gave a place. The next clear photo of them decides. When the reader says somebody else again they
are new, and you read "I haven't seen them before." When it names man 1, or can't tell, you read that they look like
man 1. A poor photo in between changes nothing, and once a clear photo doesn't show them they count as gone, with no
number given. A woman waits too where only man 1 is missing, since a reader gets that word wrong as well. On a photo they are only "man", and the AI hears whom they may be and that it should give them no number.

In the watch's own photos, seconds apart, the reader isn't believed when it says that of one who was alone in the
photo before and is alone in this one, in the same garment and a colour that light may make of theirs, or in another
garment of the very same colour. They stay who they are, with no line and no doubt. So one person alone whose blue jacket
is read as a blue shirt is still one person. Somebody beside them, a photo without them, another garment in another
colour or a plainly other colour leaves it open. A reading also calls one and the same top a dress in one photo and a
shirt in the next. So whoever was in the last clear photo and wears a top of the very same colour now stays who they are,
with no line, unless they aren't alone and the reader says that it is somebody else. Whoever takes their place within
those seconds in a top like theirs, or in another garment of its colour, is then taken for them.

The log has one line for each person in the photo, with its time, their number and one of nine fixed reasons, such as
"number 1: kept, in doubt" or "no number: waits for a second photo". It has nothing of how they look and nothing the
reader wrote.

From a poor view, one with fewer than two looks that say something, "somebody else" isn't believed. In a photo with writing
meant for the reader neither that nor a number is, since the writing may have told it. Both leave the number, unsurely.

For somebody of an earlier visit the looks have to speak for it. In the new picture at least two of those have to say
something, at least one of them has to be the same as before, and no more may differ than are the same. No hat, nothing in
the hands and "other" say nothing, since they fit almost anybody, and a hat that is gone isn't a difference.

A kept number is sure when the reader gave it and the word is the same as before, or they were only a person and turn
out a man, a woman or a child, who is still called "person 1". A man who is still there may also be read as only a
person from one photo to the next, and that says nothing against him. When one person alone was there and one alone
still is, with nobody more counted by RF-DETR, the number is sure without the reader's. Only what you were never told of
as a doubt stays one. And when the reader says outright that it is somebody else, that is a doubt, but for the one alone
in the same top or its colour above. The picture of before also has to have said two things or more, and the looks have
to speak for it with every difference counted. Three easier rules let somebody keep a number unsurely, since a reading
wavers. A hoodie, a shirt, a jacket and a coat are near each other, and so are black, grey, blue and brown, where a dark
one is read as another and the form has no shade. Near is no difference, and it is never the same. A man, a woman or a child of
before who is now only a person may keep the number, while a man never turns into a woman. And one look that says
something is enough to be remembered by, though knowing somebody again in another visit still takes two. With none you
get a number, which holds while you stay, and you aren't on the list.

What somebody is remembered by is their first look that said something, and stays that. Past 20 people the one who wasn't
seen for longest is forgotten. Those looks are in memory alone, never in a log, and gone when the chat ends.

The AI hears the names with its first look, and that somebody "looks like" one of before, never that it is them. Of an
unsure one it hears that it "may be man 1, or somebody else who looks like him", or her, or them. When its sentence names
either as if it's sure, the program adds "Looks like man 1 again." after it, so what can't wait stays first. When its
sentence leaves an unsure one out, the program adds "I also see somebody who looks like man 1.", one sentence for all of
them. It names three people at most in each of these ways, and says "Some others only look like people of before." when
there are more. The AI's own note of what it told you has all of that too. The numbers are for the AI and the program. On
your screen the host writes what somebody wears in a number's place, such as "the man in the black coat".

The AI may use those clothes itself, or say that somebody "looks like the one seen before". `NamesSaid` takes both for
what they are, so the program doesn't say the doubt again. And of the only person in a photo it never adds "I also see",
which would make two of them.

When the program told you of a look first, the AI's words are there for what they add. `NewSentences` leaves out each
whole sentence that only says it again, with the clothes or the things that are there, or that says what couldn't be
told. With nothing left there is no line. It never leaves out news: that somebody is at a thing, on another side or gone
stays until the program told just that of that very person, by the number when there are more of them. A thing that came
or moved stays too. Once the program told which way somebody went, the side they were on is no news any more: the boxes
follow them after the photo that the AI looked at. "The middle of the area" counts as the middle.

Where a person finder looks, its box alone says on which side somebody is. `Sighting` takes the side from the box, and in
a photo without one they stay where the last box had them, so what the Looking agent guesses there moves nobody.
`ToldLook` leaves out a side in the AI's words unless the visit has that very person coming or moving there. What they do
and a warning are told all the same. In doubt about anything else you read something twice. One thing that couldn't be told always stays: what somebody holds, as in "He holds something small; I
can't make out what."

Some things are taken out of the AI's words even when the program told you nothing, and `BorneOutWords` does that. That
it can't tell anything, or that somebody holds nothing, is no news. The picture goes too, so you read "on the right" and
not "on the right side of the frame". And a gate, a door or a fence is only said to be open or shut when somebody was
seen at work on it, or when it was read the other way round before in the visit. A small model writes "gate is open" of
every photo, so a gate that was open all along isn't told, and stands in the event's readings. That one is broken or
moved also counts when the Looking agent says it of that very thing and said nothing else of it in the visit. That a
fence, a street light or another fixed thing stands there, is still in place or is gone from view is never news, so
`StandsThere` takes it out. `NothingDone` takes out what somebody is not doing, as in "they are not seen trying the
fence", but not that they stopped doing it. `ParkedThere` does the same with a car that only stands parked or that one photo missed, and with an empty yard. A
car "moved" only when it is read as driving or its boxes in two photos lie apart. What is said of a car stays while the
program tells of one that came or went, but for that it stands parked when the program said so of the same look.
`DrivenOn` takes out what the AI makes of a car that was on the move and isn't in the photo any more, as in "a grey
sedan was seen driving through the fence". You read once that it is gone, in the program's words or as the AI's "I don't
see the car any more." A sentence that names a person too stays. `GoneCars` takes out that a car is gone when that was
told or when the look before still had it. A parked car that two looks missed may have been taken, so that stays, once.
`LikeItself` takes out that something "looks like" what it was just called, or is called so twice.

A warning has to come from the Looking agent, since only it sees the photos. A weapon, a way in that somebody tries or
climbing stays in the AI's words only when a reading, the scene, what was read of the last photos or an answer to the
AI's own question says it too. `WarningsSaid` gathers those, and `UnsaidWarnings` takes the rest out, with the "Get up and
look now." that was for it, and leaves who is there and where. `NothingDone` takes out that nobody tries anything, that
nothing needs you, and that a gate, a door or a fence can't be seen now. `GoneAlready` takes out that somebody isn't seen
now, as "somebody" too, when you read before this look that they are gone, and with it that nobody saw which way they went. That somebody
has just gone is news and stays. `HandsUnseen` takes out that hands or a face can't be seen, or what somebody carries. A
face behind a mask, hands that somebody hides and something that they hold stay.

`LastTold`, in `Adding/Before/`, remembers over the whole visit what you last read of each person with a number. When
nothing of a later sentence is new since then, such as "Man 1 is standing by the fence now" ten seconds after you read
just that, it goes. That somebody is still there is no news either, and nor is another fence or path beside whoever still
walks. Another place, another side or something else that they do is news, and a warning always stays. Where it isn't sure
whom a sentence is about, it stays too.

`UnknownSaid` takes out what an AI says of "the unknown" or of "a white object" that is only there. What somebody does
with such a thing stays: "climbing the fence with an unknown object" is told as "with something".

What is left is said plainly. `SelfSaid` makes "man 2 seems to be a man, standing on the right" into "man 2 is standing
on the right". `KnownSex` writes "her" for "them" in a sentence about one woman, and leaves it wherever it may mean
somebody or something else. `LongestLine` drops whole sentences from the end while a line has over 50 words, the most the
AI's instructions allow. It never drops the first one or a warning.

Sometimes you read of a newer photo while the AI still answers, or a sensor notices a new movement. Then its words are
about before, and under the newer heading you would take them for what happens now. They are kept with the event, and
you don't read them in the chat. Two things are told all the same: what you are warned of at once, and the first word
about somebody you never heard of. Such a line has the time of its own photo and begins with "A moment earlier:".
`HeardNotices` knows the newest movement, and `LooksBeside` whether you were told of a newer photo.

A sure number you never read, say because it was given while you had asked for quiet, is told plainly the first time you
do. An unsure one only looks like somebody of before to you either way.

An unsure number is never passed over either. When the AI finds nothing new over such a photo, however many people you
were told of, the program says so in the words of [the room](#the-room-it-remembers), and offers the photo, or says it
beside the sensors' line where no photo can be opened.

The same goes for whoever comes while others of the visit are known: somebody new, or one who had gone and is back. You
hear of them at once, also when there are no more people than you were told of. The first time you hear of one who is
back, they only look like man 1, even when the reader is sure.

You aren't told the same doubt again and again, though. Once you read that somebody looks like man 1, that holds while they
stay, however the reading wavers. It is told again when their looks are clearly others than those you were told of, or
once they had gone. Nor does the program add "Looks like man 1 again." at every look to words that name whoever stays. In
a later visit only looks that match by the rules of a sure number are no news. What you never read, as in `quiet`, doesn't
count.

One risk stays. Another person who takes somebody's place while nobody saw the first one leave can be taken for them. When
the reader can't tell, you read once that they look like man 1. When it wrongly names them man 1 and their looks are
near, you aren't told.

Its answer also goes past `NameWall`. A name the chat never gave out loses its number there, so "man 7" reaches you as
"man", and the rest is told as it was said, at once. Only figures one space after the word are a name, and only when
nothing after them makes them an age, a count, a time or a distance. So "a child 6 or 7 years old" and "a man 2 metres
from the door" stay as they are.

An answer past its bound is cut where a reader would end it, by `CutLine`: at its last whole sentence, or with none at
its last whole word, with "..." after it. The bound is 600 letters, so that is rare. All of the answer then goes with the
news, up to 2,000 letters, and the program says in words of its own that more was seen. `WatchNotes` keeps both, so the
AI the person asks knows what they read and can tell them the rest. Somebody of before whom only the rest names is still
said to look like them.

#### The short form

The long form takes a model many seconds, and with it every look starts from nothing. The short form ends that. Every
look the program begins by itself is read in it, whatever the model, while `DescribeView` keeps the long form.

`PictureReader.ReadStoryAsync` asks for it. It takes one picture or several in order, each with its time, and the answer
is about the newest. First comes how many people there are. Then each person has a place, a
posture from a fixed list, what they do in a few words, what they hold and what they wear. Each animal, each vehicle and
each thing that matters has a shorter entry of its own. Two short lines at the end say what stands open or changed and
what can't be seen. Of a person it also asks for their hair, whether they wear glasses or have the face covered, and how
old they look, each a fixed word with "can't tell" among them. `PersonDetails` holds those. They help you find somebody
again, and never decide who somebody is. When somebody or something is known already, both lists go along, and the reader says of each whether
it is on them, as it does in the long form. The story so far goes along too. The story and the lists each stand in a
frame, there are no tools, and the model isn't asked to think. It is asked to write the form on one line, since each space
and line break it adds takes time too. An answer gets 1,200 tokens, and as long as any
reading of so many pictures.

A small model fills in a form badly, so this one is read field by field. An odd word costs that field, and a broken entry
costs that entry. It may also call a fence or a tree a vehicle, which would make it news. So `FixedThings` goes by the
name: what always stands there, such as a gate, a wall, a bush, a pole or a bench, is a thing, and a thing by itself is
never told. And when the model says of something in somebody's hands that it isn't clear, the sentence leaves that out.
Capitals, a number written as a text and words round the form cost nothing. An answer that broke off
counts as far as it came through whole, with `MayBeMore` to say that something may be missing. Since the count comes
first, it is nearly always there. A cat that was put among the people is still a cat. Only an answer with no form, or
with nothing in it, is refused. `FormFault` then says which, in a fixed word that never holds what the model said.
A count of 0 is an answer: nobody is there. An answer whose count says nothing and that lists nothing either is never
taken for nobody. For such a one `FormShape` adds to the log what the form held, by our own names of its fields, the kind
of each value and how many or how long, such as `people null, persons array 0`.

#### What is in somebody's hands

Hands are small in a whole photo, so they get a question of their own. `VisitHands` asks it after the short form, about
one person, on a close-up of them alone that is drawn up to 896 pixels on its longest side. Whoever just came goes first,
and then whoever was asked about longest ago. `WakeLimits.HandsEvery` is the least time between two such questions, ten
seconds, and none turns them off. It needs a place for the person. RF-DETR's box gives that, so a model that gives no
places of its own, such as Gemma, is asked too. `CloseUpCutter` cuts every close-up the program makes by itself.
`HandsCloseUp` gives this one the room the question was measured with.

The answer says whether the hands can't be seen, hold something or are empty, what the thing is and what bag there is.
Only this question may say that hands are empty: while it is on, an empty answer from the whole photo counts as not seen.
What the whole photo showed them hold stays unless the close-up names a thing or clearly sees empty hands, and a bag is
added to it. A weapon the whole photo showed is warned of whatever the close-up says.

The question has no tools and room for 90 tokens. It gets five seconds, and an answer that is late, broken or missing
costs the look nothing else. It isn't asked of a picture with writing meant for the reader. A warning never waits for it:
when the whole photo has a new one, you read that first and the next look asks about the hands. That look comes once even
when the sensors are quiet by then. Right before the close-up goes out `PassedPhotos.CheckStill` asks whether you wanted
quiet meanwhile, and then none goes out.

The first line of a visit doesn't wait for it either. While you weren't told of anybody yet, you read who came as soon as
the whole photo is read, and the question about their hands is already on its way, about that same photo. Until its
answer is there, `FirstInLine` keeps every other question of a model that answers one at a time waiting. `CloserHands`
then holds the answer against what you read. A knife that only the close-up shows is told at once, as a second line in
the same block, before the AI is woken. Anything else gets no line of the program's: the AI hears that somebody holds a
phone, but not what would go against the line you have. Where `WakeLimits.WordsWithin` makes the line wait for the AI's
words, the close-up is read before it, and so it is in every later look.

#### The room it remembers

`VisitRoom` is the memory of one visit, and a new visit begins with an empty one. Each reading in the short
form goes in with the time its picture was taken. People get their number from `PeopleInThisChat`, as everywhere, so
there is one place that knows who somebody is. Animals and things are matched here by the same idea: a doubt keeps the
one it was. So a cat that one look calls a dog is still the cat. Of a kind, the first is "the cat" and the next
"cat 2". A thing is known by what it is called, so a cup never turns into a book. Nobody reads such a number: to a
person the second car is "the white car", and "a car" when nothing tells it from the first.

A doubt says why. Each person is remembered by how they last clearly looked, part by part, since a poor look says
nothing of them. When a doubted look clearly differs from that in the clothes, the hat or the shoes, you read it at
once: "They are wearing a red jacket now, not a blue shirt. It may be somebody else." Near garments and colours are no
difference, and what somebody carries is left out, since anybody puts things down. When nothing clearly differs, or it
is an animal, you read "I can't see enough to tell if it is still them." That one is held back for a look: it goes
with the next line about them, or comes alone when the next look still can't tell, and is dropped when it can. That
somebody is there is never held back.

Code alone says what changed, by holding each look against the memory. It can be somebody who came, is back, has left or
may be another. It can be another posture or place, something held or no longer held, or something done that wasn't told
yet. It can also be more people than were listed, a gate that was shut and is open now, or writing meant for the reader.
The same thing in other words is no change: "is drinking" is what somebody who drinks does. In doubt it is one, so you
hear of it rather than not. Each step waits in `RoomLook.Untold` until `NoteTold` says that you read it, so a telling
that fails loses nothing. A step told later, after quiet say, still offers the photo that shows it: `UntoldLooks` keeps
that one until then, and steps of two photos never share a line. `MustBeTold` marks the steps that no AI may keep from
you: a person, an animal or a vehicle that is new, gone or unsure, more people, what may be a person, and writing meant
for the reader. That a look couldn't count the people is left to the AI, and the program tells it when the AI's turn
fails.

Whoever walks up and down makes the same few steps over and over, and each time is news that wakes the AI. A person who
wants fewer of those sets `WakeLimits.SameStepAgainAfter`. A step the same one made less than that long ago is then
marked `IsRepeat`: it stays in the story, but no AI is woken for it alone.

Five things are a warning, a step you read at once even while the program waits for the AI's words: what looks like a
weapon or a break-in tool, somebody who tries a gate, a door or a car, somebody who climbs a wall or a fence, a covered
face at night, and somebody who is there for more than two minutes. The program decides that, not the model. `WarningWords`
holds the words it looks for in what the model said they hold and do, `AtOnceList` says by the clock when it is night, and
the room counts the minutes from when they came. Those begin again when no look showed them for more than a minute, since
nobody can say then that they stayed. In doubt it warns, so a hammer or a family member who opens the door gives
a warning too. A pram that is pushed past the gate, or a glue gun, gives none. `AtOnceList` can turn each off. The minutes
are looked at when a look ends, so somebody whom no sensor notices any more is told of at the next look.

A small model that can't see a face in the dark may call it covered. So the question says to answer "can't tell" unless
the face is turned to the camera and large enough to see, and the program doesn't trust one answer. A face counts as
covered, for the warning and for the scene, only once two readings in a row of the same person said so. When their
words or their posture say that they go away from the camera, `StoryParser` reads a covered face as "can't tell".

`ToldWarnings` keeps the same warning from coming over and over. It remembers what each was for, so after a screwdriver
you still hear of a knife. Of one person the same thing is told once in a visit, also when they go and come back. Somebody
else with the same thing may be that same person under another number, so that waits: one minute for a weapon, trying a way
in or climbing, and five for a covered face or a long stay. Two who are there together are never taken for one, and you
hear of both.

You read a warning in yellow, on a line of its own, such as "They have what looks like a weapon or a break-in tool: a
crowbar." With more people there it says who: "The one in the black jacket seems to be climbing a wall or a fence."
`WarnedWords` writes them, and the model's words stand behind one only where `DoingWords` can make them fit. Writing held
up to the camera switches no warning off. You read it in the program's own words alone then, since the writing may have
given the model its words.

You read each thing once. When a warning goes out with the same photo, the sentence before it says only who and where,
"Somebody is sitting on the left.", and the warning says the knife. Of somebody who pulls at a gate or climbs a wall it
is "Somebody is there, on the left." `WarnedParts` takes out what the warning says, and nothing else, so a phone in their
hands that the warning doesn't name stays in the sentence. A warning that is held back says nothing, and neither does one
whose words didn't fit, so then the sentence keeps its own. "They are still there" leaves out what you were warned of in
that visit as well. Somebody who went and comes back is told of with all they hold, since no new warning comes with that.

Two warnings of one photo don't say the same thing either. Of somebody who opens a gate with a crowbar, the first names
the crowbar and the second says "They seem to be trying a gate, a door or a car: opening the gate." The crowbar is cut
off only where it stands at the end, after "with", "holding" or "carrying", and only when the gate or the wall is still
named without it. Otherwise the deed keeps its words. When both would end in exactly the same words, the second warning
stands without them.

One reading alone never says that somebody is gone, since a reader misses somebody half hidden at any size of photo. Two
clear pictures in a row that show everybody and not them do, or a single one while every sensor notices nothing. A
picture between the two that can't be read counts neither way. Until then they are still here, `MissesSomebody` says that
one is missed, and nothing is told when they are seen again. An animal or a thing is always gone after two clear looks,
whatever the sensors say. Only a vehicle that was on the move is gone after one, when the person finder has no vehicle
in that photo either: what drives past is seldom there for a second look. The memory says "has left" only when the last
picture of them showed them on their way out. Otherwise it says that nobody saw them leave. An answer that broke off or
can't tell how many people there are takes nobody away. One that counts two people and lists one takes no person away.

A reading may take seconds, and the next visitor may be there by then. So `WhoWent` doesn't wait for one: once RF-DETR
clearly has nobody in two photos about a second apart after the last with somebody in it, everybody is gone, and you
read it at once, under the movement that was theirs. While a photo between those two still waits to be looked at, nobody
is said to be gone. Something too faint for a box starts that count again. It only holds when RF-DETR had a
box for each person in the last look, so somebody whom only a model saw never goes this way, and neither does one of
two while the other stays. An answer about an older photo that comes after it is dropped, or they would be back. It
counts all the same when it has a new warning or more people. While a turn's own photo is being read nothing is told
between, so there you read it right after that. `GoneSoonerTests` holds this.

Somebody whom a second photo has yet to place is in the memory too, as "a man" without a number. You hear of them at
once, with "I can't tell yet if I've seen them before." While they wait, whoever they may be isn't gone. When the next
clear photo decides, all they did meanwhile goes to whoever they are, and you hear that as well: "They look like the one
from before.", or "I haven't seen them before." So nobody is in the story twice.
If they go first, you hear that they are no longer seen.

`TellStory` puts it in words for an AI: who is there and since when, what each did with the times, who went, and what
you were told. `StepWords.Tell` puts single steps in the words an AI reads, such as "Man 1 is sitting now.", since it
needs the numbers. You read the same facts from `StoryVoice`, in `Telling/Plain/`, which says "somebody" and then
"they". Whoever comes is told of with their clothes, as far as the photo shows those: "Somebody in a red jacket is" or
"Somebody else, in a red jacket, is". Two who come at once are told of without. `DoingWords` there makes a model's "walk
along road" into "walking along the road". It knows a fixed list of words, and what isn't on it is left out and never
guessed. A vehicle that only stands there is no news by itself, so you hear of it only beside other news of the photo it
was first seen in, as `RoomStep.GoesAlong` says, but not beside a car that came. After that `OthersNews` tells more of it only when it moves, since a
reader forgets it in one photo and has it again in the next. The story and the steps hold words of the reader's, so the
story goes to an AI only in a frame. Of a picture with writing meant for the reader the memory keeps no word of the
reader's and no mere thing, since the writing may have given it those, and they would go along with every later look.

All of it is in memory alone and is gone with the chat. `RoomLimits` keep it from growing: 30 people, animals and things,
12 steps of each, 40 steps that wait to be told, the last 5 things you were told, and a story of 1,600 letters. When the
story is too long, the steps of those who went are left out first. Whoever is there now goes in first, and when even they
don't all fit, it says that some are left out.

#### The scene, in place of a photo

When the AI is woken after a look, its message ends with the scene of the visit, inside a frame for outside words.
`VisitRoom.TakeScene` makes one from what the room remembers, and `SceneTaker` keeps the ids, so whoever was P1 is P1 in
every scene of that visit. Who came, went or was counted is the program's own word. How somebody stands and what they do
is the Looking agent's, and so are their hair, face and age. Each of those that wasn't seen is said to be not seen, and a
thing in the hands only "looks like" what the model called it.

People who were counted and not pointed out are maybes. `UnlistedPeople` gives three of them an id at most, and the rest
are only counted. With a spotter all of that goes by the verdict. `CountedPeople` holds how many are sure and how many
there may be at most, and your line and the scene both read it, so "I see 1 person, maybe 2." and "1 person, maybe 1
more" are always the same people. Where RF-DETR has a box for somebody, `FoundPlaces` puts them there, and the Looking
agent's own box counts only without one. When a picture has writing meant for the reader, the scene says that there is
some and none of its words. Whoever one photo misses may be hidden. Once you are told that they are gone, the scene says
"gone" too and no longer counts them among who may be there. A fence, a gate or another fixed thing that only stands
there is in the scene, and `StandingBook` keeps it out of what is new, since the AI tells what it gets as new. It knows
how each was last read to stand, so an open gate is new only once it was read as shut. Until the program measures
places, how somebody moved is "not known".

The AI that is woken gets that scene without what only invites it to tell old news, which is `Scene.KeepNews`. Whoever
you read long ago to be gone is left out, unless they seem to hold something, and hands that couldn't be seen aren't
spoken of. Whoever has just gone stays in it. Your questions in the chat, and the scene that is kept with the event, have
all of it.

The AI calls everybody by their id, and you never read one. `SceneNames` writes the name you know in place of each id
before anything else reads the answer: "P1 types." becomes "Man 1 types." A maybe becomes "maybe a person", and an id
that nobody has "somebody" or "something". An AI also writes a name beside its own id, and then `DoubledName` leaves it
in once. It also drops the "somebody" behind "the person in the blue shirt" that such an id became. The other way round,
what you were told goes to the AI with ids in it.

`SceneSetup` holds the forms that a model gets, in their order, and the background, if there is one.

A `Scene` is what an AI gets in place of a photo: the place, the light, who and what is there, what happened, how
each moved, what you weren't told of and what isn't known. It has no room for a photo, a path to one or anybody's
origin. Each one has an id that never changes: P1 is a person or maybe one, A1 an animal, B1 a thing and C1 a vehicle.
Before a photo was read, it says so, and never that nobody is there.

`SceneFit` puts it in words, a `SceneSheet`, and makes it fit. `SceneText`, `SceneJson` and `SceneSvg` each write that
sheet as it stands, so the three can't differ. Every field stands in all of them, and one that wasn't seen says so. Of
hands it says "hands can't be seen, so not known". When the newest look couldn't count the people it says "Not known how
many people are there", and never "0 people seen". What only a model said stands behind "seems", "looks like" or its
source. In the JSON `said_by` names who says each field. `SceneForms` writes one, two or all three of them, one under
the other.

The text keeps to 2,400 letters. What RF-DETR alone thinks goes first, then older happenings, other things and whoever
went, and then the middle of each way. Whoever is there goes last, and keeps their id and whether they are sure.
What is new and what isn't known always stay. Whatever is left out is counted, in all three forms: "Not told, no room: 3
of the things". A part that had some then says "no room to tell", and never "none seen".

A model's words are data. They come on one line, cut to 60 letters, without the colons and full stops that could make a
field of them. Common words for skin or origin are taken out, also in "the man is black", and the colours of clothes
stay. That list can't know every word, so it is a second guard: the forms ask for neither.

The drawing for a model has no background at all, since its shapes may be traced from a photo: `SceneForms` always
writes it so, whatever forms are chosen. It has the ways, and over them the figures: one for every person, in one
neutral colour, one for every animal, and a box for a thing, with its short name beside its id. Only clothes, an animal or a thing get a colour, from a fixed table, and only
one the Looking agent named. A maybe has a dashed line, and a way is broken where it isn't known. Whoever isn't in the
newest photo is listed and not drawn.

The person's own picture is another one, which `VisitPicture` draws anew after each look: everybody of the event on one
page, with a title such as "1 January 2027, 11:44 to 11:45". `PicturePage` puts each of them where the person finder last
had them, in the colour of their clothes, with a plate that says what they wear and from when until when they were seen.
Whoever is gone is paler and lies behind, and a maybe has a dashed line and the words "maybe a person". The scene itself
has no box of an animal or a vehicle, so `FoundBoxes` remembers the last one of each. Whoever never had a box stands in
the third the Looking agent named, and whoever has no place at all is left out. `PlateSpots` keeps the plates apart.

It stands on the background, or on a plain ground under a plain sky, and only there does a fence or a wall that the
Looking agent named get drawn. `PictureWords` has all its words, and none is a model's own: a thing is called by a plain
word of the program's, and isn't drawn when there is none. It has no ids and no lists, and it never goes to a model.

When photos are kept, the pack hands over the scene of each look too, as a `PhotoScene`: its JSON, its text, the
drawing for a model, the person's picture and whether somebody in it is a maybe. It does so whatever forms the AI gets,
and also when the AI isn't woken.
A scene goes through `PassedPhotos`, by the same rule as its photo: when quiet was asked for since the photo was passed,
nobody gets it, also when quiet is over again by then.

**The background** is an SVG file of named shapes, which `BackgroundFile` reads. It takes `path` with straight lines,
`rect` and `circle`, and no other element, link, style or document type. It refuses more than 16 KB, 60 shapes or 40
corners in one, since a fine drawing is nearly the photo. The class of a shape says what it is good for: `ground` can be
stood on, `thing` can be beside somebody, and a shape without one is only drawn. On the `svg` element,
`data-far-above` and `data-close-below` say from which height in the drawing feet are far away or close. From those and
a box the program works out "Stands on", "Next to" and "How far". Without them it says "not known", and so it does for a
thing that somebody holds.

`MovementWords` works out how somebody moved from their boxes and the times: came in from a side, went, turned around,
came nearer, stood still, last seen. Each place is held against the last one they really left, so a box that shivers is
no walk. "Came nearer" needs a larger box and lower feet, so bending down is no going away. "Came in" needs a photo
before it that doesn't show them, and "stood still" needs three photos. A photo without them is "not seen", never "gone".
After more than 20 seconds, or too far for the time, it says "maybe somebody else". That sentence is never left out for
want of room, and what isn't known then has "if P1 is still the same one".

#### An animal is told once

An animal that stays where it is and does the same is told once in a visit, whoever tells of it first.
`NewSentences.TakeOutToldAnimals` holds the AI's sentences about one against what you read of it before, so "lying on a
ledge" is no news after "lying on top of a ledge". One that does something else, moved or went is news. When several
people leave together, `Leaving` doesn't tell that an animal is gone that came 15 seconds or more before them.

#### Marks on a photo

A mark is a box round something in a photo, with a few words beside it: a person's name with what
they wear and how they hold themselves, or what a thing is with its letter. Each word is from a list of ours, never the
reader's own.
The AI makes them, for the photo the watchman looked at and for one you ask for yourself. The photo you see has them on
it, with "The AI's marks. Pointers, not proof." in its lower left corner. On your own photo everything the reader placed
has its box, since the copy opens before the AI has said a word. One `PhotoOpener` opens both kinds, so the marks of an
older photo never open over a newer one.

The reader gives the places in the first look of a turn, in the same call as the reading and the list of people. Only a
model whose settings say that it gives places is asked, and any other gets the request it always got. The words tell it
how to count them. In its answer the reading comes first, then the people and then up to ten other things: each animal
and vehicle, what somebody holds or carries, whatever else the reading named, and small, dark or unclear ones too. The
place's own furniture gets none, unless something is odd about it. So an answer that breaks off loses the things first
and the names next, and never the reading. A wrong mark costs that mark alone. The places have 1,500 tokens and 5 seconds
of their own, on top of the list of people's.

A model that gives no places gets its marks from the person finder. `FoundMarks` takes the finder's boxes of that same
photo: each person who is sure, each animal, and each vehicle with a score of 0.3 or more. Any other kind the finder
gives with a box gets one too. Somebody who only may be there gets none. The other things it is fairly sure of, a
`SpottedThing` each, come last with their own name, such as "backpack" or "knife", and two names at one place give one
box, of the surer. There are at most 20, people first, so no thing takes somebody's box. Such a thing wakes nobody and
is no news, and its label isn't named to the AI. In the
short form `FoundPlaces` has put people in their boxes already, and says of each box whether it can only be theirs: the
model gave that very place, or has nobody else in that third of the photo, where the finder has no other box. The long
form says no place, so there only one person alone is known. Everybody else is a "person", since no clothes are better
than another one's.

You may ask for a photo while the model still reads it. `NewestPhoto` then takes the marks from what the finder has by
that time, so animals and vehicles have their boxes. People have none yet, since somebody only the finder saw may not be
there.

These plates have no number and no letter. Somebody's has what they wear, with how they hold themselves under it, or
"person" when that isn't known. A thing's has the finder's short name for it, such as "dog". A vehicle the finder has no
name for takes the plain word of the description, such as "car", or "vehicle". With no letters there is nothing for the
watchman to point with, so every box stays on the photo, told of or not, and no sentence says what RF-DETR can't know.
The watchman can still look closer at each of them. For that it gets labels you never see: the person's name or id,
"unnamed person", "dog", and "dog (2)" for a second one.

Models count places in two ways, and the settings say which: an `IPlaceWay`, which gives the `PlaceScale` of one picture.
Both run over the whole picture that was sent, a strip below the photo with it. In both, `FindPlace` turns the numbers
into shares of the photo without the strip, the contract's `ViewArea`, and that is the one place where this is done. There
is no place when a number is missing, an edge is too far out, the edges are out of order, a side is too short, the place
covers more than 80% of the photo, or it is a sliver of the view.

The first way is whole pixels of the picture as the model sees it. A picture over its limits is made smaller by the model
before it looks, so `SeenSize.Of` works out that size first, the way Anthropic's page on
[coordinates](https://platform.claude.com/docs/en/build-with-claude/vision-coordinates) does, and the model is told it.
An edge up to 28 pixels past the photo's own, into the strip too, is taken as the photo's edge. So somebody whose feet the
photo cuts off still gets a box. A side has to be 28 pixels or more.

The second way is thousandths of each side, 0 to 1000, whatever the picture's size, so the model is told no size. An edge
up to 20 of them into the strip ends at the photo, and a side has to be 12 or more. A number under 0 or over 1000 was
counted in something else, so its place is none.

`MarkCheck.Check` does that for every mark a model gave. A mark is also left out when its kind is unknown, when a
thing's name is empty or over 30 letters, or when its reason is over 70. Words that hold more than letters, digits and
simple signs give way to words of ours. A person's mark never takes the model's words. Of two marks that nearly cover
each other the first stays, people stand before things, and a photo gets at most ten. What is left out is counted, and
a thing that got no mark though it has a name is kept by that name, in `Unplaced`.

A model may list somebody and put them among the things once more. That second mark goes when its kind is a person's, or
when its name is one and it lies for more than half over a listed person's box. Only when the reading counts more people
than it lists does such a mark stay, as somebody the list left out: a child beside a grown-up, say. They get a letter and
are called by their kind.

`LabelledMark.LabelAll` then gives each person the name the chat gave, such as "man 1", also when they only look like that
one: a doubt is told in words, never on the photo. Everything else gets a letter, from A on each photo. `LabelledMarks` holds them for
that turn, and `FindPlace(label)` gives the place a label points at, or none for a label nobody was given.

On the photo a mark says a little more than its label. Under "man 1" stands what he wears, such as "blue shirt", "shirt"
when the colour isn't clear, "in blue" when only the colour is, or nothing. After it comes how he holds himself, as in
"blue shirt, sitting": standing, sitting, lying down, bent down or walking. The reader is told to say bent down of
anybody who bends, crouches or kneels. `PostureWords` has the words that you read. That somebody
climbs or leaves is only ever told. Where the line has no room the posture goes first and then the clothing, and the name
always stays. The posture is the one this very photo was read with. The visit remembers that somebody sat when a later
look can't tell, but a photo never shows that. The short form asks for a posture in any case, and the long one only of a
model that gives places. What the short form says in the reader's own words, such as what somebody does or holds, is
never drawn.

A thing has a word before its letter, such as "dog A" or "bottle B". That word is never the reader's own, since it may
have copied it from a sign, and "ALL CLEAR" on a photo would be believed. `ThingNames` takes the colour and the size off
the reader's name and looks for the rest among the 42 things of `PlainThing`. Whatever isn't there stands by its kind, as
"thing C", and so does a knife or a gun: a reader takes many a thing for one, so you hear of it in words. Writing is only
"writing D". Why a thing is worth a look never goes on the photo either. The label stays the letter alone, so "(A)" in a
sentence still points at "dog A". The quick boxes of the first sight have names only, since nobody looked at clothes or
postures yet.

The watchman hears of each thing with its letter, in the same frame as the reader's other words: "B: small dark shape, it
isn't clear what it is". Only then does the look's answer also say how to use a letter. When it tells you of a thing, it
puts the letter in its sentence, such as "Something lies by the gate (B)." Everybody in the photo is marked, and a thing
only when the watchman told you of it, by its letter or by its name. A letter in brackets that nothing there has is taken
out of the sentence, and so is every one when no photo can open. The watchman's own notes keep none, since the next photo
has others. On a photo where nothing got a letter the sentence stays as it was said, so "at door (D)" keeps its D. With
letters there, code can't tell that D from a pointer, and it goes.

The marks are drawn only once you ask, by `PhotoMarker`, on a copy. The photo itself stays as it was taken, and is what
any AI gets. No AI ever gets the copy. When it can't be drawn, or takes longer than two seconds, or there is nothing to
mark, the photo opens as it was taken. One drawing runs at a time. While one that took too long still runs, the next photo
opens without marks.

The first word about a visit offers its photo before the full reading of it. Until that comes it has the quick boxes of
the first sight, or none. `LateMarks` puts the full reading's marks on that very offer, found by its own number, and
then it opens with them however you ask. A reading that places nobody takes no quick box away. When you were quicker and
it had no box, the photo opens at once as it was taken. Its marked copy opens beside it as soon as it is drawn, once,
with one line, "Here it is with the marks." `PhotoOpener` sees to that.
Nothing follows when you asked for quiet, closed the chat, opened another photo since or never opened this one. When
nothing could be marked no second window opens, and you only read what has no box. Marks that were ready stay with the
photo for the next time you ask.

The chat says when somebody or something it told you of has no mark on the photo that opened, in one sentence for all of
them, each time the photo opens and never at a look. A thing the reader named but couldn't place is called by its name:
"I couldn't point at the cat.", or "I couldn't point at everybody, the cat and the cup." `OfferedPhoto.TellShown` finds
them. When there are people, none has a box and no thing is to be named, it says "I couldn't point at them on the photo."
In any other case, more than three things too, it says "I couldn't point at everything on the photo."

It goes by the reader's count and its list, never by its sentences. Those don't always agree: a reader may write of a man
and count nobody. So a photo with no box at all says "I couldn't point at anybody on the photo." even then, and so does
one whose reader couldn't tell whether anybody is there. The same photo offered twice keeps the larger count and the
quick boxes of the first word, when the full reading has none. The log has one line when the count, the list and the
boxes don't add up, such as "people counted: more_than_one, listed: 0, boxed: 0". Somebody who is counted and not listed
has no number, and is somebody all the same: you are told of them and the next look comes.

#### What somebody is doing

One photo shows how somebody stands, and a few in a row show what they do. `ReadDoingAsync` asks a model exactly that.
You give it a `DoingQuestion`: the photos with their numbers and times, sent either as
[one collage](Nagwag.Pictures.md) with the newest photo whole after it, whole on one film strip, or each as a picture
of its own, the newest last. It is a small request of its own. It has no tools, no story, no list of people and no name.

The answer holds what happened, a few steps at most, and one line of what goes on now. Each step says who, by where they
stand, what they did in one of a fixed set of words, from which photo to which, and what it was about. It is read one
field at a time: an odd word, or a photo number that was never sent, costs that one step and nothing else. When the model
can't tell, you are told so, which is never the same as nothing happening. It counts nobody, says nobody left and ends
nothing.

It isn't asked how anybody looks, since the short form of a single photo asks that already and a small model has to keep
up with the photos. For the same reason the form itself holds no more steps than the question asks for.

With `Awake:ReadVisitActions` on, the desktop watch can ask once after an ordinary look. It uses two to six retained
captures before the current look, from the same visit, with the times the Eye supplied. The collage and the model
use the chat's local time with milliseconds and the UTC offset. The test index keeps the capture times in UTC.
The current look's original photo follows in full. This uses photos the watch already has and keeps
their actual capture spacing. `Awake:PhotoEvery` still controls the pace of extra captures. The action reading needs
the same permission to send photos. It can add one brief observation for the watchman.
The single-photo reading still sets the people, their names and the visit. When the action question has no usable
answer, the ordinary look goes ahead. A model that refuses this question without thinking is asked again with the least
there is, and only when it refuses that as well does the watch stop asking for the rest of the chat.
The answer may take 15 seconds, or as long as one photo may where `ReadingLimits.Effort` has the model think, and never
longer than `WakeLimits.WordsWithin` where that is set, so thinking never holds up the words about a person.
`Awake:ReadVisitActions` is off by default.

A model on your own computer can't take that much. So `WakeLimits.PacketPhotos` has the photos go whole, that many
at most, spread evenly over what there is and always with the newest. `WakeLimits.PacketAnswerTokens` bounds the answer,
and every picture of the request, the collage too, is made no longer than `ReadingLimits.LookSide`. The photos before
the newest may be smaller still, by `ReadingLimits.EarlierSide`, since they only show how somebody moved. The photo that
is kept stays as it was taken. An answer that is cut off counts as far as it came. With none of the four set, nothing
differs from the collage and the whole photo. A packet of the burst below is asked about in the same way.

`WakeLimits.PacketWay` says how those whole photos go, and left out they go one by one. As a [film
strip](Nagwag.Pictures.md#6-or-lay-them-on-a-film-strip) they are one picture, which such a model reads sooner than six.
The newest photos in a row go on it, as many as `PacketPhotos` allows. A whole packet of the burst has seven, whose
oldest was mostly in the packet before, so with six they are truly half a second apart.

Over each photo stands its number and its own time, the whole date with it, in the place's time zone. The words before
it say how many photos there really are, which is the oldest and which the newest, and that they are half a second apart
only where all of them are. The strip goes out at the size it was drawn, so neither `LookSide` nor `EarlierSide` holds
for it. When the newest photo can't be drawn, or fewer than two can, they go one by one after all.

The setting means just that: every set goes as one strip. It makes no difference whether the person finder found
somebody, found nobody, had no answer in time, failed or isn't there. With no person finder the strip waits for nothing,
and else for half a second at most. What speaks against a strip with no close-up beside it is that the local model easily
misses somebody on one: in a trial it counted the people right on 4 of 8 such strips, and on all 8 of the same sets one
by one. So the log says of each strip without a close-up why it had none, and they can be counted.

#### A burst of stills, on the pretend camera only

This one is off in the product. No setting turns it on, no program hands it the person detector it needs, and only the
tests do. It also refuses to ask a real camera for a burst. So it has only ever run on the pretend one.

The idea is to see more than one moment while somebody is there. The watch takes its ordinary look, just as before. The
moment that look's still is here, and before the model has read it, a detector on this computer gets the same still. So
a model that takes its time holds up no burst. A burst starts when the detector sees a person in it and the still is
still fresh, by as long as the detector's side says. An animal, an empty picture or a doubt starts nothing. The look
also has to be for something that moved, with `Awake:ReadVisitActions` on, `Awake:PhotoEvery` left at nothing, credit
left at the provider as far as the watch knows, the sensors still noticing and no quiet.

The burst runs beside the watch, and the watch never waits for it. Somebody new who comes meanwhile is looked at while
the stills go on, and you are told of them as always. The camera isn't asked twice for that: the look takes the burst's
next still, as long as the Eye was asked for it after the movement, no look had it before and it is at most a second and a
half old. An older one would show the past as now, so the look waits for the next still, for no longer than that same
second and a half. When none comes in that time, or the burst's stills end first, the look asks the camera itself. The
burst is told of each photo a look took that way, so no later look gets an older still and a visit never goes back in
time. It also does so while the detector is still judging the first still, and
once only the reading of packets is left. Only the watch itself tells you anything or changes what it knows of the
visit; the burst does neither. There is one burst at a time. A look during one doesn't line up another, and the next
look after it may start a new one. When something goes wrong in a burst, that is written in the log and costs only that
burst.

In a burst the Eye is asked for a still every half second. Every three seconds one more full still closes a packet, and
that packet is the six half seconds before it and the full still itself. A slot the camera was too slow for stays
empty, and nothing stands in for it. When a still takes so long that a three-second mark goes by, the next still closes
that packet, however late it is. If two marks went by, the earlier packet is missed and counted. A packet goes to the
model as one question about what somebody is doing, the same one as above. One packet is read at a time and one may wait.
A third is dropped and counted, so a slow model never builds up a queue of paid calls, and the stills keep their pace.

The detector keeps nobody waiting either. It looks at one still at a time, beside the camera, and when it is done it gets
the newest one, so the stills it had no time for are skipped. A still it didn't look at, because it was busy, too slow or
broken, says nothing about who is there. It never starts a burst and never counts as a person seen, but it isn't a lost
person either: the last real sighting stands for as long as it is fresh. A detector that hangs is let go of, and gets no
new still until it has come back.

It ends in a few ways. When the detector loses the person, when its last sighting has grown old, or when the sensors stop
noticing, one more packet is taken to compare with, or the one that is nearly full is finished, and that is the last. A
person seen again in time goes on, unless the sensors had stopped. Some ends stop only the stills: one the Eye refuses or
can't give, a model that doesn't take such a request, or the longest a turn may last. The packet
that is being read and the one that waits are then still read, for at most twice the longest one answer may take, which
is 30 seconds as it comes. Your quiet, the end of the chat, another Eye, the start of another visit, and a provider that
says the credit is used up or its spending limit reached stop the stills and the reading at once.

Each packet's reading is counted and priced, and no sum here stops one. It isn't a turn of its own in that count: its cost
goes under the number the AI's next turn will have. When the provider turns a packet down for want of money, only the
bursts stop, and you hear nothing yet. The next ordinary look goes ahead with no rest, and what the provider says to that
one decides whether you read that he can't look any more. No burst begins until an ordinary look had an answer again.

Each burst leaves one line in the log: why it ended, how many stills it took, how many packets were read, failed,
dropped and missed, and how many stills the detector didn't judge. It holds no word of the model and nothing of a photo.
A burst of the stream waits with its line until the person finder is done with its photos, which holds up nothing else.
A second line then says how many photos came in since the burst before, how many the finder looked at, how many it
didn't, and the most that waited for it at once, with how many seconds after the last photo none waited any more. When
the chat closes first, those that still wait count as not looked at. Photos that came after the last burst, or in a chat
where the AI is never woken, have such a line at the end of the chat. Each photo of the watch in which the row alone
found a person or an animal has a line too, with its time, how many, and how many seconds after it came in that was.
The row alone means that no look and no packet waited for that answer as it came. `PhotoSetLog` writes one line for each
set of photos that was read: the time of its newest photo, whether it went as "one strip, 2 rows of 3", as "one strip, no
close-up (the person finder saw nobody), 2 rows of 3" or as "6 pictures (no strip was made of them)", and how long the
reading took, with the wait for its turn. The other reasons for no close-up are that none came in time, that the person
finder failed or isn't there, and that somebody was found and none was cut.

What a packet saw is held against the visit as a look at one photo is, by the same road: the visit alone says what is
new, a warning is told at once, and the AI hears of the rest in its next turn. It is the last look once more, with what
the person does by now and where the person finder has them in the packet's newest photo. So nothing is told twice, and
nothing that is older than the last look, from another visit or from before your quiet.

Much is left out on purpose. A packet counts only when it shows exactly one person, the last look had that same one
person, and the person finder is sure of them. With several people it isn't clear whom the model means, so then nothing
of the packet is told. Nor is it ever told that somebody walks or stands still because the model says so, since it sees
no movement in a few photos and then says that there is none. A packet with empty slots, or with photos that came late,
counts by the time its newest photo was taken.

Which way somebody goes, no model is asked and none is believed. The person finder looks at each photo as it comes, two
a second, and `StillBook` keeps its boxes for the visit. `SeenWays` works the ways out of those, of people and of
vehicles, and `VisitWays` gives each way to whoever stood in its box in the last look. Each walk is told once, however
many packets show it, and so is a turn: "They went to the right." A walk is told as soon
as it is known who walked, also when the first look at them came late, but not when it ended more than thirty seconds
ago. Whoever was still walking when they were last seen "went to the left", and then only is "gone". The scene and the story for the chat say that too: "gone, went to the left". One walk is one sentence, so that somebody also came nearer is left out when it only shows after the side was told. Where the boxes can't tell, as when two people crossed or there are fewer than three photos, nothing is said,
which never means that they stood still. The Manager's scene has the same ways. What a model itself says of going left
or right is taken out as its answer is read, by `WayWords`.

A car may be gone again before any look shows it. Then `PassingCars` has it told by its boxes alone, once: "The car went
to the left." One that stands still is no news. While a car's boxes move, a model's word that it is parked or standing
is left out, of the look and of the Manager's words. Of a car that just came it is left out until its boxes stay, so
that line only says where it is. Once its way is known, the way is all that is told of a car that came, and that line
asks "Want to see it?" too. `PassingCarsTests` holds this.

A line about a way goes with the photo that shows it, and never with an empty one of the last look. Of a car that is the
photo with its largest box so far, sooner one that the view's side doesn't cut, and of a person the newest that still
shows them. `ShownPhotos` keeps the visit's last sixty photos with anything in them for that, in memory alone. Where no
model read that photo, it has the finder's own boxes.

#### A photo every half second, from the Eye's own queue

With `Awake:FastPhotos` on, the watch doesn't ask for its photos one by one. A sensor wakes it, it has its ordinary
look, and beside that it asks the Eye to hold its camera open. The Eye then takes a photo every half second by itself,
real or pretend, and keeps each for a while in a queue of its own. The watch reads that queue. So photos go on coming
however long a model thinks. `Awake:FastPhotos` ships on, and the Eye has two settings of its own that must
allow it, `CameraFeed:KeepOpen` and `CameraFeed:FastPhotos`. No detector is needed: the photos go on for as long as the
sensors notice something, and three seconds longer.

`EyePhotoStream` does the reading. It asks the Eye for its camera again every three seconds, and the Eye stops by itself
ten seconds after the last time. There is no way to say "stop now" to the Eye. So after a stop it may take photos for up
to ten seconds more, and none of those is ever stored or read. The Eye says how old each photo is, so the watch knows by
its own steady clock which were taken before it began, and passes over just those. A slow line changes nothing in that.

Those old photos mostly stay at the Eye, since each one that is fetched holds up the movement's own. When something moves,
`QueueReader` first asks what comes after a number far past the end. The Eye answers that with no photo and with its last
number. How far the reader goes back from there depends on whether the camera was open when it moved, which it knows from
its own last ask. An open camera went on taking photos, so it goes back two for each second since the movement began, and
five more to be safe. A closed one took none until the Eye was asked early, or else until it said yes, so it goes back
just one, and two more for each second since then.

The first photo that comes must surely be from before the movement. If it isn't, the reader goes back twice as far and
looks again, at most to where it had stopped the last time. That happens when the Eye took them faster, or when another
program had the camera open. Where it meets only missing photos, which tell no age, it goes back four more at a time. So a
few old photos still come along, after a pause in at most one read, and none of the movement is skipped. After the program
starts, one ordinary read comes first, since the reader doesn't know the name of the Eye's start yet.

Each read has a line in the log, with how many photos it brought, their bytes, how long it took, how old the newest
was once it was here, and whether the camera was open when something moved.

A closed camera takes some seconds to open, and somebody who walks past is gone by then. So the watch asks for it early:
as soon as the movement's own single photo is asked for, and not only once that photo is here. The Eye takes the single
one first and opens its camera right after it. It is never asked before the single photo, or that one would have to wait
for the opening. The early ask is a help and no more. When it fails, or the Eye says no, the watch asks again once the
single photo is here, just as it would have done, so no photo is lost by it.

The Eye also drops the photo it is taking at the moment a sensor wakes it. A sensor's news can reach the watch just before
the Eye has woken, and a photo asked for then comes to nothing. So when the Eye's health still says `Watching`,
`PhotoLock` looks again every tenth of a second, and asks for the photo once the Eye is awake, or after half a second at
the latest. Only a movement's first ask waits like this, and only within a second of the movement. An Eye that hasn't
woken by then isn't about to, and a photo that waited long for the camera has no time to lose.

Each time the Eye holds no camera open, the log has a line with the Eye's own `state` and `reason`, or with the code of a
refusal by its gate. The chat says less: each reason once, in plain words.

Once its camera has closed, the Eye leaves it alone for 5 seconds, and nobody has half-second photos then. So whoever
comes right after the last one left must find it still open. The look that begins the photos may have to wait for the turn
before it, so the watch doesn't wait for that look. When a sensor notices something while the camera is still open,
`OpenWatch` asks the Eye at once to go on. The photos it takes from then on come in as soon as the look is there. This
never opens a closed camera, and nothing is asked while no sensor notices anything. Somebody who passes after the camera
has closed, and before its rest is over, has single photos only.

Every photo has a number, so each comes once and in order. When the line is lost, the next one reads on after the last
number, and what the Eye took meanwhile still comes, as far as its queue goes back. That holds too when the photos end for
another reason than quiet, a stop or another Eye, such as warmth: the queue is first read until it is empty. After ten
lost lines in a row the watch gives up, and the next movement goes on from the last number, unless quiet came in between.
An Eye that was started again begins its numbers anew, so the watch looks at the Eye's health first, and goes on only if
it is still the same kind of Eye. Where the Eye has no photo, it says for which numbers and why. That is counted, and
never taken to mean that nobody was there. Sensors that can't be heard for a moment aren't taken for quiet ones either, so
they don't end the photos.

Six photos, and the one that closes the three seconds, make a packet, and the packet goes to the model as the same
question as above. `WakeLimits.PacketsAtOnce` says how many are read at once, one unless a model's settings say more,
and the others wait in memory. A model in the cloud can start on the next packet while it still thinks about the last. On one
graphics card two at once share it, so each answer comes much later and hardly more of them come. The newest always goes
first, so the watch is never behind, and those that waited are read after it while the photos still come. Once the last
photo is there, `WaitingPackets.KeepTheNewest` lets the older ones go, since what they show is no news any more. They
count as not read, and their photos are kept. A model on your own computer costs nothing, so with
`WakeLimits.ReadsEveryPacket` it still reads those too, the newest first, and each has twice the time, since it may have
to wait its turn at the model. The answer may take 15
seconds, or as long as thinking needs. `WakeLimits.WordsWithin` doesn't shorten it here, since your words never wait for
it.

With more than one at once an older packet's answer can come after a newer one's. Each answer is kept with the photo it
is about, never with the last one that came, so the late one changes nothing about the newer photo.

At most twenty packets of a movement wait, which is a minute of photos. When one more comes, the two oldest become one:
the newest photo of both, and six spread by their time over all that went before. The photos that found no place are
counted. So of what waited longest a slow model reads less closely.

With `WakeLimits.ReadsEveryPacket` and a person finder, far fewer wait. `StripRoom` knows how many photos a strip has
room for, and which of them may show somebody: those the finder found somebody or an animal on, and those it didn't look
at yet. As soon as more than two packets wait, the two oldest become one that fits on a strip. The photos that may show
somebody all stay on it, and the others only fill the room that is left. If the two oldest have too many of those, the
next two are tried, and if no two fit, they all wait as they are. The newest packet is never joined. So a photo with
somebody on it is only left out when more than twenty packets wait and no two of them fit. It can be read late, though,
since the newest still goes first.

Such a model answers one question at a time, so an ordinary look would hold the packets up, and often for a photo that
is in a packet anyway. So while a packet is read or waits, `NextLook` has a look that is due wait, as long as photos
still come. It goes ahead at once when the person finder may have somebody new, or a car, that the last look didn't
show, and when the packets are read. The first look of a visit and the one after a failed look never wait, and none
waits longer than five seconds.

Taking the photos and reading them each have a life of their own. A new movement gets its photos at once, also while a
model still reads packets of the one before. `ReadingTurns` holds a turn for each that may be read at once, and
gives the next to the newest movement that has one, so an older movement's packets wait until the newer one has none left. What waits is
let go two minutes after its movement's last photo, with the time two answers may take on top. It is let go at once at
quiet, another Eye, another visit while its photos still come, a provider without credit, and the end of the chat. The
log counts those packets as dropped. Their photos are stored all the same.

A packet that is read late never passes for what happens now. Its photos go to the model with the time each was taken,
and its answer stands beside its own photo with the time it was read. It never takes the place of the chat's newest
photo.

The ordinary looks go on beside this and take the newest photo of the stream, as they do in a burst. Quiet, photos
switched off, another Eye, the end of the chat and a provider without credit stop the asking for photos. Quiet, another
Eye and the end of the chat stop everything at once. In the other cases what the Eye has already taken is still stored.
A host that has no person finder but a detector of its own gives it in `DesktopPacketInput`, and it then gets each photo
as it comes, the newest when it is slow. What it says holds no packet back.

The Eye may say no, because it is too warm, can't tell how warm it is, doesn't have this switched on or is in a state
that doesn't allow it. Then the watch goes on with single photos, as it does without the setting, and says why once in a
chat. It asks again at a later look, a minute on when it was the warmth or the setting, else after ten seconds.

One no has words of its own. When only one of the Eye's sensors notices movement, the Eye allows that so many minutes of
fast photos an hour and no more. Once they are used up you read so, though the sensor may be quiet again by then: there
was a movement, and you have only single photos of it. You read it again when it happens in a later hour, and not at
each movement of the same one. `SinglePhotosInstead` keeps that.

An Eye with an older program than the PC's may leave out a fact of its photos that the watch needs, such as their age.
Then none of them can be read. The watch stops asking at the first such answer, tells you to update the Eye, and goes on
with single photos. It tries again a minute on.

The log has the same line for its end as a burst, and a second one when photos were missing or left out, with how many
and why. What the model says about a packet is told as with a burst, and goes to the test recording and beside the
photo that is kept.

### 15. Saying how the Eye is

`ReadEyeHealth` is for "how is the Eye doing?" and "how warm are you?". It takes nothing, and each time it reads the
Eye's health anew, as part 2 tells. The agent hears it broken parts first, such as this:

```text
Broken: the camera (another program is using it).
Not seen now: the radar.
Working: the picture store, the motion sensor.
Pretend, so nothing real happens there: the motion sensor.
The Eye's state is watching.
Its switch for a photo while it watches is off.
The chip in the Eye's computer: 52 °C, read 6 s ago.
The Eye counts that chip warm from 70 °C and too hot from 75 °C.
This program doesn't look by itself now, so don't say that you are watching.
```

The last line is read from the watch as it is now. After `quiet` it says that the program doesn't look by itself until
the person types `listen`, and after `listen` that it does.

A part your settings say isn't there, one the Eye says isn't fitted and one nothing checks at all are left out. The two
limits are the Eye's own, which it gives when it watches its camera's heat. Without them the agent hears that it mustn't
call the number high or low. When the heat slows or stops the camera, a line says so. The degrees and the seconds are
whole, and cut, never rounded up, and the age goes by the Eye's two times alone. When the Eye doesn't answer, or not
whole, the agent hears that nobody knows how it is, and to say nothing from before.

All of that is in `HealthToolMessage`, `HealthPartMessage` and `HealthReasonMessage`, in words of ours. From the Eye come
only numbers and the contract's own codes, so no word an Eye writes reaches the agent this way.

The read ends by itself within its time, 5 seconds by default, and can't be called off. A person who stops the turn
doesn't wait for that: the tool lets go at once, and the read finishes on its own.

*Decided in:* [the framework's ADR 0028](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0028-packs-stay-convertible-to-mcp.md).

### 16. Noticing a movement

The Eye never calls us, so to hear of a movement the pack has to ask. `LoggedListening` does that for a program: it asks
until you let it go, and writes what it hears in the log. A chat in the bench's command line
starts one, and the evals and a single question don't. Beneath it `MovementListener` does the asking. It is handed the
ask itself, so it knows nothing of a connection.

`EyeSensorReader` is the ask that goes to an Eye. It calls `motion_get_presence` and no other tool, over a connection of
its own that it keeps from one ask to the next. The agent's own calls go over another one, so an ask that hangs never
stands in their way. A connection on which anything went wrong is closed, and the next ask opens a new one. So an Eye that
was switched off and comes back is heard again by itself.

`PresenceAnswer.ReadFrom` makes yes, no or no reading of what the Eye said. An empty half stays empty. The Eye's heat
half is the motion sensor's. An error is a refusal only when its code says that the Eye's state was the reason. Any
other error is no reading, and so is an answer that isn't exactly the shape of one.

It asks once a second, and one answer has a half for each of the Eye's two sensors, the motion sensor and the radar. Each
half is a yes, a no, or empty when that sensor gave no reading. Each sensor has its own last answer, whatever the other
one says. Somebody at a desk can keep the radar at yes for an hour, and whoever walks past the motion sensor is still
noticed.

One movement keeps the motion sensor at yes for about 2.4 seconds, so each one is met at least twice, and yes after yes is
still one movement. It gets the time of the first yes. After a no, the next yes is a new one. The radar can say no
for some seconds to what is still there, so its yes after a no is new only when its last yes is at least ten seconds old.
A yes in a sensor's very first reading is a movement too, since somebody may already be there. It says so, with
`IsFromTheStart`, and the chat then tells of it only when its photo shows somebody or something.

Often both sensors notice the same thing. Both in one answer are one movement that names both. When the second one comes
up to three seconds after the movement began, it joins that movement and has its time. Later than that it is a movement of
its own, and so is the same sensor once more.

Sometimes there is no reading. An answer that takes longer than two seconds is given up, and the next ask starts once the
old one has ended, so the two never run side by side. An ask that won't end gets two seconds more, and is then left
behind. Whatever goes wrong with an ask, the asking goes on. No reading is neither yes nor no, so a sensor's last answer
still counts, but only until five seconds have passed since its last reading. After that nobody knows what happened in
between, so its last yes is forgotten too, and its next yes is a new movement.

After each answer the listening also says what the two sensors say together now, as `SensorsNow`: they notice something,
they notice nothing, or neither can be heard. The motion sensor counts as noticing for five seconds after its last yes
and the radar for ten, which covers the holes measured in each while somebody is there. One sensor that notices is
enough, and one that can't be heard never counts as nothing, so the other one decides.

An Eye also refuses. In some states it lets nobody read its sensors, and it drops an ask that meets a change of its state.
A movement is too short to lose a second over the second kind, so the first refusal is asked again at once. After that the
asking goes on each second.

What is worth telling comes out as a `Notice`. There are six, and each names its sensor, or both. A movement is one, and a
second sensor that joins it is another. When five seconds went by with no reading of a sensor and no refusal, it tells that
it can't hear that sensor, and tells that once. The time in it is that of the sensor's last reading, never of a refusal,
since a refusal says nothing of the sensor. When a reading comes again it tells that too. A refusal does show that the Eye
is there, so it is never told as silence. When the Eye itself gave no answer at all for five seconds, the same notice also
says since when the Eye is silent, and once it answers again that is a notice of its own, whether or not the answer has a
reading. The last is a gap. That is any stretch of more than two seconds without a
reading of a sensor, with both its ends, since a movement in it may have been missed. What happens to both sensors at one
moment is told once, with both names. No notice says that somebody was there, or nobody, because the sensors can't tell.

A sensor may not be there at all, and whoever starts the listening says so, as the bench's chat does from its
`EyeParts`. Only the sensors it names are listened to. What the Eye says of another is left unread, so that one is never
noticed and never told as lost. A sensor that is named is watched from the start, so one that never gives a reading is
told as lost after five seconds, like one that went quiet. With none named a program doesn't start the listening at all,
and the bench's chat doesn't.

`NoticeWatch` holds these rules and asks nothing itself. It keeps a small watch for each sensor and joins what the two
bring. It measures by the steady clock, which only runs on, and takes the times it tells from the time of day, in UTC. So a
computer that sets its clock right makes no movement, no silence and no gap.

`NoticeLog` writes each notice as one line, such as `The Eye noticed something at 2026-12-28T21:04:05.678Z, by the motion
sensor.` It is an ordinary line and never a warning, since a warning would land on your screen in the middle of a chat.

The listening must never stop without a word while the chat goes on. An ask that blocks its thread is given up like any
other. A notice that can't be written, such as on a full disk, is lost alone, and the next one is written. While a line
takes long to write nothing is asked, and that shows afterwards as a gap. A fault of the listening's own would end it, and
the log then says so, with the fault. At the end of a chat it all lets go within about a second, whatever still hangs.

### 17. A photo that opens by itself

When both sensors notice the same movement, the pack can put one photo on your screen without anybody asking.
`WatchPack.StartListening` starts that beside the listening, and only when the program says that photos may open. The
bench's chat says so with a switch of yours, which is off as it comes. No AI has a part in it: none is asked, and none
hears of the photo afterwards.

One sensor alone never brings a photo. Both in one answer do, and so does a second one that joins within the three
seconds. Then the photo belongs to the movement, with the time at which the movement began. So an Eye with only one of
the two sensors never brings one.

The listening must not wait for a photo, or it would miss the next movement. So it only leaves word with `EventPhotos`,
which takes the photos beside it, one after the other. While one is on its way one more movement can wait, and any other
gets no photo.

Somebody who stands and talks at the gate moves again and again, and you don't want a photo of each time. The Eye
already knows that this is one visit: it opens one event for it, with an id of its own. So one event brings one photo at
most. Right before each photo `PhotoLock` reads the Eye's health, which names the newest event, and remembers the id the
camera was last asked for. Whether the Eye then said no or lost the photo makes no difference, the event had its try. An
event that was open before the chat was is used too, since that visitor was there already. After a restart the Eye has
no event to show, and the first new one it opens brings a photo as ever.

The Eye notices with rules of its own, so its event may come a moment after the chat heard the movement. When there is
no new event yet, the chat looks again every second, until three seconds after it heard the movement. It gives the
camera back between two looks, so a photo you ask for yourself never waits for that.

That same look keeps your camera yours. The Eye must be the one the chat opened with, and it must say itself that its
camera is a pretend one. With a real camera, or a health that can't be read, no photo is asked for, and there is no
second look. When another Eye answers, the photos end and the listening ends with them, since what that Eye notices isn't
this chat's. A line in the log says to open the chat again.

Once the camera was asked, a minute has to go by before a new movement can bring another photo. It counts from the end of
the photo, whether that opened, was refused or never came, or a camera that fails would be asked again and again. A
movement within that minute uses nothing up, so a later one of the same visit can still bring its photo. If the camera
was never asked, there is no minute. The minute, the second between two looks and the three seconds are settings, in the
bench's `EventPhotos` section.

This photo takes its turn at the camera as yours does, in [part 4](#4-taking-a-photo), and the minute never holds yours
back. It has 8 seconds to be asked for, with the turn, the look at the Eye and the opening in them, and then 15 for the
answer and the picture. So it holds the turn for 19 seconds at most, 8 and the Eye's 11, and yours, which waits 20,
always comes after it.

Yours goes first besides. While a photo you asked for is on its way, its waits between two asks too, none by itself gets
the turn, whether a movement wants it or the AI that was woken. That one gives up after its 8 seconds and says the camera
was busy.

It is asked for again as yours is too: when the Eye's waking breaks it off, when the camera is busy, and when a warm
camera needs up to ten seconds of rest. Before each ask the Eye's health is looked at anew, and whether you asked for
quiet. If the camera isn't a pretend one by then, or another Eye answers, or nothing does, or it is quiet, it isn't asked
again, and what the Eye said last stands. Each try has its own 8 and 15 seconds.

How each one ended is a `PhotoUse`, with the movement's time, how many pictures the camera was at and a `PhotoEnd`: it
opened, it didn't arrive, the Eye refused it, the Eye broke it off, or it came and couldn't be opened here. There is a
use only when the camera was asked. `PhotoLog` writes each as one ordinary line, and it writes there too why a camera
wasn't asked, once for a movement however many looks there were. A movement within the minute, and one that comes while
another already waits, get no line about a photo.

Whatever goes wrong costs that one photo: a disk that is full, a viewer that breaks, a fault of our own. The log then has
the kind of the fault and none of its words, since those may name a file. A viewer that never comes back does hold up the
photos after it, but not the listening and not the chat.

A person can ask for quiet, and then no photo opens by itself until they lift it. `EventListening.SetQuiet` does both. A
photo the camera is already at isn't broken off, or the camera would still be busy when that person asks for one of their
own. It is never shown, also when they listen again before it arrives, and the log says "not shown, since quiet was asked
for meanwhile". The camera was asked, so the minute counts from it. The listening and its log go on as ever.

When the chat ends, a photo on its way is stopped and nothing opens afterwards. The end waits a second at most for one
that hangs.

### 18. One door for what the chat says by itself

A chat that speaks without being asked can easily talk too much. So `Telling/` gives it one door: everything the chat
would say by itself goes in as a piece of `News`, such as a movement, a sensor that went quiet or a photo that didn't
open, and `LineDoor` says what comes out. The bench's chat has such a door, and gives it all that its listening brings,
and your `quiet` and `listen`.

Two things can come out. A line tells one thing at once. A message tells what was only counted, once it has waited a
while, with a count for each subject and how that subject stands by then. So the first time something happens you hear
it straight away, and a gate that keeps swinging is added up for you.

The door gets stingier the longer the same thing goes on. Each sensor has a small stock of lines that fills up again
while nothing moves, and a subject that has gone on for long is told less often. Some things are too important for
that: losing the Eye or both sensors, and another Eye answering, after which the door says no more. Those still come
when you have asked it to be quiet. Being quiet stops the telling and not the noticing, so when you let it speak again
it can say which sensor it still can't hear.

A chat can't always show a text at once, since an open yes-or-no question holds it back. So whoever asks the door says
whether its last text still waits. If it does, the door puts what is new into that text and gives the whole of it back, to
take the old one's place: one text, however long the question stays open. A text that waited no longer after all, because
the person answered just then, is not said twice. `Rest` gives only what they haven't seen.

The door asks nothing and writes nothing itself. It is handed the news, the limits and a clock, waits by the clock's
steady time, and shows the time the thing happened. A lock makes it safe to hand news in from more than one place.

What brings the news is `HeardEvents`, in `Movements/Hearing/`. All that happens beside a chat goes through it: a notice, a
use of the camera, the listening's end by a fault, and another Eye. Each goes to every `IEventHearer` in turn, before a
photo is thought of and before the log has its line, so a disk that hangs keeps nothing from the person. Only one thing is
told at a time, whichever thread brings it. A hearer that throws loses that one thing, and the next hearer, the listening
and the photos lose nothing. The log gets the kind of the fault.

A program gets the news by handing `WatchPack.StartListening` one method, `tell`. For it the pack puts in a hearer of its
own, `NewsHearer`. That has a `NewsSource` turn what happened into `News` and hands each one on, in the order it happened.
The source remembers what was told before. So an Eye that went away is news once and not once for each sensor, a second
sensor that joins a movement keeps to that movement, and so does the photo that came of it. A gap is no news, and stays in
the log. The next ask of the Eye waits until `tell` returns, so it must be quick, and the bench's chat only puts the news
in a queue there.

### 19. Boxes round people and animals

What is here is the shape a spotter keeps, with a pretend one behind it. The real one, with a model, is
[its own library](Nagwag.Spotter.RfDetr.md), and the chat has it look at the watch's photos before a model does. How the
two are weighed is [further on](#the-finder-looks-first).

A spotter looks at one photo and draws a box round each person and each animal it finds. In the code that is `ISpotter`,
and `LookAsync` is how you ask. You hand it a `PhotoToSpot`: your own number for the photo, the photo, and when the Eye says
it took it, if it said. A part of a photo is refused, since a box is told in shares of the whole view.

You also say how carefully to look, with `SpotterCare`. There is one way, `AllPieces`: the whole view and every piece of
it, for each photo.

The answer carries your number back, so a late one can't land on another photo. It is `Spotted`, with its boxes and the
care it looked with, or `NotSpotted`, with why it couldn't look. They are two types on purpose: whoever asks has to tell
them apart, so a failure can't pass for an empty photo. Even `Spotted` with no box only says that none was found. It
never says nobody is there.

`Spotted` also says yes or no to `CallsForALook`: the spotter saw something too faint for a box that is worth a closer
look. It tells no place, kind or score of it, so nobody can take it for a box. One that stays still calls only once. So
`HasFaintPerson` says apart, for each photo anew, whether what was too faint may be a person. Whoever keeps the photo
reads it, and no look follows from it.

In `Vehicles` stand the vehicles it found, apart from the boxes, so nobody counts a car as somebody. A spotter that looks
for none leaves that out.

And it says in `Looked` where it looked. A look may go over the whole view roughly and over a part of it closely, so
somebody small elsewhere isn't found, and that says nothing about them. Each `LookedPlace` is a place with the
narrowest box it can be trusted to find there. Ask `WouldShow` with a place, and you hear whether somebody standing there
would likely have been found.

Some spotters remember what stood still in earlier photos, so as not to ask about it each time. `Forget` clears that, for
a new watch or a camera that was turned. A spotter that remembers nothing has nothing to write for it.

A model gives a box as its four edges, and `SpottedBox.FromEdges` makes one of them. What reaches over the view is cut off.
A side thinner than a hundredth of the view is widened to that and never dropped, since a thin box is somebody far away.
An edge that isn't a number, edges in the wrong order, a box with no part in the view or a score outside 0 to 1 are
refused.

A spotter can be slow or hang, so `BoundedSpotter` goes round one. It lets one look run at a time. A second photo hears
`Busy` at once, so nothing queues up. Each look gets a time, which whoever makes it gives. When that is up the answer is
`TooSlow` and the look is told to stop. A look that gives way has four times as long while nobody waits. Some code can't
be stopped halfway, so the place stays taken until the look really ends. Once it has run ten times its time the answer
is `Stuck`, which a caller can tell from a busy moment. A look that throws is `Failed`, and the answer keeps what was
thrown. A caller who leaves hears a cancel, which is no failure. A time of nothing or less, without end or over an hour
is refused, since it would limit nothing. Letting the wrapper go takes no new look, asks the one that runs to stop and
waits at most 2 seconds for it. It leaves the spotter inside to whoever made it.

A look that hangs in somebody else's library never ends, and then the watch would be blind until the program starts again.
`RecoveringSpotter` is for that, with the wrapper above inside it. You give it a spotter, a way to make another, and
somebody to tell. When a look is `Stuck` it leaves that spotter behind and makes a new one beside the looks. Until that
one is there each look is answered `Remaking`, at once. Making one may take a minute, and one that fails is tried again
after 10 seconds. A program that waits for the first one calls `PrepareAsync`, which says how it ended and makes the
next one without that pause.

What hangs can't be ended, so its thread and about half a gigabyte stay behind. That is why it stops: with three hanging it
makes no other, and every look is answered `GivenUp`. If one of them ends after all, it is let go and there is room for a
new one. Whoever you named hears each step once, as `RecoveryNews`: `Hung`, `Remade`, `NotMade` and `GivenUp`. If your
method throws, as a log on a full disk might, the look still answers and the rest of the news is still told. It only
notices when somebody asks for a look, so a watch has to go on asking.

The pretend one, `PretendSpotter`, finds the boxes a test gives it, none at first, and calls for a look only when a test
says so. A test can make it slow, make it throw, or make it deaf to being stopped. It keeps the numbers of the latest
100 photos, and never a picture.

#### The finder looks first

A model misses somebody at times, and at times it counts a cat as a person. So a second pair of eyes looks at each photo
of the watch: the spotter, on your own computer. What the two make of a photo decides what you are told, and goes to the
log, and to the test recording when you started one.

`StillBook` has the spotter look at each photo once, whoever asks. The answer stays with its photo, and with a copy of it
that got marks, for as long as anybody keeps that photo. So a packet that waits long to be read still has its answers,
and the book itself keeps no photo. A look waits for its answer for `SpotLimits.LookWaits`, a second as it ships, and then goes on without it. A
packet waits half a second at most, for its last still first. In what is left of that time the spotter looks at each
earlier one that it had no time for yet, one after the other, so a look's photo never waits behind all of them. Only when
it saw them all does it say of the packet that nobody is there. Once the half second is over the packet goes on without
the rest, and then it says that it hasn't looked. Every look goes through all of the photo.

No photo is left out. `PassedPhotos` gives each one that comes in to `PhotosForTheFinder`, also one that no model reads,
one that still waits when you ask for quiet, one you ask for yourself and one that opens by itself. Those last two begin
no news. Where the AI isn't woken `FindWith` gives them a finder all the same. What the spotter has no time for waits,
the newest first, also once its movement or its visit is over. An older visit's photo says nothing of who is there now.
A spotter that is busy, hung or not there yet is asked again until it looks. A photo that took too long goes behind the
others and is tried until it is looked at or the chat ends, so a busy computer makes it later and never missed. One that
the spotter breaks on is tried three times, and then counts as not looked at, never as empty.

What the row finds goes to the keeper as each look ends, also that it found nothing, and then stands with its photo.

Somebody the row is sure of is never dropped for being late. When nobody was seen in the set their photo was in, the
set's verdict is raised with that photo, once. They are told of with it too, also when a newer look saw nobody or another
visit has begun: "I found somebody on an earlier photo, from 18:36:11: a person, on the right. Want to see it?" Nobody can
say whether two photos show the same person, so a visit goes by how many people it knows of, and only a photo with more
of them than that is told. The line names who is new: whoever stands where somebody you were told of stood is taken for
that one, then whoever the spotter is surest of, and the rest are new. Of two new ones it tells of the surest. While the
visit goes on and no look is newer, its next look tells of them as of anybody. After you asked for quiet, no photo from
before it is told of.

Beside somebody the spotter sometimes has a faint second box where nobody is, such as 0.34 next to 0.86. Such a box is
in one photo alone, so nobody is told of a second person under 0.5 beside a surer one until `FaintPeople` has them in
the photo half a second before or after as well, no farther than 0.15 of the picture away, or the model counts them too.
Each person of one photo takes the nearest of the other, the surest first, so a box round somebody who walks doesn't
pass for a second one. Somebody alone is told of however faint, and so is somebody beside one who never moved, such as a
statue. The faint box stays in the log and with the kept photo. What it costs is that a faint real second person is told
of half a second later, and not at all when only one photo has them and the model doesn't count them.

An animal found at the same place for a minute is part of the view and doesn't count until it moves, such as a tree that
looks like a giraffe. `FixedAnimals` goes by place and time alone, however sure the spotter is: the same animal, with
boxes that have 0.4 or more in common, on three photos over a minute or longer. Each box round the tree has a place of
its own. The place holds from visit to visit, and is forgotten after ten minutes with nothing found there or once the
camera faces elsewhere. `Spotter:AnimalStaysFor` and the three settings after it change that. Such an animal goes from
`Spotted.Boxes` to `Spotted.PartOfView`, so it gets no close-up and no mark, keeps no photo, and a photo with nothing
else is empty. The log's line of each photo counts them. One that arrives or moves counts, and a person is never held
against any place. A photo you ask for yourself is described on its own, so there each animal counts.

Each photo of the row gets a line in the log once its last look is over: when it was taken, how many seconds it waited
since it came in, how long that look took, and how many looks at it were stopped before and done again. The wait behind
somebody else's look counts as waiting. Without the watch there is no such line.

Nobody waits for a look of this row, so it may take four times as long as another, which `PhotoToSpot.GivesWay` says.
Once the watch or your question wants a look meanwhile, it has the ordinary time and no more. At most 120 pictures wait
in memory. Of older ones only the file's name is kept, and they are read from the disk again. Where photos aren't kept
on the disk at most 1200 wait, and beyond that the oldest is counted as not looked at.

A photo is kept first, by `PassedPhotos`, as soon as it comes in. Then the spotter looks, and only after that wait does
the photo or the packet go to the model. So a slow spotter holds the model back for that wait at most, and one that is
broken or missing loses no photo. When you ask for quiet during the wait, the photo goes to no model any more. The
verdict on a reading that failed isn't kept with the photo. It is in the log and the test recording alone. What the
spotter found is kept with its photo either way, as a `PhotoFind` for each box, so `ReadEvent` can tell it later. The
vehicles it saw, faint ones too, and its other things are kept beside those, each in a list of their own in
`FoundInPhoto`. An empty
list says that it found nobody, and no list that it didn't look.

What it finds goes along to the model. `CloseUpChoice` takes the surest boxes, people before animals, two at most as it
ships, and `SpotCloseUp` frames a square round each in the photo as it came, which `CloseUpCutter` cuts out at 448 pixels
on a side. Before each close-up
stands what the spotter guesses, how sure it is, and that it can be wrong. The model judges each close-up first, then the
photo, and then says how many people there are.

That is a short question, asked alone. Nothing of the visit's story goes along, since a model that reads of man 1 and his
blue shirt may tell of him in an empty street. It says first whether the photo is clear, too dark or too blurred, so a
dark photo is never an empty one. `LookReader` asks it beside the full description, about the very same photo, and its
answer is the model's side of the verdict. So a look with a spotter is two requests, and the first quick sentence of a
visit isn't asked for, since this question takes its place. Without a spotter nothing of this happens.

`PersonJudge` then gives the verdict:

| The model says | The spotter: a person | A person or an animal | Nobody | It didn't look |
|---|---|---|---|---|
| A person | a person | maybe | maybe | a person |
| Nobody | maybe | maybe | nobody | nobody |
| Two things that don't fit | maybe | maybe | maybe | maybe |
| It can't tell, or it failed | maybe | maybe | no verdict | no verdict |

When the model's look failed it is never "nobody". Two things that don't fit are, for example, a count of nobody beside
a close-up called a person. A label alone never undoes a counted person, since labels can't be trusted that far. Somebody
both saw earlier in the visit stays a person when the spotter misses them later. An answer of the spotter's that comes
while the model still reads counts at once. One that comes only after the verdict can raise it, never lower it, also
after the turn itself has ended. The line in the log also says on how many photos the spotter saw
something too faint or too cut off for a box, which changes no verdict.

Answers don't always come in the order of their photos, since a packet can be read after a newer look. So each verdict is
written down with its own photo's time, and only the newest photo says who is there now. An older one changes neither how
many both saw nor who may be there. Older and newer go by this computer's own steady clock, when the photo was asked for,
because the Eye's clock can be set back.

All of that is kept for each visit apart, in `VisitVerdicts`. A burst gets the one of its visit when it begins, and all
its packets count there. When such a packet is read after its visit is over, it touches nothing of the new one. The
spotter doesn't look for it any more either, since its time is for the visit that goes on. What it found by then still
counts, and a photo it never got to is "not looked", which isn't the same as seeing nobody. Such a verdict is in the log,
but no maybe of a visit that is over is told any more.

The verdict decides what is left of the full description. `JudgedReading` takes everybody out of it when nobody is there,
or when somebody only may be, with their clothes, their number and every text that speaks of a person. Animals, vehicles
and what stands open stay. The Manager then never reads of the invented person, and what it says of people without news
is dropped.

When a person is there, how many can still be in doubt. The sure ones are those the spotter and the model agree on. If
any of the three counts more, you read "I see 1 person, maybe 2.", and the Manager's scene has the others as maybes.
Whoever is beyond the sure ones gets no number.

A model also writes one person down twice. `CopiedPeople` leaves the second out while the short answer counts one. With
one box of the spotter at most, all that is said of both has to be the same. While the spotter has no answer, the same
place and the same deed are enough, since a model easily takes a dress for a shirt.

With more than three people there is one number and nothing more, such as "I see about 11 people, most of them in the
middle." `WeighedLook.About` is that number: the model's count, or the spotter's boxes that are more likely somebody than
not, whichever is larger. `Crowd`, in `Story/Room/Crowds/`, tells it again only once it has grown by three. Until two
looks in a row have three people or fewer, nobody is told of by themselves, nobody is a maybe, and no doubt is told of who
is who. A warning still is, whoever it is about. The Manager's scene has "about 11 people" too and lists only whoever you
are warned of, and `CrowdWords` drops what it says of the others. When all of them have gone you read one sentence:
"They are all gone. I didn't see which way they went."

A small model sometimes counts more people than it lists: two in the list, and "3" as the count. Then the list holds, and
the higher number comes from the list or from the short answer, never from that count alone. The log says how many it
counted and how many it listed. When it lists nobody but counts somebody, or an entry of its list was lost, the count
stands, so nobody is dropped.

When nobody is listed, or the description came to nothing, `ShortWords`, in `Looks/Short/`, looks in the words of the
short answer. Where it counts one person in one garment of one colour, say "a woman in a blue dress", you read "Somebody
in a blue dress is there." Only the form's own colours and garments are taken from it, never a word of the model's.
Where it says less, you read "I count 1 person."

Somebody who only may be there is kept by `MaybePeople`, and `MaybeTeller` tells of them: "Maybe a person, on the left.
I'm still looking.", and later that it is a person or can't be seen any more. It says at most one such line a minute,
and that a maybe is a person after all never waits. Once you read that everybody is gone, a maybe from that photo
or an older one that still waits for its minute is dropped, since it may well be one of them. You still read of it when
its photo had more people than you were told of, or is newer than that. A maybe that is new wakes the Manager, as
[how long it looks](#how-long-it-looks) says.

Each answer also goes to the program as a `HelperFinding`, with who found it and in which photo, so a screen can show who
says what.

With photos off nothing reads them, so the spotter gets none either. In quiet no photo is taken at all.

### 20. The same one, from still to still

The spotter looks at each still afresh, so it can't say that the person on the left now is the one from half a second ago.
`LocalTracker` does that. You give `Follow` the spotter's answer and the clock's time when the still was taken, and you get
a `TrackedStill` back, with a `LocalTrack` for everybody it holds. Each has a number that stays the same from still to
still. No program uses it yet.

That number is the tracker's own, and not a person's. It goes by boxes, where they are and when, and knows no face. A box
near where a track last was, of the same kind, is that track. So somebody who arrives where another just left can take
their number, and somebody who leaves and comes back later gets a new one. A number is never used twice.

Where it may have got the wrong one, it keeps the number and doubts it. That is when two could be the same one, when the new
box shares nothing with the old, when its height changed more than 1.3 times from the last time, or its width more than 1.5
times since it was last doubted, when it was found again after more than four seconds, and when a look that would have shown
it didn't in between. A doubt stays for as long as the track lasts. `DoubtedAt` holds the time of the still it was last
doubted at, so you can ask whether it was doubted since you last read the photo whole.

A track that isn't found in a still is held, and told as not seen. It ends after more than four seconds, but only at a look
that would have shown it: one that went closely enough over the place where it last was. A look at the other side, or one
that failed, says nothing about it. Past ten seconds it ends whatever was looked at, so none lives for ever unseen. The
numbers of the ended ones are in `OutOfSight`, and that is all it means. It holds sixteen tracks at most, and people get a
place before animals.

`IsCertain` says whether the tracks stand for all the still could show. Its look covered the view, every box has a track
and nothing faint asks for a look. Covering the view means that anybody at least 0.02 of it wide would likely have been
found, wherever they stood. A look at every piece does that when its pieces are narrow enough. Those of RF-DETR on
the graphics card, a third of the view, are trusted from 0.014. On the processor they are 0.55 of it and trusted from
0.023, so no still is certain then. Nothing in the program goes by it yet. A short
look, at the whole view and one piece, doesn't, since somebody small in another part is too narrow for the whole view to
show.

A watch runs on short looks, so each still also says `WholeViewCoveredWithin`: how far back you must go for the close looks
to cover the view between them. It promises that for anybody that wide, wherever they are, some look no older than that
would likely have found them there. It doesn't promise that somebody who came into a part after its look has been seen. It
is none when this still wasn't followed or didn't look at the whole view, when a box has no track, when something faint asks
for a look, and until every part has had a close look in the last ten seconds. With the spotter's pieces taken in turn, half
a second apart, it is two seconds once all five have had their turn.

Don't read more into it than it says. The same number is not sure to be the same person. A track that isn't doubted can
still have been swapped, since two who change places between stills, or one who steps into the spot another just left, look
the same by their boxes. Certain is not "everybody in the photo is known". A number out of sight, or an empty list, is not
somebody gone. And it knows nothing of what anybody does.

So whoever uses it to leave out a read of the photo must still read the whole photo at any new number, any number out of
sight, any doubt since the last whole read and any still that asks for a look or isn't covered lately enough. They also need
a hard limit on the time since the last whole read, whatever the tracker says.

Give it a still at least every 3.5 seconds or so. Past four seconds apart it doubts every track it finds again, for good, so
a slower watch learns little from it. It takes one caller at a time. Two at once would spoil its tracks, and nothing in it
stops them. `Clear` starts a new visit, and refuses every still taken before it. Call it too when the camera has turned,
since the boxes and looks of before are of another view.

The numbers it decides by are in `TrackLimits`: how far somebody may have gone, how much a box may change, how long a track
is held, how close a look has to be. They are guesses and not yet measured on real stills. The view's shape is the
camera's own. Each of the others may be set only toward more doubt and more new numbers, which cost a read.

## Structure

What asks the Eye is in `Connection/`, `Health/` and `Photos/`, and what asks a model about a picture is in
`Reading/`. What listens for a movement is in `Noticing/`, what opens a photo for one is in `Movements/`, and what
decides what the chat says by itself is in `Telling/`. The spotter is in `Spotting/`, with the tracker. The voices
are in `Speaking/`, but for the words a person reads, in `Messages/`, and the guides are in `skills/`.

| File | What it is |
|---|---|
| `WatchPack.cs`, `WatchToolsets.cs` | The pack itself, with the table of its sets of tools in a class of its own: its name, `watch`, its sets of tools, `photos`, `view`, `health` and `told`, two more that only an AI that is woken has, `ending` and `looking`, in `AwakeToolsets`, `Notes`, what was told, and `StartListening(…, tell, listened, awake)`, which listens to the sensors, hands each piece of news to `tell` and wakes the AI through `awake` |
| `skills/eye-that-cant-turn/SKILL.md` | The guide the `photos` set brings on an Eye without motors |
| `Connection/EyeConnection.cs` | The pack's own, one open connection to an Eye: `OpenAsync(address, replyBytes, patience, cancellationToken)`, the MCP `Client` on it, and `DisposeAsync` |
| `Connection/EyeToolList.cs` | The tools an Eye lists, within a reply's cap and a time: none when it can't be asked |
| `Connection/CappedReplyHandler.cs` | Gives up on a reply that is too big, for that one connection |
| `Health/EyeHealthReader.cs` | Reads an Eye's health: `ReadAsync(address, limits)` |
| `Health/EyeHealthLimits.cs` | How long one read may take and how much its reply may hold: `Default` has 5 seconds and 16 KB, and the range each may be set in |
| `Health/HealthRead.cs` | What one read brought, the `Health` or the kind of `Failure`; `HasNoMotors`, whether the Eye says it can't turn; and `IsSameEyeAs`, whether two reads may be of the same Eye |
| `Photos/EyePhotographer.cs` | Takes one photo and fetches it: `TakeAsync(cancellationToken)`, for the address and the limits it was made with; and `TakeByItselfAsync`, for one nobody asked for, which asks its guard before each ask. One ask of either at a time |
| `Photos/Asking/CameraTurn.cs`, `HeldTurn.cs` | The camera's turn, one ask at a time, taken by `TakeAsync(ending)`; and the turn once it is yours, whose `AskAsync` gives it back when the Eye has answered or its 11 seconds are over |
| `Photos/Asking/AskingAgain.cs` | Whether a photo is asked for again, and when: `WaitAfter(answer)` |
| `Photos/Asking/PhotoTimes.cs` | How long one try may wait and take |
| `Photos/Asking/IPhotoLine.cs`, `EyePhotoLine.cs` | The line one photo is asked for and fetched over, and the real one, on an `EyeConnection` |
| `Photos/Losing/` | `LossBook` counts the watch's photos and the lost ones and gathers what is to be told; `PhotoCount`, what `WatchPack.PhotoCount` reads; `PhotoLoss` with its `LossCause`; `CountedAsks`, whether a single photo that failed had been taken; and `IPhotoStore`, where a single one goes on arrival |
| `Photos/Streaming/Following/EyePhotoStream.cs` | Follows the Eye's queue of a photo every half second: `RunAsync(run, enough, stop)` hands on each `StreamPart`, a photo or a gap, by what the `StreamRun` says, and ends with a `StreamTrouble`, why the Eye gives none; `GoOnAsync` has a camera that is still open go on for somebody new, by what `OpenWatch` knows of the last ask, and `AskAheadAsync` has a closed one opened for a run that is likely to begin; `Progress` is how far it is; `QueueReader` does each read and leaves the old photos at the Eye, and `TimedCalls` gives up on a word that takes too long; in the folder above `StreamLimits`, `StreamSource` and `IWatchLine`, and in `Reading/` the real line, `EyeWatchLine`, with `WatchLog`, which writes each refusal in the log, and `KeptGroup`, which checks one read and throws `OlderEyeException` where an older Eye leaves out a fact |
| `Movements/Waking/Following/Packets/Streamed/StreamedPacketWatch.cs` | Follows a movement with those photos and has the packets read beside that; `StreamTaking` stores each and makes the packets, `ReadingTurns`, in `Movements/Waking/Turns/Looks/`, lets as many packets be read at once as the model may, the newest movement's first, `SinglePhotosInstead` remembers why the Eye gives none, and `BurstLog` writes all this in the log |
| `Movements/Waking/Taking/Packets/Streamed/PacketMaker.cs`, `WaitingPackets.cs` | Makes the packets of three seconds, and holds those that wait, the newest handed out first and the two oldest joined when they are too many: by `StripRoom` so that nobody is left out, else by `EvenPick` |
| `Photos/IAskGuard.cs` | Has the last say before the camera is asked for a photo nobody asked for, hears of each ask that is made, of one that is on its way, and of one the Eye refused without taking anything |
| `Photos/EyePhoto.cs` | The photo: `Jpeg`, the Eye's sentence, `Said`, and what the Eye told of the strip under it, `Strip`, or none; `IsLightUnsettled`, whether its colours may be wrong; `ToPictureToRead()` is the photo as a model reads it |
| `Photos/PhotoLimits.cs` | How much one reply may hold, how long one try may take, how many of the Eye's letters are kept and how long a person waits for the turn: `Default` has 16 MiB, 30 seconds, 500 and 20 seconds, and the range each may be set in. Also the 11 seconds the Eye has to answer, which has none |
| `Photos/TakenPicture.cs` | The picture the Eye says it took, read from its answer by `Of`; `CodeOf`, the code a refusal carries; `FailureOf`, the failure a refusal is; and `ReadPhoto`, which checks what was fetched against it, the strip's rows too |
| `Photos/JpegHead.cs` | How many rows a JPEG says it has, by `FindHeight`, or none, as Nagwag.Pictures reads its size |
| `Photos/Cutting/PlaceCutter.cs` | Cuts one place from a photo: `Cut(photo, place, closeness)` gives the JPEG and whether it was made lighter, above any strip of ours; in the same folder, `Closeness`, and `CloserArea`, how much round a place is cut |
| `Photos/Failures/PhotoFailure.cs` | Why there is no photo, eight codes |
| `Photos/Failures/PhotoFailedException.cs` | A photo that isn't there: `Why`, and the Eye's own words in `Said` when it refused |
| `Photos/Showing/PhotoTools.cs` | The tool, `ShowPhoto`: takes a new picture and hands it to the person's screen |
| `Photos/Describing/MarkedReading.cs` | Reads a photo the person asked for, lets its marked copy follow, and gives what the agent hears, all from one reading |
| `Photos/Describing/PhotoReading.cs`, `Photos/Showing/LocalTimes.cs` | What reads a shown photo, where one may be read; and a time written as the person's own, with its date when that isn't today, for all who write one |
| `Movements/Waking/Lines/CutLine.cs` | Where a line that was cut to its bound ends: at its last whole sentence or word |
| `Photos/Showing/IPhotoScreen.cs` | Where a person sees a photo: `WhyNot()`, asked before one is taken, `ShowAsync(photo, cancellationToken)`, `TryShowMarkedAsync(photo, marked, cancellationToken)`, which opens a copy with marks in its place, `TryShowSeveralAsync(several, cancellationToken)`, which opens several kept photos together, `ShowPeopleUnknown()`, which tells them that the reader couldn't tell whether anybody is in it, and `TellFollowed(opened)`, which tells them of the marks of a photo they asked for |
| `Photos/Showing/Marked/PhotoOpener.cs`, `PhotoMarker.cs` | Opens a photo with its marks, or lets them follow once; and draws the marks on a copy |
| `Photos/Showing/Marked/OfferedPhoto.cs`, `OpenedPhoto.cs`, `ShownPhoto.cs` | A photo that can open, with its marks and how many people it shows; how it opened and what has no mark; and whether it opened, and with somebody marked |
| `Photos/Showing/PhotoWords.cs` | What the agent hears of a photo one of our tools took, and the frame around words from outside, under that tool's name |
| `Photos/Describing/ViewTools.cs` | The tool, `DescribeView`: takes a new picture, hands it to the person's screen, has it read, and has the screen say so when the reader couldn't tell whether anybody is in it |
| `Photos/Describing/ReadingWords.cs` | What the agent hears of a photo that was read, or of one that wasn't, and `LeavesPeopleUnknown(reading)`, which the screen's line hangs on |
| `Health/HealthTools.cs`, `WatchCondition.cs` | The tool, `ReadEyeHealth`: reads the Eye's health anew and says how it is; and whether the program looks by itself now |
| `Health/HealthWords.cs` | What the agent hears of that read, broken parts first, or that nobody can say |
| `Reading/PictureReader.cs` | Has a model read one or several pictures: `ReadAsync(pictures, cancellationToken)`, one with its people listed: `ReadLookAsync(picture, listed, cancellationToken)`, or answer one question about one: `AskAsync(picture, question, cancellationToken)` |
| `Reading/PictureToRead.cs` | One picture to read: its `Jpeg`, its `Strip`, or none, and whether it is a part of what the camera sees (`IsPart`) or was made lighter (`IsLightened`), which a question's request tells the reader |
| `Reading/People/` | The list of people beside a reading: what we send for it, the form with it, each `DescribedPerson` on it, and each `ListedPerson` they are held against; in `Comparing/`, the three answers to whether somebody is on that list; in `Kinds/`, whether each is a person or an animal, asked first, and the animals taken off; in `Looks/`, the choices a look has; in `Postures/`, how somebody holds themselves, `PersonPosture`, with our words for it; and in `Places/`, the form with a posture and a place for each and the things beside them |
| `People/PeopleInThisChat.cs`, `PeopleLimits.cs` | Gives people their numbers and remembers them: `List()`, `Name(look, sent)`, `HasGiven(word, number)`, `BeginVisit()`, `NoteTold(person)`, `NoteShown(people)` and `NoteCounted(people)`; and how many, `Default`, with its range |
| `People/Telling/PeopleWords.cs` | What the agent hears of the people in a photo by name, the watch's or one the person asked for |
| `People/Knowing/` | One who is remembered, `KnownPerson`, and whether they are here, gone or of an earlier visit; `PhotoMatch`, which gives a whole photo its numbers; and `SecondPhoto`, which has a `Stranger` wait for the next photo and says of each person who they are, a `Placing` |
| `People/NumberReason.cs` | Why somebody has their number, or none yet, in the log's fixed words |
| `People/SeenPerson.cs`, `NameWall.cs`, `NamesSaid.cs` | Somebody with a name, whether they only look like one of before and whether that is unsure; what takes a number nobody was given out of the AI's words; and whom those words name, and how surely |
| `Marks/PhotoMark.cs`, `PhotoMarks.cs`, `MarkKind.cs`, `LabelledMark.cs` | A checked mark; a photo's marks, at most ten, how many were left out and the names of things without one; what a mark is round; and a mark with its label, its `Title`, its `Words` and its `FewerWords`, `LabelAll(marks, people, plates)` |
| `Marks/Telling/ThingNames.cs`, `PlainThing.cs`, `PlateWords.cs` | What a thing is called on the photo itself, and the 42 names there are; and what stands under somebody's name |
| `Marks/LabelledMarks.cs`, `Marks/Telling/LabelsSaid.cs` | One photo's marks by their labels: `FindPlace(label)`, `TellThings()`, `TakeOutUnknown(words)` and `KeepTold(words)`; and the letters in brackets in an AI's words |
| `Marks/Checking/` | A place and a mark as a model says them, `SaidPlace` and `SaidMark`; the size a model sees and how many of its rows are the photo, `SeenSize`, with its `SeenLimits`; and `MarkCheck.Check(said, seen)` |
| `Marks/Scales/` | How a model says places: `IPlaceWay`, whose `ScaleFor(width, height, photoRows)` gives the `PlaceScale` of one picture, which tells the model how to count and whose `FindPlace(left, top, right, bottom)` makes a place a `ViewArea`; and the way that counts in thousandths, `Thousandths` with its `ThousandthsScale` |
| `Reading/Asking/` | The question, cleaned and framed; what we send with it; and the answer's form, with how sure the model is |
| `Reading/PictureSight.cs` | Whether the model sees pictures: `Yes`, `No` or `Untried` |
| `Reading/ReadingLimits.cs` | How long the model may take, how big the pictures may be, and how much it may answer: `Default`, and the range each may be set in |
| `Reading/FormRoom.cs` | How many lines each list of the form has room for, and how many letters each line |
| `Reading/ReadingRequest.cs` | What we send the model: our fixed words, the pictures after their numbers, and the form |
| `Reading/Form/PictureReading.cs` | The form, filled in: `Seen`, `CannotTell`, `People` and `WritingToYou` |
| `Reading/Form/SeenLine.cs` | One thing that is seen, and the numbers of the pictures that show it |
| `Reading/Form/PeopleSeen.cs` | How many people: none, one, more than one, or can't tell |
| `Reading/Form/ReadingForm.cs`, `ReadingParts.cs`, `FormWire.cs` | How the form is asked for, and when an answer is refused; how one is read part by part, each bad one left out; and how every form is written as JSON |
| `Reading/Failures/ReadingFailure.cs`, `ModelRefusal.cs` | Why pictures weren't read, seven codes; and why a provider turned a request down |
| `Reading/Failures/ReadingFailedException.cs`, `FormFault.cs` | Pictures that weren't read: `Why`, the form's `Fault`, and nothing the model said; and what can be wrong with a form, eight words for the log |
| `Outside/OutsideWords.cs` | Makes an Eye's or a model's words fit for a screen: `Clean(words, letters)` and `CountLetters(words)` |
| `Outside/OriginWords.cs` | Takes the common words for skin or origin out of a model's words, its questions and a search: `TakeOut(words)` and `TakeOut(text)` |
| `Movements/EventListening.cs` | What `WatchPack.StartListening` gives a program: the listening with the photos it opens, `SetQuiet(quiet)`, under which none opens, and `DisposeAsync`, which ends both |
| `Movements/Hearing/HeardEvents.cs`, `IEventHearer.cs` | The one place all that happens beside a chat goes through, one thing at a time; and whoever hears it, each caught alone |
| `Movements/EventPhotos.cs` | Takes the photos nobody asked for, one after the other: `Hear(notice)`, which never waits |
| `Movements/EventPhotoLimits.cs` | The times those go by: `Default` has a minute between two, a look at the Eye every second for 3 seconds, 8 seconds until one is asked for, 15 from then to the picture, and a second for the end; and the range each of the first three may be set in |
| `Movements/PhotoUse.cs`, `PhotoEnd.cs` | One use of the camera, with the movement's time, how it ended, after how many tries and when that was known; and the five ends |
| `Movements/Holding/PhotoLock.cs`, `PhotoHold.cs` | The look at the Eye right before each ask, `LookAsync(ending)`, with the event that was used last, `Use(asked)`; and the ten reasons why a movement brought no photo though nothing broke |
| `Movements/Holding/PhotoAttempt.cs` | One photo's asking: why the camera wasn't asked, or how many pictures it was at |
| `Movements/Logging/PhotoLog.cs` | Writes what became of each photo as one line of the log |
| `Movements/Looking/LookEnd.cs` | The three ends of a look, which nothing uses yet |
| `Movements/Looking/HeardNotices.cs` | What was noticed and waits for the waking's loop, each end of quiet with it |
| `Movements/Waking/AwakeWatch.cs`, `VisitBook.cs` | Wakes the AI, one turn at a time, and tells what came of it; and the visit that goes on, with when its next turn is due |
| `Movements/Waking/IAwakeHost.cs`, `AwakeParts.cs` | What a program gives to have an AI woken; and all that the waking works with |
| `Movements/Waking/Lines/AwakeTeller.cs`, `IHeldLines.cs` | Tells the person how a turn ended or why nobody could look; and what the waking says of the held lines |
| `Movements/Waking/Lines/MoneyTeller.cs` | Tells that the provider has no money left for the looking, again at each new visit, and when it has again, and says how long the next look rests |
| `Telling/Sources/MovementLines.cs` | Holds the sensors' lines of movement while the AI looks after them |
| `Movements/Waking/Taking/` | `PhotoPace`, which has the Eye take a photo every so often; `VisitPhotos`, the visit's photos, each a `VisitPhoto`; and `AskedPhoto`, one with a model's answer |
| `Movements/Waking/Following/Packets/` | `AwakePackets`, which leaves an ordinary look's still for a burst when it may; the `PacketOffer` it leaves; `PacketRunner`, which runs the bursts beside the watch; and `DesktopPacketWatch`, one burst with the camera's guard |
| `Movements/Waking/Taking/Packets/` | `VisitPacketWatch`, the half-second stills and the packets; a `VisitPacket`; `PacketBurst`, one burst's two ways to end, with its `PacketEnd`, why it did, and its `PacketTally`, the counts; `BurstStills`, where a look finds the burst's next still; and in `Presence/`, `SensorPacketWatch`, which starts and ends a burst by what the detector and the sensors say, `StillObserver`, which asks the detector about one still at a time, and `DesktopPacketInput`, the detector's side, which only tests give |
| `Movements/Waking/Following/Beside/` | `LooksBeside`, which looks on while the AI answers, `Newcomers`, who may be new since a look, and the `TurnBeside` it belongs to |
| `Movements/Waking/Following/News/` | What a packet saw of the one person in it, `PacketNews`; `PacketNewsBox`, where its reader leaves that until the watch takes it in; `PacketWords`, what of a model's words may be told; and `PacketLook`, which makes a look of it |
| `Movements/Story/Room/Ways/` | Which way each of a visit went, told once for each walk: `VisitWays`; and the cars that no look showed, `PassingCars` |
| `Reading/Story/Going/` | What a model says of which way somebody goes, which is left out, and whether they go away: `WayWords` |
| `Movements/Waking/Following/` | `VisitFollower`, one look of the program's and the AI's turn when it needs one; `StoryLook`, the photo read in the short form and held against the visit, with `FollowedLook`; `LookWords`, what the AI reads of it; `StepTeller`, who tells you what; in `Aside/`, `WordsAside`, the words that came too late to be told; in `Due/`, `NextLook`, when the watch looks again by itself, and `EmptyLooks`, how long it pauses after looks that show nobody; and `FirstWas`, what of it the first word told already. Its texts are in `Messages/Following/` |
| `Movements/Story/FirstLook.cs` | The first word about a visit: the turn's photo, taken at once, and who its small copy shows |
| `Reading/Efforts/` | `LeastThinking`, how a model is asked with the thinking the settings say, or the least it takes; and `ThinkingRoom`, how much longer an answer may be for it |
| `Reading/Turns/` | `FirstInLine`, which marks all that a movement's first look asks, so a model that answers one question at a time takes it before a packet or a later look; and `ReadingTime`, the time one reading has, which stands still while it waits for a place at the model |
| `Movements/Story/LookSizes.cs` | Which looks of a visit are read from a smaller copy, and which at full size |
| `Movements/Story/FirstWord.cs` | The room a turn leaves for that word: when it is waited for, and when it is over |
| `Reading/First/` | What a model is sent for that first sight, the form it answers in, with boxes from a model that gives places, and what it says, `FirstSight` |
| `Reading/Story/` | The short form and what it says, `StoryReading`, with its limits; in `Asking/`, what goes along with it; in `Choices/`, its fixed words; and in `Parsing/`, how an answer is read field by field |
| `Reading/Doing/` | What a model says was done over a few photos, `DoingReading`, with its steps, its form and its limits; in `Asking/`, the question and the request for a collage, a film strip or separate photos; in `Choices/`, the fixed words for who and what; and in `Parsing/`, how an answer is read. Its words to the model are in `Messages/Doing/` |
| `Movements/Story/Room/` | The memory of one visit, `VisitRoom`: `ListOthers()`, `Take(reading, at, sentPeople, sentOthers, isQuiet)`, `NoteTold(look, said, at)`, `MissesSomebody` and `TellStory(tellTime)`; who wasn't in the last clear picture, `MissedPeople`; what one look came to, `RoomLook`; each `RoomStep`; and `RoomLimits` |
| `Movements/Story/Room/Members/`, `Choices/`, `Telling/` | One of a visit and their name, and which animal or thing of before one is; what kind of step it is and whether one is still there; and the story and the steps in words |
| `Movements/Story/Room/Members/Parked/`, `Members/Fixed/`, `Doubts/`, `Maybe/` | Whether a vehicle only stands there, `ParkedWords`; which names and lines are about a fence or a gate, `FixedThings`, and which of those was opened or shut, `StandingBook`, with each `StandingTurn`; whether somebody may be there who wasn't pointed out, `MaybeSomebody`; and how many are sure and how many there may be, `CountedPeople` |
| `Movements/Story/Room/Telling/UntoldSteps.cs`, `LastSeenWords.cs`, `ShownWords.cs`, `Doubts/NewsOfNobody.cs` | The steps that wait to be told; who of those still counted as there was last seen, and when, in one sentence; who one look showed, and where, likewise; and what a look says of nobody in particular, such as a gate that was opened |
| `Movements/Waking/Signs/Ending/LastLook.cs` | Whether a look in the quiet has shown who is still there |
| `Reading/Story/Others/FixedThings.cs` | What always stands there, such as a fence or a tree, and is no vehicle whatever a model calls it |
| `Movements/Story/Room/Telling/Plain/Warned/WarnedWords.cs`, `WarnedParts.cs` | Each warning as a sentence of the chat's, with and without a model's words; and what the other sentences leave out since a warning says it |
| `Movements/Story/Room/AtOnce/` | What you are warned of at once: the list, `AtOnceList`, with the night and the minutes; the words that name each, `WarningWords`, over `SaidWords`; `Warnings`, which finds each `Warning` in a look; and `ToldWarnings`, which knows what was told already |
| `Movements/Story/Room/Hands/` | `CloserHands`, which adds what a close-up of somebody's hands shows to a look you read the line of already |
| `Movements/Waking/Following/Hands/`, `Reading/Hands/`, `Messages/Hands/` | Whose hands are asked about and when, `VisitHands`; the question's request, its form and what it says, `HandsReading`; and its words |
| `Reading/People/Details/` | Somebody's hair, face and age as they look, `PersonDetails`, each a fixed word |
| `Movements/Story/Room/Telling/Scenes/` | The scene an AI gets in place of a photo, `Scene`, its `SceneLimits`, and `SceneFit`, which puts it in words that fit; in `Entries/`, a person, an animal and a thing; in `Grounds/`, the background, where somebody stands in it, and in `Reading/` its file; in `Moves/`, how somebody moved; in `Taking/`, how a scene is made from a visit, and what a program sets of it; in `Naming/`, an id and the name the person reads; in `Sheets/`, the scene in words; and in `Forms/`, the text, the JSON and the SVG, `KeptScene`, all of them for the photo's event, and in `Pictured/` the person's own picture. Its words are in `Messages/Scene/` |
| `Movements/Waking/WakeLimits.cs`, `AwakeLog.cs` | How often, how long and how much, `Default`, each with its range; and its lines in the log |
| `Movements/Waking/Timing/` | `FirstLineLog`, which writes one line in the log for each visit: how many milliseconds after the sensor its first line about a photo came, and each `LookStep` of the look at that photo, from the ask for the photo on, kept in `LookTimes`. The question about the hands may end after the line, and the log waits for it. It holds times alone. Without a person finder only the line's own time is known |
| `Movements/Waking/Turns/` | The one turn that runs and how it ended, the tools `LookNow` and `Conclude`, and which failure is told as what; in `Looks/`, what one call of a look may do and how an answer is told; in `Closer/`, the tool `LookCloser` and how its answer is told |
| `Movements/Keeping/` | `PassedPhotos`, the one way a photo of the watch is stored and goes to the Looking agent; `IPhotoKeeper`, who keeps each; `DiskWait`, how long a write is waited for; the `PhotoEvent` it belongs to; `ToldLine`, a line the person read about it, or one only kept aside that they never read; the `PhotoScene` of its look; and in `Counting/`, `UnreadPhotos`, how many are kept that no look was given |
| `Movements/Keeping/Finding/`, `Tools/`, `Messages/EventTool/` | `IKeptEvents`, whoever finds and reads kept events; `EventSearch`, which fit; in `Asking/`, `ThingWords`, one word for each vehicle and animal, and `AskedTime` and `AskedWords`, a day, a time and words as a person says them, `AskedWho`, whom a question is about, and `GarmentWords`, the everyday names of one garment; `EventLines`, what comes back; `EventTools` with `EventPages`, the two tools and their pages; `KeptPhotoTools` with `KeptPhotoWords`, the tool that opens kept photos and its words; in `Pictures/`, `IKeptPictures`, whoever finds those photos, with `PhotoSearch`, `FoundPhotos` and `KeptSight`, the boxes of one; and what the AI reads of them |
| `Movements/Waking/Offering/PhotosAtHand.cs`, `Photos/Showing/Marked/NewestPhoto.cs` | The photos a program opens by itself when a person asks for one; and the newest of the chat, with its marks |
| `Movements/Waking/Offering/OfferedPhotos.cs`, `LateMarks.cs` | The photos the person was told of, in memory alone; and what puts the marks of the full reading on the photo the first word offered |
| `Movements/Waking/Told/WatchNotes.cs`, `ToldNote.cs`, `NewNotes.cs`, `NewsOrigin.cs` | What the watchman told, kept while the chat runs; one such thing, what is new of it, and where one came from |
| `Movements/Waking/Told/ToldPhotoTools.cs`, `ToldPhotoWords.cs`, `Messages/ToldTool/` | `ShowToldPhoto` and what the AI reads of it |
| `Movements/Waking/Told/Seen/` | `FoundLately`, who the person finder has in the newest photo, and `SeenLately`, what an answer to "is anybody there now?" may say of it |
| `Movements/Waking/Told/Asking/`, `Messages/AskToldTool/` | `AskToldPhoto`, which has a kept photo read again for a question; `EarlierPhoto`, which finds the one of an earlier day; `AskedNumber`, what the model wrote for the number; `MeantPerson`, who is meant; `CloserPicture`, what of it the model gets; and what the AI reads of it |
| `skills/told-photos/SKILL.md`, `skills/told-photos-no-watch/SKILL.md` | What the chat's AI is told of the watchman it is, where he looks by himself and where he can't |
| `Movements/Waking/Words/` | What the AI is told when it is woken, what the person is told afterwards, and why nobody could look; in `Adding/`, `NewSentences`, which keeps what an AI adds to a `ToldLook`, and `BorneOutWords`, which keeps what the visit bears out, with `ViewWords`, `StandingWords` and their `StandingProof`, in `Unsaid/` what nobody has to read, such as a warning that the Looking agent never gave, in `Plainer/` how the rest is said shorter, and in `Before/` `LastTold`, what was last read of each person |
| `Noticing/Logging/LoggedListening.cs` | The listening: `Start(eye, log)`, and `DisposeAsync`, which ends it within about a second |
| `Noticing/Logging/NoticeLog.cs` | Writes each notice as one line of the log, and the end by a fault |
| `Noticing/Logging/UtcLogTime.cs` | A time as both logs write it, in UTC to the millisecond |
| `Noticing/Asking/EyeSensorReader.cs` | Reads the Eye's two sensors over a connection of its own: `ReadAsync(givenUp)` |
| `Noticing/Asking/PresenceAnswer.cs` | What one ask told: `MotionSensor` and `Radar`, each yes, no or no reading, or that the Eye `IsRefused`; `ReadFrom(answer)` makes it from the Eye's answer |
| `Noticing/MovementListener.cs` | Asks again and again and tells each notice: `Start(ask, tell, tellEnd, limits, clock, listened)`, and `DisposeAsync`, which ends it |
| `Noticing/NoticeWatch.cs` | What an answer is worth telling, by when it comes and which sensors are listened to: `Take(answer)`, `Look()` for a silence, and `FindTimeLeft()` until one |
| `Noticing/Notice.cs` | What is told: `Movement`, `Joined`, `CantHear`, `AnswersAgain`, `HeardAgain` or `Gap`, each with its times in UTC and its sensors in `By` |
| `Noticing/NoticingSensors.cs` | Which sensors are meant, `MotionSensor`, `Radar` or both: those a notice is about, or those listened to |
| `Noticing/SensorWatch.cs` | One sensor's last reading, its last yes and its silence, for `NoticeWatch` |
| `Noticing/State/SensorsNow.cs` | What the two sensors say now, taken together: they notice something, nothing, or none can be heard |
| `Noticing/ListeningLimits.cs` | Every time the listening goes by: `Default` asks each second, waits 2 seconds, tells a silence at 5 and a gap over 2, wants the radar's last yes 10 seconds old, and joins two sensors within 3 |
| `Telling/LineDoor.cs` | The one door: `Take(news, held)` gives a line, a message or neither, `Rest()` what a text shown just then left out, `Quiet(held)` and `Listen()` stop and resume the ordinary lines, `CantHear` says what can't be heard now, and `MotionInHand` and `RadarInHand` say how many lines are left |
| `Telling/News.cs`, `GatheredNews.cs` | One thing that happened, with its time and the movement it belongs to; and a message of what was counted, one entry for each subject |
| `Telling/LineLimits.cs` | The numbers the door goes by, which whoever makes it gives |
| `Telling/SensorBucket.cs`, `SensorHearing.cs` | One sensor's stock of lines, and what is known and told of the two sensors together |
| `Telling/Sightings/SeenMovements.cs` | Tells each movement once, whichever sensor saw it first and whatever became of its photo |
| `Telling/Sources/NewsSource.cs`, `NewsHearer.cs` | Turns a notice, a photo, the listening's end or another Eye into news, each change once; and the hearer that hands it to the program |
| `Telling/Kinds/EyeNews.cs`, `NewsRule.cs` | The kinds of news, and for each the subject it is counted under and whether being quiet stops it |
| `Speaking/SpokenLanguage.cs` | The languages Nagwag speaks: `afrikaans` and `english` |
| `Speaking/Voices/IVoiceProvider.cs` | What every provider keeps: `FindWhyOut(profile)` and `MakeAsync(profile, words, cancellationToken)` |
| `Speaking/Voices/VoiceProviderName.cs` | Who makes a voice's sound: `azure`, `piper` or `pretend` |
| `Speaking/Voices/StandInVoice.cs` | Who speaks when: `MakeAsync(words, language, cancellationToken)`, the chosen voice and then its stand-in |
| `Speaking/Voices/MadeSpeech.cs` | What came of a sentence: `Sound`, `SpokenBy` and `Failed` |
| `Speaking/Voices/Profiles/VoiceLimits.cs` | How long each provider may take and how long a sentence may sound: 4, 5 and 15 seconds, 2 for an ended Piper to go, and `MostWavBytes`, the longest sound in bytes |
| `Speaking/Voices/Profiles/VoiceProfile.cs` | One voice: its name, provider, the provider's name for it, language, speaker and stand-in, and `IsNamePlain`, whether a voice's name can go into an address or a path |
| `Speaking/Voices/Profiles/ChosenVoices.cs` | The voice chosen for each language: `From(options)` and `Of(language)` |
| `Speaking/Voices/Profiles/Settings/VoiceOptions.cs` | The `Voice` settings: the list, the two choices, Azure and Piper, and `TryFind`, a voice on the list by its name |
| `Speaking/Voices/Profiles/Settings/VoiceProfileOptions.cs` | One voice on the list, as the settings write it, and `FindProvider`, `FindLanguage` and `TryReadSpeaker`, which read it |
| `Speaking/Voices/Profiles/Settings/AzureVoiceOptions.cs` | Azure's region and key, a class so the key is never in its text, and `IsRegionPlain` and `IsKeyPlain`, whether each can be used as it is |
| `Speaking/Voices/Profiles/Settings/PiperVoiceOptions.cs` | The full paths of Piper's program and of the voices' folder, and `IsOnThisComputer`, whether a path is a full one on this computer, with `IsPathRefused`, whether one is given and isn't |
| `Speaking/Voices/Profiles/Settings/VoiceOptionsValidator.cs` | The check of all of them, .NET's `IValidateOptions` |
| `Speaking/Voices/Profiles/Settings/InstalledVoice.cs` | What a voice's own file says: its rate and how many speakers, and `IsAtOurRate`, whether the Eye plays that rate |
| `Speaking/Voices/Failures/VoiceFailure.cs` | Why a voice made no sound, eleven codes, each with its name for the log |
| `Speaking/Voices/Failures/VoiceFailedException.cs` | A sound that couldn't be made: `Why`, `StatusCode`, and the failure underneath |
| `Speaking/Voices/Failures/FailedVoice.cs` | One voice that failed for a sentence: its profile, `Why` and `StatusCode` |
| `Speaking/Voices/Azure/AzureVoice.cs` | Azure's voice, over one connection it lets go in `Dispose` |
| `Speaking/Voices/Azure/SpeechMarkup.cs` | One sentence in the markup Azure reads: `For(profile, words)` |
| `Speaking/Voices/Piper/PiperVoice.cs` | Piper's voice: one Piper for each sentence, one at a time, none left behind |
| `Speaking/Voices/Piper/IPiperChild.cs` | One running Piper: its words, sound and errors, how it ended, and `Kill` |
| `Speaking/Voices/Piper/ProcessPiperChild.cs` | Piper as a real program: `Prepare`, how it is started, with almost nothing of ours and never to outlive us |
| `Speaking/Voices/Piper/PiperModelFiles.cs` | Where a voice's file belongs, `PathOf(options, voice)`, and what the file beside it says, `Find(options, voice)` |
| `Speaking/Voices/Piper/PiperReaper.cs` | Ends a Piper and sees it gone, or keeps it: `EndAsync(child)` and `HoldsAChild` |
| `Speaking/Voices/Pretend/PretendVoice.cs` | The pretend voice: a tone, what a test can set, and `Asked`, the latest 100, `MostKept`, each an `AskedVoice` |
| `Spotting/ISpotter.cs`, `PhotoToSpot.cs` | What a spotter is, `LookAsync` and `Forget`, and the one whole photo it is handed |
| `Spotting/SpotterCare.cs` | How much of a photo one look goes through |
| `Spotting/BoundedSpotter.cs` | One look at a time, each within its time, round any spotter |
| `Spotting/Recovery/` | `RecoveringSpotter`, which makes another spotter when one hangs, and `RecoveryNews`, what it tells |
| `Spotting/Answers/` | `Spotted`, with its boxes and each `LookedPlace`, or `NotSpotted`, with a `SpotterFailure`: `Busy`, `TooSlow`, `Stuck`, `Failed`, `Remaking` or `GivenUp` |
| `Spotting/Boxes/` | `SpottedBox`, what it is round (`SpottedKind`), where and how sure, and `FromEdges`; and `SpottedThing`, a thing that is no box of somebody, with its `ThingKind` |
| `Spotting/FittedSpotter.cs`, `SpotLimits.cs` | The spotter a program hands the pack, how long it is waited for and how many close-ups go along |
| `Spotting/Stills/` | `StillBook`, one look for each photo, kept with it; `StillFinds`, what was found on one, with its `LookTime`; `NewestSomebody`, the newest photo with somebody in it; `NewestVehicle`, the newest photo while a vehicle is in it; and `ShownPhotos`, the last photos with anything in them; and in `Waiting/`, `PhotosForTheFinder`, the row of photos the finder still has to look at, with its `WaitingPhoto` and its `FinderCount`; and in `Fixed/`, `FixedAnimals`, which takes out the animals that are part of the view, with its `FixedPlace` and its `FixedAnimalLimits` |
| `Photos/Facing/CameraAim.cs` | Whether the camera faced elsewhere between two photos, by the Eye's own sentence |
| `Spotting/Sharing/SharedSpotter.cs` | One spotter for the watch and for a person's own questions, one after the other |
| `Photos/Describing/AskedPhotoTools.cs`, `Checking/` | The maker of `ShowPhoto` and `DescribeView`; what checks the people in a photo somebody asked for, `IPeopleCheck`, and what comes of it, `CheckedLook` |
| `Movements/Waking/Following/Judging/Looks/AskedPhotoCheck.cs`, `JudgedLook.cs` | That check, with the finder and the short question, and what it leaves of a description |
| `Spotting/Verdicts/` | `PersonJudge`, the verdict, and what each side says: `SpotterOpinion` and `ModelOpinion` |
| `Photos/Cutting/CloseUpCutter.cs`, `HandsCloseUp.cs`, `SpotCloseUp.cs` | Cuts every close-up the program makes by itself; one person, large enough to see their hands; and the square round one place for the question who is there |
| `Movements/Waking/Following/Judging/` | `PhotoJudge`, which has the spotter look and writes each verdict down; `VisitVerdicts`, which weighs the two and holds who is there in one visit; `CloseUpChoice`, which places go along; in `Looks/Placing/`, `FoundVehicles`, whether the finder bears a vehicle out, and `VehiclesBefore`, whether it came |
| `Movements/Waking/Following/Judging/Newest/` | `FoundNow`, who the person finder has in the newest photo, for "is anybody there now?" |
| `Movements/Waking/Following/Judging/Faint/` | `FaintPeople`, which knows who is too faint to be told of beside somebody surer |
| `Movements/Waking/Following/Judging/Late/` | `LatePeople`, whoever was found too late for the look their photo was in, and `JudgedSet`, the photos of a question with nobody that it then raises |
| `Movements/Story/Room/Maybe/Late/` | `LatePerson`, whom it has in which photo, and `LateWords`, the one place for the line about them |
| `Reading/CloseUps/`, `Messages/CloseUps/` | A close-up with its words, the two questions, and the model's second answer |
| `Spotting/Pretend/PretendSpotter.cs` | The pretend spotter: its `Boxes`, what a test can set, and `Asked`, the latest 100 numbers |
| `Spotting/Tracks/` | `LocalTracker`, one number for each box from still to still, with `TrackLimits`, and what it tells: `TrackedStill` and `LocalTrack` |
| `Spotting/Tracks/Looks/CloseLooks.cs` | Where the looks of a visit went closely, and how far back they cover the view |
| `Messages/PhotoTool/PhotoToolMessage.cs` | What the agent reads once it asked for a photo, ten answers, with the holes of three in `Holes/` |
| `Messages/ViewTool/ViewToolMessage.cs` | What the agent reads once it asked what the camera sees, with the holes in `Holes/` |
| `Messages/HealthTool/` | What the agent reads once it asked how the Eye is: the sentences, the parts' names and the reasons, with their holes in `Holes/` |
| `Messages/Reader/ReaderMessage.cs`, `AskerMessage.cs` | All that we tell the reading model, for a reading and for a question, with the holes in `Holes/` |
| `Messages/People/PeopleMessage.cs` | What we tell the reading model of the list of people, and how a person and a name are written, with the holes in `Holes/` |
| `Messages/Story/StoryMessage.cs` | What we tell a model for the short form, with its holes in `Holes/` |
| `Messages/Room/RoomMessage.cs` | How the story of a visit and its steps are said, with its holes in `Holes/` |
| `Messages/Marks/MarkMessage.cs` | What we ask a model about places, the line for each thing, the note on the copy, and our own words for a mark where the model's aren't taken |
| `Messages/NoticeLog/NoticeLogMessage.cs` | The seven lines the listening writes in the log and the names of the sensors in them, with the holes of six in `Holes/` |
| `Messages/HearingLog/HearingLogMessage.cs` | The line in the log on something a hearer lost to a fault of ours, with its hole in `Holes/` |
| `Messages/PhotoLog/PhotoLogMessage.cs` | The lines about a photo that opens by itself, with what became of it, and their holes in `Holes/` |
| `Messages/VoiceSettings/VoiceSettingsMessage.cs` | The words that refuse a setting: the line itself and its eighteen reasons, with their holes in `Holes/` |
| `Messages/VoiceLog/VoiceLogMessage.cs` | The four lines in the log: made, failed, failed with a status, and a Piper that won't go, with the holes of the first three in `Holes/` |

`Health/` and `Photos/` each use `Connection/`, never the other way round, and never each other. `Health/`'s tool uses its read
alone. `Spotting/` uses `Reading/` for the photo and `Marks/` for how much two places overlap, takes the contract's
`ViewArea`, and nothing in the pack uses it.
`Photos/` uses `Reading/`, which knows of none of them, and both use `Outside/`. `People/` uses `Reading/` too, and
`Reading/` never uses `People/`: it is handed a list and knows no names. `Marks/` uses neither: it is handed each
person's name as words, and takes `Outside/` and the contract's `ViewArea`. None of these knows of the voices,
and the voices know of none of them.

Of Nagwag's projects it references `Nagwag.Devices.Contract` and `Nagwag.Pictures`, which draws the marks, reads a
photo's size and cuts a place from it. The bench's command line references this pack, so
`BenchCliReferencesTests`, in `tests/Nagwag.Rules.Tests`, would find a driver, a pretend device, the device service or the
siren's board here too.

## Configuration

What asks the Eye reads no settings. Whoever asks gives the address and the limits, a health read's two as one
`EyeHealthLimits` and a photo's as one `PhotoLimits`. Each record's `Default` is what a program gets when a person
set nothing, and the bench's command line makes settings of all but the Eye's 11 seconds, on [its page](Nagwag.Bench.Cli.md#configuration).

What reads a photo reads no settings here either. Whether a photo may go to a model is the program's to know, and so are
the limits it is read within, which the program hands to the pack as one `ReadingLimits`. The bench's settings for both are
on [its page](Nagwag.Bench.Cli.md#configuration). `ReadingLimits.Default` is what a program gets when a person set nothing.
The model has 20 seconds for one picture and 30 for several. On a model that is asked in turn, they count from when it
begins on the picture, so a photo isn't lost to waiting. The wait has a minute of its own, after which the reading is
given up as too slow. A picture may be 7 MiB and all of them together 20 MiB, and an
answer 4,000 tokens, the pieces of words a model counts in. The model is told to keep each list to 12 lines of 200 letters,
and what comes after 18 lines or 300 letters is left out, since a model counts letters badly. Beside each of these numbers
`ReadingLimits` keeps the range a person may set it in, and the program that reads the setting holds it to that range.

These are the settings the voices can take. No program reads them yet, so no settings file holds them.

| Setting | What it is | Default |
|---|---|---|
| `Voice:Afrikaans` | The short name of the voice that speaks Afrikaans | blank |
| `Voice:English` | The short name of the voice that speaks English | blank |
| `Voice:Profiles:<name>:Provider` | `azure`, `piper` or `pretend` | blank |
| `Voice:Profiles:<name>:Voice` | The provider's own name for the voice | blank |
| `Voice:Profiles:<name>:Language` | `afrikaans` or `english` | blank |
| `Voice:Profiles:<name>:Speaker` | Which speaker, in a Piper voice that holds several, counted from 0 | none |
| `Voice:Profiles:<name>:StandIn` | The short name of the Piper voice that speaks when this one can't | none |
| `Voice:Azure:Region` | Azure's name for the region | `southafricanorth` |
| `Voice:Azure:SpeechKey` | Azure's key, only ever in a person's own secrets | blank |
| `Voice:Piper:Program` | The full path of the Python that has Piper in it | blank |
| `Voice:Piper:VoicesFolder` | The full path of the folder the voices were downloaded to | blank |

The time limits and the longest sound aren't settings. They are in the code, in `VoiceLimits.Default`.

It takes two of the framework's released packages: `LouisAgent.Choices`, for the names its enums travel by, and
`LouisAgent.Abstractions`, for what a pack and a tool are, the frame around the Eye's words, the words that refuse a
setting and the lines in the log. The third package is `Microsoft.Extensions.FileProviders.Embedded`, which builds the
guide in. The fourth is an open one, `ModelContextProtocol`, for the client that asks the Eye. .NET's `IValidateOptions`
and `ILogger` come with .NET itself.

## Extending it

Something else that has to ask the Eye is written in this pack, and opens an `EyeConnection` of its own, with the limits
that fit what it asks. It closes it again when it has its answer, and it hands on a token that ends the asking.

Another tool gets a set of its own in `WatchPack`, unless it belongs with one that is there, so that a program that
doesn't name the set doesn't get the tool. A program that wants either photo tool brings an `IPhotoScreen`. The words
that gives back go to the agent, so they are fixed ones and never hold a full path or a link. What its
`ShowPeopleUnknown()` says goes to the person alone, and it throws nothing when it can't be said. For `DescribeView` the
program also hands in what gives the model that reads, or nothing when no photo may go to one, and its own rule for
whether one may be read now. The pack asks that rule right before each picture and holds none itself, so a program that
looks for another reason can bring another rule.

A new provider keeps `IVoiceProvider`, in a folder of its own beside `Pretend/`, and gets its name in
`VoiceProviderName`. When a sound can't be made, only a `VoiceFailedException` may leave its `MakeAsync`, and an
`OperationCanceledException` when it was called off. Any other error means a mistake of our own: words nobody checked, a
key with a line break that skipped its check, or a voice that was already let go of. `StandInVoice` lets that one out as
it is and asks nobody else.

It holds no time limit of its own, but its time goes into `VoiceLimits`. Once it is called off it has to end, since
`StandInVoice` waits for it. A folder in `Voices/` never uses one that already uses it: each provider's folder uses
`Profiles/` and `Failures/`, and `Profiles/` uses neither. `SiblingFoldersTests`, in `tests/Nagwag.Rules.Tests`, holds
that no two of them form a circle.

No device's project may take this pack, straight or through another, since a voice provider's key is never on a camera.
`DevicesStayOffTheVoicesTests`, in `tests/Nagwag.Rules.Tests`, holds that.

## Tests

`tests/Nagwag.Packs.Watch.Tests` holds them, offline. `EyeHealthReaderTests` holds what an Eye's answer is read as. A
whole health is read, with all that the device service writes in it, and a second reason beside a part's first too. A
health with one thing wrong, twenty-three cases of it, is unread, and so are the page of an Eye built before it told of
the picture switch, an answer that is no health and free text with control characters. A failed read gives its kind and
never its message. `NoticedEventReadTests` holds that the newest event is read whole or not at all, and that a page
with no word on it, or none on whether it drives, is unread. It holds the same of a page that contradicts itself: an
event no sensor noticed, or a part that is no presence sensor, a sensor or a name written twice, and a yes in each of
the five states no event drives in. A yes is read in the four others, and a no in all nine. `EyeWarmthReadTests` holds
the same of the warmth. A number is read with both its times, and a chip that can't be read with its reason. A page with
no word on it, a list with a hole in it, without the Pi's chip or with it twice, a name the contract doesn't have, a
number that is said to be missing, one the Pi's chip can't have, a time that isn't in UTC and a number read after the
answer are each unread, and so is a stage of the camera's heat whose reason or last stop can't be true beside it.
`HealthReadTests` holds what a read may hold, that only a head that isn't fitted means an Eye without
motors, and when two reads may be of the same Eye.

The tests in `Marks/` hold the size a model sees, the checks on a place in either way and on a mark, each reason for
leaving one out and both sides of each bound, the labels, and which letters stay in a sentence. `PlacedReadingTests` and
`PlacedRequestSnapshotTests` hold what is asked about places and what an answer is read as. `PointingTests` and
`MarkedPhotoTests` hold the way from the reading to the photo that opens, and that no model gets the marked copy.
`LateMarksTests` and `FollowedPhotoTests` hold the marks that come after their photo, and when none may follow.

`HealthWordsTests`, in `Health/Words/`, holds what the agent hears of such a read, written out: broken parts first, the
limits and the heat's stop as the Eye gives them, a read that failed, and words of ours for every part and reason.

`TakenPictureTests`, in `Photos/`, holds what the Eye's two answers about a picture are read as. The right pair gives the
photo, byte for byte, and sixteen pairs that are wrong in one way each give none. A refusal hands on the Eye's words, and
the exception's own text has none of them. One by a change of state is a cut-off with none of them, and that code beside
a picture that was taken changes nothing. Far too many words are cut, with a photo and with a refusal, and what would
drive a screen is taken out of them. A strip is kept only when its rows and the photo's make the picture's own height, and
`JpegHeadTests` holds that twisted bytes give no height and never an error. `EyePhotoTests` holds that a photo's own text
has none of the Eye's words either.
`PhotoLimitsTests` holds the limits, and `EyePhotographerTests` that with no address the Eye is lost.

In `Photos/Asking/` a pretend camera says when it is warm, busy or changing its state, on a clock the test moves, so none
of it takes real time. `CameraTurnTests` holds that a movement's ask and yours right behind it both come, that whoever
leaves is gone at once while the turn waits for the Eye, that an ask which never ends still gives the turn back, and when
you hear that the camera is busy, and that yours goes before one by itself, also while it waits to ask again.
`AskingAgainTests` holds what each code brings, that ten seconds are waited for and
eleven not, and where the asking stops.

`ReadingWordsTests`, in `Photos/Describing/`, holds that the person is told the reader couldn't tell whether anybody is in
the photo just when the agent is. It goes over every answer the form has, so one added later is held too, and over one
that isn't on it.

`EyeConnectionTests`, in `Connection/`, holds that `EyeConnection` can't be used from outside the pack.

`WatchPackTests` holds that a program which promises a model and gives none is refused as the tool is made, and that one
which promises none still gets the tool.

The tests in `Reading/` have a photo read by a model the test plays, so no real one is asked. `PictureReaderTests` holds
that a picture goes out alone and with no tools, and several in their order, each after its number. The request doesn't
lead the model to an answer, and the form names its fields and its answers. `ReadingRequestSnapshotTests` holds our own
words in it, letter for letter, for pictures with and without a strip. That a program sends the framework's principles
before them, and nothing else, is held by `DescribeViewTests` in the device service's integration tests, where a whole
chat runs.

`ReadingAnswerTests` holds what counts as an answer: each thing wrong with one costs itself alone, one with nothing to
use isn't read, and what would drive a screen becomes a space. `FirstBoxTests`, in `Reading/First/`, holds that a box on
the small copy lands right on the whole photo, in either way of counting, and what a wrong one costs. A model that
fails is asked once from here, and none of its words are left in the error. `ReadingSizeTests` holds both limits on the
pictures, and `ReadingTimeTests` the times on a fake clock, and that a caller who stops gets their own stop back.

`MovementTests`, `RadarTests` and `SilenceTests`, in `Noticing/`, hold the listening, on a clock the test moves and with
answers from a script. The first holds when a yes of the motion sensor is a movement of its own and which time it gets.
`RadarTests` holds the same for the radar, 9.9 and 10 seconds after its last yes, and what the two sensors make together:
one movement in one answer, one that joins at 3 seconds and not at 3.1, a radar at yes that hides no walk past, and each
sensor lost by its own name and with its own time. It holds too that a sensor that isn't listened to is never noticed
or lost. `SilenceTests` holds what is told when no reading comes: nothing at 4.9
seconds and once at 5, the last reading's time after a row of refusals, a gap at 2.1 seconds and none at 1.9. It also
holds that no failure ends the asking, a notice that can't be told among them, that two asks never run side by side, that
nothing is asked after the end, and that a fault of the listening's own is told. `ListeningRig` is the listener they
share.

`LineDoorTests` and `QuietTests`, in `Telling/`, hold the door's lines and messages at their times, on a clock the test
moves. `HeldTextTests`, beside them, holds the same while a text still waits: it stays one, what is new joins it, and what
the person saw just then isn't said again.

`NewsSourceTests` and `NewsHearerTests`, in `Telling/Sources/`, hold what a notice or a photo becomes as news. The first
holds that each movement names who noticed, that a joined sensor and the photo keep to their movement, that a loss is told
once and that an Eye with one sensor has its own words. The second holds that all of it is told in its order, that a fault
costs one piece of news alone, and that the listening's own end is told before the log has it.

`PresenceAnswerTests`, in `Noticing/Asking/`, holds what the Eye's answer is read as, each error with and without its code
and each half that is empty or wrong. In `Noticing/Logging/`, `NoticeLogTests` holds every line's words, and that one
movement of many asks is not a line for each. `LoggedListeningTests` holds that neither an ask nor a log that blocks its
thread holds up the start or the end.

`Movements/Waking/` holds the AI that is woken, on such a clock and with a script in the model's place: `VisitTests` when
it is woken, over a whole hour too, and `AwakeTurnTests` what one turn may do and what becomes of its photo.
`NextLookTests` tells a whole visit as a story, and holds how long a line may be held and that whoever stays is looked at
once quiet is over. `EmptyLooksTests`, in `Following/Due/`, holds the pauses after looks that show nobody, all that ends
them, and that they delay neither a burst nor a look for something that moved. In `Waking/Money/`, `NoCreditTests` holds
that a look says that the provider has no money left, again at each new visit and once an hour within one, that a refused
packet stops the bursts alone, that quiet stays quiet, that the sensors' lines go on, that the provider is asked at most
once a minute however much moves, and that only an answer says it is back; `RefusedTurnTests` that people come before the credit's line, the rest after
every refused turn, and that nothing says it is still looking meanwhile. `FirstLookTests`, in `Story/`, holds that the
first word adds to the AI's and never holds it back or comes after it.
`NothingNewTests` holds when "nothing new" stands, `UnendedTurnTests` that a turn without an end loses nobody its photo
showed and is no failure once that photo was read, `FormFaultTests` what the log keeps of a bad form, `PassedPhotosTests`,
in `Movements/Keeping/`, which photos are handed over to be kept and which never are, `StoredPhotosTests`, beside it, that
each is stored once as it comes in and never after quiet, and that each lost one is counted and told once,
`StreamedStoringTests` the same for a whole movement with photos of the Eye's queue, `CatchUpTests` that what waited is
read afterwards, the newest first, and not at all after a stop, `ReadTogetherTests` that two are read at once only where
the model may and that a late answer stays with its own photo, in `Slow/` `SlowModelTests`, which plays a minute of
people walking past to a model as slow as one on a laptop, that no packet is answered very late and nobody on a photo is
left out, and `LooksThatWaitTests` when an ordinary look waits for a packet, and
`SensorLineTests` when the sensors' line is shown. `LookAgainTests` holds the questions about the photo, how many there
may be, that one that fails spoils nothing, that none goes out in quiet, and that an answer's people only ever add.
`PictureQuestionTests`, in `Reading/Asking/`, holds what the reader is sent for one, with its two notes, and what of an
answer is taken.

`NamedPeopleTests`, in `Movements/Waking/Looks/`, holds the names from the movement to your line: one man who comes twice
and a woman after him, that a kept sure number changes nothing about who is told of, and that an unsure one is told of
once for the same looks, also when the AI's words leave them out. `ListedPeopleTests`, beside it, holds that the list
only has more told and keeps nothing back, and who is said to look like one of before. `PeopleInThisChatTests`, in
`People/`, holds who keeps a number from one visit to the next, `HeldNumbersTests` that the numbers hold within one,
however a weak reader wavers, `SecondPhotoTests` that "somebody else" in one photo alone makes nobody new,
`UnsureNumberTests` the easier rules and when a doubt is no news any more, and `HeldVisitTests`, in
`Movements/Waking/Looks/Visits/`, who is told of over a visit's looks and what the log says of them. `NameWallTests`
holds what becomes of a name nobody was given and which figures are no name.
`MarkedViewTests`, in `Photos/Describing/`, holds a photo you ask for: its marks, that people keep their number on it, that
one who can't be placed uses none up, and that two photos read at once give one person one number.
`PeopleReadingTests`, in `Reading/People/`, holds that nothing wrong with the list, broken off or not, costs the
reading, and `PeopleRequestSnapshotTests` all that is sent for it, with and without people to compare with, and our note
on a strip with it. `LookAgainTests` holds too that `LookNow` sends that note, to be read and to be asked about.

`StoryFormTests`, in `Reading/Story/`, holds the short form: a sloppy answer, a broken entry, and one cut off at each
letter, where the count and whatever came through whole always live on. `StoryRequestSnapshotTests` holds all that is sent
for it. `VisitRoomTests`, in `Movements/Story/Room/`, plays whole visits through a pretend weak reader and holds what is
told, in order: one man who sits down, turns away in other light and picks up a cup, a second who comes and leaves, and
another who comes after the first left unseen. It holds too what the story says of them, that nothing untold is lost, that
no poor answer takes anybody away, and that 5,000 looks grow it no larger than its limits. `WaitingPeopleTests`, beside
it, holds that somebody without a number is told of at once, and that their story goes on with whoever they turn out to
be. `FollowedVisitTests`, in `Movements/Waking/Following/`, holds that a look with nothing new is one request and wakes
nobody, and that whoever came is told of whatever the AI says, however slow it is, and after quiet too. `OwnPhotoTests`,
in `Movements/Waking/Offering/`, holds that each line offers, and is kept with, the photo that shows what it says,
however late it is told. `FollowedMarksTests`, beside `FollowedVisitTests`, holds that such a photo shows only the form's
own choices, and never a posture of before.
`WarnedAtOnceTests`, in `Movements/Story/Room/AtOnce/`, holds what is warned of and what isn't. `WarningWordsTests`,
beside it, has both lists of words in one table, and `WarnedOnceTests` holds that the same isn't told over and over and
that nothing else is hidden by that. `WarnedWordsTests`, in `Telling/Plain/Warned/`, holds each warning's sentence, with
and without a model's words, and with one person or two. `WarnedPartsTests`, beside it, holds that what a warning says is
said once, by two warnings as well, and that nothing is lost when one is held back. `VisitHandsTests`, in
`Movements/Waking/Following/Hands/`, holds who is asked about and when, that the close-up shows them alone, also for a model
that gives no places, what each answer says they hold, that a warning waits neither for it nor for anybody's words, and
that quiet stops it. `LastLookTests`, in `Movements/Waking/Following/LookingOn/`, holds that whoever was in the last photo
is looked for once the sensors are quiet, and what is said after it.

In `Movements/Story/Room/Telling/Scenes/`, all on an invented yard, `SceneFormsTests` holds that the text, the JSON and
the SVG say the same, that each field not seen says so and gets no colour, that a model's words stay words, and that no
form a model gets has anything of the background's shapes. `ParkedVehicleTests`, in `Members/Parked/`, and
`MaybeSomebodyTests`, in `Doubts/`, hold which looks wake the AI.
`CrowdTests` and `LeavingTogetherTests`, in `Crowds/`, hold what is told of more than three people and of several who
leave at once, and `JudgedCrowdTests` which number that is when the spotter and the model differ.
`SceneFitTests` holds the length after hours of looks and in a crowd, `BackgroundTests` what of a file gets in and where
somebody stands, and `MovementWordsTests` how a way is told. `SceneTakerTests`, in `Taking/`, plays a visit look by look
and holds what its scene says and what it calls not known, and `SceneNamesTests`, in `Naming/`, that an id is read as a
name and a name written as an id. `PlainerWordsTests`, in `Waking/Following/Due/Plainer/`, holds which of the AI's words say
nothing, and how the rest is said.

`DoingRequestTests`, in `Reading/Doing/`, holds what is sent to ask what is done, each way, and that it has no tools.
`OneByOneTests`, in `Movements/Waking/Following/Actions/`, holds which photos of a packet go when only a few may, that
they go out small, and that the kept photo stays whole. `FilmStripQuestionTests`, beside it, holds the strip: that it
always goes, whatever the person finder made of the photos, at its full size and after half a second at most, its
numbers and times, and that a broken photo never costs the question. `DoingAnswerTests`,
beside it, holds that an odd step costs only itself, that "can't tell" never reads as nothing happening, and that the
model is stopped when its time is up. `GonePeopleTests`, beside `VisitRoomTests`, holds when somebody is told of as
gone: never on one reading alone while a sensor notices something, and nothing is said of whoever is missed once.
`WalkingTests`, beside `FollowedVisitTests`, holds which steps come of somebody who gets up, crosses the room and sits
down, and that pacing up and down wakes the AI each time, or less often once a time is set. `MissedOnceTests` there
holds that no line takes somebody for gone after one look without them, and that it is no failed look.
`ListedAnimalTests`, beside `GonePeopleTests`, holds that an animal put among the people gets no number.
`VisitDoubtTests` there holds what a doubt says, that whoever one look missed is still held against their clear looks,
and that a doubted look never counts as one without them, and `StillTheSameTests`, in `Doubts/`, that nobody is doubted
who is still there in the same clothes.
`UnsettledLightTests`, beside it, holds that nobody is for a photo taken before the light had settled.
`FollowedOfferTests`, beside `FollowedVisitTests`, holds when a line asks if you
want to see its photo. `LookSizeTests`, beside `WalkingTests`, holds which looks are small and which are at full size,
and the one more look for whoever is missed. `LooksBesideTests`, in `Movements/Waking/Taking/`, holds that photos go on
coming while a model reads or answers, that whoever comes meanwhile is told of at once, that such a look is counted with
its turn, and that the Eye's no, quiet, another Eye and the end of the chat stop it. `VisitPhotosTests` there holds
which photo is read next and which is let go first. `StoryPictureSizeTests`, in `Reading/Story/`, holds that a place
said of a small copy lands on the same spot of the whole photo, and which readings get the copy when the model keeps to
it.

The bursts have their own tests, all on a pretend camera or none. `VisitPacketWatchTests`, in
`Movements/Waking/Taking/Packets/`, holds the half-second pace, the packet that waits and the one that is dropped, the
gaps a slow camera leaves, and that quiet stops both sides. `VisitPacketPaceTests` beside it holds that a slow camera
jumps over no three-second mark. `SensorPacketWatchTests`, in `Presence/` below it, holds
what starts a burst and what the last check does. `DesktopPacketTests`, in `Movements/Waking/Following/Packets/`, holds
that the ordinary look stays where no burst may follow: with nobody in the photo, at a real camera, at an Eye that is
too warm, and in quiet. Beside it, `PacketDetectorTests` holds what a slow, stuck, broken or busy detector does,
`PacketEndingTests` which ends let a paid reading finish and which cancel it, with the stills, and the line in the log,
and `PacketMoneyTests` which refusals of the provider end one. In `Beside/` below it,
`PacketsBesideTests` holds that the watch goes on beside a burst: somebody new is looked at before it ends, a held line
is let go, a slow reading holds up no burst, and a watch that ends by itself ends it too. `PacketRunnerTests`
holds that a burst that breaks costs only itself and that one called off leaves the next its place. That a refusal keeps
bursts away until a look was answered is in `NoCreditTests`. `PacketNewsTests`, in `News/` beside it, holds that what a packet
saw is told as a look is, once and never after quiet, and `PacketWordsTests` which of a model's words may be.
`WaysToldTests` follows a walk from the Eye's photos to the chat, and `VisitWaysTests` holds who is told of, and when.
`BurstStillsTests` holds which of the burst's stills a look
may take, how old it may be and how long a look waits for one, and `PacketThinkingTests` that a
model which always thinks still has its packets read. `LeastThinkingTests`, in `Reading/Efforts/`, holds that the least
thinking is kept only once it worked, and `LookingEffortTests` beside it that one effort holds for every kind of
reading. `PackEffortTests`, in the service's integration tests under `WatchPack/Efforts/`, holds that
the pack's own photo and view tools still read with a model that always thinks. `WatchPackTests` holds that a detector handed to the pack reaches
the watch, and that there is none otherwise.

`Movements/Waking/Closer/` holds the closer look. `CloserPictureTests` holds which part of the photo reaches the reader
and what the AI is told of its answer. `CloserRefusalTests` holds the refusals that cost no look, the one count and that
no cut goes out after quiet, and `CloserTroubleTests` that nothing that fails costs the turn what it had seen. In
`Photos/Cutting/`, `CloserAreaTests` holds how much round a place is cut, and `PlaceCutterTests` that a place is cut
from a photo alone.

`Movements/` holds the photo that opens by itself, on a clock the test moves. `MovementPhotoTests` holds what brings one:
both sensors at once or a second one at 3 seconds, and never one alone or one at 3.1. It holds that a movement 59.9
seconds after the end of a photo brings none and one at 60 does, however that photo ended, and that whoever tells of a
movement never waits. In `Holding/`, `OneEventOnePhotoTests` holds that one event brings one photo in every state of the
Eye, what uses an event up and what doesn't, that an event which comes up to three seconds late still brings its photo,
and that however many looks there were, the log has one line. `SecondTryTests` holds the one more try after a cut-off:
that the Eye is looked at again first, that there is no third, and that both tries are one photo to the minute.
`WaitingMovementTests` holds that a photo which waited twice is told by its two pictures and not by its four asks, and
that quiet asked for meanwhile ends the asking.
`PhotoTroubleTests` holds what goes wrong: a screen that throws, a full disk, an Eye that doesn't say its camera is
pretend or can't be read, another Eye, and an end in the middle of a photo, between its two tries or between two looks.
`EventListeningTests` holds that another Eye ends the listening too, once, and that a log which takes no line costs no
photo. `QuietPhotoTests`, in `Holding/`, holds that under quiet the camera isn't asked, that a photo on its
way is never shown, and that the next movement afterwards has one. `HeardEventsTests`, in `Hearing/`, holds that
everything is heard in its order and one at a time, before the log, and that a hearer which throws at everything costs
the next hearer, the listening and the photos nothing. `PhotoLogTests`, in `Logging/`, holds the words of each line.

`EyeListeningTests`, in the device service's integration tests, listens to a whole pretend Eye. A movement of 2.4 seconds
is noticed ten times out of ten, wherever between two asks it starts. Following somebody for 6 seconds, when the Eye lets
nobody read its sensors, isn't told as silence. An Eye that goes away and comes back is heard again. And while the asks
hang, another caller is still answered within a second.

`PretendVoiceTests` holds that a sound lasts 80 ms for each letter, an accented one counted once. A length of the test's
own is kept to the sample, as a quiet 440 Hz tone. A slow voice isn't done at 1,999 ms and is at 2,000, whether it gives
a sound or fails. A failing one says why, with the service's status. A sound of no samples is a bad sound, said once its
time has passed. One called off halfway ends at once, with the clock standing still. What it was asked is kept in order,
a sound called off before it began too, and a list already read doesn't change. Asked 101 times, it has let the first
one go. A voice that is out says why, and that doesn't count as asking.

`VoiceFailureTests` holds the name each of the eleven reasons has for the log, written out, and that there are no others.

`VoiceProfileTests` holds the two answers a profile works out, among them that a name that only starts with the same two
letters is no English voice. `ChosenVoicesTests` holds that each language gets the voice chosen for it, whole and with its
stand-in, and that a name is found in other capitals. A chosen Piper voice has no stand-in, a stand-in or a speaker left
blank is none, and a setting that can't be read is never guessed. A name that isn't on the list is refused and never
repeated, a blank choice doesn't find a voice listed under no name, and the key isn't in the settings' own text.
`VoiceProfileOptionsTests` holds which text is a speaker's number, which is none, and which is refused.

`VoiceOptionsValidatorTests` holds the check. A good list passes and can be chosen from. Each mistake is refused once,
for its own reason and by the setting's whole name, and several are all named together. A null counts as a blank. A
Piper voice with a wrong name is never looked for, nor is any without a full folder on this computer. A path to another
computer is refused, in each of four ways to write one. A speaker one past the last is refused, and a voice at another
rate too. A key with a letter past `z`, a curly quote, a space or a line break in it is refused, and a blank one isn't.
A key pasted into any setting is in none of the words.

`StandInVoiceTests` holds who speaks when, over two pretend voices, one in Azure's place and one in Piper's. The chosen
voice speaks alone when it can, and each way to fail hands the same sentence to its stand-in, with the reason and the
status. Azure is still waited for at 3,999 ms and left at 4,000, and Piper has its 5 seconds. A voice that is slow to end
keeps the stand-in waiting. A failing voice is asked once, and again for the next sentence, and one that is out is never
asked. When both fail there is no sound and both reasons. A sound of 15 seconds is given back, and one sample more isn't,
with no stand-in asked. Called off before it began, while a voice is busy or while one is still ending, nobody else is
asked. The log's lines are written out whole, each with its level, and the words aren't in them. `VoiceLimitsTests` holds
the times, the longest sound, and that sound in bytes.

`SpeechMarkupTests` holds what Azure is asked to say. The markup is written out whole once. Each kind of voice is told
its language, one with only `en_GB` for a name too, and the words arrive as they were, an `&` and markup among them.

`AzureVoiceTests` holds Azure's voice over a fake that stands where the internet would be. Half an answer is broken off,
whichever way it stops. A refusal keeps its status and isn't read. The request is held whole: the address, the key, the
kind of sound and the markup, byte for byte. A sound of 15 seconds comes back as it was sent, and of a longer one it
reads one byte too many and stops. A web page, another rate and two bytes too many are bad sounds, also when that makes
the answer longer than any sound may be. With no key, or a key of spaces, nothing is sent. Nor are words with a
character no markup can hold, and that error doesn't repeat them. Called off before the answer or halfway, it ends and
lets go. The address and the connection are read from the voice a program would get.

`AzureKeyTests` holds that the key and the words go to Azure and nowhere else. It says a marked sentence with a made-up
key, and Azure ends it in six ways, four of which repeat both the key and the words. Then it looks for both in the log, the
answer and every error. It first finds them in what Azure was sent, and one test puts them in an error on purpose, so the
search is known to work. A key with a line break in it is never sent at all, and the error doesn't hold it.

`PiperVoiceTests` holds Piper's voice over a pretend program. One that hangs is still there at 4,999 ms and gone at
5,000. One that won't go has 2 seconds, is kept, and no other is started until it has gone, not even for a sentence that
was already waiting. Of two sentences at once the second starts when the first one's Piper has gone, and one called off
while it waits starts nothing. When the voice is let go of, every sentence after that is refused, and so is one still
waiting its turn. Called off halfway or after all the sound, Piper is gone first. The words arrive byte for byte, and the
options are held whole. Each bad ending says why, with no other program's words, and a sound one byte too long is left
there. After every test the log is searched for any line but the one it may hold. `PiperReaperTests` holds that a Piper
whose ending fails is kept until it has gone, and that a reaper already let go of keeps none.

`PiperModelFilesTests` holds that a voice needs both its files, and that the second must say both its rate and its
speakers. `PiperInstalledTests` holds that nothing is started where Piper or the voice isn't installed, and that the
chosen voice still speaks when only its stand-in is missing. A name that leads out of the voices' folder starts nothing,
even with the files there, and a path to another computer makes no voice. A voice at another rate is a bad sound, and
starts nothing either.

Five kinds of test are elsewhere. One needs a running Eye, and the device service's integration tests already start one
on port 5100. `EyeHealthReaderTests`, in their `BenchCli/Opening/`, reads the health of the pretend Eye, of one whose
answer is too big, of one that never answers and of an address where nothing is, and holds that the longest health an Eye
could write is still read. It also holds that an Eye that was given up on isn't asked any more. `EyeTemperaturesTests`, in
their `BenchCli/Warmth/`, holds `ReadEyeHealth` in a whole chat, as [the bench's page](Nagwag.Bench.Cli.md#tests)
tells. `FirstRequestSnapshotTests`, in their `BenchCli/Asked/`, holds that the guide reaches the model on an Eye without
motors alone, and holds its words in that Eye's golden file.

The photos need one too. A second `EyePhotographerTests`, in their `WatchPack/Photos/`, takes them with the pretend Eye.
Two in a row are each the one just taken, a picture of exactly 8 MiB comes back whole, and an Eye that only watches
refuses in its own words. For what a true Eye can't be made to do there is `StagedEye`, a small server that speaks the
same protocol. With it the tests hold a picture that is gone, in the protocol's newest version and an earlier one, a line
that breaks, an answer that is no Eye's, a reply just under and just over the cap, a request or an opening that is never
finished, two answers that are too slow together, and a caller who stops. A redirect isn't followed, while taking or
while fetching, and the other address hears nothing. `PhotoConnectionTests`, beside it, holds that the closing holds up
neither a photo nor a caller who stops, and that never more than two lines are open for what an Eye asks back.
`PhotoToolsTests`, beside it too, holds what the agent reads after a photo and after each way to get none, word for word.
The Eye's words stay inside their frame, even when they hold an end of that frame. A screen that can't show photos is
asked first, and one is never handed anything after a failure or a caller's stop.

`CutOffPhotoTests`, in the same folder, holds the second ask. In a whole chat somebody is noticed while the camera takes
a photo in its watch, and one photo still opens after two asks, for `ShowPhoto` and `DescribeView` alike. The rest is
staged. A refusal with no code, or with one that is unknown or can't be read, is asked once. A second cut-off is told as
one after exactly two asks, and a second ask that fails in another way is told as what it is. Two asks that are too slow
together run out of the one time, and a caller who stops at the second gets their own stop back.

`PhotoTurnTests`, in `Turns/` there, holds that a photo by itself and yours take turns. Yours waits for one that hangs and
then comes, one that hangs behind yours gives up with nothing asked, and yours waits for nothing while the other only
looks for its event. One by itself is asked for twice only when it was cut off. Its second try stays in the same turn and
the same time, and without a yes from the look before it there is none. The whole chat with such a photo is held by the
bench's tests, as [its page](Nagwag.Bench.Cli.md#tests) tells.

`ViewToolsTests`, next to `PhotoToolsTests`, holds the same for a photo that is read, with a model the test plays. What the reader
said stays in its own frame, words that speak to the agent among it, and each way not to be read is said to leave the
photo unread. That writing is never an order is said also when the reader saw none. A photo the screen didn't take isn't
sent. When the program's rule says no the Eye isn't asked, and the rule is asked once for each picture and never for a
call that is refused before it. The screen is told once that the reader couldn't tell whether anybody is in the photo. It
is told nothing for each other answer about people, for a photo that wasn't shown or wasn't read, or after a person's stop.

Another needs .NET's reader of settings files, which this test project doesn't take.
`VoiceProfilesFileTests`, in `tests/Nagwag.Bench.Cli.Tests`, holds that a file with `luke` and `Luke` on the list is
refused and the voice named, and that one with two different names loads.

The fourth needs a real socket. `AzureVoiceSocketTests`, in `tests/Nagwag.Devices.Service.IntegrationTests`, asks Azure's
voice over a real connection, to a server on this computer in Azure's place. A server that hangs up halfway is broken
off, and where nobody listens it is not reached. One that sends the caller on to another address is refused, and the
other address never hears the key. Asked inside a trace of ours, the server hears the voice's own headers and nothing of
the trace.

The last needs a real program. `PiperProcessTests`, beside the socket's, holds Piper's voice over the stand-in for the
camera's still program. One that hangs is gone from the computer once it is called off, a flood of errors doesn't hold the
sound up, and neither of two made-up keys set in our environment reaches a program. A program works in its own folder,
isn't handed a pipe that we hold open, and is started to end with us and to show no window. That the system then does end
it is .NET's own to test, so ours only hold that we ask for it.

`RealPiperTests` says a sentence with the real Piper, and ends it while it runs. Its third test puts an empty file named
like Piper beside a copy of the voice, and Piper still speaks. Those three run only when you ask for them by name, and
skip themselves where Piper isn't installed, so GitHub's check never proves that part. Run them after each update of
Piper, with
`dotnet test tests/Nagwag.Devices.Service.IntegrationTests --filter "FullyQualifiedName~RealPiper"`.

The spotter's tests are in `Spotting/`, on a clock the test moves. `BoundedSpotterTests` holds that a look which fails is
never an empty list, each of its four reasons, that a caller who leaves hears a cancel, which times are refused, and that
letting go stops the look and waits 2 seconds. `RecoveringSpotterTests` holds that a hung spotter is replaced and let go
once when it ends, that it stops at the cap and says so, and that nothing goes untold.
`SpottedBoxTests` holds how edges become a box and which ones are refused. `SpotterContract`, in
`Nagwag.Packs.Watch.Testing`, holds what every spotter does, and `PretendSpotterTests` runs it over the pretend one.

What the two are made of is held in `Spotting/Verdicts/`: the whole table, and that no answer is ever nobody.
`StillBookTests` holds one look for each photo, that a hanging one is left, and that an answer stays with its photo.
`FixedAnimalsTests` holds which animals are part of the view, with the boxes of a tree that was found as giraffes.
`PhotosForTheFinderTests` and `EveryPhotoLookedAtTests` hold that no photo is left out and that each miss is counted.
`RowFindsTests` holds that each find of the row is kept, and that the log has whom it alone found.
`LatePeopleTests` and `LateLineTests` hold that whoever it finds late is told of once, with their photo.
`FaintPeopleTests` holds who is too faint to be told of beside somebody, and `FaintTellingTests` that nobody is, in a
look or late, and that a late line names the new one.
`PhotoJudgeTests` holds that an older verdict changes nobody and that a packet counts for its own visit alone, and
`PacketEndingTests` holds that last thing through a whole burst. `JudgedLookTests` and `JudgedPacketTests`, in
`Movements/Waking/Following/Judging/`, run it in a visit: a maybe is told as one, quiet asks nothing, a late find only
raises. `ToldAsSeenTests`, in `Looks/` below them, holds that a person the full description invents is read nowhere,
that a second one only it counts is a doubt, and that one person listed in two kinds of clothes is told as one.
`CheckedViewTests`, in `Photos/Describing/`, holds the same for a photo somebody asks for, in `DescribeView`,
`ShowPhoto` and `LookNow`, and that the finder's boxes follow on a copy. `FoundMarksTests`, in
`Movements/Recording/Finds/`, holds which of the finder's boxes become marks, and whose clothes stand there.
`LookerSaysTests`, in `Movements/Recording/Looker/`, holds what is kept of the Looking agent's word, and that a failed or
unsure answer never says nobody was there.
`FoundMarksOnPhotosTests` follows them to the photo that is offered, and from the watchman's `LookCloser` to the cut the
reader gets. `FoundLabelsTests`, in `Marks/Found/`, holds their plates and labels. `MaybePeopleTests` holds who may be
there from photo to photo, and `FoundPlacesTests`, in `Looks/Placing/`, whose box is whose. `JudgedKeepingTests`, beside
them, holds that a photo is kept before the finder or the model gets it, also with a finder that is broken or never
answers, and that your line, the scene and the kept file count the same people. `CloseUpRequestTests` holds the words
that go out, letter for letter.

The tracker's tests are in `Spotting/Tracks/`, over boxes and seconds a test writes down, with no spotter and no picture.
`LocalTrackerTests` holds who keeps a number, who gets a new one and who is doubted. `LocalTrackerTimeTests` holds what time
does, and `LocalTrackerUnseenTests` that only a look which would have shown somebody counts against them, up to ten
seconds. `LocalTrackerHiddenTests` holds that nobody new hides behind an old number: when a doubt comes, when a still is
certain and how far back the view is covered. `TrackLimitsTests` holds how far each number may go. None of them shows that
the numbers fit a real walk.

## Limits and plans

The tests' photos all come from a pretend camera or a staged Eye. A photo is checked at its start, its end and its size, so
one that is damaged in the middle still counts.

The MCP client may send a request again when a server asks for another round before it answers, up to ten times for one
request. Our Eye never asks for one. A server that did could have more than one picture taken for a single photo. The photo
you get is still the one in its last answer.

These tests ask no real model about a photo. They hold what is sent and what is done with an answer, and not how well a
model sees. What the reader says can be wrong, and nothing here checks it against the picture.

The listening has heard only a pretend Eye so far. So nobody has seen yet whether 3 and 10 seconds fit a real walk past
both sensors.

By default the Eye calls its camera broken when a picture takes ten seconds. A photo by itself waits for the answer longer
than that, so a camera that hangs is called broken, just as it would be for your own photo. If somebody sets the Eye's
own deadline to 11 seconds or more, the turn is given back before the Eye has let its camera go, and the next one hears
that it is busy. That one then asks again every second, as part 4 tells.

It takes a person's word for which sensors there are. A sensor named there that was never fitted is told as lost after
five seconds, and one that is fitted but left out is never heard.

No program can speak yet, and the voices aren't ready for one. `StandInVoice` is handed the providers by name and
doesn't check that they are all there. So a program that forgot to hand Piper's in would get an exception as soon as
Azure failed and the stand-in's turn came, and no sound.

The tool that says a sentence isn't built either. So nothing yet refuses words with a character that can't be in XML.
Until the tool does, whoever calls `StandInVoice` has to.

The pretend voice makes a tone, so it can't show how a real voice sounds. Azure's voice has only been asked over a fake
and over a socket on this computer. Only a run by hand asks the real Piper, so GitHub's check never hears a real voice,
and `StandInVoice` has had no real sound to give yet. That run was on Windows, and nobody has seen the real Piper start
anywhere else. The check of the settings isn't given `PiperModelFiles` yet, so a wrong speaker or rate doesn't stop the
start yet. The rate is looked at before each sentence. What comes next is in [the work log](../work-log.md).

The tracker has only followed boxes a test wrote down, so its numbers are guesses until somebody measures them on real
stills. No real spotter has hung here either: what replaces one was tried with pretend ones only.

## Related docs

[Nagwag.Bench.Cli](Nagwag.Bench.Cli.md), which uses the read of the Eye and both photo tools,
[Nagwag.Devices.Contract](Nagwag.Devices.Contract.md), which holds the health's records and `SpeechSound`, and
[Nagwag.Devices.Emulators](Nagwag.Devices.Emulators.md), whose pretend speaker plays one.

---
[Docs index](../README.md) · Related: [Projects](README.md) · [The work log](../work-log.md)
