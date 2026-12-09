using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Emulators.Lights;

namespace Nagwag.Devices.Emulators.Tests.Lights;

/// <summary>
/// The lights' hardware on a bench a test can see: the port itself, whether the LEDs are really lit, and a read or a
/// switch held so that it won't answer. The pretend hardware is one rig, and a real board is another.
/// </summary>
public interface ILightsRig
{
    /// <summary>The port under test.</summary>
    ILightsHardware Hardware { get; }

    /// <summary>Whether the LEDs give light now, seen from outside the port.</summary>
    bool IsLit { get; }

    /// <summary>Makes the next call of this kind wait until it is let go.</summary>
    HeldCall Hold(LightsCall call);
}
