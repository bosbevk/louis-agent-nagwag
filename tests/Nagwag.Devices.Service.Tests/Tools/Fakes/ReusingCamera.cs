using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Tests.Tools.Fakes;

/// <summary>
/// A camera whose driver writes every picture into the same buffer, as a real driver may: each picture is the buffer
/// filled with its number, one for the first. A picture must be its own before the next one is taken.
/// </summary>
internal sealed class ReusingCamera(int size) : ICamera
{
    private readonly byte[] _buffer = new byte[size];
    private byte _taken;

    /// <inheritdoc />
    public AimAngles Aim { get; private set; } = AimAngles.Home;

    /// <inheritdoc />
    public AimReach Reach { get; } = new(new AngleRange(-35, 35), new AngleRange(-35, 35));

    /// <inheritdoc />
    public PictureLimits Limits => PictureLimits.Provisional;

    /// <summary>No: it has no module to keep open.</summary>
    public bool MayKeepItsModuleOpen => false;

    /// <summary>Both its parts are ok; only its buffer is shared.</summary>
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PartHealth>>(
            [PartHealth.Ok(DevicePart.CameraModule), PartHealth.Ok(DevicePart.HeadPosition)]);

    /// <summary>The bytes of the picture with this number, as the camera took it.</summary>
    public byte[] Picture(byte number) => Enumerable.Repeat(number, size).ToArray();

    /// <inheritdoc />
    public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken)
    {
        Aim = aim;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<CameraFrame> CaptureAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        // The same array every time, written over with the next picture.
        _taken++;
        Array.Fill(_buffer, _taken);
        return Task.FromResult(new CameraFrame(_buffer, DateTimeOffset.UnixEpoch, PictureReading.NotSaid));
    }

    /// <inheritdoc />
    public Task<SceneLight> ReadSceneLightAsync(CancellationToken cancellationToken) =>
        Task.FromResult(SceneLight.Unknown);
}
