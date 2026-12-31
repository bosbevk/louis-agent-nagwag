using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Time;
using Nagwag.Devices.Emulators.Camera.Opening;
using Nagwag.Devices.Emulators.Camera.Sensor;
using Nagwag.Devices.Emulators.Health;

namespace Nagwag.Devices.Emulators.Camera;

/// <summary>
/// A camera with no hardware behind it: it aims at once within its reach of -35 to 35 on each axis, unless it is made
/// without motors, and takes its pictures from a folder. A test sets its failures, the scene's light and what comes of
/// focus, and sees what each picture was asked for with.
/// </summary>
/// <remarks>
/// Fowler's fake: a working object that takes a shortcut, here an aim kept in memory instead of a motor and a
/// picture read from a file instead of a sensor. It keeps the same contract as the real camera's driver, so the tools
/// and their tests are proved before any hardware exists, and the same tests later run on the real one.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed class PretendCamera : ICamera, IStaysOpen
{
    /// <summary>The only kind of picture the camera takes.</summary>
    private const string JpegExtension = ".jpg";

    /// <summary>How far the head turns on its motors.</summary>
    private static readonly AimReach Turning = new(new AngleRange(-35, 35), new AngleRange(-35, 35));

    /// <summary>All a camera without motors can face.</summary>
    private static readonly AimReach HomeAlone = new(new AngleRange(0, 0), new AngleRange(0, 0));

    private readonly Lock _gate = new();
    private readonly PretendHealth _health;
    private readonly Lazy<IReadOnlyList<string>> _pictures;
    private readonly List<PictureRequest> _requests = [];
    private string? _shown;
    private int _sceneReads;
    private int _openings;
    private int _closings;

    // The hold on it while it is open, and when the last one ended, on its clock's steady count.
    private PretendOpening? _held;
    private long? _heldUntil;

    /// <summary>A camera with motors, that faces home and shows the first of its pictures.</summary>
    public PretendCamera() : this(Turning, ICamera.Parts)
    {
    }

    /// <summary>A camera with this reach, which answers for these parts.</summary>
    private PretendCamera(AimReach reach, IReadOnlyList<DevicePart> parts)
    {
        Reach = reach;
        _health = new PretendHealth([.. parts]);
        _pictures = new Lazy<IReadOnlyList<string>>(ListPictures);
    }

    /// <summary>
    /// A camera without motors: it takes its pictures as any other, answers for its module alone and refuses every aim.
    /// </summary>
    public static PretendCamera WithoutMotors(TimeProvider? clock = null) =>
        new(HomeAlone, ICamera.FixedParts) { Clock = clock ?? TimeProvider.System };

    /// <summary>The folder it takes its pictures from: its own night pictures beside the program, unless set.</summary>
    public string PicturesFolder { get; init; } = Path.Combine(AppContext.BaseDirectory, "Camera", "Pictures");

    /// <summary>The clock a picture is stamped with.</summary>
    public TimeProvider Clock { get; init; } = TimeProvider.System;

    /// <inheritdoc />
    public AimAngles Aim { get; private set; } = AimAngles.Home;

    /// <inheritdoc />
    public AimReach Reach { get; }

    /// <summary>The Eye's own limits, as the real camera's driver keeps them.</summary>
    public PictureLimits Limits => PictureLimits.Provisional;

    /// <summary>Yes, on its own clock, with the pictures it shows.</summary>
    public bool CanStayOpen => true;

    /// <summary>How often it was opened to be held, whatever came of it.</summary>
    public int Openings => Volatile.Read(ref _openings);

    /// <summary>How many of those holds have ended.</summary>
    public int Closings => Volatile.Read(ref _closings);

    /// <summary>No: it has no real module to keep open, though it can be held open itself.</summary>
    public bool MayKeepItsModuleOpen => false;

    /// <summary>The lens, which a test tells what comes of each picture's focus.</summary>
    public PretendLens Lens { get; } = new();

    /// <summary>The image sensor, which a test tells what it says of each picture's light and framing.</summary>
    public PretendImageSensor Sensor { get; } = new();

    /// <summary>What each picture it began was asked for with, in order; one it refused isn't kept.</summary>
    public IReadOnlyList<PictureRequest> Requests
    {
        get
        {
            lock (_gate)
                return [.. _requests];
        }
    }

    /// <summary>
    /// Shows this picture from the folder at the next capture. Only the exact name of one of its pictures is taken.
    /// </summary>
    public void Show(string fileName)
    {
        // Only a name from the folder's own list, so no path can lead the camera out of its folder.
        if (!_pictures.Value.Contains(fileName, StringComparer.Ordinal))
            throw new ArgumentException(null, nameof(fileName));

        lock (_gate)
            _shown = fileName;
    }

    /// <summary>Makes one of the parts this camera answers for answer this health from now on.</summary>
    public void Answer(PartHealth health) => _health.Answer(health);

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        _health.CheckAsync(cancellationToken);

    /// <inheritdoc />
    public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken)
    {
        // A caller that has already given up gets no aim: the camera stays where it is.
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled(cancellationToken);

        // Without motors there is no head to turn or to fail, so even home is refused, and no part is called at fault.
        if (Reach.IsFixed)
            return Task.FromException(new NotSupportedException());

        // A head a test failed can't move: every aim fails as a real driver's does, naming the head and why, a lost
        // position too, before its reach is asked, and the health a test set goes on being answered.
        if (_health.FaultOf(DevicePart.HeadPosition) is { } headFault)
            return Task.FromException(headFault);

        // Past its reach on either axis the camera refuses on its own, whatever was checked before it was asked.
        if (!Reach.Allows(aim))
            return Task.FromException(new ArgumentOutOfRangeException(nameof(aim), aim, null));

        // Both axes change as one value, so a reader never sees half an aim.
        Aim = aim;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async Task<CameraFrame> CaptureAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // A module a test failed takes no picture: the capture fails as a real driver's does, naming the module.
        if (ModuleFault() is { } moduleFault)
            throw moduleFault;

        // Past its limits the camera refuses on its own, whatever was checked before it was asked.
        if (!Limits.Allows(request))
            throw new ArgumentOutOfRangeException(nameof(request), request, null);

        if (NextOfTheOpenCamera(request) is { } next)
            return await next.WaitAsync(cancellationToken) ?? throw RefusalAfterAnEnd();

        Keep(request);
        var jpeg = await File.ReadAllBytesAsync(Path.Combine(PicturesFolder, Shown()), cancellationToken);
        return FrameOf(jpeg, request);
    }

    /// <inheritdoc />
    public async Task<IOpenCamera> OpenAsync(SteadyMoment until, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var left = until.FindTimeLeft(Clock);
        if (left <= TimeSpan.Zero) throw new OperationCanceledException();

        // It may be open until its moment and no longer, and an opening is that already.
        using var atItsMoment = new CancellationTokenSource(left, Clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, atItsMoment.Token);
        var opening = BeginHold();
        try
        {
            if (await opening.NextAsync().WaitAsync(either.Token) is null)
            {
                ThrowIfItMayNotOpen();
                throw new CameraBusyException();
            }

            // Its owner's time to say something begins only now, with the camera in hand.
            opening.HoldOn(until);
            either.Token.ThrowIfCancellationRequested();
            return opening;
        }
        catch (OperationCanceledException)
        {
            await opening.LetGoAsync(LetGoWhy.Asked);
            throw;
        }
    }

    /// <summary>
    /// Refuses an opening while the module has failed, or is too warm to be open or nobody can tell.
    /// </summary>
    private void ThrowIfItMayNotOpen()
    {
        if (ModuleFault() is { } moduleFault) throw moduleFault;
        if (_health.Of(DevicePart.CameraModule).Reason is PartReason.Overheated or PartReason.HeatUnread)
            throw CameraHeldBackException.CreateKeptClosed();
    }

    /// <summary>
    /// Begins a hold, or refuses it: the module may not be opened, somebody holds it, or it still rests.
    /// </summary>
    private PretendOpening BeginHold()
    {
        ThrowIfItMayNotOpen();
        lock (_gate)
        {
            if (_held is not null) throw new InvalidOperationException();

            var left = _heldUntil is { } since
                ? OpenCameraLimits.RestAfterAHold - Clock.GetElapsedTime(since)
                : TimeSpan.Zero;
            if (left > TimeSpan.Zero) throw CameraHeldBackException.CreateTooSoon(left);

            Interlocked.Increment(ref _openings);
            return _held = new PretendOpening(TakeForTheHold, () => _health.Of(DevicePart.CameraModule), EndHold,
                Clock);
        }
    }

    /// <summary>Hears that the hold has ended, so the camera rests from now on.</summary>
    private void EndHold()
    {
        lock (_gate)
        {
            (_held, _heldUntil) = (null, Clock.GetTimestamp());
            Interlocked.Increment(ref _closings);
        }
    }

    /// <summary>The usual picture of what the camera shows now.</summary>
    private CameraFrame TakeForTheHold() =>
        FrameOf(File.ReadAllBytes(Path.Combine(PicturesFolder, Shown())), PictureRequest.Usual);

    /// <summary>
    /// The next picture of the open camera, which began with its settings and takes no others, or none at rest.
    /// </summary>
    private Task<CameraFrame?>? NextOfTheOpenCamera(PictureRequest request)
    {
        PretendOpening? held;
        lock (_gate) held = _held;
        if (held is not null && request != PictureRequest.Usual)
            throw new ArgumentOutOfRangeException(nameof(request), request, null);

        return held?.NextAsync();
    }

    /// <summary>What whoever still waited hears once a hold ended: the module's fault, or that it was busy.</summary>
    private Exception RefusalAfterAnEnd() => (Exception?)ModuleFault() ?? new CameraBusyException();

    /// <summary>The picture of these bytes taken now, as it was asked for.</summary>
    private CameraFrame FrameOf(byte[] jpeg, PictureRequest request) =>
        new(jpeg, Clock.GetUtcNow(), Sensor.AddTo(Lens.Read(request.Focus), request));

    /// <summary>How lit the scene is, as the camera answers it: what a test sets, unknown until then.</summary>
    public SceneLight Scene { get; set; } = SceneLight.Unknown;

    /// <summary>How many scene reads the camera has answered.</summary>
    public int SceneReads => Volatile.Read(ref _sceneReads);

    /// <inheritdoc />
    public Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken)
    {
        // A caller that has already given up gets no answer, and the read isn't counted.
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<SceneLight>(cancellationToken);

        // A module a test failed gives no frame to judge: the read fails as a capture does, naming the module.
        if (ModuleFault() is { } moduleFault)
            return Task.FromException<SceneLight>(moduleFault);

        Interlocked.Increment(ref _sceneReads);
        return Task.FromResult(Scene);
    }

    /// <summary>
    /// The fault that keeps the module from giving a picture, or none while it is ok or only degraded, since a slowed
    /// camera still works.
    /// </summary>
    private PartFailedException? ModuleFault() =>
        _health.Of(DevicePart.CameraModule).Condition == PartCondition.Degraded
            ? null
            : _health.FaultOf(DevicePart.CameraModule);

    /// <summary>Keeps what a picture was asked for with.</summary>
    private void Keep(PictureRequest request)
    {
        lock (_gate)
            _requests.Add(request);
    }

    /// <summary>
    /// The picture a capture takes: the one shown, or the first by name. A folder with none is refused.
    /// </summary>
    private string Shown()
    {
        var pictures = _pictures.Value;
        if (pictures.Count == 0)
            throw new InvalidOperationException();

        lock (_gate)
            return _shown ?? pictures[0];
    }

    /// <summary>The folder's pictures, by name, read once on first use.</summary>
    private IReadOnlyList<string> ListPictures() =>
    [
        .. Directory.EnumerateFiles(PicturesFolder)
            .Select(Path.GetFileName)
            .OfType<string>()
            .Where(name => name.EndsWith(JpegExtension, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
    ];
}
