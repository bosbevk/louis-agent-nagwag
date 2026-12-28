using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Sections.Reaching;

namespace Nagwag.Bench.Cli.Tests.Starting.Sections;

/// <summary>The line's settings: two plain names and some times, each refused by its own name.</summary>
public sealed class EyeLineOptionsTests
{
    [Test]
    public void WhatIsWritten_IsRead()
    {
        var read = Read(("Host", "eye.home.arpa"), ("Account", "louis_1"), ("Patience", "00:00:45"));

        Assert.That(read, Is.EqualTo(new EyeLineOptions
        {
            Host = "eye.home.arpa",
            Account = "louis_1",
            Patience = TimeSpan.FromSeconds(45)
        }));
    }

    [Test]
    public void ABlankHost_IsTaken_AndAsksForNoLine() => Assert.That(Read(("Host", "")).Host, Is.Empty);

    [TestCase("Host", "-oProxyCommand=x")]
    [TestCase("Account", "-oProxyCommand=x")]
    [TestCase("Host", "eye local")]
    [TestCase("Host", "eye.local\n")]
    [TestCase("Account", "me@elsewhere")]
    public void ANameThatIsntPlain_IsRefused_ByItsSettingsName(string key, string value)
    {
        Assert.That(() => Read((key, value)), Throws.TypeOf<DamagedSettingsException>()
            .With.Message.Contains($"EyeLine:{key} isn't a plain name")
            .And.Message.Not.Contains("ProxyCommand"));
    }

    [TestCase("Patience", "00:00:01")]
    [TestCase("EyePort", "0")]
    [TestCase("RetryAtMost", "02:00:00")]
    public void ANumberOutsideItsRange_IsRefused(string key, string value) =>
        Assert.That(() => Read((key, value)), Throws.TypeOf<DamagedSettingsException>()
            .With.Message.Contains($"EyeLine:{key} is outside its range"));

    private static EyeLineOptions Read(params (string Key, string Value)[] written) =>
        EyeLineOptions.ReadFrom(new ConfigurationBuilder()
            .AddInMemoryCollection(written.ToDictionary(one => $"EyeLine:{one.Key}", string? (one) => one.Value))
            .Build());
}
