# 0021. Speech is made on the main computer and sent as finished sound

**Status:** Accepted · **Date:** 2026-12-23 · **Recorded:** 2026-12-23 (Louis, on N1.6's plan: "yes, write the decision record with those words")

![0021 at a glance: speech is made on the main computer and sent as finished sound, a voice provider's key stays there, whatever plays the sound holds its own limits, Louis chooses the voices, and a device's own alarm sound isn't covered](diagrams/0021-speech-is-made-on-the-main-computer.svg)

## Context

The Eye hangs outside, where it can be stolen, and a good voice comes from a provider that may ask for a key. Louis wants two of them: "I want a Azure and Piper provider". So something had to say where speech is made, and what travels to the Eye.

Three ways were weighed. The Eye could make its own voice, and would then see every word. But Azure's key would hang outside, and by the embedded engineer's sum Piper is too slow there, which leaves a robotic voice. The finished sound could travel with its words, for the Eye's log, but the Eye still couldn't tell whether the two match. The pick was to send finished sound, and to limit it where it is played.

## Decision

The words are the software architect's, and Louis said yes to them:

> Nagwag's speech is made on the main computer, the one that runs the brain, and is sent as finished sound to whatever plays it. A voice provider's key stays on the main computer, and is never on a camera. Whatever plays the sound holds its own limits on it, whoever sent it. Louis chooses the voice for each language and its stand-in, and the AI chooses neither. A device's own alarm sound isn't speech, and this record doesn't cover it.

Not built yet: today the Eye takes words, and its speaker is pretend. It limits those words to 200 characters, cuts speech off after 15 seconds, rests for 5 seconds and plays at volume 70. N1.6 builds the voices, their stand-ins and the making of the sound. N1.7 has the Eye take sound instead of words, and lets Louis choose a voice in the chat.

## What it costs

Once N1.7 has the Eye take sound, it can't tell what is said. It can't check the words, the language, or whether the sound is speech at all. So, until N2.4's tokens ([record 0007](0007-a-tool-call-carries-a-short-lived-token.md)), another program on the main computer could play any sound within the Eye's limits. Louis was told this before saying yes. Louis asked "can the mcp not accept a voice file from the brain?", and heard that this is what the plan builds, and that the Eye then can't tell what is said.

Sending words will then no longer be enough to make the Eye speak: a caller will have to make the sound first. A camera that can't reach the main computer has nothing new to say. A provider on the internet, such as Azure, receives the words it turns into sound.

## Links

- [Record 0004](0004-a-devices-limits-live-in-the-device.md), a device's limits live in the device
- [Record 0007](0007-a-tool-call-carries-a-short-lived-token.md), who may call a device
- [Record 0017](0017-the-camera-keeps-its-own-operating-state.md), the states in which the camera may speak
- [Record 0018](0018-raw-audio-never-leaves-the-camera-by-default.md), sound going the other way
- [N1.6's plan](https://github.com/bosbevk/louis-planning/blob/main/nagwag/docs/N1.6-the-eyes-voices.md), the options and what is built when

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
