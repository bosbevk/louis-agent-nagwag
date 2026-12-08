using Microsoft.AspNetCore.Http;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.Guards;

/// <summary>
/// The service answers only a request addressed to this machine by name: localhost, 127.0.0.1 or [::1]. A foreign
/// Host, no Host and an empty one are answered 400, the camera never moves, and no setting widens the list.
/// </summary>
public class HostFilterTests
{
    /// <summary>The angle each test asks for, which a refused request must never reach.</summary>
    private const int Asked = 20;

    /// <summary>The service's own origin, approved, to show that it can't make up for a foreign Host.</summary>
    private const string ApprovedOrigin = "http://127.0.0.1:5100";

    /// <summary>A request addressed to this machine, by any of its three names, turns the camera.</summary>
    [TestCase("127.0.0.1:5100")]
    [TestCase("[::1]:5100")]
    [TestCase("localhost:5100")]
    public async Task AHostOfThisMachine_IsServed(string host)
    {
        var camera = new PretendCamera();
        await using var device = await CameraScenario.InDetectionAsync(camera);

        var status = await PanRequest.SendAsync(device.Server, Asked, host);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(StatusCodes.Status200OK));
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(Asked, 0)));
        });
    }

    /// <summary>A request addressed to another host is answered 400.</summary>
    [Test]
    public async Task AForeignHost_IsRefused()
    {
        var camera = new PretendCamera();
        await using var device = await CameraScenario.InDetectionAsync(camera);

        var status = await PanRequest.SendAsync(device.Server, Asked, "evil.example");

        AssertRefused(status, camera);
    }

    /// <summary>A request with no Host at all is answered 400.</summary>
    [Test]
    public async Task NoHost_IsRefused()
    {
        var camera = new PretendCamera();
        await using var device = await CameraScenario.InDetectionAsync(camera);

        var status = await PanRequest.SendAsync(device.Server, Asked, host: null);

        AssertRefused(status, camera);
    }

    /// <summary>A request whose Host is there but empty is answered 400.</summary>
    [Test]
    public async Task AnEmptyHost_IsRefused()
    {
        var camera = new PretendCamera();
        await using var device = await CameraScenario.InDetectionAsync(camera);

        var status = await PanRequest.SendAsync(device.Server, Asked, "");

        AssertRefused(status, camera);
    }

    /// <summary>The service's own origin doesn't let a foreign Host through.</summary>
    [Test]
    public async Task AForeignHostWithAnApprovedOrigin_IsRefused()
    {
        var camera = new PretendCamera();
        await using var device = await CameraScenario.InDetectionAsync(camera);

        var status = await PanRequest.SendAsync(device.Server, Asked, "evil.example", ApprovedOrigin);

        AssertRefused(status, camera);
    }

    /// <summary>AllowedHosts set to every host in the settings leaves the list in code as it is.</summary>
    [Test]
    public async Task EveryHostAllowedInTheSettings_StillRefusesAForeignHost()
    {
        var camera = new PretendCamera();
        await using var device = await CameraScenario.InDetectionAsync(camera, "--AllowedHosts=*");

        var status = await PanRequest.SendAsync(device.Server, Asked, "evil.example");

        AssertRefused(status, camera);
    }

    /// <summary>The request was answered 400, and the camera still faces straight ahead.</summary>
    private static void AssertRefused(int status, PretendCamera camera) =>
        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(StatusCodes.Status400BadRequest));
            Assert.That(camera.Aim, Is.EqualTo(AimAngles.Home));
        });
}
