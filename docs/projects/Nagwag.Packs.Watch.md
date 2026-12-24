# Nagwag.Packs.Watch

> **Explanation.** How the watch pack works, and where to look in it. **Elsewhere:** why speech is made here and not on
> the Eye is in [decision record 0021](../adr/0021-speech-is-made-on-the-main-computer.md), and where the pack sits among
> Nagwag's projects is in [the building block view](../architecture/05-building-block-view.md).

![Nagwag.Packs.Watch at a glance: a library with no tool yet, holding what a voice provider is, a voice's profile, why a voice makes no sound, the voice chosen for each language, the settings that choose it, the check of those settings, the stand-in that speaks when the chosen voice can't, and the three providers it can ask: the pretend voice, Azure's voice and Piper's voice](diagrams/Nagwag.Packs.Watch.svg)

A pack is the framework's word for a set of tools an agent is built with. This one is for the tools that are Nagwag's own.
It's a library. It takes the devices' contract and two of the framework's packages, and nothing else of Nagwag's.

## Purpose

Nagwag has to say something aloud: a greeting, a warning, an answer. The Eye has the speaker, but it hangs outside, where
it can be stolen, and a good voice may need a key. So the sound is made on the main computer, and this pack is where that
happens.

Only the first pieces of it are here: what a voice is to the rest of the code, a pretend one to test with, Azure's,
Piper's, how a person chooses one, and who speaks when that one can't. There is no tool the agent can call, and nothing
uses the pack yet but its tests. So no sentence has gone to Azure through it, and to Piper only in a test somebody starts
by hand. The story below tells how a sentence is asked for, how a voice says it can't, what the pretend one does, how a
voice is chosen, how the settings that choose it are checked, who speaks when, how Azure's voice is asked, and how Piper's
is. The table after it is the place to look things up.

*Decided in:* [decision record 0021](../adr/0021-speech-is-made-on-the-main-computer.md).

## How it works

### 1. Asking for a sentence

![Nagwag.Packs.Watch's types: PretendVoice, AzureVoice and PiperVoice implement IVoiceProvider, which takes a VoiceProfile, gives the contract's SpeechSound and throws VoiceFailedException with its VoiceFailure; a profile names its VoiceProviderName and its SpokenLanguage; ChosenVoices holds a profile for each language, made from VoiceOptions and its VoiceProfileOptions; VoiceOptionsValidator checks those options; AzureVoice is made from Azure's part of VoiceOptions, keeps within the VoiceLimits, and writes its request with SpeechMarkup; PiperVoice is made from Piper's part of VoiceOptions, keeps within the VoiceLimits, looks for a voice's files with PiperModelFiles, starts a ProcessPiperChild, which is an IPiperChild, and holds a PiperReaper that ends it; StandInVoice holds the ChosenVoices, asks an IVoiceProvider within the VoiceLimits, and gives a MadeSpeech](diagrams/Nagwag.Packs.Watch-classes.svg)

Whoever makes a voice's sound is a voice provider, `IVoiceProvider`. You hand its `MakeAsync` a voice and the words, and
you get one finished sound back, the contract's `SpeechSound`. It's whole or it isn't there at all, so half a sentence
never reaches a speaker.

The voice you hand it is a `VoiceProfile`. It has a short name, such as `leah`, the provider that makes it, and that
provider's own name for it. It says which language the voice speaks, `SpokenLanguage`, today Afrikaans or English. Some
voices hold several speakers, and then a number says which one. Last comes its stand-in, the voice that speaks when this
one can't. That is a whole profile and not a name, so nobody has to look one up. When it speaks is told in part 6.

A profile also answers two questions from the provider's own name for the voice. `SpeaksItsLanguage` says whether the
voice can speak the language it is listed for. It can when its name starts with `af` or `en` and then a `-` or a `_`, as
`af-ZA-WillemNeural` and `en_GB-cori-medium` do. It also can when `IsMultilingual` says yes, for a name with
`Multilingual` in it, since such a voice speaks many languages.

The providers' names are `VoiceProviderName`: Azure, Piper and the pretend one. All three exist.

### 2. When there is no sound

A provider can say no in two ways. Some reasons are known before trying, such as a missing key. `FindWhyOut` gives that
reason, or none when the voice can speak, and it asks no other program and nothing on the web to find out. The other
reasons only show while the sound is being made, and then `MakeAsync` throws a `VoiceFailedException`.

Either way the reason is a `VoiceFailure`, a code with a name for the log. The exception carries it as `Why`. It also has
the web's status when a service refused, and the failure underneath when there was one. It holds no text of ours, and
the code never repeats another program's own words.

A caller who changes his mind calls it off through the cancellation token. He then gets an `OperationCanceledException`,
once everything the provider started has ended.

### 3. The pretend voice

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

### 4. Choosing a voice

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

### 5. Checking the settings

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

### 6. Who speaks when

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

### 7. Azure's voice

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

### 8. Piper's voice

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

## Structure

Everything here is in `Speaking/`, but for the words a person reads, in `Messages/`.

| File | What it is |
|---|---|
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
| `Messages/VoiceSettings/VoiceSettingsMessage.cs` | The words that refuse a setting: the line itself and its eighteen reasons, with their holes in `Holes/` |
| `Messages/VoiceLog/VoiceLogMessage.cs` | The four lines in the log: made, failed, failed with a status, and a Piper that won't go, with the holes of the first three in `Holes/` |

## Configuration

These are the settings it can take. No program reads them yet, so no settings file holds them.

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
`LouisAgent.Abstractions`, for the words that refuse a setting and the lines in the log. .NET's `IValidateOptions` and
`ILogger` come with .NET itself.

## Extending it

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

`tests/Nagwag.Packs.Watch.Tests` holds them, offline. `PretendVoiceTests` holds that a sound lasts 80 ms for each letter,
an accented one counted once. A length of the test's own is kept to the sample, as a quiet 440 Hz tone. A slow
voice isn't done at 1,999 ms and is at 2,000, whether it gives a sound or fails. A failing one says why, with the
service's status. A sound of no samples is a bad sound, said once its time has passed. One called off halfway ends at
once, with the clock standing still. What it was asked is kept in order, a sound called off before it began too, and a
list already read doesn't change. Asked 101 times, it has let the first one go. A voice that is out says why, and that
doesn't count as asking.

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

Three kinds of test are elsewhere. One needs .NET's reader of settings files, which this test project doesn't take.
`VoiceProfilesFileTests`, in `tests/Nagwag.Bench.Cli.Tests`, holds that a file with `luke` and `Luke` on the list is
refused and the voice named, and that one with two different names loads.

Another needs a real socket. `AzureVoiceSocketTests`, in `tests/Nagwag.Devices.Service.IntegrationTests`, asks Azure's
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

## Limits and plans

This pack isn't ready for a program yet. `StandInVoice` is handed the providers by name and doesn't check that they are
all there. So a program that forgot to hand Piper's in would get an exception as soon as Azure failed and the stand-in's
turn came, and no sound.

The tool isn't built either. So nothing yet refuses words with a character that can't be in XML. Until the tool does,
whoever calls `StandInVoice` has to.

The pretend voice makes a tone, so it can't show how a real voice sounds. Azure's voice has only been asked over a fake
and over a socket on this computer. Only a run by hand asks the real Piper, so GitHub's check never hears a real voice,
and `StandInVoice` has had no real sound to give yet. The check of the settings isn't given `PiperModelFiles` yet, so a
wrong speaker or rate doesn't stop the start yet. The rate is looked at before each sentence. What comes next is in
[the work log](../work-log.md).

## Related docs

[Nagwag.Devices.Contract](Nagwag.Devices.Contract.md), which holds `SpeechSound`, and
[Nagwag.Devices.Emulators](Nagwag.Devices.Emulators.md), whose pretend speaker plays one.

---
[Docs index](../README.md) · Related: [Projects](README.md) · [The work log](../work-log.md)
