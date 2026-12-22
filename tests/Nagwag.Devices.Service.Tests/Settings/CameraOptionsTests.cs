using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Tests.Camera;

namespace Nagwag.Devices.Service.Tests.Settings;

/// <summary>
/// The camera's settings keep their defaults for every key a board leaves out, an axis given no key at all too, where
/// no appsettings.json is read to fill them in; each axis's keys are spelt from the settings' own names; and the
/// ranges they bring into force never come out wider than the camera's reach.
/// </summary>
public class CameraOptionsTests
{
    /// <summary>
    /// Given only the tilt's lowest angle, the tilt keeps its default highest and the pan keeps both its defaults.
    /// </summary>
    [Test]
    public void GivenOneKey_EveryOtherKeepsItsDefault()
    {
        var options = BoundFrom(new Dictionary<string, string?> { ["Camera:Tilt:MinDegrees"] = "-5" });

        Assert.Multiple(() =>
        {
            Assert.That(options.Pan.ToRange(), Is.EqualTo(new AngleRange(-35, 35)));
            Assert.That(options.Tilt.ToRange(), Is.EqualTo(new AngleRange(-5, 35)));
        });
    }

    /// <summary>
    /// The ranges in force are the settings kept within what each axis can turn: narrower settings stand, wider ones
    /// stop at the reach's ends, and an axis that can't turn keeps home alone, whatever the other does.
    /// </summary>
    [TestCaseSource(nameof(SettingsOnAReach))]
    public void TheRangesInForce_AreTheSettingsWithinTheReach(CameraOptions settings, AimReach reach,
        AimReach inForce) =>
        Assert.That(settings.Within(reach), Is.EqualTo(inForce));

    /// <summary>Settings, the reach of the camera they are read for, and the ranges that come into force.</summary>
    private static IEnumerable<TestCaseData> SettingsOnAReach()
    {
        AngleRange home = new(0, 0), ten = new(-10, 10), eye = new(-35, 35), wide = new(-90, 90);
        AimReach turning = new(eye, eye);

        yield return new TestCaseData(Set(eye, ten), turning, new AimReach(eye, ten)).SetArgDisplayNames("Narrower");
        yield return new TestCaseData(Set(eye, eye), CameraWithReach.HomeAlone, CameraWithReach.HomeAlone)
            .SetArgDisplayNames("Neither axis turns");
        yield return new TestCaseData(Set(eye, eye), new AimReach(home, eye), new AimReach(home, eye))
            .SetArgDisplayNames("Only the tilt turns");
        yield return new TestCaseData(Set(wide, wide), turning, turning).SetArgDisplayNames("Wider");
    }

    /// <summary>Settings that ask for these two ranges.</summary>
    private static CameraOptions Set(AngleRange pan, AngleRange tilt)
    {
        var panSet = new AngleRangeOptions
        {
            MinDegrees = pan.MinDegrees,
            MaxDegrees = pan.MaxDegrees
        };
        var tiltSet = new AngleRangeOptions
        {
            MinDegrees = tilt.MinDegrees,
            MaxDegrees = tilt.MaxDegrees
        };
        return new CameraOptions
        {
            Pan = panSet,
            Tilt = tiltSet
        };
    }

    /// <summary>Each axis's two keys sit under the camera's section, named for the axis.</summary>
    [TestCase(AimAxis.Pan, "Camera:Pan:MinDegrees", "Camera:Pan:MaxDegrees")]
    [TestCase(AimAxis.Tilt, "Camera:Tilt:MinDegrees", "Camera:Tilt:MaxDegrees")]
    public void EachAxis_HasItsOwnKeys(AimAxis axis, string minKey, string maxKey) =>
        Assert.That(CameraOptions.KeysOf(axis), Is.EqualTo(new CameraOptions.AxisKeys(minKey, maxKey)));

    /// <summary>
    /// Every property of the camera's settings is one a key can set. A property the settings only work out would count
    /// as a known key to the strict binding, which would take a key under it and throw the value away.
    /// </summary>
    [TestCase(typeof(CameraOptions))]
    [TestCase(typeof(AngleRangeOptions))]
    public void EveryProperty_IsOneAKeyCanSet(Type settings)
    {
        var workedOut = settings.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.SetMethod is null)
            .Select(property => property.Name);

        Assert.That(workedOut, Is.Empty);
    }

    /// <summary>
    /// The camera's settings bound from these keys alone, by the same call the service makes, with no appsettings.json
    /// behind them.
    /// </summary>
    private static CameraOptions BoundFrom(Dictionary<string, string?> keys)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(keys).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        CameraOptions.AddTo(services);
        return services.BuildServiceProvider().GetRequiredService<IOptions<CameraOptions>>().Value;
    }
}
