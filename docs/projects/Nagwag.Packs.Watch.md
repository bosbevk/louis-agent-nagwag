# Nagwag.Packs.Watch

> **Explanation.** How the watch pack works, and where to look in it. **Elsewhere:** why speech is made here and not on
> the Eye is in [decision record 0021](../adr/0021-speech-is-made-on-the-main-computer.md), and where the pack sits among
> Nagwag's projects is in [the building block view](../architecture/05-building-block-view.md).

![Nagwag.Packs.Watch at a glance: a library with no tool yet, holding what a voice provider is, a voice's profile, why a voice makes no sound, and the pretend voice](diagrams/Nagwag.Packs.Watch.svg)

A pack is the framework's word for a set of tools an agent is built with. This one is for the tools that are Nagwag's own.
It's a library. It takes the devices' contract and two of the framework's packages, and nothing else of Nagwag's.

## Purpose

Nagwag has to say something aloud: a greeting, a warning, an answer. The Eye has the speaker, but it hangs outside, where
it can be stolen, and a good voice may need a key. So the sound is made on the main computer, and this pack is where that
happens.

Only the first piece of it is here: what a voice is to the rest of the code, and a pretend one to test with. There is no
real voice, no tool the agent can call, and nothing uses the pack yet but its tests. The story below tells how a sentence
is asked for, how a voice says it can't, and what the pretend one does. The table after it is the place to look things up.

*Decided in:* [decision record 0021](../adr/0021-speech-is-made-on-the-main-computer.md).

## How it works

### 1. Asking for a sentence

![Nagwag.Packs.Watch's types: PretendVoice implements IVoiceProvider, which takes a VoiceProfile, gives the contract's SpeechSound and throws VoiceFailedException with its VoiceFailure; a profile names its VoiceProviderName and its SpokenLanguage](diagrams/Nagwag.Packs.Watch-classes.svg)

Whoever makes a voice's sound is a voice provider, `IVoiceProvider`. You hand its `MakeAsync` a voice and the words, and
you get one finished sound back, the contract's `SpeechSound`. It's whole or it isn't there at all, so half a sentence
never reaches a speaker.

The voice you hand it is a `VoiceProfile`. It has a short name, such as `leah`, the provider that makes it, and that
provider's own name for it. It says which language the voice speaks, `SpokenLanguage`, today Afrikaans or English. Some
voices hold several speakers, and then a number says which one. Last comes its stand-in, the voice that speaks when this
one can't. That is a whole profile and not a name, so nobody has to look one up. The profile only holds these things:
nothing checks them yet, and nothing turns to a stand-in yet.

The providers' names are `VoiceProviderName`: Azure, Piper and the pretend one. Only the pretend one exists.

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

It keeps everything it was asked for in `Asked`, in order: the voice and the words. A sound that failed or was called off
is there too, even one called off before it began. So a test can see that a voice that should have been left alone was
asked after all. `FindWhyOut` isn't asking for a sound, and isn't in the list.

## Structure

Everything here is in `Speaking/`.

| File | What it is |
|---|---|
| `Speaking/SpokenLanguage.cs` | The languages Nagwag speaks: `afrikaans` and `english` |
| `Speaking/Voices/IVoiceProvider.cs` | What every provider keeps: `FindWhyOut(profile)` and `MakeAsync(profile, words, cancellationToken)` |
| `Speaking/Voices/VoiceProviderName.cs` | Who makes a voice's sound: `azure`, `piper` or `pretend` |
| `Speaking/Voices/Profiles/VoiceProfile.cs` | One voice: its name, provider, the provider's name for it, language, speaker and stand-in |
| `Speaking/Voices/Failures/VoiceFailure.cs` | Why a voice made no sound, eleven codes, each with its name for the log |
| `Speaking/Voices/Failures/VoiceFailedException.cs` | A sound that couldn't be made: `Why`, `StatusCode`, and the failure underneath |
| `Speaking/Voices/Pretend/PretendVoice.cs` | The pretend voice: a tone, what a test can set, and `Asked`, each an `AskedVoice` |

## Configuration

It has no settings yet. It takes two of the framework's released packages: `LouisAgent.Choices`, for the names its enums
travel by, and `LouisAgent.Abstractions`, which nothing in it uses yet.

## Extending it

A new provider keeps `IVoiceProvider`, in a folder of its own beside `Pretend/`, and gets its name in `VoiceProviderName`.
Nothing but a `VoiceFailedException` or an `OperationCanceledException` may leave its `MakeAsync`. A folder in `Voices/`
never uses one that already uses it: each provider's folder uses `Profiles/` and `Failures/`, and `Profiles/` uses
neither. `SiblingFoldersTests`, in `tests/Nagwag.Rules.Tests`, holds that no two of them form a circle.

## Tests

`tests/Nagwag.Packs.Watch.Tests` holds them, offline. `PretendVoiceTests` holds that a sound lasts 80 ms for each letter,
an accented one counted once. A length of the test's own is kept to the sample, as a quiet 440 Hz tone. A slow
voice isn't done at 1,999 ms and is at 2,000, whether it gives a sound or fails. A failing one says why, with the
service's status. A sound of no samples is a bad sound, said once its time has passed. One called off halfway ends at
once, with the clock standing still. What it was asked is kept in order, a sound called off before it began too, and a
list already read doesn't change. A voice that is out says why, and that doesn't count as asking.

`VoiceFailureTests` holds the name each of the eleven reasons has for the log, written out, and that there are no others.

## Limits and plans

The pretend voice makes a tone, so it can't show how a real voice sounds. The Azure and Piper voices, the stand-in's
rules and the tool aren't built. What comes next is in [the work log](../work-log.md).

## Related docs

[Nagwag.Devices.Contract](Nagwag.Devices.Contract.md), which holds `SpeechSound`, and
[Nagwag.Devices.Emulators](Nagwag.Devices.Emulators.md), whose pretend speaker plays one.

---
[Docs index](../README.md) · Related: [Projects](README.md) · [The work log](../work-log.md)
