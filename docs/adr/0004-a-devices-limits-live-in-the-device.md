# 0004. A device's limits live in the device, never in the model

**Status:** Accepted · **Date:** 2026-12-05 · **Recorded:** 2026-12-05 (From the device contract of Rev L, Louis's earlier design files. Accepted by Louis on 5 December 2026: "The model requests; the device enforces.") · **Amended:** 2026-12-07, every call to a device's driver is bounded, on the review of PR #33; 2026-12-08, a part that has lost its position refuses every move, on the boundary review of PR #38; 2026-12-09, the service enforces operational limits and a part's driver protects it from physical damage, in N2.2.1.2.3; 2026-12-20, two exceptions for the Pi bench; 2026-12-21, the lights' heartbeat edge comes only from a completed pass of the safety loop

![0004 at a glance: A limit on what a device may do is checked by code in the device itself, a request past it is refused with its reason, a part's driver protects it from heat and current whoever asked and whatever the service is doing, every call to a device's driver is bounded, and a part that has lost its position refuses every move](diagrams/0004-a-devices-limits-live-in-the-device.svg)

## Context

A spotlight gets hot. A siren may only sound for so long. An eye can only turn so far. A model can be told these limits in its prompt, and it will keep them most of the time. That is not good enough for a part that can overheat or wake a neighbourhood, and a model can also be talked into things by what a camera sees.

The framework's own rule is the same idea: where code can hold a rule better than a prompt, code holds it.

## Decision

Louis, 5 December 2026: "A device must enforce its own physical and operational limits. The AI model may request an action, but the device decides whether that request is valid and safe." And: "A device must never depend on the AI remembering its safety limits."

- **Every physical device enforces its own limits, in its own code.** A limit is a number in the program that drives the hardware, checked every time the hardware is asked to act, whoever asks.
- **The device service enforces operational limits on every request; a part's driver protects it from physical damage.** How long a camera's own alarm may sound, how far the eye may turn and how bright the light is asked to be are checked by the device service on every request. Too much heat or too much current is the business of that part's driver and its protective hardware. That protection holds whether a caller or the camera's own controller asked for the operation, and it never depends on the agent, on the service's health refresh, or on the service still running. A trip is reported through the device's health and diagnostics. Where a protection needs a latch, the driver that owns it keeps the latch and controls its recovery. Clearing a protection only makes the part eligible for a new request; it never restarts the operation by itself. And a protection written in C# is no substitute for an independent physical cutoff: the electrical protection must still work if the device service's process stops. The lights' driver, `InfraredLightsDriver` in `Nagwag.Devices.Drivers`, is the first part built to this rule, and its physical cutoff is proved on the bench in part 7. Louis, 8 December 2026: "The device service enforces operational limits on every request, including limits such as alarm duration, permitted movement and requested brightness. Protection against physical damage to a device part, including excessive temperature and electrical current, is owned by that part's driver and protective hardware. This protection must remain effective regardless of whether the operation was requested by a caller or the controller, and must not depend on the agent, service health refresh or continued service availability. Protection trips are reported through device health and diagnostics. Where protection requires a latch, the owning driver maintains that latch and controls its recovery. Clearing a protection condition makes the part eligible for a new request; it does not automatically restart the operation." And: "putting protection logic in a C# driver is not a substitute for an independent physical cutoff… the electrical protection must still work if the device-service process stops."
- **The siren's board enforces the house siren's limits.** The house siren is not a device's tool: the brain orders it from the siren's board ([record 0014](0014-only-the-sirens-board-switches-the-house-siren.md)). How long it may sound, and how its output is switched, are held by the siren's board in its own code.
- **A pretend device enforces the same limits as the real one.** Otherwise a night that passes on a laptop proves nothing.
- **A request past a limit is refused with its reason.** For a tool, the agent reads the refusal like any other tool result and can try something else.
- **A device protects itself when it is alone.** The spotlight goes dark when its link drops, and its temperature limit cuts in whoever asked.
- **Every call to a device's driver is bounded.** Each driver operation, its health check too, ends within a deadline the device service sets, honours its cancellation, and leaves its part in a state it reports when it times out. A timeout doesn't only stop the caller waiting: the operation itself stops, or the device knows it hasn't and holds back any work that would conflict with it, so a pan that timed out can't still move the head after the service took it as failed. A driver that can't be stopped is recovered or kept apart by a rule of its own. No real driver is wired in, but for the bench exceptions below, and the camera's alarm (N2.2.1.6) relies on no reader, until this is built, as N2.2.1.8. A real driver here means a driver over real hardware: a driver over a pretend part's port, such as the lights' driver over the pretend lights' hardware, may be fitted before, with its own deadline at the start (Louis, 9 December 2026, answer 15 of N2.2.1.2.3: "Skip held part, answer from memory", with this line read so). Louis, 7 December 2026, on the review of PR #33: "This is a cross-cutting device reliability requirement, not merely a detail of N2.2.1.6."
- **A part that has lost its position refuses every move until it knows it again.** A limit is checked against where the part is, so once its driver can't say where that is, every check means nothing. From the move that lost it until the position is known again, the driver refuses every move with that same failure and moves nothing, whoever asks, and the part's health reports it lost. A move the service let in before it marked the part down therefore can't turn a part nobody can place. For the camera's head this is `IAimMount`'s contract, and the pretend camera's tests hold it; the real head is held to it on the bench in part 7. Louis, 8 December 2026, on the boundary review of PR #38: "Rule in the contract", and "yes, add the L1 rule to record 0004".

- **The lights' heartbeat edge is made only by a completed pass of the driver's safety loop, never by a timer, a kernel trigger or anything else that can outlive the loop.** The lights' board has a watchdog that drops the lights unless heartbeat edges keep arriving, and the hardware can't tell where an edge came from. An edge made by anything that can outlive the loop would keep the lights lit after the service hangs, so the protection that must hold "whether or not the service runs" would not. (Approved by Louis on 21 December 2026, "yes to the 0004 rule".)

## Exceptions

Two exceptions to the line that no real driver is wired in before N2.2.1.8, each approved by Louis on 20 December 2026 and ending when N2.2.1.8 lands.

- (approved 20 December 2026, "yes to both") "Until N2.2.1.8 is built, the real camera may be wired into the device service on the Pi bench alone, for N7.1, N7.2 and N7.3: each still (`rpicam-still`) and each live view (`rpicam-vid`) runs as a child process whose call the service bounds by its own deadline, ends on cancellation, and is reaped before the camera is freed; a process that can't be reaped is a camera module fault; and the camera's alarm relies on no reader. The exception ends when N2.2.1.8 lands, and covers no other part."
- (approved 20 December 2026, "yes to the 0004 exception") "Until N2.2.1.8 is built, the PIR's and the radar's drivers may be wired into the device service on the Pi bench alone, for N7.5: each reads its sensor's output line through a call the service bounds by its own deadline and ends on cancellation; a read that can't complete is a fault of that sensor; and the camera's alarm relies on no reader. The exception ends when N2.2.1.8 lands, and covers no other part."

## What it costs

A limit that should change needs a new build of the program that drives that hardware, the device service for a camera or a light and the siren's board's program for the house siren, and not a new sentence in a prompt. That is the point: nobody changes it by accident, and no picture of a sign can.

The bench exceptions cost a Pi bench that runs real hardware before N2.2.1.8's supervision is built, so until it lands only the call's own deadline and its reaping stand between a stuck process or read and the device service.

Every limit is written twice, once for the real device and once for its pretend twin, and the two have to be kept the same.

## Links

- [The framework's ADR 0080, a tool when it improves the prompt](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0080-a-tool-when-it-improves-the-prompt.md)
- [The plan, *The device tools and their emulators*](../plans/nagwag-plan.md#the-device-tools-and-their-emulators)
- [Record 0017](0017-the-camera-keeps-its-own-operating-state.md), the camera's own operating state apart from the farm's safety state

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
