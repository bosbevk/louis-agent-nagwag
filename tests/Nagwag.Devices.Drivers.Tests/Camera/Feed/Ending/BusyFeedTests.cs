using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Rigs;
using Nagwag.Devices.Drivers.Tests.Clocks;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Ending;

/// <summary>
/// A camera whose next picture is always there already, so no read of it ever waits and hears that it is called off.
/// </summary>
public sealed class BusyFeedTests
{
    /// <summary>However many pictures are waiting, a close ends the program.</summary>
    [Test]
    public async Task ACloseOfACameraThatAlwaysHasAPicture_EndsItsProgram()
    {
        var (_, port, hardware) = await OpenAsync();

        var closed = await CameraBench.OutcomeOfAsync(hardware.CloseAsync());

        Assert.Multiple(() =>
        {
            Assert.That(closed, Is.Null);
            Assert.That(port.IsClosed, Is.True);
        });
    }

    /// <summary>
    /// A picture that was on its way when the camera was closed counts for nobody, so whoever waited for it hears that
    /// the camera is busy.
    /// </summary>
    [Test]
    public async Task APictureOnItsWayAsTheCameraIsClosed_IsGivenToNobody()
    {
        var (clock, port, hardware) = await OpenAsync();
        port.HoldReads();
        await FeedBench.AssertComesAsync(port.ReadHeld, "no read ever waited");
        var asked = hardware.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        clock.Advance(FeedBench.Pace);

        var closing = hardware.CloseAsync();
        port.LetReadsGo();
        var heard = await CameraBench.OutcomeOfAsync(asked);

        Assert.That(await CameraBench.OutcomeOfAsync(closing), Is.Null);
        Assert.That(heard, Is.TypeOf<CameraBusyException>());
    }

    /// <summary>A camera kept open over a busy feed, with its clock and its port.</summary>
    private static async Task<(SteppedClock Clock, BusyFeedPort Port, FedCameraHardware Hardware)> OpenAsync()
    {
        var clock = new SteppedClock();
        var port = new BusyFeedPort(clock);
        var heat = new CameraHeat(HeatLimits.Highest, clock);
        _ = new SteadyPi(heat, clock);
        var hardware = new FedCameraHardware(port, new PretendCameraHardware(), heat, FeedLimits.Provisional, clock);
        var opening = hardware.OpenAsync(CancellationToken.None);
        clock.Advance(FeedBench.Pace);
        await FeedBench.StillOfAsync(opening);
        return (clock, port, hardware);
    }

    /// <summary>The port and its one feed, whose reads take no notice of a call-off.</summary>
    private sealed class BusyFeedPort(TimeProvider clock) : ICameraFeedPort, ICameraFeed
    {
        private readonly TaskCompletionSource _readHeld = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _letGo = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private volatile bool _holdsReads;
        private volatile bool _closed;

        /// <summary>Whether the feed was closed.</summary>
        public bool IsClosed => _closed;

        /// <summary>Done once a read waits because the test holds it.</summary>
        public Task ReadHeld => _readHeld.Task;

        /// <summary>Keeps the next read waiting until the test lets it go.</summary>
        public void HoldReads() => _holdsReads = true;

        /// <summary>Lets the held read bring its picture.</summary>
        public void LetReadsGo() => _letGo.TrySetResult();

        /// <inheritdoc />
        public bool HoldsAChild => false;

        /// <inheritdoc />
        public Task<ICameraFeed> OpenAsync(CancellationToken cancellationToken) => Task.FromResult<ICameraFeed>(this);

        /// <inheritdoc />
        public async Task<FeedPicture> ReadAsync(CancellationToken cancellationToken)
        {
            // A moment of real time, so a reader that never stops is no busy loop.
            await Task.Delay(1, CancellationToken.None);
            if (_holdsReads)
            {
                _readHeld.TrySetResult();
                await _letGo.Task;
            }

            return new FeedPicture([], clock.GetTimestamp()) { SensorCelsius = 40 };
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            _closed = true;
            return ValueTask.CompletedTask;
        }
    }
}
