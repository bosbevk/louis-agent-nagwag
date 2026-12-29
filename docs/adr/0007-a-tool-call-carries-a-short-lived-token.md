# 0007. A tool call carries a short-lived token from a token server in the brain

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (Louis's pick 13 of 5 December 2026, after an outside review) · **Amended:** 2026-12-20, 2026-12-21, a token says who is calling (Louis, 21 December 2026, "yes to all five", the record words as one set), 2026-12-22, a second exception, for a developer's machine and the tests, 2026-12-24, in the bench exception Louis's PC counts as his laptop (Louis, 24 December 2026, "yes to all"), 2026-12-29, in the bench exception the chat may open the line to the Eye by itself, and an icon may start the Eye's program (Louis, 29 December 2026, "yes")

![0007 at a glance: Every call to a device carries a short-lived token that a token server in the brain gives out, which is MCP's own way](diagrams/0007-a-tool-call-carries-a-short-lived-token.svg)

## Context

A camera's MCP server sits on the farm's Wi-Fi. Anyone on that Wi-Fi who could call its tools could aim the eye, sound its alarm or read its pictures. So a device has to know who is calling.

MCP has its own answer for an HTTP server: OAuth, a standard way to hand a caller a token that proves what it may do, with that token on every call.

## Decision

- **A token server runs in the brain.** It gives out tokens that last a short time.
- **Every call to a device carries one.** The framework's client fetches and sends it, and the device service checks it before a tool runs.
- **A token says who is calling, Louis or the AI, and the AI's never says Louis.** Louis, 21 December 2026: "then we must make the camera know it is me", "or the ai". Not built yet: the token server and the caller in its tokens arrive with N2.4, and the exceptions below apply until then.
- **A backup unit needs the token server too.** Whatever can take over the brain's work must be able to give out tokens.
- **Events are a separate matter.** MQTT is outside MCP's rules, and [record 0008](0008-a-device-proves-itself-with-its-own-name-and-key.md) answers it.

## Exceptions

Approved by Louis on 20 December 2026, "yes to both": "Until N2.4 is built, the device service on the Pi bench may answer tool calls, resource reads and the live view without a token, only on loopback: a client on the Pi, or an MCP client such as Claude Code on Louis's laptop through an SSH tunnel he opens bound to localhost. No address beyond loopback is opened, and the exception ends when N2.4 lands." Approved by Louis on 24 December 2026, "yes to all": "In the bench exception, Louis's PC counts as his laptop. This ends with that exception." Approved by Louis on 29 December 2026, "yes": "The chat may open the line to the Eye by itself, over ssh with Louis's own key, and closes only the one it opened. When an icon is opened and the Eye doesn't answer, it may start the Eye's own program over that login, once, and nothing else there. It never accepts an unknown Eye's key and never asks for a password." This belongs to the bench exception and ends with it, when N2.4 lands. The chat has opened and kept its own line since 28 December 2026 (`src/Nagwag.Bench.Cli/Reaching`), so before this yes. Starting the Eye's program isn't built yet.

Approved by Louis on 22 December 2026, "Yes, these words (Recommended)": "Until N2.4 is built, a device service may also answer tool calls and resource reads without a token on a developer's machine, or in the tests there and on GitHub, while none of its drivers runs over real hardware and its event flow reaches no siren's board, only on loopback. No address beyond loopback is opened, and this exception ends when N2.4 lands, with the one above."

## What it costs

The token server is a new package, put to Louis when part 1 is planned.

A device needs a clock that is roughly right to judge a token's age.

The bench exception costs a device service that answers with no token until N2.4 lands, kept safe only by listening on loopback alone.

Letting the chat open the line has a cost too. A program on Louis's computer can now reach the Eye without his opening the line first, and later start the Eye's program.

The second exception costs the same on a developer's machine and in the tests: until N2.4 lands, any program on that machine can call such a service. Today that call reaches no siren's board, since the service's program composes only the pretend event flow. Nothing in the code checks that a service on a developer's machine has no real driver, so that condition rests on whoever starts it.

With the brain down no new token is given out, so tools stop. That is why arming never goes through a tool call ([record 0011](0011-arming-never-needs-the-main-board.md)). [Record 0014](0014-only-the-sirens-board-switches-the-house-siren.md) keeps the house siren out of tool calls too.

## Links

- [The MCP specification](https://modelcontextprotocol.io/specification/), whose chapter on authorization this follows
- [The plan, *Two kinds of traffic, two patterns*](../plans/nagwag-plan.md#two-kinds-of-traffic-two-patterns)

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
