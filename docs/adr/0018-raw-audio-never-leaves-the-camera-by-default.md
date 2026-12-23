# 0018. Raw audio never leaves the camera by default

**Status:** Accepted · **Date:** 2026-12-07 · **Recorded:** 2026-12-07 (Louis, approving N2.2.1's plan: "I approve raw audio staying on the camera by default, bounded listening windows, physical mute taking priority over software, and explicit retention consent before raw audio can leave the device. This is a good privacy boundary. It does not claim that the product is automatically legally compliant.")

![0018 at a glance: the device service owns every listening window and its sound, a window is bounded and only speech ending commits it, only events and transcripts leave the camera, the physical mute overrides every request, and the microphone, voice detector and transcriber are separate contracts](diagrams/0018-raw-audio-never-leaves-the-camera-by-default.svg)

## Context

The camera has two microphones, so it can hear a visitor answer and it can hear people who are not talking to it. Rev L asks that listening be local, bounded and stoppable with a physical mute. The plan's note on the interception Act makes sound a legal risk as well as a private one: listening to people who are talking to each other is the hard case, and it wants a lawyer's eye before the pilot.

The camera's engines for voice detection and speech to text are not chosen yet, and whether any fits a Pi Zero 2 WH's 512 MB beside the device service is only known once it is measured. Whatever engine wins, the line between what stays on the camera and what leaves it must not move with it.

## Decision

- **The device service owns every listening window and its sound.** A window is bounded in code, one at a time.
- **Only "speech ended" commits a window**, and only a committed window is transcribed. Every other close clears its sound with no partial transcript: no speech before the wait runs out, the window reaching its longest time, a cancellation, a stop, a state change and the mute.
- **What leaves the camera is voice events and transcripts, never sound.** Sending sound off the camera needs a retention setting Louis turns on, and its own record.
- **The physical mute overrides every software request.** While it is on, a listen is refused, and a window open when it flips closes at once with its sound cleared. The speaker and the camera's alarm keep working.
- **The microphone, the voice detector and the transcriber are separate contracts**, each with its pretend twin, so an engine can be replaced without touching the tools.

This is a privacy boundary in the design. It does not claim that the product is legally compliant on its own.

## What it costs

Transcription runs on a 512 MB board, so an engine that doesn't fit means a smaller engine or a later change of this record, never quietly sending sound away. Nothing can be listened to again afterwards, so a transcript that was wrong can't be checked against what was said. A sentence cut off by the window's longest time is lost rather than half kept.

## Links

- [Record 0004](0004-a-devices-limits-live-in-the-device.md), a device's limits live in the device, and [record 0016](0016-camera-captures-are-returned-by-reference.md), what a camera hands over and how
- [Record 0021](0021-speech-is-made-on-the-main-computer.md), speech going the other way, made on the main computer
- [The plan, *Microphones*](../plans/nagwag-plan.md#microphones)
- [N2.2.1's plan](../plans/N2.2.1-the-complete-camera.md), the microphone, the mute and the hardware gates
- Rev L, [`design/rev-l/nagwag-camera-design-rev-l.html` at `f7039ac`](https://github.com/bosbevk/louis-agent-nagwag/blob/f7039acd7ef4eb23aebc849889c3151a8842dd29/design/rev-l/nagwag-camera-design-rev-l.html), its audio privacy boundary

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
