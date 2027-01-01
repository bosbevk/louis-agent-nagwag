using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Testing.Camera.Opening;
using Nagwag.Devices.Contract.Time;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Opening;

/// <summary>
/// The camera's driver over the pretend feed, proved and at rest, with the Pi beside it to make it too warm. The clock
/// moves on only once the last picture was dealt with.
/// </summary>
internal sealed class OpeningDriverRig : ICameraOpeningRig
{
    /// <summary>A Pi that is too warm for an open camera and not yet for single photos.</summary>
    private const double WarmPi = 70;

    private readonly int _openingsBefore;
    private bool _fails;

    /// <summary>A rig over this bench, whose own openings so far don't count.</summary>
    private OpeningDriverRig(FeedBench bench) => (Bench, _openingsBefore) = (bench, bench.Port.Openings);

    /// <summary>All there is of this camera, for what only its driver can show.</summary>
    public FeedBench Bench { get; }

    /// <inheritdoc />
    public ICamera Camera => Bench.Driver;

    /// <inheritdoc />
    public IStaysOpen Opener => Bench.Driver;

    /// <inheritdoc />
    public TimeProvider Clock => Bench.Clock;

    /// <summary>A moment so far off that it ends nothing in a test that isn't about it.</summary>
    public SteadyMoment FarOff => SteadyMoment.After(TimeSpan.FromHours(1), Clock);

    /// <inheritdoc />
    public int Openings => Bench.Port.Openings - _openingsBefore;

    /// <inheritdoc />
    public bool IsProgramThere => Bench.Port.Programs > 0;

    /// <summary>A camera whose driver has proved it, and that has rested since.</summary>
    public static async Task<OpeningDriverRig> RestedAsync()
    {
        var bench = await FeedBench.RestingAsync();
        return new OpeningDriverRig(bench);
    }

    /// <inheritdoc />
    public async Task SendNextAsync()
    {
        int read = Bench.Port.PicturesRead;
        if (_fails)
            (await NewestFeedAsync()).Die();
        else
            await FeedBench.AssertBecomesAsync(() => Bench.Port.TryMoveOn(ICameraOpeningRig.Pace),
                "no camera came to wait for its next picture");
        await FeedBench.AssertBecomesAsync(() => Bench.Port.HasDealtWith(read + 1) || !IsProgramThere,
            "nobody dealt with the picture");
    }

    /// <summary>The pretend feed of the last opening.</summary>
    public Task<PretendCameraFeed> NewestFeedAsync() => Bench.FeedAsync(Bench.Port.Openings);

    /// <summary>The pretend feed of an opening that has only just been asked for.</summary>
    public Task<PretendCameraFeed> NextFeedAsync() => Bench.FeedAsync(_openingsBefore + 1);

    /// <inheritdoc />
    public void Rest(TimeSpan time) => Bench.Clock.Advance(time);

    /// <inheritdoc />
    public void FailModule()
    {
        _fails = true;
        Bench.Stills.Fail(CameraCause.ExitFailed);
    }

    /// <inheritdoc />
    public void WarmUp() => Bench.Pi.Say(WarmPi);

    /// <summary>Stops the driver, whatever the test left open or broken.</summary>
    public async ValueTask DisposeAsync() =>
        await CameraBench.OutcomeOfAsync(Bench.Driver.StopAsync(CancellationToken.None));
}
