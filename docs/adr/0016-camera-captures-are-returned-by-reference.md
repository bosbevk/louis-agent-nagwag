# 0016. Camera captures are returned by reference, not inline

**Status:** Accepted · **Date:** 2026-12-06 · **Recorded:** 2026-12-06 (Louis, closing N2.2.1: "This is no longer just an implementation detail. It establishes how Nagwag's camera, Brain and MCP resource reader exchange image data. Both N2.4 and N2.5 depend on it.") · **Amended:** 2026-12-20, 2026-12-24, 2026-12-28, 2026-12-29, 2026-12-31, 2027-01-01

![0016 at a glance: a capture tool answers a nagwag:// reference, the picture is read through resources/read, the address grants nothing, and pictures are held in bounded memory](diagrams/0016-camera-captures-are-returned-by-reference.svg)

## Context

A picture is the heaviest thing a device tool can hand back. If `camera_capture_frame` answered with the JPEG inside its result, every capture would put the whole image in front of whoever called it, the agent's conversation included, whether or not anyone needed to look. The night's first turn often only needs to know that a picture exists, and the reading tool of N2.5 is the one that looks.

MCP gives a tool result a second way to point at data: a `resource_link`, which names a resource the caller may then read with `resources/read`. N2.2.1 built the camera's capture that way, with the device's own `nagwag://camera/{deviceId}/frames/{captureId}` address, a store of pictures in memory and a resource that answers only an address that rebuilds to itself. Two later parts lean on that shape: N2.4 puts a token check on every call to a device, and N2.5 reads a picture into a typed record. Each must build on the same rule rather than make it again from a plan that will be deleted.

Louis, 6 December 2026, on why the brain gains from it: the brain "can decide whether it actually needs to inspect a picture. It doesn't automatically pay the image-transfer cost every time a camera tool captures something. Reading the image still transfers its content, of course."

## Decision

- **A capture tool returns a resource reference**, using the device's own `nagwag://` address.
- **The picture's bytes are retrieved through MCP's `resources/read`**, and are never embedded in the capture tool's own answer.
- **The resource address identifies a picture. It is not a credential and grants nothing**: knowing an address is no permission to read it.
- **Captured pictures are held in bounded memory**, with rules for how long each is kept and which goes first when the store is full.
- **Authentication and authorisation apply to `resources/read` exactly as they apply to tool calls.** The token check of [record 0007](0007-a-tool-call-carries-a-short-lived-token.md) guards a read too.
- **N2.5 defines the longer-term policy** for keeping pictures and for reading them into records.
- **A live view is never kept, linked or logged, and it passes the same state gate** (Louis: "take all recommendations", 20 December 2026).
- Photos the Eye takes, by itself while the watching is on or because Louis asked, may go to the AI model Louis chose for the Looking agent: one or several together, earlier ones from the same chat beside new ones, whole or as close-ups, with the story so far and what he kept of the last days, as often as the AI needs to tell what somebody is doing and whether it looks like the same person. Each time in a call of its own that has no tools. It goes by clothes, build and what they carry, is told never to go by the face, and never says who somebody is. Looking more only adds reasons to wake. A kept photo of an earlier day may go to the Looking agent again when Louis asks about it. When Louis turns photos off, none go, and only Louis can turn them on or off. The app sets no limit on money or on the number of looks. Louis sets that on his API account.
- On the computer the watch runs on, RF-DETR, a program that only finds where people, animals and things are, may look at the same photos. It sends no photo anywhere and keeps none. On the graphics card, Microsoft's parts may send Microsoft facts about the program and the card, and what can be switched off is off. When Louis turns photos off it gets none. An animal that RF-DETR finds at the same place for a minute is part of the view and doesn't count until it moves; one that arrives or moves counts, and a person always counts.
- **It is on by default.** No tool of ours can change it, and the program says at its start which model it is and where it runs.
- The chat's own AI gets the answer, and it may look up the words and the simple drawing kept with an event, never the photo. Never a name, and never who somebody is by their face. It may hear that somebody wears glasses or has the face covered.
- While a watch runs, its photos go to Louis's PC as they come. The brain stores each one on the PC's disk the moment it comes in, before any agent looks at it, in a folder only Louis's account can open. Louis sets how long they stay and how much room they may take, and the oldest go first. The Eye keeps them in its own memory only so that none is lost on the way, at most 12 MiB and never longer than ten minutes. None is written to the Eye's card. Photos Louis asks for in the chat are kept in the same folder, under the same limits. When Louis turns on 'only people, cars and animals', a photo in which neither RF-DETR nor the Looking agent found a person, an animal or a moving car goes to a separate folder after both have looked, and is deleted after one day. A photo that was not checked, or that Louis asked for, stays.

Reading each picture alone for "an animal" in an armed area stays as [record 0006](0006-what-nagwag-may-do-alone.md) has it.

*Amended 2026-12-24 (Louis, 24 December 2026: "yes and yes", then "yes go" for the wording):* the question on the bench came in, to Claude alone, and off until Louis turned it on.

*Amended 2026-12-28 (Louis, 28 December 2026, "yes change it it is not true" of the record saying Claude, and "IT MUST ALWAYS BE ON"):* the picture goes to the AI model Louis chose, both are on until he turns them off, and a photo taken because somebody moved came in.

*Amended 2026-12-28 (Louis, 28 December 2026, "that is smart", shown both texts and asked for a yes):* a photo Louis asks for went in beside the question, and the seven looks and the words about people seen earlier came in.

*Amended 2026-12-29 (Louis, 29 December 2026, "finish the fucking features", to the PC's question "May I put this rule in, so they can build the burst, the zoom and the findings on it?", with the rule shown word for word):* the rule for photos took the place of the question on the bench, the photo taken because somebody moved and the seven looks.

*Amended 2026-12-31 (Louis, 31 December 2026, "yes to both", shown the sentence word for word):* the app's own limit on money and on the number of looks went out, and the limit is the one on his API account.

*Amended 2026-12-31 (Louis, 31 December 2026, "yes to both"):* the photos the Eye takes may go to the AI model Louis chose for the Looking agent, where the rule said the AI model Louis chose.

*Amended 2026-12-31 (Louis, 31 December 2026, "yes to both", with the words shown to him as they stand):* a watch's photos came in. The Eye's half is built and off by default, and the PC stores each photo as it comes in.

*Amended 2026-12-31 (Louis, 31 December 2026, "yes", shown the sentence word for word):* the photos Louis asks for in the chat came in.

*Amended 2026-12-31 (Louis, 31 December 2026, "yes change the record and build it"):* the brain stores each photo of a watch the moment it comes in, before any agent looks at it, where the rule said the moment it passes it to the Looking agent.

*Amended 2026-12-31 (Louis, 31 December 2026, "yes to both"):* RF-DETR, which looks at the same photos on the watch's own computer, came in.

*Amended 2027-01-01 (Louis, 1 January 2027, "yes to all", shown the sentence word for word):* the chat's own AI may hear that somebody wears glasses or has the face covered, where the rule said never anything about a face.

*Amended 2027-01-01 (Louis, 1 January 2027, "yes", shown the sentence word for word):* a kept photo of an earlier day came in, where the rule had only those from the same chat. It isn't built yet.

*Amended 2027-01-01 (Louis, 1 January 2027, "yes build it and add the sentence"):* an animal that stays at one place came in as part of the view.

*Amended 2027-01-01 (Louis, 1 January 2027, "yes to both", shown the sentence word for word):* RF-DETR sends no photo anywhere, and what Microsoft's parts may send on the graphics card came in, where the rule said it sends nothing anywhere.

*Amended 2027-01-01 (Louis, 1 January 2027, having approved the two sentences word for word):* with 'only people, cars and animals' on, a photo with nothing on it goes after one day.

## What it costs

A caller that does want the picture makes a second request, and reading it still moves its bytes. A reference goes stale: today a picture is gone after ten minutes, or once twenty newer pictures or 16 MiB push it out, and a late read is answered as not found. Every device that takes pictures needs a store and a resource of its own, and every reader must follow a link instead of finding the image in the answer.

## Links

- [Record 0002](0002-tools-over-mcp-events-over-mqtt.md), tools travel over MCP, and [record 0007](0007-a-tool-call-carries-a-short-lived-token.md), the token on every call
- [Record 0017](0017-the-camera-keeps-its-own-operating-state.md), the camera's operating state, where the state gate a live view passes lives
- [The device service](../projects/Nagwag.Devices.Service.md), how the capture, the frame store and the frame resource work today
- [N2.2.1's write-up](../learning/N2.2.1-the-cameras-night-tools.md), where it was first built
- [N1.9.2's write-up](../learning/N1.9.2-what-do-you-see.md), where the bench question first sent one picture to Claude
- MCP, [Tools](https://modelcontextprotocol.io/specification/2025-11-25/server/tools), a tool result's `resource_link`, and [Resources](https://modelcontextprotocol.io/specification/2025-11-25/server/resources), `resources/read`

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
