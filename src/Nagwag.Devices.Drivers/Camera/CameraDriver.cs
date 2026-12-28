using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Power;
using Nagwag.Devices.Drivers.Camera.Heat.Watch;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Camera.Searching;

namespace Nagwag.Devices.Drivers.Camera;

/// <summary>
/// The camera module, with no motors to turn it: stills through the camera's port, taken only once a still at the start
/// has proved the module, and every aim refused. A failed still or too much heat holds the module down until a trial
/// still comes back, and a stop calls off a still in flight and fails if a child is left.
/// </summary>
/// <remarks>
/// Ports and Adapters: the driver is written once over <see cref="ICameraHardware"/>, so the pretend hardware and the
/// still utility on the board run the very same code, and a port's failure reaches the device as the module's fault.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class CameraDriver : ICamera, IQualifies, IProvesAgain, IReportsWarmth, IStops
{
    /// <summary>All a camera without motors can face.</summary>
    private static readonly AimReach HomeAlone = new(new AngleRange(0, 0), new AngleRange(0, 0));

    private readonly CancellationTokenSource _stopping = new();
    private readonly CameraModuleState _state;
    private readonly PictureStamps _stamps;
    private readonly ICameraHardware _hardware;
    private readonly HeatWatch _watch;
    private readonly CameraHeat _heat;
    private readonly CameraNotes _notes;
    private readonly AnotherProgramSearch _search;
    private readonly TimeProvider _clock;

    /// <summary>
    /// A driver over this camera hardware, noting what it finds here and timing by this clock. The watch is the
    /// driver's to start and to end, and tells that camera's own heat: the very one a camera that can stay open was
    /// made with, or it is refused.
    /// </summary>
    public CameraDriver(ICameraHardware hardware, HeatWatch watch, ICameraJournal journal, TimeProvider clock)
    {
        var heat = watch.Heat;
        if (hardware.CanStayOpen && hardware.OwnHeat != heat) throw new ArgumentException(null, nameof(watch));

        _watch = watch;
        _heat = heat;
        _state = new CameraModuleState(clock);
        _notes = new CameraNotes(journal, clock);
        _stamps = new PictureStamps(_state, _notes.Write);

        // A camera that can stay open tells the heat itself, since only it knows a single still from a picture of an
        // open camera.
        _hardware = hardware.CanStayOpen ? hardware : new MeasuredStills(hardware, heat);
        _search = new AnotherProgramSearch(_hardware, heat, _state, _notes);
        _clock = clock;
    }

    /// <summary>The camera never turns, so it always faces home.</summary>
    public AimAngles Aim => AimAngles.Home;

    /// <summary>Home alone, on both axes.</summary>
    public AimReach Reach => HomeAlone;

    /// <inheritdoc />
    public PictureLimits Limits => PictureLimits.Provisional;

    /// <summary>As its own hardware can, whatever its heat allows now.</summary>
    public bool MayKeepItsModuleOpen => _hardware.CanStayOpen;

    /// <summary>Ends once the journal has been given every note made so far.</summary>
    internal Task NotesWritten => _notes.AllWritten;

    /// <summary>How the camera stands now, by its port and its heat.</summary>
    private CameraStanding Standing => CameraStanding.ReadFrom(_hardware, _heat);

    /// <summary>
    /// Has the camera's heat watched, gives its first reading 2 seconds at most, then takes one usual still and lets it
    /// go, proving the module. One that proves nothing owes a trial, for as long as it takes; a watch that can't start
    /// leaves the module down until the device starts again.
    /// </summary>
    public async Task QualifyAsync(CancellationToken cancellationToken)
    {
        // First of all, since a start called off before it got here still owes a trial, and no trial comes unwatched.
        StartTheWatch();
        cancellationToken.ThrowIfCancellationRequested();

        // Before the still and no part of it: a start that ends here has taken no photo, so no rest begins for one.
        using (var ended = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _stopping.Token))
            await _watch.WaitForTheFirstRoundAsync(ended.Token);
        cancellationToken.ThrowIfCancellationRequested();
        await TakeStillAsync(_hardware.ProveAsync, cancellationToken);
    }

    /// <summary>
    /// Whether a trial may begin now: a still failed, the start's own too, the open camera was lost, somebody else's
    /// program was in the way, or it was too hot or nobody could tell, and the camera is watched, has rested since and
    /// can be closed. Ask it in every state, since asking while it can't be closed is what starts the rest again.
    /// </summary>
    public bool IsTrialDue => _state.IsTrialDue(Standing);

    /// <summary>
    /// Looks for somebody else's program when a trial is due and, with none there and the heat allowing it, takes one
    /// usual still and answers whether it came back, which makes the module ok. One that fails holds it down for its
    /// own reason, and one called off changes nothing but what is known of the heat and when the next may come.
    /// </summary>
    public async Task<bool> TakeTrialAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!IsTrialDue) return false;

        // The port forgets a loss at the first good picture, which comes before this trial has come back.
        NoteTrouble();
        _state.KeepLoss(_hardware.Lost);

        // The look comes before the heat is asked, so whoever is in the way is seen to go while it is too warm too.
        if (_search.Look() is not null || Standing.Allowed is not { MayProveItself: true } allowed)
            return false;

        // Never through the refusal a capture meets: the module is down, and this still is the only way out of that.
        await TakeStillAsync(_hardware.ProveAsync, cancellationToken);
        if (allowed.IsCoolingPhotoDue)
            _notes.Write(new CameraNote(DevicePart.CameraModule, CameraFinding.CoolingPhotoTaken));
        return true;
    }

    /// <summary>
    /// Takes one round of the watch over the camera's power, begun before that power was read. While it is on with no
    /// program of ours there, the same round looks whether somebody else's program is why.
    /// </summary>
    internal void TakeRound(CameraLook look, CameraPowerStatus power) => _search.TakeRound(look, power);

    /// <summary>
    /// Keeps a picture that missed its deadline as the module's failure, so only a still that comes back makes it ok
    /// again. A failure held already keeps its own reason, and another part's calls change nothing.
    /// </summary>
    public void KeepTimeout(IReadOnlyList<DevicePart> parts)
    {
        if (parts.Contains(DevicePart.CameraModule)) _state.KeepTimeout();
    }

    /// <inheritdoc />
    public async Task<CameraFrame> CaptureAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        NoteTrouble();
        _state.ThrowIfDown(Standing);

        // Past its limits the driver refuses on its own: the still utility sends the lens anywhere without a word.
        if (!Limits.Allows(request))
            throw new ArgumentOutOfRangeException(nameof(request), request, null);

        var before = _clock.GetUtcNow();
        var still = await TakeStillAsync(calledOff => _hardware.CaptureStillAsync(request, calledOff),
            cancellationToken);

        // A caller who gave up while the still was taken gets no picture, and nothing is noted of its time.
        cancellationToken.ThrowIfCancellationRequested();
        var after = _clock.GetUtcNow();
        return new CameraFrame(still.Jpeg, _stamps.StampOf(still, before, after), still.Reading);
    }

    /// <summary>
    /// Answers that it can't judge the light, and takes no still for that: no way of judging this camera's frames has
    /// been measured. A module already known to be down fails, as a capture does.
    /// </summary>
    public async Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        NoteTrouble();
        _state.ThrowIfDown(Standing);
        return SceneLight.Unknown;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<IReadOnlyList<PartHealth>>(cancellationToken);

        // The health round comes whether or not anybody asks for a picture, so a trouble is soon noted. Only a log that
        // is stuck may lose that note, and the answer below says the trouble all the same.
        NoteTrouble();
        return Task.FromResult<IReadOnlyList<PartHealth>>([_state.Health(Standing)]);
    }

    /// <inheritdoc />
    public WarmthReply ReadWarmth() => _heat.ReadWarmth();

    /// <summary>
    /// Refuses every aim, home too, as something this camera can't do, never as a part's fault.
    /// </summary>
    public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled(cancellationToken);

        // Without motors there is no head to turn or to fail, so even home is never said to be reached.
        return Task.FromException(new NotSupportedException());
    }

    /// <summary>
    /// Refuses every still from now on, calls off any in flight and closes a camera kept open, its heat watched until
    /// every child is gone; one it can't see gone by its deadline fails the stop, as a module that can't be closed. Any
    /// stop then waits a second at most for the last notes, never past its deadline, and a second one does no more.
    /// </summary>
    public Task StopAsync(CancellationToken cancellationToken) =>
        _notes.WriteOutAfterAsync(CloseDownAsync(cancellationToken), cancellationToken);

    /// <summary>
    /// Ends the camera and its watch, or answers at once when an earlier stop did, and makes the notes of a stop.
    /// </summary>
    private async Task CloseDownAsync(CancellationToken cancellationToken)
    {
        // Read before the closing, since nobody may ask anything after it.
        var (lost, isLeftOn) = (_hardware.Lost, _heat.IsLeftOn);
        if (_state.TakeTheStop() is not { } inFlight)
        {
            _notes.WriteTrouble(lost, isLeftOn);
            return;
        }

        bool isClosed;
        try
        {
            isClosed = await HasClosedAsync(inFlight, cancellationToken);
        }
        finally
        {
            // Last, however the closing went, since a camera that runs on is a warm one.
            await _watch.StopAsync();
            _notes.WriteTrouble(lost, isLeftOn);
        }

        if (isClosed) return;

        _notes.Write(new CameraNote(DevicePart.CameraModule, CameraFinding.ChildOutlivedStop));
        throw new PartFailedException(DevicePart.CameraModule, PartReason.CannotClose);
    }

    /// <summary>
    /// Starts the watch over the camera's heat, or fails this start of the module: unwatched, it takes no photo.
    /// </summary>
    private void StartTheWatch()
    {
        try
        {
            _watch.Start(TakeRound);
        }
        catch (Exception failed)
        {
            // Whatever it was, it is this part's failure alone, and the rest of the device starts.
            _heat.HearThatNobodyWatches();
            throw _state.RefuseUnwatched(failed.Message);
        }
    }

    /// <summary>
    /// Calls off these stills and closes the camera, and answers whether every child was seen gone before the deadline.
    /// </summary>
    private async Task<bool> HasClosedAsync(Task inFlight, CancellationToken cancellationToken)
    {
        await _stopping.CancelAsync();

        // The camera is closed even when the stills used up the deadline, so an open one is never left running.
        bool stillsEnded = await CameraEnding.HasEndedAsync(inFlight, cancellationToken);
        bool closed = await CameraEnding.HasEndedAsync(_hardware.StopAsync(), cancellationToken);

        // The port is asked only once every still has ended, so a child the last of them left behind is counted too.
        if (stillsEnded && closed && !_hardware.HoldsAChild) return true;

        _state.MarkUnreaped();
        return false;
    }

    /// <summary>
    /// Takes one still through the port, as a proof or a capture, called off by the caller or the stop, and keeps what
    /// it shows of the module; a failure the port names reaches the caller as the module's fault. A camera that is too
    /// hot or can't be closed refuses it, and so does a slowed one when it comes too soon, which is no failure.
    /// </summary>
    private async Task<CameraStill> TakeStillAsync(Func<CancellationToken, Task<CameraStill>> takeAsync,
        CancellationToken cancellationToken)
    {
        var ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Exception? refused = null;
        CameraStill still;
        bool hasCleared;
        _state.Enter(ended.Task, Standing);
        try
        {
            // Asked here for every still, since a start asks nothing before it and the heat may have changed since a
            // caller or a trial was let in.
            Standing.ThrowIfItMayTakeNoStill();
            using var bounded = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _stopping.Token);
            still = await takeAsync(bounded.Token);

            // One that comes back after its call-off is thrown away before this, so what is kept here proves the
            // module, whatever ends later.
            hasCleared = _state.KeepStill();
            _notes.ForgetFailures();
        }
        catch (Exception refusal)
            when (refusal is CameraHeldBackException or CameraBusyException or PartFailedException
                  || PictureRequest.IsRefusedBy(refusal))
        {
            // The camera is stopped or held back by its heat, busy, can't be closed, or can't take such a picture. No
            // still was taken, so nothing is kept of it and no rest between two photos begins.
            refused = refusal;
            if (refusal is CameraHeldBackException) throw _state.RefuseAfterAClosing(Standing);
            throw;
        }
        catch (CaptureFailedException failed)
        {
            // Kept before it is noted, so whoever reads the note finds the module down.
            _state.KeepFailure(failed);
            _search.HearIfItCantClose(failed);
            NoteTrouble();
            _notes.WriteFailedStill(failed);

            // Another program's name is told in that one note, and goes no further.
            string? said = failed.Program is null ? failed.Detail : null;
            throw new PartFailedException(DevicePart.CameraModule, failed.Reason, said);
        }
        finally
        {
            _state.Leave(ended.Task, refused);
            ended.SetResult();
        }

        // Told only now, so whoever reads it finds the camera proved.
        if (hasCleared) _notes.Write(new CameraNote(DevicePart.CameraModule, CameraFinding.ModuleProvedAgain));
        return still;
    }

    /// <summary>Notes what the port and the heat tell of now that lasts, each once.</summary>
    private void NoteTrouble() => _notes.WriteTrouble(_hardware.Lost, _heat.IsLeftOn);
}
