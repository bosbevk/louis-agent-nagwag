using System.Diagnostics;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Children;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Running;
using Nagwag.Devices.Drivers.ScriptedRpicamStill;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Hardware.Rpicam.Running;

/// <summary>
/// The look over the programs that really run on this machine: it finds one that somebody else started, never the
/// camera's own child of the still before, and the camera on the board looks for the board's own camera programs.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public sealed class CameraProgramsTests
{
    /// <summary>How long Windows is given to take an ended program off its list.</summary>
    private static readonly TimeSpan LongestLinger = TimeSpan.FromSeconds(10);

    private readonly CameraPrograms _programs = new(StandInStill.Name);

    /// <summary>
    /// A program that the test itself started is found until it has ended, with its number, its start and the memory it
    /// holds, and is the same one in a second look. The line it was started with is nowhere in what is known of it.
    /// </summary>
    [Test]
    public async Task AProgramSomebodyElseStarted_IsFound_UntilItEnds()
    {
        using var standIn = new StandInStill(RpicamScenario.Hang);
        const string startLine = "--said-by-a-stranger";
        var running = Process.Start(new ProcessStartInfo(StandInStill.ProgramFile, startLine)
        {
            UseShellExecute = false
        })!;
        int id = await standIn.ReadIdAsync();

        var found = _programs.FindRunning();
        Assert.Multiple(() =>
        {
            Assert.That((found?.Id, found?.Name), Is.EqualTo((id, StandInStill.Name)));
            Assert.That(found?.StartedAtUtc, Is.EqualTo(DateTime.UtcNow).Within(TimeSpan.FromMinutes(1)));
            Assert.That(found?.MemoryBytes, Is.GreaterThan(0));
            Assert.That(found?.HasEnded, Is.False);
            Assert.That(found?.IsTheSameAs(_programs.FindRunning()), Is.True);
            Assert.That(found?.ToString(), Does.Not.Contain(startLine));
        });

        running.Kill();
        await running.WaitForExitAsync().WaitAsync(StandInStill.Patience);
        running.Dispose();

        // Windows keeps a program that has ended on its list while anybody, a virus scanner too, still holds on to it.
        // Linux doesn't, so there the first look must find none.
        var waited = Stopwatch.StartNew();
        while (OperatingSystem.IsWindows() && _programs.FindRunning() is not null && waited.Elapsed < LongestLinger)
            await Task.Delay(TimeSpan.FromMilliseconds(20));
        Assert.That(_programs.FindRunning(), Is.Null);
    }

    /// <summary>
    /// Two stills right after each other both come, since the first one's child has gone when the second look is made.
    /// </summary>
    [Test]
    public async Task TwoStillsRightAfterEachOther_BothCome()
    {
        using var standIn = new StandInStill(RpicamScenario.Jpeg);

        // The clock stands still, so neither a second try nor a child's own time can help either still.
        using var camera = new RpicamCameraHardware(new StillSettings(), RpicamLimits.Provisional,
            new FakeTimeProvider(), arguments => new ProcessCameraChild(StandInStill.ProgramFile, arguments),
            _programs.FindRunning);

        var first = await StillOfAsync(camera);
        var second = await StillOfAsync(camera);

        Assert.Multiple(() =>
        {
            Assert.That(first.Jpeg, Is.EqualTo(ScriptedJpeg.Bytes));
            Assert.That(second.Jpeg, Is.EqualTo(ScriptedJpeg.Bytes));
        });
    }

    /// <summary>
    /// The camera as the device makes it looks for the board's own camera programs: beside one that stays, it refuses
    /// the first still by that one's name, and never comes to starting its own.
    /// </summary>
    [Test]
    public async Task TheBoardsCamera_LooksForTheBoardsPrograms()
    {
        using var standIn = new StandInStill(RpicamScenario.Hang);
        using var running = Process.Start(new ProcessStartInfo(StandInStill.CopyAs("rpicam-stand-in"))
        {
            UseShellExecute = false
        })!;
        try
        {
            int id = await standIn.ReadIdAsync();
            using var camera = new RpicamCameraHardware(new StillSettings(), RpicamLimits.Provisional,
                TimeProvider.System);

            await Assert.ThatAsync(() => StillOfAsync(camera),
                Throws.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause))
                    .EqualTo(CameraCause.HeldElsewhere).And.Property(nameof(CaptureFailedException.Detail))
                    .EqualTo($"{id} rpicam-stand-in"));
        }
        finally
        {
            running.Kill();
            running.WaitForExit(StandInStill.Patience);
        }
    }

    /// <summary>One usual still, waited for within the test's patience.</summary>
    private static Task<CameraStill> StillOfAsync(RpicamCameraHardware camera) =>
        camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None).WaitAsync(StandInStill.Patience);
}
