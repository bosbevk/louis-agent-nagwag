using LouisAgent.Core.Mcp;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Testing;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Messages.Camera.Holes;
using Nagwag.Devices.Service.Settings;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli;

/// <summary>
/// The bench's agent asking a running Eye, over the real road between them: what it is offered, what it reads back,
/// and that a refusal or a lost Eye never looks like a reading.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class BenchReadsTests
{
    /// <summary>
    /// The model is offered the Eye's three reads, its three acts, the photo for the person, what the camera sees, how
    /// warm the Eye is, the look-up in the kept events and the framework's clock, and nothing else.
    /// </summary>
    [Test]
    public async Task TheModel_IsOffered_SixOfTheEyesTools_ThePhoto_TheView_TheWarmth_TheEvents_AndTheClock()
    {
        await using var eye = await PretendEye.StartAsync();

        await BenchChat.RunAsync(async chat =>
        {
            await chat.CallAsync(EyeCall.Presence);

            var offered = new[]
            {
                "GetToday", "ShowPhoto", "DescribeView", "ReadEyeHealth", "eye_motion_get_presence",
                "eye_thermal_get_hotspots", "eye_camera_capture_frame", "eye_camera_set_pan", "eye_camera_set_tilt",
                "eye_audio_speak", "FindEvents", "ReadEvent"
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
            var presence = await chat.CallAsync(EyeCall.Presence);
            var warmPlaces = await chat.CallAsync(EyeCall.WarmPlaces);

            Assert.Multiple(() =>
            {
                Assert.That(presence.Read, Does.Contain("\"radar\":{\"detected\":false"));
                Assert.That(presence.Asked, Is.Empty);
                Assert.That(warmPlaces.Read, Does.Contain("\"hotspots\":[]"));
                Assert.That(warmPlaces.Asked, Is.Empty);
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
            var picture = await chat.CallAsync(EyeCall.Picture);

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
            var before = await chat.CallAsync(EyeCall.Presence);
            await eye.NoticeSomeoneAsync();
            var after = await chat.CallAsync(EyeCall.Presence);

            // An angle no camera starts at, so an answer that made one up would be seen.
            await eye.Camera.FaceAsync(new AimAngles(12, -7));
            var picture = await chat.CallAsync(EyeCall.Picture);

            Assert.Multiple(() =>
            {
                Assert.That(before.Read, Does.Contain("\"radar\":{\"detected\":false"));
                Assert.That(after.Read, Does.Contain("\"radar\":{\"detected\":true,\"metres\":4"));
                Assert.That(eye.Camera.Taken, Has.Count.EqualTo(1));
                Assert.That(picture.Asked, Is.Empty);
            });
            var taken = FrameTakenHoles.Of(eye.Camera.Taken[0], eye.Camera.Aim);
            var here = LocalTimes.Ready(taken.TakenAtUtc, TimeProvider.System);
            Assert.That(picture.Read, Does.Contain($"Taken at {here}, facing pan 12 and tilt -7 degrees.")
                .And.Contain("Nothing was opened on the person's screen."));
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
            var off = new Dictionary<string, object?> { ["output"] = "off" };
            var switched = await chat.CallAsync(new EyeCall(DeviceTool.InfraredSetIllumination, off));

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
            var before = await chat.CallAsync(EyeCall.Presence);
            await eye.DisposeAsync();
            var lost = await chat.CallAsync(EyeCall.Presence);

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
