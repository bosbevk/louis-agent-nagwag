# Nagwag.Devices.Emulators

> **Explanation.** How the pretend devices stand in for the hardware, and where to look in them. **Elsewhere:** the
> interface they keep is [Nagwag.Devices.Contract](Nagwag.Devices.Contract.md), and the program that serves them is
> [Nagwag.Devices.Service](Nagwag.Devices.Service.md).

![Nagwag.Devices.Emulators at a glance: the pretend camera turns at once, refuses past its own reach, and stays put for a caller that gave up](diagrams/Nagwag.Devices.Emulators.svg)

It's a library. It references only the contract, and the device service references it.

## Purpose

Every device tool in Nagwag has a pretend twin, built first. That's one of Nagwag's three standing rules,
[decision record 0001](../adr/0001-three-standing-rules.md). The pretend twin keeps the same contract as the real
device, with no hardware behind it. So a tool and its tests are proved on a laptop before a board or a motor is
bought. The same tests later run on the real one.

Today the library holds one pretend device, the pretend camera. The story below follows one pan of it, then the
table after it is the place to look things up.

## How it works

![One pan of the pretend camera: a token already cancelled gives no turn, an angle past its reach is refused, and any other angle is faced at once](diagrams/Nagwag.Devices.Emulators-flow.svg)

### 1. A camera with no motor

`PretendCamera` keeps the contract's `ICameraPan`. It starts straight ahead, at 0 degrees, and keeps the angle it
faces in memory. When you ask it to turn, it faces the new angle at once: no motor, no travel time.

Martin Fowler calls this a fake in [Mocks Aren't Stubs](https://martinfowler.com/articles/mocksArentStubs.html): a
working object that takes a shortcut. Here the shortcut is an angle in memory instead of a motor. It isn't a
mock, set up with the calls it expects. It really works, so the device service's tool can be run through it.

### 2. It refuses past its own reach

The pretend camera's reach is -35 to 35 degrees, a `PanLimits` it states as `Reach`. Asked for an angle past it, it
refuses on its own, with an `ArgumentOutOfRangeException`, and stays where it was. It doesn't matter what was checked
before it was asked.

That's [decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md): a device's limits live in the
device, and a pretend device enforces the same limits as the real one. The device service also reads this reach when
it starts, to make sure its own range never reaches past it.

### 3. A caller that has already given up

`PanToAsync` takes a cancellation token. If the token is already cancelled when the pan arrives, the camera doesn't
turn: it returns a cancelled task and stays where it is. Because it turns at once, there's no turn in progress to
stop part of the way. A pan cancelled mid-turn is tested in the device service instead. Its tests use a camera
of their own, which stays mid-turn until the test lets it go.

## Structure

This is the place to look things up.

![Nagwag.Devices.Emulators, its types: PretendCamera keeps ICameraPan, and its reach is a PanLimits](diagrams/Nagwag.Devices.Emulators-classes.svg)

| File | What it is |
|---|---|
| `Camera/PretendCamera.cs` | A camera with no hardware: starts at 0, turns at once, reach -35 to 35, no turn for a token already cancelled |

## Configuration

It has no settings and takes no package of its own. It references `Nagwag.Devices.Contract`.

## Extending it

A new pretend device keeps the contract's interface for its kind, and refuses what its real twin would refuse. It's
built before the real device's driver, and its tests are written against the contract, so the same tests can run on
the real one.

## Tests

`tests/Nagwag.Devices.Emulators.Tests` runs them, with `dotnet test tests/Nagwag.Devices.Emulators.Tests`.
`PretendCameraTests` holds that a new camera faces straight ahead, and that turned to 30 or -35 it faces that angle.
It also holds two refusals, where the call throws and the camera doesn't move: a pan already cancelled, and a pan to
36 or -400.

## Limits and plans

It holds only the pretend camera, and it turns at once, so nothing here takes time to move. What comes next is in
[the work log](../work-log.md).

## Related docs

[Nagwag.Devices.Contract](Nagwag.Devices.Contract.md), the interface it keeps;
[Nagwag.Devices.Service](Nagwag.Devices.Service.md), the program that serves it;
[decision record 0001](../adr/0001-three-standing-rules.md), the pretend twin built first;
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md), a device's limits.

---
[Docs index](../README.md) · Related: [Projects](README.md) · [The work log](../work-log.md)
