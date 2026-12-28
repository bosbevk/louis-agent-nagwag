using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Arguments;
using Nagwag.Devices.Service.Settings.Stills;

namespace Nagwag.Devices.Service.Tests.Settings.Stills;

/// <summary>
/// The still's settings are the camera driver's own numbers unless a key sets one, each reaches the driver as it was
/// set, and a key no setting has is refused.
/// </summary>
public sealed class CameraStillOptionsTests
{
    /// <summary>With no key at all, the driver gets its own numbers.</summary>
    [Test]
    public void WithNoKey_TheDriverGetsItsOwnNumbers() =>
        Assert.That(BoundFrom([]).ToSettings(), Is.EqualTo(new StillSettings()));

    /// <summary>Every setting has a key of its name, and the number set there is the one the driver gets.</summary>
    [Test]
    public void EverySetting_ReachesTheDriver_AsItsKeySetsIt()
    {
        var keys = new Dictionary<string, string?>
        {
            ["CameraStill:Width"] = "1536",
            ["CameraStill:Height"] = "864",
            ["CameraStill:Quality"] = "80",
            ["CameraStill:JpegCapBytes"] = "2000000",
            ["CameraStill:WarmTimeout"] = "00:00:05",
            ["CameraStill:ColdTimeout"] = "00:00:06",
            ["CameraStill:Settle"] = "00:00:00.500",
            ["CameraStill:LensDioptres"] = "0.2",
            ["CameraStill:FocusSettle"] = "00:00:02",
            ["CameraStill:FocusTimeout"] = "00:00:06.500",
            ["CameraStill:Mounting"] = "UpsideDown"
        };

        var settings = BoundFrom(keys).ToSettings();

        var asked = new StillSettings
        {
            Width = 1536,
            Height = 864,
            Quality = 80,
            JpegCapBytes = 2_000_000,
            WarmTimeout = TimeSpan.FromSeconds(5),
            ColdTimeout = TimeSpan.FromSeconds(6),
            Settle = TimeSpan.FromMilliseconds(500),
            LensDioptres = 0.2,
            FocusSettle = TimeSpan.FromSeconds(2),
            FocusTimeout = TimeSpan.FromSeconds(6.5),
            Mounting = CameraMounting.UpsideDown
        };
        Assert.Multiple(() =>
        {
            Assert.That(settings, Is.EqualTo(asked));
            Assert.That(keys.Keys,
                Is.EquivalentTo(NamesIn(typeof(StillSettings)).Select(CameraStillOptions.KeyOf)),
                "a setting the driver gains needs a key here");
        });
    }

    /// <summary>The camera's way of sitting is read in any letter case, as every choice of ours is.</summary>
    [TestCase("upsidedown")]
    [TestCase("UPSIDEDOWN")]
    public void TheMounting_IsRead_InAnyLetterCase(string word)
    {
        var keys = new Dictionary<string, string?> { ["CameraStill:Mounting"] = word };

        Assert.That(BoundFrom(keys).ToSettings().Mounting, Is.EqualTo(CameraMounting.UpsideDown));
    }

    /// <summary>A lens position left blank names none, so the lens goes to the maker's own place.</summary>
    [Test]
    public void ABlankLensPosition_IsNone()
    {
        var keys = new Dictionary<string, string?> { ["CameraStill:LensDioptres"] = "" };

        Assert.That(BoundFrom(keys).ToSettings().LensDioptres, Is.Null);
    }

    /// <summary>A key under the section that no setting has is refused, naming it.</summary>
    [Test]
    public void AnUnknownKey_IsRefused_NamingIt()
    {
        var keys = new Dictionary<string, string?> { ["CameraStill:Widht"] = "1536" };

        var refusal = Assert.Throws<InvalidOperationException>(() => BoundFrom(keys));

        Assert.That(refusal?.Message, Does.Contain("Widht"));
    }

    /// <summary>Every property is one a key can set, so the strict binding takes no worked-out one.</summary>
    [Test]
    public void EveryProperty_IsOneAKeyCanSet() =>
        Assert.That(NamesIn(typeof(CameraStillOptions)), Is.EquivalentTo(
            NamesIn(typeof(StillSettings)).Append(nameof(CameraStillOptions.UsualPicturesSearchForFocus))));

    /// <summary>The names of a type's own settings, those with a setter.</summary>
    private static IEnumerable<string> NamesIn(Type settings) =>
        settings.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(property => property.Name);

    /// <summary>The settings bound from these keys alone, by the same call the service makes.</summary>
    private static CameraStillOptions BoundFrom(Dictionary<string, string?> keys)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(keys).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        CameraStillOptions.AddTo(services);
        return services.BuildServiceProvider().GetRequiredService<IOptions<CameraStillOptions>>().Value;
    }
}
