using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Service.Settings;

namespace Nagwag.Devices.Service.Tests.Settings;

/// <summary>
/// The camera's settings keep their defaults for every key a board leaves out, an axis given no key at all too, where
/// no appsettings.json is read to fill them in; and each axis's keys are spelt from the settings' own names.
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
            Assert.That(options.Pan.Range, Is.EqualTo(new AngleRange(-35, 35)));
            Assert.That(options.Tilt.Range, Is.EqualTo(new AngleRange(-5, 35)));
        });
    }

    /// <summary>Each axis's two keys sit under the camera's section, named for the axis.</summary>
    [TestCase(AimAxis.Pan, "Camera:Pan:MinDegrees", "Camera:Pan:MaxDegrees")]
    [TestCase(AimAxis.Tilt, "Camera:Tilt:MinDegrees", "Camera:Tilt:MaxDegrees")]
    public void EachAxis_HasItsOwnKeys(AimAxis axis, string minKey, string maxKey)
    {
        Assert.Multiple(() =>
        {
            Assert.That(CameraOptions.MinKeyOf(axis), Is.EqualTo(minKey));
            Assert.That(CameraOptions.MaxKeyOf(axis), Is.EqualTo(maxKey));
        });
    }

    /// <summary>
    /// The camera's settings bound from these keys alone, as the service binds its section, strictly, with no
    /// appsettings.json behind them.
    /// </summary>
    private static CameraOptions BoundFrom(Dictionary<string, string?> keys)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(keys).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddOptions<CameraOptions>()
            .BindConfiguration(CameraOptions.Section, binder => binder.ErrorOnUnknownConfiguration = true);
        return services.BuildServiceProvider().GetRequiredService<IOptions<CameraOptions>>().Value;
    }
}
