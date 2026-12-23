using LouisAgent.Core.Mcp;
using Microsoft.Extensions.Configuration;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Chat;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;
using Nagwag.Devices.Service.Messages.Camera.Holes;
using Nagwag.Devices.Service.Settings;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli;

/// <summary>
/// The bench's agent asking a running Eye, over the real road between them: what it is offered, what it reads back,
/// and that a refusal or a lost Eye never looks like a reading.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class BenchReadsTests
{
    /// <summary>The model is offered the Eye's three reads and the framework's clock, and nothing else.</summary>
    [Test]
    public async Task TheModel_IsOffered_TheThreeReads_AndTheClock()
    {
        await using var eye = await PretendEye.StartAsync();

        await BenchChat.RunAsync(async chat =>
        {
            await chat.CallAsync(DeviceTool.MotionGetPresence);

            var offered = new[]
            {
                "GetToday", "eye_camera_capture_frame", "eye_motion_get_presence", "eye_thermal_get_hotspots"
            };
            Assert.That(chat.Offered, Is.EquivalentTo(offered));
        });
    }

    /// <summary>While it watches, the Eye answers what its sensors read, and no person is asked for a read.</summary>
    [Test]
    public async Task WhileWatching_TheSensorsAnswer_WithNobodyAsked()
    {
        await using var eye = await PretendEye.StartAsync();

        await BenchChat.RunAsync(async chat =>
        {
            var presence = await chat.CallAsync(DeviceTool.MotionGetPresence);
            var hotspots = await chat.CallAsync(DeviceTool.ThermalGetHotspots);

            Assert.Multiple(() =>
            {
                Assert.That(presence.Read, Does.Contain("\"radar\":{\"detected\":false"));
                Assert.That(presence.AskedAPerson, Is.False);
                Assert.That(hotspots.Read, Does.Contain("\"hotspots\":[]"));
                Assert.That(hotspots.AskedAPerson, Is.False);
            });
        });
    }

    /// <summary>While it watches, the Eye refuses a picture; the model reads why, and none is taken.</summary>
    [Test]
    public async Task WhileWatching_APicture_IsRefused_InTheEyesOwnWords()
    {
        await using var eye = await PretendEye.StartAsync();

        await BenchChat.RunAsync(async chat =>
        {
            var picture = await chat.CallAsync(DeviceTool.CameraCaptureFrame);

            const string refusal =
                "camera_capture_frame isn't allowed while the camera is in Watching, so nothing was asked.";
            Assert.Multiple(() =>
            {
                Assert.That(picture.Read, Does.Contain("says that it failed").And.Contain(refusal));
                Assert.That(eye.Camera.Taken, Is.Empty);
            });
        });
    }

    /// <summary>
    /// Once the radar sees someone the next answer says so, and a picture says when it was taken and where the camera
    /// faced then.
    /// </summary>
    [Test]
    public async Task OnceSomeoneIsSensed_TheAnswersAreNew()
    {
        await using var eye = await PretendEye.StartAsync();

        await BenchChat.RunAsync(async chat =>
        {
            var before = await chat.CallAsync(DeviceTool.MotionGetPresence);
            await eye.NoticeSomeoneAsync();
            var after = await chat.CallAsync(DeviceTool.MotionGetPresence);

            // An angle no camera starts at, so an answer that made one up would be seen.
            await eye.Camera.AimAtAsync(new AimAngles(12, -7), CancellationToken.None);
            var picture = await chat.CallAsync(DeviceTool.CameraCaptureFrame);

            Assert.Multiple(() =>
            {
                Assert.That(before.Read, Does.Contain("\"radar\":{\"detected\":false"));
                Assert.That(after.Read, Does.Contain("\"radar\":{\"detected\":true,\"metres\":4"));
                Assert.That(eye.Camera.Taken, Has.Count.EqualTo(1));
                Assert.That(picture.AskedAPerson, Is.False);
            });
            var taken = FrameTakenHoles.Of(eye.Camera.Taken[0], eye.Camera.Aim);
            Assert.That(picture.Read,
                Does.Contain($"Taken at {taken.TakenAtUtc}, facing pan 12 and tilt -7 degrees."));
        });
    }

    /// <summary>
    /// A tool of the Eye's that the bench leaves out can't be reached by asking for it anyway. It asks for an off,
    /// which the Eye allows in any state, so an order that got through would be counted.
    /// </summary>
    [Test]
    public async Task AToolLeftOut_CantBeReached_ByItsName()
    {
        await using var eye = await PretendEye.StartAsync();

        await BenchChat.RunAsync(async chat =>
        {
            var before = eye.Lights.Orders;
            var lightsOff = new Dictionary<string, object?> { ["output"] = "off" };
            var switched = await chat.CallAsync(DeviceTool.InfraredSetIllumination, lightsOff);

            Assert.Multiple(() =>
            {
                Assert.That(switched.Read, Does.Contain("not found"));
                Assert.That(eye.Lights.Orders, Is.EqualTo(before));
            });
        });
    }

    /// <summary>With the Eye gone, a read comes back as a call that never ran, and holds no reading.</summary>
    [Test]
    public async Task WithTheEyeLost_ARead_IsAFailure()
    {
        await using var eye = await PretendEye.StartAsync();

        await BenchChat.RunAsync(async chat =>
        {
            var before = await chat.CallAsync(DeviceTool.MotionGetPresence);
            await eye.DisposeAsync();
            var lost = await chat.CallAsync(DeviceTool.MotionGetPresence);

            Assert.Multiple(() =>
            {
                Assert.That(before.Read, Does.Contain("detected"));
                Assert.That(lost.Read, Does.Contain("NOT run").And.Not.Contain("detected"));
            });
        });
    }

    /// <summary>
    /// The bench waits longer for an answer than the Eye may take over its longest job, a picture, so a slow picture is
    /// never given up on while it is still being taken.
    /// </summary>
    [Test]
    public void TheBench_WaitsLonger_ThanAPictureMayTake()
    {
        var settings = new ConfigurationBuilder().AddJsonFile(BenchProgram.PathOf("appsettings.json")).Build();
        var limits = new McpServerLimits();
        settings.GetSection(McpServerLimits.Section).Bind(limits);

        var longest = new CameraOptions().CaptureDeadline;

        Assert.That(limits.CallTimeout, Is.GreaterThan(longest));
    }
}
