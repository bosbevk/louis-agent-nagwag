using System.Reflection;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Contract.Tests.Health;

/// <summary>
/// A part's health always says why it isn't ok, every part and condition travels by a name of its own, and a driver's
/// sign of a fault names the part that failed.
/// </summary>
public class PartHealthTests
{
    /// <summary>A part that works needs no reason.</summary>
    [Test]
    public void AnOkPart_NeedsNoReason()
    {
        var health = PartHealth.Ok(DevicePart.Speaker);

        Assert.That(health.Condition, Is.EqualTo(PartCondition.Ok));
        Assert.That(health.Reason, Is.Empty);
    }

    /// <summary>
    /// The parts are the camera's whole hardware, as the complete camera's plan lists it, each part named whether or
    /// not a driver answers for it yet.
    /// </summary>
    [Test]
    public void TheParts_AreTheCamerasWholeHardware() =>
        Assert.That(Enum.GetValues<DevicePart>(),
            Is.EquivalentTo(new[]
            {
                DevicePart.CameraModule, DevicePart.FrameStore, DevicePart.HeadPosition, DevicePart.ServoSupply,
                DevicePart.CoreSupply, DevicePart.Radar, DevicePart.HeatSensor, DevicePart.ThermalSensor,
                DevicePart.Sonar, DevicePart.InfraredLights, DevicePart.Microphones, DevicePart.Speaker,
                DevicePart.BoardLink
            }));

    /// <summary>A part that isn't ok, with its reason, is kept as given.</summary>
    [TestCase(PartCondition.Degraded)]
    [TestCase(PartCondition.Unavailable)]
    [TestCase(PartCondition.NotFitted)]
    [TestCase(PartCondition.NotMonitored)]
    public void APartNotOk_WithItsReason_IsKept(PartCondition condition)
    {
        var health = new PartHealth(DevicePart.Radar, condition, "no echo for ten seconds");

        Assert.That(health.Reason, Is.EqualTo("no echo for ten seconds"));
    }

    /// <summary>A part that isn't ok with no reason is refused, naming the reason as what's wrong.</summary>
    [TestCase(PartCondition.Degraded, "")]
    [TestCase(PartCondition.Unavailable, " ")]
    [TestCase(PartCondition.NotFitted, "\t")]
    [TestCase(PartCondition.NotMonitored, "")]
    public void APartNotOk_WithNoReason_IsRefused(PartCondition condition, string reason)
    {
        var refusal = Assert.Throws<ArgumentException>(() => _ = new PartHealth(DevicePart.Radar, condition, reason));

        Assert.That(refusal.ParamName, Is.EqualTo(nameof(PartHealth.Reason)));
    }

    /// <summary>Every part travels by a name of its own.</summary>
    [Test]
    public void EveryPart_HasAWireNameOfItsOwn() => AssertEachHasItsOwnWireName<DevicePart>();

    /// <summary>Every condition travels by a name of its own.</summary>
    [Test]
    public void EveryCondition_HasAWireNameOfItsOwn() => AssertEachHasItsOwnWireName<PartCondition>();

    /// <summary>A driver's sign of a fault names the part that failed, and why.</summary>
    [TestCase(DevicePart.CameraModule)]
    [TestCase(DevicePart.Speaker)]
    public void APartFailed_NamesThePartAndWhy(DevicePart part)
    {
        var failed = new PartFailedException(part, "no frame for two seconds");

        Assert.That(failed.Part, Is.EqualTo(part));
        Assert.That(failed.Reason, Is.EqualTo("no frame for two seconds"));
    }

    /// <summary>A fault with no reason is refused, naming the reason, as a health that isn't ok is.</summary>
    [TestCase("")]
    [TestCase(" ")]
    public void APartFailed_WithNoReason_IsRefused(string reason)
    {
        var refusal = Assert.Throws<ArgumentException>(() => _ = new PartFailedException(DevicePart.Radar, reason));

        Assert.That(refusal.ParamName, Is.EqualTo("reason"));
    }

    /// <summary>Each member of the enum is marked with a wire name, and no two share one.</summary>
    private static void AssertEachHasItsOwnWireName<TChoice>()
        where TChoice : struct, Enum
    {
        var names = Enum.GetValues<TChoice>().Select(WireNameOf).ToList();

        Assert.That(names, Has.None.Null);
        Assert.That(names, Is.Unique);
    }

    /// <summary>Reads the name a member is marked with, or nothing when it isn't marked.</summary>
    private static string? WireNameOf<TChoice>(TChoice choice)
        where TChoice : struct, Enum =>
        typeof(TChoice).GetField(choice.ToString())!.GetCustomAttribute<WireNameAttribute>()?.Name;
}
