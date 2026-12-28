using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Tests.Hosting;

namespace Nagwag.Devices.Service.Tests.Settings;

/// <summary>Whose time the photos tell is a setting, checked as the service starts.</summary>
public sealed class DeviceTimeZoneTests
{
    /// <summary>A zone nobody knows, or none at all, stops the start with the key's name.</summary>
    [TestCase("Africa/Nowhere")]
    [TestCase("")]
    public async Task AZoneNobodyKnows_StopsTheStart(string zone)
    {
        var builder = CompleteCamera.Create(new PretendCamera(), $"--Device:TimeZone={zone}");

        var refusal = await InMemoryDeviceHost.RefusalOfAStartAsync(builder);

        Assert.That(refusal, Does.Contain("The time zone in the settings, Device:TimeZone, must be one this computer"));
    }

    /// <summary>Another zone's name starts the service, and with none set it is Johannesburg's.</summary>
    [Test]
    public async Task AKnownZone_IsTaken()
    {
        await using var service =
            await InMemoryDeviceHost.StartAsync(new PretendCamera(), "--Device:TimeZone=Europe/Amsterdam");

        var options = service.Services.GetRequiredService<IOptions<DeviceOptions>>().Value;

        Assert.That(options.TimeZone, Is.EqualTo("Europe/Amsterdam"));
        Assert.That(new DeviceOptions().TimeZone, Is.EqualTo("Africa/Johannesburg"));
    }
}
