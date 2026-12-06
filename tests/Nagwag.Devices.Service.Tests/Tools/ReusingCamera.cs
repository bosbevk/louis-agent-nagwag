using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;

namespace Nagwag.Devices.Service.Tests.Tools;

/// <summary>
/// A camera whose driver writes every picture into the same buffer, as a real driver may: each picture is the buffer
/// filled with its number, one for the first. A picture must be its own before the next one is taken.
/// </summary>
internal sealed class ReusingCamera(int size) : ICamera
{
    private readonly byte[] _buffer = new byte[size];
    private byte _taken;

    /// <inheritdoc />
    public int Degrees { get; private set; }

    /// <inheritdoc />
    public PanLimits Reach { get; } = new(-35, 35);

    /// <summary>The bytes of the picture with this number, as the camera took it.</summary>
    public byte[] Picture(byte number) => Enumerable.Repeat(number, size).ToArray();

    /// <inheritdoc />
    public Task PanToAsync(int degrees, CancellationToken cancellationToken)
    {
        Degrees = degrees;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<CameraFrame> CaptureAsync(CancellationToken cancellationToken)
    {
        // The same array every time, written over with the next picture.
        _taken++;
        Array.Fill(_buffer, _taken);
        return Task.FromResult(new CameraFrame(_buffer, DateTimeOffset.UnixEpoch));
    }
}
