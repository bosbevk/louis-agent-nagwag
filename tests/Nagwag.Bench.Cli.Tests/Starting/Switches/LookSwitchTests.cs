using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Starting.Switches;

/// <summary>Whether the AI is woken, as a person sets it.</summary>
public sealed class LookSwitchTests
{
    /// <summary>True and false count.</summary>
    [TestCase("true", true)]
    [TestCase(" True ", true)]
    [TestCase("false", false)]
    public void TrueAndFalse_Count(string? written, bool isOn) =>
        Assert.That(LookSwitch.IsOn(Set(written)), Is.EqualTo(isOn));

    /// <summary>The program's own file holds it on, and with nothing set anywhere it is on too.</summary>
    [Test]
    public void AsCommitted_AndWithNothingSet_ItIsOn()
    {
        var settings = new ConfigurationBuilder()
            .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json")).Build();

        Assert.That((settings[LookSwitch.Setting], LookSwitch.IsOn(new ConfigurationBuilder().Build())),
            Is.EqualTo(("True", true)));
    }

    /// <summary>What nobody can read may be a no, so it stops the start in one line that names the setting.</summary>
    [Test]
    public void AWordNobodyCanRead_StopsTheStart([Values("on", "1", "yes", "", "  ", null)] string? written)
    {
        var refused = Assert.Throws<DamagedSettingsException>(() => LookSwitch.IsOn(Set(written)))!;

        Assert.That(refused.Message, Does.Contain(LookSwitch.Setting).And.Not.Contain("\n"));
    }

    /// <summary>The switch at this, and nothing else.</summary>
    private static IConfiguration Set(string? written) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { [LookSwitch.Setting] = written }).Build();
}
