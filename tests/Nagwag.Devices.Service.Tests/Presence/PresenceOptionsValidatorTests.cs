using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Tests.Hosting;

namespace Nagwag.Devices.Service.Tests.Presence;

/// <summary>
/// The presence read's deadline is a second and may be nothing else for now: longer or shorter, the camera would
/// notice less.
/// </summary>
public class PresenceOptionsValidatorTests
{
    /// <summary>
    /// With slower reads a door is never proved quiet, so a start with a longer deadline is refused, saying the one
    /// value it may have.
    /// </summary>
    [Test]
    public async Task Start_WithAReadDeadlineOverASecond_IsRefused()
    {
        var builder = CompleteCamera.Create(new PretendCamera(), "--Presence:ReadDeadline=00:00:01.0100000");

        var refusal = await InMemoryDeviceHost.RefusalOfAStartAsync(builder);

        Assert.That(refusal,
            Does.Contain("Presence:ReadDeadline is 00:00:01.0100000, and for now it may only be 00:00:01."));
    }

    /// <summary>With no setting at all it is one second, as it always was.</summary>
    [Test]
    public void TheDefault_IsOneSecond() =>
        Assert.That(new PresenceOptions().ReadDeadline, Is.EqualTo(TimeSpan.FromSeconds(1)));
}
