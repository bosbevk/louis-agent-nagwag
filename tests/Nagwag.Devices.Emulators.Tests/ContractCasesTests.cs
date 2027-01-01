using System.Reflection;
using Nagwag.Devices.Contract.Testing.Camera.Contract;
using Nagwag.Devices.Contract.Testing.Presence;

namespace Nagwag.Devices.Emulators.Tests;

/// <summary>
/// Every check of a shared contract is in its list of cases. One left out would compile and never run, on any device.
/// </summary>
public sealed class ContractCasesTests
{
    /// <summary>A contract's cases run each of its checks once, under the check's own name, and nothing else.</summary>
    [TestCase(typeof(CameraContract))]
    [TestCase(typeof(CameraFaultContract))]
    [TestCase(typeof(CameraFocusContract))]
    [TestCase(typeof(FixedCameraContract))]
    [TestCase(typeof(AimMountContract))]
    [TestCase(typeof(PresenceSensorContract))]
    [TestCase(typeof(PresenceFaultContract))]
    [TestCase(typeof(PresenceMovementContract))]
    public void TheCases_NameEveryCheck(Type contract)
    {
        var cases = CasesOf(contract).Select(each => (Runs: CheckOf(each).Name, As: each.TestName));

        Assert.That(cases, Is.EquivalentTo(ChecksOf(contract).Select(check => (Runs: check.Name, As: check.Name))));
    }

    /// <summary>
    /// The contract's checks: all it offers that can be called, so one written in a shape no case can run is still
    /// missed.
    /// </summary>
    private static IEnumerable<MethodInfo> ChecksOf(Type contract) =>
        contract.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(method => !method.IsSpecialName);

    /// <summary>The contract's own list of cases.</summary>
    private static IEnumerable<TestCaseData> CasesOf(Type contract) =>
        (IEnumerable<TestCaseData>)contract.GetProperty(nameof(CameraContract.Cases))!.GetValue(null)!;

    /// <summary>The method a case runs.</summary>
    private static MethodInfo CheckOf(TestCaseData each) => ((Delegate)each.Arguments[0]!).Method;
}
