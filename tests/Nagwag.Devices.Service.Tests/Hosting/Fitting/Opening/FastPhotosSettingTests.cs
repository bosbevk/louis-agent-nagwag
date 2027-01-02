using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Kept;
using Nagwag.Devices.Service.Settings.Feed;
using Nagwag.Devices.Service.Tests.Hosting.Composition;
using Nagwag.Devices.Service.Tests.Tools.Fakes;

namespace Nagwag.Devices.Service.Tests.Hosting.Fitting.Opening;

/// <summary>
/// Fast photos are refused, in words a person can act on, without the setting they stand on, with a camera the Eye
/// doesn't know, and with its real camera but not its own sensors.
/// </summary>
[NonParallelizable]
public sealed class FastPhotosSettingTests
{
    private const string FastPhotos = "--CameraFeed:FastPhotos=True";

    /// <summary>Fast photos need a camera that may be kept open.</summary>
    [Test]
    public async Task WithoutACameraKeptOpen_TheStartIsRefused()
    {
        var refusal = await InMemoryDeviceHost.RefusalOfAStartAsync(
            CompleteCamera.Create(new PretendCamera(), FastPhotos));

        Assert.That(refusal.ReplaceLineEndings(" "), Does.Contain(
            "it needs a camera that may be kept open, but CameraFeed:KeepOpen is off, so the device service did not"));
    }

    /// <summary>
    /// A watch's photos stay no longer than the settings let any photo stay, and never longer than ten minutes.
    /// </summary>
    [TestCase("00:02:00", 2)]
    [TestCase("01:00:00", 10)]
    public async Task AWatchsPhotos_StayNoLongerThanAnyPhoto_AndTenMinutesAtMost(string maxAge, int minutes)
    {
        var builder = CompleteCamera.Create(new PretendCamera(), KeptOpenCameraTests.KeptOpen, FastPhotos,
            $"--Photos:MaxAge={maxAge}");
        await using var service = CompositionTests.Built(builder, out _);

        Assert.That(service.Services.GetRequiredService<KeptLimits>().MaxAge,
            Is.EqualTo(TimeSpan.FromMinutes(minutes)));
    }

    /// <summary>
    /// The real camera beside the Eye's own real sensors passes with both settings on. It is refused without either of
    /// them, and with both beside pretend sensors, which never truly notice anybody. It is only built, never started.
    /// </summary>
    [TestCase(true, true, "Real", null)]
    [TestCase(false, true, "Real", "but CameraFeed:KeepOpen is off")]
    [TestCase(true, false, "Real", "a camera that can stay open, together with the real sensors")]
    [TestCase(true, true, "Pretend", "but its presence sensors aren't its own real ones")]
    public async Task TheRealCamera_PassesOnlyWithBothSettings_AndItsOwnSensors(
        bool keepOpen, bool fastPhotos, string sensors, string? refusal)
    {
        using var lines = new PretendSensorLines();
        var builder = KeptOpenCameraTests.RealCamera($"--CameraFeed:KeepOpen={keepOpen}",
                $"--CameraFeed:FastPhotos={fastPhotos}", $"--Composition:Presence={sensors}")
            .WithPresenceLines(_ => lines)
            .WithRadarPort(_ => new PretendRadarPort());

        Assert.That(await RefusalOfTheSettingsAsync(builder),
            refusal is null ? Is.Empty : Does.Contain(refusal));
    }

    /// <summary>A camera the Eye doesn't know may keep no limits of its own, so no watch may open it.</summary>
    [Test]
    public async Task WithAnUnknownCamera_TheyAreRefused()
    {
        var builder = CompleteCamera.Create(new ReusingCamera(1), KeptOpenCameraTests.KeptOpen, FastPhotos);

        Assert.That(await RefusalOfTheSettingsAsync(builder), Does.Contain("with a camera the device service doesn't"));
    }

    /// <summary>What the settings' checks say of a service that is built and not started, or nothing.</summary>
    private static async Task<string> RefusalOfTheSettingsAsync(DeviceHostBuilder builder)
    {
        try
        {
            await using var service = CompositionTests.Built(builder, out _);
            _ = service.Services.GetRequiredService<IOptions<CameraFeedOptions>>().Value;
            _ = service.Services.GetRequiredService<IOptions<ControllerOptions>>().Value;
            return "";
        }
        catch (OptionsValidationException refused)
        {
            return refused.Message.ReplaceLineEndings(" ");
        }
    }
}
