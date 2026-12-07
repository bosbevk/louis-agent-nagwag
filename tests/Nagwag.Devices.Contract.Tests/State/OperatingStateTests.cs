using System.Reflection;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Contract.Tests.State;

/// <summary>The camera's states are Rev L's nine, in its order, each travelling by a name written on it.</summary>
public class OperatingStateTests
{
    /// <summary>The nine states and the names written on them, in Rev L's order.</summary>
    [Test]
    public void TheStates_AreRevLsNine_EachWithItsWireName() =>
        Assert.That(Enum.GetValues<OperatingState>().Select(WireNameOf),
            Is.EqualTo(new[]
            {
                "boot", "watching", "detection", "verification", "tracking", "interaction", "alert", "recovery",
                "fault"
            }));

    /// <summary>The name written on a state, or none.</summary>
    private static string? WireNameOf(OperatingState state) =>
        typeof(OperatingState).GetField(state.ToString())!.GetCustomAttribute<WireNameAttribute>()?.Name;
}
