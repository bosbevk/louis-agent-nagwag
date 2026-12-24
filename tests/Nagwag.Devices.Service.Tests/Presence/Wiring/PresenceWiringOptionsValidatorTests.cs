using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Messages.PresenceWiring;
using Nagwag.Devices.Service.Messages.PresenceWiring.Holes;
using Nagwag.Devices.Service.Presence.Wiring;

namespace Nagwag.Devices.Service.Tests.Presence.Wiring;

/// <summary>
/// The presence wiring passes only with two different pins, both usable ones, and a named radar port, and a refusal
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

    /// <summary>
    /// A pin no part of ours may use is refused once on either line, naming the setting and the pin, and says why.
    /// </summary>
    [Test]
    public void APinThatIsntUsable_IsRefused_NamingIt([Values] bool isRadar, [Values(-1, 0, 1, 28, 40)] int pin) =>
        Assert.That(RefusalsOf(WiredTo(isRadar, pin)), Is.EqualTo(new[] { UnusableRefusal(isRadar, pin) }));

    /// <summary>The first and the last usable pin pass on either line.</summary>
    [Test]
    public void TheFirstAndLastUsablePins_Pass([Values] bool isRadar, [Values(2, 27)] int pin) =>
        Assert.That(RefusalsOf(WiredTo(isRadar, pin)), Is.Empty);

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

    /// <summary>Two equal pins that aren't usable are each refused for that, and not also as equal.</summary>
    [Test]
    public void TwoEqualUnusablePins_AreRefusedOnceEach_AndNotAsEqual([Values(-2, 0, 40)] int pin)
    {
        var refusals = RefusalsOf(new PresenceWiringOptions
        {
            HeatSensorPin = pin,
            RadarOutPin = pin
        });

        Assert.That(refusals,
            Is.EqualTo(new[] { UnusableRefusal(isRadar: false, pin), UnusableRefusal(isRadar: true, pin) }));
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

    /// <summary>The default wiring, but for the radar's output line, or the heat sensor's, on this pin.</summary>
    private static PresenceWiringOptions WiredTo(bool isRadar, int pin) =>
        isRadar ? new PresenceWiringOptions { RadarOutPin = pin } : new PresenceWiringOptions { HeatSensorPin = pin };

    /// <summary>
    /// How the radar's pin, or the heat sensor's, is refused, on one line and written out here so the words can't
    /// change unseen.
    /// </summary>
    private static string UnusableRefusal(bool isRadar, int pin)
    {
        var line = isRadar
            ? "radar's output pin PresenceWiring:RadarOutPin"
            : "heat sensor's pin PresenceWiring:HeatSensorPin";

        return $"""
                The {line} is {pin}, and only the board's GPIO pins 2 to 27 can be used: 0 and 1 are kept for a HAT's
                memory chip, and the others aren't on the header. So the device service did not start.
                """.ReplaceLineEndings(" ");
    }

    /// <summary>Every refusal of these options, each on one line, or none.</summary>
    private static string[] RefusalsOf(PresenceWiringOptions options) =>
        [.. (Validate(options).Failures ?? []).Select(refusal => refusal.ReplaceLineEndings(" "))];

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
