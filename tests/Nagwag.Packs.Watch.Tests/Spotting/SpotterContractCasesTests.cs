using System.Reflection;
using Nagwag.Packs.Watch.Testing.Spotting;

namespace Nagwag.Packs.Watch.Tests.Spotting;

/// <summary>
/// Every check of the spotters' contract is in its list of cases. One left out would compile and never run, on any
/// spotter.
/// </summary>
public sealed class SpotterContractCasesTests
{
    /// <summary>The cases run each check once, under the check's own name, and nothing else.</summary>
    [Test]
    public void TheCases_NameEveryCheck()
    {
        var checks = typeof(SpotterContract)
            .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(method => !method.IsSpecialName)
            .Select(check => (Runs: check.Name, As: (string?)check.Name));

        var cases = SpotterContract.Cases.Select(each => (((Delegate)each.Arguments[0]!).Method.Name, each.TestName));

        Assert.That(cases, Is.EquivalentTo(checks));
    }
}
