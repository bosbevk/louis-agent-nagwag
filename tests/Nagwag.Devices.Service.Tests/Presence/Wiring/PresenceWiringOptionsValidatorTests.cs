using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Messages.PresenceWiring;
using Nagwag.Devices.Service.Messages.PresenceWiring.Holes;
using Nagwag.Devices.Service.Presence.Wiring;

namespace Nagwag.Devices.Service.Tests.Presence.Wiring;

/// <summary>
/// The presence wiring passes only with pins that exist, two different ones, and a named radar port, and a refusal
/// names the setting and its value.
/// </summary>
public class PresenceWiringOptionsValidatorTests
{
    /// <summary>The settings' defaults are pins 23 and 24 on the board's first serial port, and they pass.</summary>
    [Test]
    public void TheDefaults_AreTheBenchWiring_AndPass()
    {
        var defaults = new PresenceWiringOptions();

        Assert.Multiple(() =>
        {
            Assert.That(defaults.HeatSensorPin, Is.EqualTo(23));
            Assert.That(defaults.RadarOutPin, Is.EqualTo(24));
            Assert.That(defaults.RadarPortName, Is.EqualTo("/dev/serial0"));
            Assert.That(Validate(defaults).Succeeded, Is.True);
        });
    }

    /// <summary>Pin zero, the lowest there is, passes on either line.</summary>
    [Test]
    public void PinZero_Passes() =>
        Assert.Multiple(() =>
        {
            Assert.That(Validate(new PresenceWiringOptions { HeatSensorPin = 0 }).Succeeded, Is.True);
            Assert.That(Validate(new PresenceWiringOptions { RadarOutPin = 0 }).Succeeded, Is.True);
        });

    /// <summary>A heat sensor pin below zero is refused, naming the setting and the pin.</summary>
    [Test]
    public void ANegativeHeatSensorPin_IsRefused_NamingIt()
    {
        var negative = new HeatSensorPinNegativeHoles(-1);
        var refusal = MessageText.Format(PresenceWiringMessage.HeatSensorPinNegative, negative);

        var result = Validate(new PresenceWiringOptions { HeatSensorPin = -1 });

        Assert.Multiple(() =>
        {
            Assert.That(result.Failures, Is.EqualTo(new[] { refusal }));
            Assert.That(refusal, Does.Contain("PresenceWiring:HeatSensorPin").And.Contain("-1"));
        });
    }

    /// <summary>A radar output pin below zero is refused, naming the setting and the pin.</summary>
    [Test]
    public void ANegativeRadarOutPin_IsRefused_NamingIt()
    {
        var negative = new RadarOutPinNegativeHoles(-7);
        var refusal = MessageText.Format(PresenceWiringMessage.RadarOutPinNegative, negative);

        var result = Validate(new PresenceWiringOptions { RadarOutPin = -7 });

        Assert.Multiple(() =>
        {
            Assert.That(result.Failures, Is.EqualTo(new[] { refusal }));
            Assert.That(refusal, Does.Contain("PresenceWiring:RadarOutPin").And.Contain("-7"));
        });
    }

    /// <summary>Two lines set to one pin are refused, naming both settings and the pin.</summary>
    [Test]
    public void EqualPins_AreRefused_NamingThem()
    {
        var equal = new PinsEqualHoles(5);
        var refusal = MessageText.Format(PresenceWiringMessage.PinsEqual, equal);

        var result = Validate(new PresenceWiringOptions
        {
            HeatSensorPin = 5,
            RadarOutPin = 5
        });

        Assert.Multiple(() =>
        {
            Assert.That(result.Failures, Is.EqualTo(new[] { refusal }));
            Assert.That(refusal,
                Does.Contain("PresenceWiring:HeatSensorPin").And.Contain("PresenceWiring:RadarOutPin"));
        });
    }

    /// <summary>Two equal pins below zero are each refused as negative, and not also as equal.</summary>
    [Test]
    public void TwoEqualNegativePins_AreRefusedAsNegative_OnlyOnce()
    {
        var first = MessageText.Format(PresenceWiringMessage.HeatSensorPinNegative, new HeatSensorPinNegativeHoles(-2));
        var second = MessageText.Format(PresenceWiringMessage.RadarOutPinNegative, new RadarOutPinNegativeHoles(-2));

        var result = Validate(new PresenceWiringOptions
        {
            HeatSensorPin = -2,
            RadarOutPin = -2
        });

        Assert.That(result.Failures, Is.EqualTo(new[] { first, second }));
    }

    /// <summary>A radar port that is empty, or only spaces, is refused, naming the setting.</summary>
    [TestCase("")]
    [TestCase("   ")]
    public void ABlankRadarPort_IsRefused_NamingIt(string port)
    {
        var refusal = MessageText.Template(PresenceWiringMessage.RadarPortNameBlank);

        var result = Validate(new PresenceWiringOptions { RadarPortName = port });

        Assert.Multiple(() =>
        {
            Assert.That(result.Failures, Is.EqualTo(new[] { refusal }));
            Assert.That(refusal, Does.Contain("PresenceWiring:RadarPortName"));
        });
    }

    /// <summary>Every refusal at once is listed, one for each setting.</summary>
    [Test]
    public void SeveralBadSettings_AreAllRefused()
    {
        var result = Validate(new PresenceWiringOptions
        {
            HeatSensorPin = -1,
            RadarOutPin = -1,
            RadarPortName = ""
        });

        Assert.That(result.Failures, Has.Exactly(3).Items);
    }

    /// <summary>A key under the section that no setting has stops the start, naming the section.</summary>
    [Test]
    public void AnUnknownKey_StopsTheStart_NamingIt()
    {
        var keys = new Dictionary<string, string?> { ["PresenceWiring:HeatSensorPni"] = "9" };

        var thrown = Assert.Throws<InvalidOperationException>(() => BoundFrom(keys));

        Assert.That(thrown.Message, Does.Contain("HeatSensorPni"));
    }

    /// <summary>A known key under the section sets its setting, and the rest keep their defaults.</summary>
    [Test]
    public void AKnownKey_SetsItsSetting_AndTheRestKeepTheirDefaults()
    {
        var keys = new Dictionary<string, string?> { ["PresenceWiring:RadarOutPin"] = "17" };

        var bound = BoundFrom(keys);

        Assert.That(bound, Is.EqualTo(new PresenceWiringOptions { RadarOutPin = 17 }));
    }

    /// <summary>Every wiring setting is one a key can set, so the strict binding takes no worked-out one.</summary>
    [Test]
    public void EveryProperty_IsOneAKeyCanSet() =>
        Assert.That(
            typeof(PresenceWiringOptions)
                .GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
                .Where(property => property.SetMethod is null)
                .Select(property => property.Name),
            Is.Empty);

    /// <summary>Checks the options as the service would.</summary>
    private static ValidateOptionsResult Validate(PresenceWiringOptions options) =>
        new PresenceWiringOptionsValidator().Validate(Options.DefaultName, options);

    /// <summary>The wiring bound from these keys alone, by the same call the service makes.</summary>
    private static PresenceWiringOptions BoundFrom(Dictionary<string, string?> keys)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(keys).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        PresenceWiringOptions.AddTo(services);
        return services.BuildServiceProvider().GetRequiredService<IOptions<PresenceWiringOptions>>().Value;
    }
}
