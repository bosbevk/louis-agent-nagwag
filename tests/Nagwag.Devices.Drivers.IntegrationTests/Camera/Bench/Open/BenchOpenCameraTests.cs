using Nagwag.Devices.Drivers.IntegrationTests.Bench.Cases;
using Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Holding;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open;

/// <summary>
/// The Eye's real camera is held open for as long as whoever starts the run asks, in the light or in the dark. Without
/// their word for how long, and anywhere but on the bench, both cases are Ignored with nothing built.
/// </summary>
[Category("Integration")]
[Category("Bench")]
public sealed class BenchOpenCameraTests
{
    /// <summary>The camera stays open to the end of its time in a room with its lights on.</summary>
    [Test]
    public Task HeldOpen_InTheLight() => HoldAsync();

    /// <summary>The same in a dark room. Only its name differs, since nothing here can switch a light.</summary>
    [Test]
    public Task HeldOpen_InTheDark() => HoldAsync();

    /// <summary>Holds the camera open as the run asks, through the run's one bench case.</summary>
    private static async Task HoldAsync()
    {
        if (HoldRequest.ForTheRun is not { } request)
        {
            Assert.Ignore($"{HoldRequest.MinutesVariable} names no minutes, so nothing is held open");
            return;
        }

        await BenchCase.ForTheRun.RunAsync<BenchOpenCameraRig>((rig, token) =>
        {
            // Only once the gate has let the case in, so a shut gate makes no folder.
            var kept = request.KeepsPictures ? KeptPictures.InTheRunsFolder() : null;
            return new OpenCameraHold(rig.Watched, request, HoldRows.ForTheRun, kept).RunAsync(token);
        });
    }
}
