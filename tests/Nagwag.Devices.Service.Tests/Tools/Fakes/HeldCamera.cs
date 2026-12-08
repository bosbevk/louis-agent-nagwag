using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Tests.Tools.Fakes;

/// <summary>
/// A camera that stays mid-aim, or mid-picture, until the test lets it go, so a test can ask for more while the
/// camera is busy, or cancel what is under way. Cancelled, an aim stops at the aim the test chose as the one it
/// reached. Made deaf, it ignores a picture's token and answers only when the test lets it go.
/// </summary>
internal sealed class HeldCamera(AimAngles stopsAt, bool deaf = false) : ICamera
{
    private readonly TaskCompletionSource _letGo = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _turning = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _capturing = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _cancelled = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private AimAngles _aim = AimAngles.Home;
    private AimAngles? _aimAsked;
    private int _asked;
    private int _capturesAsked;
    private int _aimReads;

    /// <summary>Where the head last stopped; each read is counted, so a test can see when a caller looked.</summary>
    public AimAngles Aim
    {
        get
        {
            Interlocked.Increment(ref _aimReads);
            return Volatile.Read(ref _aim);
        }
        private set => Volatile.Write(ref _aim, value);
    }

    /// <summary>How many times anything read where the head stopped.</summary>
    public int AimReads => Volatile.Read(ref _aimReads);

    /// <summary>The last aim that reached the camera, or nothing before the first.</summary>
    public AimAngles? AimAsked => Volatile.Read(ref _aimAsked);

    /// <summary>
    /// Puts the head at this aim as though an earlier move had left it there, past the settings' ranges too, without
    /// asking the camera or counting a read.
    /// </summary>
    public void Place(AimAngles aim) => Aim = aim;

    /// <inheritdoc />
    public AimReach Reach { get; } = new(new AngleRange(-35, 35), new AngleRange(-35, 35));

    /// <summary>Both its parts are ok; a held camera is only ever slow.</summary>
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PartHealth>>(
            [PartHealth.Ok(DevicePart.CameraModule), PartHealth.Ok(DevicePart.HeadPosition)]);

    /// <summary>How many aims reached the camera.</summary>
    public int Asked => Volatile.Read(ref _asked);

    /// <summary>How many pictures the camera was asked for.</summary>
    public int CapturesAsked => Volatile.Read(ref _capturesAsked);

    /// <summary>Done once an aim has reached the camera and it has started turning.</summary>
    public Task Turning => _turning.Task;

    /// <summary>Done once a picture was asked for and the camera has started taking it.</summary>
    public Task Capturing => _capturing.Task;

    /// <summary>Done once a turn's or a picture's token was cancelled and the camera stopped.</summary>
    public Task Cancelled => _cancelled.Task;

    /// <summary>Lets the work under way finish, and every turn or picture after it finish at once.</summary>
    public void LetGo() => _letGo.TrySetResult();

    /// <inheritdoc />
    public async Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken)
    {
        Volatile.Write(ref _aimAsked, aim);
        Interlocked.Increment(ref _asked);
        _turning.TrySetResult();

        try
        {
            await _letGo.Task.WaitAsync(cancellationToken);
            Aim = aim;
        }
        // A cancelled aim stops part of the way, and the camera faces the aim it reached.
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Aim = stopsAt;
            _cancelled.TrySetResult();
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<CameraFrame> CaptureAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _capturesAsked);
        _capturing.TrySetResult();

        try
        {
            // A deaf camera hears no cancellation, as a driver that ignores its token wouldn't.
            await _letGo.Task.WaitAsync(deaf ? CancellationToken.None : cancellationToken);
            return new CameraFrame([0xFF, 0xD8], DateTimeOffset.UnixEpoch);
        }
        // A cancelled picture is never taken.
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _cancelled.TrySetResult();
            throw;
        }
    }
}
