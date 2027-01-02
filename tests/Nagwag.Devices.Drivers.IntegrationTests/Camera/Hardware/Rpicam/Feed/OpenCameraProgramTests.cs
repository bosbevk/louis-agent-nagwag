using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Children;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Running;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.IntegrationTests.Camera.Hardware.Rpicam.Running;
using Nagwag.Devices.Drivers.ScriptedRpicamStill;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Hardware.Rpicam.Feed;

/// <summary>
/// The camera kept open over a real program and its real pipes: pictures bigger than a pipe come whole beside a stream
/// of errors, and however the camera is let go, no program is left.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public sealed class OpenCameraProgramTests
{
    /// <summary>How many pictures are asked for in a row, so that more errors came than a pipe holds.</summary>
    private const int Asked = 20;

    /// <summary>Every picture asked for comes whole, each later than the one before, and from after its call.</summary>
    [Test]
    public async Task APictureAfterPicture_ComesWhole_AndNewerEachTime()
    {
        // The stand-in starts after the call, so a picture in unsettled light is the first that counts for it.
        Assert.That(ScriptedFeed.ShortestSettling, Is.GreaterThan(FeedLimits.Provisional.LongestExposure));
        using var standIn = new StandInStill(RpicamScenario.Feed);
        using var port = MakePort();
        var camera = MakeCamera(port);
        var first = await camera.OpenAsync(CancellationToken.None).WaitAsync(StandInStill.Patience);

        var last = first.SensorTimeUtc;
        for (int number = 0; number < Asked; number++)
        {
            var asked = DateTimeOffset.UtcNow;
            var still = await camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None)
                .WaitAsync(StandInStill.Patience);
            Assert.That(still.Jpeg, Is.EqualTo(ScriptedFeed.Picture));
            Assert.That(still.SensorTimeUtc, Is.GreaterThan(last).And.GreaterThan(asked));
            Assert.That(still.IsLightUnsettled, Is.False);
            last = still.SensorTimeUtc;
        }

        await camera.StopAsync().WaitAsync(StandInStill.Patience);
        // The opening gives its first picture as it comes, and only a picture asked for waits for the light.
        Assert.That(first.IsLightUnsettled, Is.True);
    }

    /// <summary>
    /// A camera that is stopped asks its program to end. The program still writes more than its pipe holds, is read to
    /// its end all the same, and so gets to its own last act.
    /// </summary>
    [Test]
    public async Task AStoppedCamera_LetsItsProgramFinish_AndLeavesNone()
    {
        using var standIn = new StandInStill(RpicamScenario.Feed);
        using var port = MakePort();
        var camera = MakeCamera(port);
        await camera.OpenAsync(CancellationToken.None).WaitAsync(StandInStill.Patience);
        int id = await standIn.ReadIdAsync();

        await camera.StopAsync().WaitAsync(StandInStill.Patience);

        using var running = standIn.FindRunning(id);
        Assert.That(running, Is.Null, "the program still runs");
        Assert.That(camera.HoldsAChild, Is.False);
        Assert.That(standIn.HasFinished(), Is.True, "the program was ended before it had finished");
    }

    /// <summary>A program that never listens is killed, and is gone once the camera has stopped.</summary>
    [Test]
    public async Task ADeafProgram_IsKilled_AndGone()
    {
        using var standIn = new StandInStill(RpicamScenario.DeafFeed);
        using var port = MakePort();
        var camera = MakeCamera(port);
        await camera.OpenAsync(CancellationToken.None).WaitAsync(StandInStill.Patience);
        int id = await standIn.ReadIdAsync();

        await camera.StopAsync().WaitAsync(StandInStill.Patience);

        using var running = standIn.FindRunning(id);
        Assert.That(running, Is.Null, "the program still runs");
    }

    /// <summary>A port that is let go without its camera being stopped leaves no program either.</summary>
    [Test]
    public async Task APortLetGo_LeavesNoProgram()
    {
        using var standIn = new StandInStill(RpicamScenario.DeafFeed);
        var port = MakePort();
        await MakeCamera(port).OpenAsync(CancellationToken.None).WaitAsync(StandInStill.Patience);
        int id = await standIn.ReadIdAsync();

        port.Dispose();

        Assert.That(() => IsRunning(standIn, id), Is.False.After(5000, 50), "the program still runs");
    }

    /// <summary>
    /// A program that dies is a loss that names it, and the camera can be opened again, on a program of its own.
    /// </summary>
    [Test]
    public async Task AProgramThatDies_IsALoss_AndTheCameraOpensAgain()
    {
        using var standIn = new StandInStill(RpicamScenario.Feed);
        using var port = MakePort();
        var camera = MakeCamera(port);
        await camera.OpenAsync(CancellationToken.None).WaitAsync(StandInStill.Patience);
        using (var program = standIn.FindRunning(await standIn.ReadIdAsync()))
            program!.Kill();

        Assert.That(() => camera.Lost?.Failure.Cause, Is.EqualTo(CameraCause.ExitFailed).After(5000, 50));
        await camera.OpenAsync(CancellationToken.None).WaitAsync(StandInStill.Patience);

        Assert.That(camera.Lost, Is.Null);
        await camera.StopAsync().WaitAsync(StandInStill.Patience);
    }

    /// <summary>Whether that program of the stand-in's still runs.</summary>
    private static bool IsRunning(StandInStill standIn, int id)
    {
        using var running = standIn.FindRunning(id);
        return running is not null;
    }

    /// <summary>The real port, over the stand-in in place of the camera's program.</summary>
    private static RpicamFeedPort MakePort()
    {
        var vacancy = new VacancyCheck(() => null, RpicamLimits.Provisional.LeftoverWait, TimeProvider.System);
        return new RpicamFeedPort(vacancy, new FeedSettings(new StillSettings()), RpicamLimits.Provisional,
            FeedLimits.Provisional, TimeProvider.System,
            arguments => new ProcessCameraChild(StandInStill.ProgramFile, arguments, canBeAsked: true));
    }

    /// <summary>The camera over that port, cool, whose single stills nobody asks for.</summary>
    private static FedCameraHardware MakeCamera(RpicamFeedPort port)
    {
        var clock = TimeProvider.System;
        var heat = new CameraHeat(HeatLimits.Highest, clock);
        heat.JudgePi(new PiTemperature(Celsius: 40, clock.GetTimestamp()));
        heat.HearOfARoundsEnd();
        var stills = new RpicamCameraHardware(new StillSettings(), RpicamLimits.Provisional, clock);
        return new FedCameraHardware(port, stills, heat, FeedLimits.Provisional, clock);
    }
}
