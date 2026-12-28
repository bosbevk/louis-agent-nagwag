using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;

namespace Nagwag.Bench.Cli.Tests.Starting.Sections;

/// <summary>How many people are remembered, as a person sets it: in its range, and the start stops past it.</summary>
public sealed class RememberedPeopleOptionsTests
{
    private const string Setting = "RememberedPeople:Most";

    /// <summary>The number reaches the waking's limits, and without one it is twenty.</summary>
    [TestCase("5", 5)]
    [TestCase("50", 50)]
    [TestCase(null, 20)]
    public void TheNumber_ReachesTheLimits(string? written, int most) =>
        Assert.That(ChatLimits.ReadFrom(Set(written)).Waking.People.Most, Is.EqualTo(most));

    /// <summary>One outside its range stops the start by its name.</summary>
    [TestCase("4")]
    [TestCase("51")]
    public void PastItsRange_ItStopsTheStart_ByName(string written) =>
        Assert.That(Assert.Throws<DamagedSettingsException>(() => ChatLimits.ReadFrom(Set(written)))!.Message,
            Does.StartWith($"{Setting} is outside its range"));

    /// <summary>Settings with this number, or with none.</summary>
    private static IConfiguration Set(string? written)
    {
        var settings = new Dictionary<string, string?>();
        if (written is not null) settings[Setting] = written;
        return new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
    }
}
