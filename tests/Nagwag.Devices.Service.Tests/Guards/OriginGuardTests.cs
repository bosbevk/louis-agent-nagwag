using Microsoft.AspNetCore.Http;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.Guards;

/// <summary>
/// A request with no Origin, as a native MCP client sends it, is served, and so is one from the service's own origin.
/// Every other Origin is answered 403 before it reaches /mcp, one that only looks like this machine too, and the
/// camera never moves.
/// </summary>
public class OriginGuardTests
{
    /// <summary>The angle each test asks for, which a refused request must never reach.</summary>
    private const int Asked = 20;

    /// <summary>This machine, as a client on it addresses the service.</summary>
    private const string ThisMachine = "127.0.0.1:5100";

    /// <summary>A native client sends no Origin, and its pan turns the camera.</summary>
    [Test]
    public async Task NoOrigin_IsServed()
    {
        var camera = new PretendCamera();
        await using var device = await CameraScenario.InDetectionAsync(camera);

        var status = await PanRequest.SendAsync(device.Server, Asked, ThisMachine);

        AssertServed(status, camera);
    }

    /// <summary>Each of the service's own three origins, with its own Host, turns the camera.</summary>
    [TestCase("127.0.0.1:5100", "http://127.0.0.1:5100")]
    [TestCase("[::1]:5100", "http://[::1]:5100")]
    [TestCase("localhost:5100", "http://localhost:5100")]
    public async Task AnOriginOfThisService_IsServed(string host, string origin)
    {
        var camera = new PretendCamera();
        await using var device = await CameraScenario.InDetectionAsync(camera);

        var status = await PanRequest.SendAsync(device.Server, Asked, host, origin);

        AssertServed(status, camera);
    }

    /// <summary>
    /// Any other origin is answered 403: a foreign one, null, one that doesn't parse or carries more than scheme, host
    /// and port, a trailing slash or capitals too, and one that only looks like this service.
    /// </summary>
    [TestCase("http://evil.example")]
    [TestCase("null")]
    [TestCase("")]
    [TestCase("http://")]
    [TestCase("127.0.0.1:5100")]
    [TestCase("http://127.0.0.1:5100/")]
    [TestCase("HTTP://LOCALHOST:5100")]
    [TestCase("http://127.0.0.1:5100/path")]
    [TestCase("http://127.0.0.1:5100?query=1")]
    [TestCase("http://127.0.0.1:5100#fragment")]
    [TestCase("http://user@127.0.0.1:5100")]
    [TestCase("http://localhost.evil.example:5100")]
    [TestCase("http://127.0.0.1:5101")]
    [TestCase("https://127.0.0.1:5100")]
    public async Task AnOriginNotThisServices_IsAnswered403(string origin)
    {
        var camera = new PretendCamera();
        await using var device = await CameraScenario.InDetectionAsync(camera);

        var status = await PanRequest.SendAsync(device.Server, Asked, ThisMachine, origin);

        AssertForbidden(status, camera);
    }

    /// <summary>A request with two Origin values is answered 403, even when both are the service's own.</summary>
    [Test]
    public async Task TwoOrigins_AreAnswered403()
    {
        var camera = new PretendCamera();
        await using var device = await CameraScenario.InDetectionAsync(camera);

        var status = await PanRequest.SendAsync(device.Server, Asked, ThisMachine, "http://127.0.0.1:5100",
            "http://127.0.0.1:5100");

        AssertForbidden(status, camera);
    }

    /// <summary>The request was answered, and the camera turned as asked.</summary>
    private static void AssertServed(int status, PretendCamera camera) =>
        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(StatusCodes.Status200OK));
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(Asked, 0)));
        });

    /// <summary>The request was answered 403, and the camera still faces straight ahead.</summary>
    private static void AssertForbidden(int status, PretendCamera camera) =>
        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(StatusCodes.Status403Forbidden));
            Assert.That(camera.Aim, Is.EqualTo(AimAngles.Home));
        });
}
