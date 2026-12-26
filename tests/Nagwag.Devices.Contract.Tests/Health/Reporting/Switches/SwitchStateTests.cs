using System.Reflection;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Health.Reporting.Switches;

namespace Nagwag.Devices.Contract.Tests.Health.Reporting.Switches;

/// <summary>How a switch of the bench stands travels by a name of its own, on and four ways of being off.</summary>
public class SwitchStateTests
{
    /// <summary>The five are every state there is, each by its own name, so a sixth must be named here too.</summary>
    [Test]
    public void TheStates_AreFive_EachWithItsWireName() =>
        Assert.That(Enum.GetValues<SwitchState>().Select(WireNameOf),
            Is.EqualTo(new[] { "off", "on", "off_with_a_motor", "off_beside_this_flow", "off_unreadable" }));

    /// <summary>A state nobody set is off, never on.</summary>
    [Test]
    public void AStateNobodySet_IsOff() => Assert.That(default(SwitchState), Is.EqualTo(SwitchState.Off));

    /// <summary>Reads the name a state is marked with, or nothing when it isn't marked.</summary>
    private static string? WireNameOf(SwitchState state) =>
        typeof(SwitchState).GetField(state.ToString())!.GetCustomAttribute<WireNameAttribute>()?.Name;
}
