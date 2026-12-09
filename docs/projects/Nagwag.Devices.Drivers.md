# Nagwag.Devices.Drivers

> **Explanation.** How the drivers library works, and where to look in it. **Elsewhere:** where it sits among
> Nagwag's projects is in [the building block view](../architecture/05-building-block-view.md), and the pretend
> hardware that fills its ports is in [the pretend devices' page](Nagwag.Devices.Emulators.md).

![Nagwag.Devices.Drivers at a glance: the lights' hardware port with its limits and readings, filled by the pretend lights in Nagwag.Devices.Emulators, and one generic set of contract tests for every hardware that fills it](diagrams/Nagwag.Devices.Drivers.svg)

Nagwag.Devices.Drivers is a library. It references the contract and `Nagwag.Storage`, and nothing else of Nagwag's.

## Purpose

Some of the camera's hardware can hurt itself. The 940 nm lights can draw too much current or run too hot, and the
code that stops them must be the code that runs on the farm, not a copy that only the tests see. So a driver here is
written once, against a small port for its hardware, and the pretend hardware and the real board each fill that port.
The tests run the very driver that will ship, on Windows and in CI, long before the real board is on the bench.

Today the library holds the lights' hardware port, its limits and its readings. The story below walks through the
port, then the pretend hardware that fills it, then the contract tests every hardware must pass. The table after it
is the place to look things up.

## How it works

### 1. A port as small as the driver needs

`ILightsHardware`, in `InfraredLights/Hardware/`, is everything the lights' driver may ask of the hardware. It can
switch the output on or off with `SwitchAsync` and read it back with `ReadOutputAsync`, so the driver never takes a
switch for its result. It reads the current and the board's temperature with `ReadAsync`. It asserts the emergency
inhibit with `AssertInhibit`. And it states the limits of the LED and the driver that are fitted, as `Limits`.

The port is public in this library and never in the contract. What a caller of the device sees is the contract's
`IInfraredLights`; how the hardware is switched and read stays here, beside the driver that needs it.

### 2. The inhibit is the safety boundary

`AssertInhibit` holds the output dark until the process ends, and there is no call that lets it go. It waits for no
other call and takes no lock another call holds, so it completes even while a read or a switch is stuck. Once it is
asserted, switching on reads back off and nothing is lit. That is what lets the program make the lights safe when
something else has hung. A method in C# is not proof of an independent off switch on a real board, so part 7's bench
proves the same on the real bus, at process death and at power loss.

### 3. Limits travel with the hardware

`LightsLimits` holds the current limit, the heat trip and the clearing temperature below it, how long the board must
stay cool before a trip clears, how many trips in a window of running time lock the lights out, the LED's rated
temperature, how often the driver reads, how long one read may take, and how old the last full read may be before
monitoring counts as lost. The hardware states them, so the service never picks them. Limits that don't hold together
are refused, naming the one at fault: a clearing temperature at or above the trip, a stale age no longer than a
period and a read's deadline, a trip count below one, or a current limit at or below zero.

### 4. A reading is a number or nothing

`LightsReading` holds the current and the board's temperature, each a `Measurement`. A measurement is a finite
number or not measured at all, never a null and never NaN: `Measurement.Of` refuses a number that isn't finite. One
that wasn't measured is neither above nor below any limit, and asking its value throws, so the driver can't mistake
"no reading" for "cool".

### 5. The pretend lights, and the tests every hardware passes

`PretendLightsHardware`, in the pretend devices' `Lights/`, fills the port with no LEDs behind it. A test warms its
board, makes it draw current, holds or fails a call to stand for hardware that won't answer, and asks whether it is
really lit. Its limits are provisional, reasoned values until part 7 measures the real parts, with the LED's rating
taken from its data sheet.

The port's own contract tests are one generic NUnit fixture, `LightsHardwareContract`, in the pretend devices'
tests. It runs over a rig, which gives it the port, whether the LEDs are really lit, and a way to hold a call. Today
it runs on the pretend lights, and at part 7 the real board joins as a second rig on the bench.

## Structure

| File | What it holds |
| --- | --- |
| `InfraredLights/Hardware/ILightsHardware.cs` | The lights' port: `Limits`, `SwitchAsync(output, token)`, `ReadOutputAsync(token)`, `ReadAsync(token)` and `AssertInhibit()` |
| `InfraredLights/Hardware/LightsLimits.cs` | The fitted parts' limits, refused when they don't hold together |
| `InfraredLights/Hardware/LightsReading.cs` | `CurrentAmps` and `BoardCelsius`, each a `Measurement`, and `IsComplete` when both were taken |
| `InfraredLights/Hardware/Measurement.cs` | A finite number or `NotMeasured`: `Of(value)`, `IsMeasured`, `Value`, `IsAbove(limit)` and `IsBelow(limit)` |
| `InfraredLights/Hardware/LightsOutput.cs` | `Off` or `On`, as switched or read back |

## Tests

`Nagwag.Devices.Drivers.Tests` holds `MeasurementTests`, that NaN and either infinity are refused, naming `value`,
that a reading not taken is neither above nor below a limit and has no value, and that a reading compares strictly;
and `LightsLimitsTests`, that a clearing temperature at the trip, a stale age too short, a trip count of zero and a
current limit of zero are each refused, naming the limit. The port's contract tests run with the pretend devices'
tests, `LightsHardwareContract`: a hardware just made is dark and reads back off, on then off reads back off,
readings are finite or not measured, the limits are stated, the inhibit asserted twice keeps on dark, and the inhibit
completes while a read is held and while a switch is held, with the LEDs dark once each lets go. Run them with
`dotnet test tests/Nagwag.Devices.Drivers.Tests` and `dotnet test tests/Nagwag.Devices.Emulators.Tests`.

## Limits and plans

No driver is here yet, only the lights' port: the driver that protects them comes next, in N2.2.1.2.3. Every limit
the pretend lights state is provisional until part 7 picks the LED and its driver at a South African shop and
measures them. What comes next is in [the work log](../work-log.md).

## Related docs

[The building block view](../architecture/05-building-block-view.md), where it sits among Nagwag's projects, and
[the pretend devices](Nagwag.Devices.Emulators.md), which fill its ports.

---
[Docs index](../README.md) · Related: [Projects](README.md) · [The work log](../work-log.md)
