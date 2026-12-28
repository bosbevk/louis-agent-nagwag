using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Tests.Hosting;

namespace Nagwag.Devices.Service.Tests.Settings;

/// <summary>Whose time the photos tell is a setting.</summary>
public sealed class DeviceTimeZoneTests
{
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
