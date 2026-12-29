using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Sections.Warming;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Starting.Sections.Warming;

/// <summary>Which models the settings have asked to get ready, and what the start refuses of those settings.</summary>
public sealed class ModelWarmthOptionsTests
{
    /// <summary>
    /// As committed only the model on your own computer is asked, and a profile nobody described isn't.
    /// </summary>
    [TestCase("ollama", true)]
    [TestCase("anthropic", false)]
    [TestCase("sonnet", false)]
    [TestCase("a-profile-of-my-own", false)]
    public void AsCommitted_OnlyTheModelAtHomeIsAsked(string profile, bool asked)
    {
        var committed = new ConfigurationBuilder()
            .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
            .Build();

        var warmth = ModelWarmthOptions.ReadFrom(committed, profile);

        Assert.That((warmth.Warm, warmth.AskEvery, warmth.StayLoaded),
            Is.EqualTo((asked, TimeSpan.FromMinutes(4), TimeSpan.FromMinutes(5))));
    }

    /// <summary>
    /// A wrong setting is told at the start, by its name: a model gone before it is asked again among them.
    /// </summary>
    [TestCase("ModelWarmth:ollama:Warm", "maybe")]
    [TestCase("ModelWarmth:ollama:AskEvery", "00:00:01")]
    [TestCase("ModelWarmth:ollama:StayLoaded", "-00:00:01")]
    [TestCase("ModelWarmth:ollama:StayLoaded", "00:04:00")]
    [TestCase("ModelWarmth:ollama:Wram", "true")]
    public void AWrongSetting_IsNamed(string setting, string value)
    {
        var settings = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [setting] = value })
            .Build();

        var refused = Assert.Throws<DamagedSettingsException>(() => ModelWarmthOptions.RequireReadable(settings));

        Assert.That(refused!.Message, Does.Contain(setting));
    }
}
