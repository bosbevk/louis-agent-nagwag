# Nagwag.Devices.Contract

> **Explanation.** What every device, the device service and the tests agree on, and where to look in it.
> **Elsewhere:** how a tool is served is [Nagwag.Devices.Service](Nagwag.Devices.Service.md), and the pretend camera
> that keeps this contract is [Nagwag.Devices.Emulators](Nagwag.Devices.Emulators.md).

![Nagwag.Devices.Contract at a glance: a tool's name, a range of angles and a camera that turns, on the framework's wire names](diagrams/Nagwag.Devices.Contract.svg)

It's a contracts library. It holds no behaviour of a device, only what the devices and their callers share, and it
references nothing of Nagwag's. So a device, the brain and a test can each take it alone.

## Purpose

When two programs talk about a camera, they have to agree on the words. What is the tool called? How far may the
camera turn? What can you ask a camera to do? This library answers those three questions once, in C#, so nobody
answers them twice and gets them different.

Today it holds what the first tool needs: the tool's name, a range of angles, and the interface a camera that turns
keeps. The story below takes them in that order, and the table after it is the place to look things up.

## How it works

### 1. A tool's name, written once

A tool travels between programs by its name, as text. If the device spelled it one way and the brain another, the
call would miss. So each tool is a member of the enum `DeviceTool`, marked with the name it travels by.
`CameraSetPan` travels as `camera_set_pan`.

The mark is the framework's `[WireName]`, from its `LouisAgent.Choices` package. Code reads the name from the enum,
never from a string of its own. So the device service, the brain and the tests all take it from here. That a name
used more than once is an enum is [the framework's ADR 0043](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0043-repeated-names-are-enums.md).

A tool's name must also suit every place it travels. MCP and each model provider set their own rules for a name. The
tests hold every member of `DeviceTool` to the strictest of them, the framework's rule: 1 to 64 letters, digits,
underscores or hyphens. So a tool added later is checked the moment it's named.

### 2. A range of angles that answers for itself

A camera may face only so far left and right. `PanLimits` is that range, in whole degrees from straight ahead,
negative to the left. It holds `MinDegrees` and `MaxDegrees`, and you ask it `Allows(degrees)` before a camera is
told to face an angle. Both ends count as allowed.

A range whose lowest angle is above its highest can't be made: the constructor refuses it, naming `MinDegrees`. A
range of one angle, the same at both ends, can.

The range is a record because it's a value, and the question is asked of it rather than worked out by each caller.
Those are [the framework's ADR 0040](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md)
and [the framework's ADR 0123](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md).

### 3. A camera that turns

`ICameraPan` is what a camera that turns left and right offers: the pretend one now, and later the real one's driver.
It tells you `Degrees`, the angle it faces, where 0 is straight ahead and negative is left. It tells you `Reach`, how
far it can turn at all, as a `PanLimits`. And `PanToAsync` turns it to face an angle.

`PanToAsync` takes a cancellation token, and you await it. A real camera takes time to turn, so the caller waits.
However the pan ends, turned, refused or cancelled, it ends only once the motor has stopped and `Degrees` says where
it stopped. That matters because the device service lets the next pan in as soon as this one ends: a driver that
reported a cancellation while its motor still moved would let two turns overlap. A camera refuses to turn past its
own reach itself, whoever asks. The device service asks its own range before it asks
the camera. When it starts, it checks that range against the camera's reach, so it never widens what the camera can
do. That a device's limits live in the device is
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md).

## Structure

This is the place to look things up.

![Nagwag.Devices.Contract, its types: the DeviceTool enum, the ICameraPan interface, and the PanLimits record it states its reach as](diagrams/Nagwag.Devices.Contract-classes.svg)

| File | What it is |
|---|---|
| `Tools/DeviceTool.cs` | The tools a device offers, each with the name it travels by; today `CameraSetPan`, `camera_set_pan` |
| `Camera/PanLimits.cs` | A range of angles, from `MinDegrees` to `MaxDegrees`, that answers `Allows(degrees)` |
| `Camera/ICameraPan.cs` | A camera that turns: `Degrees`, `Reach` and `PanToAsync(degrees, cancellationToken)` |

## Configuration

It has no settings. It takes one package, the framework's `LouisAgent.Choices` at 0.2.0, for `[WireName]`, from the
framework's GitHub Packages feed. The framework comes only as released packages, by
[decision record 0015](../adr/0015-the-framework-only-as-released-packages.md).

## Extending it

A new tool is a new member of `DeviceTool`, marked with its `[WireName]`, and the name test checks it at once. A
new kind of device gets its interface here, beside `ICameraPan`, so its pretend twin and its real driver keep the same
one. Nothing here may reference another project of Nagwag's.

## Tests

`tests/Nagwag.Devices.Contract.Tests` runs them offline, with `dotnet test tests/Nagwag.Devices.Contract.Tests`.
`DeviceToolTests` holds that every tool has a wire name that keeps the name rule, and that turning the camera travels
as `camera_set_pan`. `PanLimitsTests` works on the range -35 to 35. It holds that both ends and straight ahead are
allowed, and that one degree past either end is refused. And it holds that a backwards range can't be made.

## Limits and plans

It holds one tool's name and one kind of device, a camera that turns. The name the agent will see has the device's
name in front of it, such as `gate_camera_capture_frame`. Whether the longest device name and the longest tool name
still fit 64 together isn't checked here, since the prefix is made by the framework's side of part 1. What comes
next is in [the work log](../work-log.md).

## Related docs

[Nagwag.Devices.Service](Nagwag.Devices.Service.md), which serves the tool and asks the range;
[Nagwag.Devices.Emulators](Nagwag.Devices.Emulators.md), the pretend camera that keeps `ICameraPan`;
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md), a device's limits;
[the building block view](../architecture/05-building-block-view.md), where it sits among Nagwag's projects.

---
[Docs index](../README.md) · Related: [Projects](README.md) · [The work log](../work-log.md)
