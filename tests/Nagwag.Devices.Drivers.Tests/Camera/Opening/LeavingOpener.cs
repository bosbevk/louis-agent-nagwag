using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed.Holding;
using Nagwag.Devices.Drivers.Camera.Holding;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Camera.Searching;
using Nagwag.Devices.Drivers.Camera.Taking;
using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;

namespace Nagwag.Devices.Drivers.Tests.Camera.Opening;

/// <summary>
/// An open camera whose owner leaves in the moment between its first picture and the hold being theirs, so that moment
/// needs no race.
/// </summary>
internal sealed class LeavingOpener(FedCameraHardware camera, CancellationTokenSource leaving) : IOpensForAHolder
{
    private readonly IOpensForAHolder _camera = camera;

    /// <inheritdoc />
    public async Task<CameraStill> OpenAsync(IPictureHolder holder, CancellationToken cancellationToken)
    {
        var still = await _camera.OpenAsync(holder, cancellationToken);
        await leaving.CancelAsync();
        return still;
    }

    /// <inheritdoc />
    public Task CloseAsync(IPictureHolder holder) => _camera.CloseAsync(holder);

    /// <summary>Who may hold this camera, put together as the driver does over the same bench.</summary>
    public CameraHolding BuildHolding(FeedBench bench)
    {
        var state = new CameraModuleState(bench.Clock);

        // As its proof at the start leaves it.
        state.KeepStill();
        var notes = new CameraNotes(bench.Journal, bench.Clock);
        var search = new AnotherProgramSearch(camera, bench.Heat, state, notes);
        var taker = new StillTaker(camera, bench.Heat, state, notes, search, CancellationToken.None);
        return new CameraHolding(this, taker, state, new PictureStamps(state, notes.Write), notes, bench.Clock);
    }
}
