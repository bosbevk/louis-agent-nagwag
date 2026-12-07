using System.Reflection;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Health.Reporting;

namespace Nagwag.Devices.Contract.Tests.Health.Reporting;

/// <summary>A device's readiness travels by a name of its own for each of its three answers.</summary>
public class ReadinessTests
{
    /// <summary>Waiting, ready and lost each travel by their own name, in lower case.</summary>
    [TestCase(Readiness.Waiting, "waiting")]
    [TestCase(Readiness.Ready, "ready")]
    [TestCase(Readiness.Lost, "lost")]
    public void EachReadiness_TravelsByItsOwnName(Readiness readiness, string name) =>
        Assert.That(
            typeof(Readiness).GetField(readiness.ToString())!.GetCustomAttribute<WireNameAttribute>()?.Name,
            Is.EqualTo(name));

    /// <summary>The three are every readiness there is, so a fourth must be named here too.</summary>
    [Test]
    public void TheThree_AreEveryReadiness() =>
        Assert.That(Enum.GetValues<Readiness>(),
            Is.EquivalentTo((Readiness[])[Readiness.Waiting, Readiness.Ready, Readiness.Lost]));
}
