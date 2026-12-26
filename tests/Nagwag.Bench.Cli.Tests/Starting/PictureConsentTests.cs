using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Starting;

/// <summary>When a picture may go to Claude, by what the settings hold.</summary>
public sealed class PictureConsentTests
{
    /// <summary>Only the one word true is a yes. Anything else is a no, and never stops the program.</summary>
    [TestCase("true", true)]
    [TestCase("True", true)]
    [TestCase("false", false)]
    [TestCase("", false)]
    [TestCase("treu", false)]
    [TestCase("1", false)]
    [TestCase("yes", false)]
    [TestCase("on", false)]
    [TestCase("true, false", false)]
    [TestCase(null, false)]
    public void OnlyTheWordTrue_IsAYes(string? held, bool given)
    {
        var settings = Build(new Dictionary<string, string?> { [PictureConsent.Setting] = held });

        Assert.That(PictureConsent.IsGiven(settings), Is.EqualTo(given));
    }

    /// <summary>With no such setting at all, or with more settings where its value should be, it is a no.</summary>
    [Test]
    public void AMissingSetting_AndASection_AreANo()
    {
        var section = new Dictionary<string, string?> { [$"{PictureConsent.Setting}:Front"] = "true" };

        Assert.Multiple(() =>
        {
            Assert.That(PictureConsent.IsGiven(Build([])), Is.False);
            Assert.That(PictureConsent.IsGiven(Build(section)), Is.False);
        });
    }

    /// <summary>The program is committed with the setting there to be found, and off.</summary>
    [Test]
    public void AsCommitted_ItIsOff()
    {
        var committed = new ConfigurationBuilder()
            .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
            .Build();

        Assert.That(committed[PictureConsent.Setting], Is.EqualTo("False"));
    }

    /// <summary>Settings that hold this and nothing else.</summary>
    private static IConfigurationRoot Build(Dictionary<string, string?> held) =>
        new ConfigurationBuilder().AddInMemoryCollection(held).Build();
}
