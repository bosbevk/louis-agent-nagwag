# 0016. Camera captures are returned by reference, not inline

**Status:** Accepted · **Date:** 2026-12-06 · **Recorded:** 2026-12-06 (Louis, closing N2.2.1: "This is no longer just an implementation detail. It establishes how Nagwag's camera, Brain and MCP resource reader exchange image data. Both N2.4 and N2.5 depend on it.") · **Amended:** 2026-12-20, 2026-12-24, 2026-12-28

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
- **A question on the bench may send one picture to the AI model Louis chose.** When Louis asks what the camera sees, or asks for a photo, that one new picture is given to the AI model Louis chose in a call of its own, which has no tools, and the chat's own AI gets only its answer. It is on by default. Only Louis can turn it off, no tool of ours can change it, and the program says at its start which model it is and where it runs.
- **A photo the Eye took because somebody moved is given by itself to the AI model Louis chose, and the chat says what it shows.** It is on by default, and only Louis can turn it off.
- For one movement, the AI that keeps watch may have up to seven looks: at the photo, at parts cut from it, and at new closer photos it asks for. Each goes to the AI model Louis chose in a call of its own that has no tools. Our code counts them. A closer look only adds reasons to wake. A few fixed words about the people seen earlier in the same chat may go with a photo: man, woman, child or person, and what they wore and carried. Never a name, and never anything about a face.

*Amended 2026-12-24 (Louis, 24 December 2026: "yes and yes", then "yes go" for the wording):* the question on the bench came in, to Claude alone, and off until Louis turned it on.

*Amended 2026-12-28 (Louis, 28 December 2026, "yes change it it is not true" of the record saying Claude, and "IT MUST ALWAYS BE ON"):* the picture goes to the AI model Louis chose, both are on until he turns them off, and a photo taken because somebody moved came in.

*Amended 2026-12-28 (Louis, 28 December 2026, "that is smart", shown both texts and asked for a yes):* a photo Louis asks for went in beside the question, and the seven looks and the words about people seen earlier came in.

## What it costs

A caller that does want the picture makes a second request, and reading it still moves its bytes. A reference goes stale: today a picture is gone after ten minutes, or once twenty newer pictures or 16 MiB push it out, and a late read is answered as not found. Every device that takes pictures needs a store and a resource of its own, and every reader must follow a link instead of finding the image in the answer.

## Links

- [Record 0002](0002-tools-over-mcp-events-over-mqtt.md), tools travel over MCP, and [record 0007](0007-a-tool-call-carries-a-short-lived-token.md), the token on every call
- [Record 0017](0017-the-camera-keeps-its-own-operating-state.md), the camera's operating state, where the state gate a live view passes lives
- [The device service](../projects/Nagwag.Devices.Service.md), how the capture, the frame store and the frame resource work today
- [N2.2.1's write-up](../learning/N2.2.1-the-cameras-night-tools.md), where it was first built
- [N1.9.2's write-up](../learning/N1.9.2-what-do-you-see.md), the bench question that sends one picture to Claude
- MCP, [Tools](https://modelcontextprotocol.io/specification/2025-11-25/server/tools), a tool result's `resource_link`, and [Resources](https://modelcontextprotocol.io/specification/2025-11-25/server/resources), `resources/read`

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
