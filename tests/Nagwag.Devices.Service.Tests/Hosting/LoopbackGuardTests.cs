using Microsoft.Extensions.Configuration;
using Nagwag.Devices.Service.Hosting;

namespace Nagwag.Devices.Service.Tests.Hosting;

/// <summary>
/// The loopback guard, offline: only 127.0.0.1 and [::1] pass, every other address and every setting that would
/// open one is refused and named back, and a setting that is there but empty is refused too.
/// </summary>
public class LoopbackGuardTests
{
    private const string LoopbackFour = "http://127.0.0.1:5100";

    /// <summary>The two loopback addresses the program binds are what it may listen on.</summary>
    [TestCase("http://127.0.0.1:5100")]
    [TestCase("http://[::1]:5100")]
    public void ALoopbackAddress_Passes(string address)
    {
        var found = LoopbackGuard.TryFindOutsideAddress([address], out _);

        Assert.That(found, Is.False);
    }

    /// <summary>Every address but the two, a name such as localhost too, is refused and named back.</summary>
    [TestCase("http://0.0.0.0:5100")]
    [TestCase("http://[::]:5100")]
    [TestCase("http://*:5100")]
    [TestCase("http://+:5100")]
    [TestCase("http://localhost:5100")]
    [TestCase("http://192.168.1.20:5100")]
    [TestCase("http://127.0.0.2:5100")]
    public void AnAddressBeyondLoopback_IsRefused_AndNamedBack(string address)
    {
        var found = LoopbackGuard.TryFindOutsideAddress([LoopbackFour, address], out var outside);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);
            Assert.That(outside, Is.EqualTo(address));
        });
    }

    /// <summary>With only the program's own settings, nothing opens an address.</summary>
    [Test]
    public void SettingsWithNoAddress_Pass()
    {
        var configuration = SettingsOf(("Logging:LogLevel:Default", "Information"));

        var found = LoopbackGuard.TryFindOpeningSetting(configuration, out _);

        Assert.That(found, Is.False);
    }

    /// <summary>Each setting that gives Kestrel an address is refused and named, a loopback one too.</summary>
    [TestCase("Kestrel:Endpoints:External:Url", "http://0.0.0.0:5100")]
    [TestCase("Kestrel:Endpoints:Local:Url", LoopbackFour)]
    [TestCase("urls", "http://0.0.0.0:5100")]
    [TestCase("http_ports", "5100")]
    [TestCase("https_ports", "5101")]
    public void ASettingThatOpensAnAddress_IsRefused_AndNamed(string key, string value)
    {
        var configuration = SettingsOf(("Logging:LogLevel:Default", "Information"), (key, value));

        var found = LoopbackGuard.TryFindOpeningSetting(configuration, out var opening);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);
            Assert.That(opening, Is.EqualTo(key));
        });
    }

    /// <summary>A setting that is there but empty is refused as well: it fails shut.</summary>
    [TestCase("Kestrel:Endpoints:External:Url")]
    [TestCase("urls")]
    [TestCase("http_ports")]
    [TestCase("https_ports")]
    public void AnEmptySetting_IsRefused(string key)
    {
        var configuration = SettingsOf((key, ""));

        var found = LoopbackGuard.TryFindOpeningSetting(configuration, out var opening);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);
            Assert.That(opening, Is.EqualTo(key));
        });
    }

    /// <summary>A configuration holding just these settings, as the program would read them.</summary>
    private static IConfiguration SettingsOf(params (string Key, string Value)[] settings) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(setting => KeyValuePair.Create(setting.Key, (string?)setting.Value)))
            .Build();
}
