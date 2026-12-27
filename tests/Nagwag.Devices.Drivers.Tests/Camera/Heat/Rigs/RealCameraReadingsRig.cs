using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware.Power;
using Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Rigs;

/// <summary>
/// The two real readers as a rig, with no camera: the still adapter over a child the rig plays, and the power's reader
/// over an ordinary folder laid out as the kernel's is.
/// </summary>
public sealed class RealCameraReadingsRig : ICameraReadingsRig
{
    private readonly string _folder = Directory.CreateTempSubdirectory("nagwag-camera-readings-").FullName;
    private readonly List<FakeStillChild> _children = [];
    private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _letGo = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly RpicamCameraHardware _camera;
    private readonly SysfsCameraPower _power;
    private volatile bool _readsFail;
    private int _hangs;
    private int _startedReads;

    /// <summary>A camera at rest, its power off.</summary>
    public RealCameraReadingsRig()
    {
        _camera = new RpicamCameraHardware(new StillSettings(), RpicamLimits.Provisional, new FakeTimeProvider(),
            FakeStillChild.StartingInto(_children), () => null);
        _power = new SysfsCameraPower(_folder, ReadText);
        SwitchOff();
    }

    /// <inheritdoc />
    public ICameraPower Power => _power;

    /// <inheritdoc />
    public int StartedReads => Volatile.Read(ref _startedReads);

    /// <summary>The folder the kernel would keep for this camera's chip.</summary>
    private string Chip => Path.Combine(_folder, "10-001a");

    /// <inheritdoc />
    public Task<CameraStill> TakeStillAsync(double? celsius)
    {
        var capture = _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        string line = celsius is null
            ? FakeStillChild.WallClockLine
            : FormattableString.Invariant($"SensorTemperature={celsius:F6}");
        _children[^1].Exit(0, FakeStillChild.WithMetadata(line));

        return capture;
    }

    /// <inheritdoc />
    public void SwitchOn() => Write("active\n");

    /// <inheritdoc />
    public void SwitchOff() => Write("suspended\n");

    /// <inheritdoc />
    public void Refuse() => Directory.Delete(Chip, true);

    /// <inheritdoc />
    public void FailReads() => _readsFail = true;

    /// <inheritdoc />
    public Task HangNextRead()
    {
        Volatile.Write(ref _hangs, 1);
        return _reached.Task;
    }

    /// <inheritdoc />
    public void LetGo() => _letGo.TrySetResult();

    /// <summary>Lets go of a read that still hangs, and takes the camera and its folder away.</summary>
    public void Dispose()
    {
        LetGo();
        _camera.Dispose();
        Directory.Delete(_folder, true);
    }

    /// <summary>Puts this word where the kernel says whether the chip has its power.</summary>
    private void Write(string word)
    {
        _readsFail = false;
        string power = Directory.CreateDirectory(Path.Combine(Chip, "power")).FullName;
        File.WriteAllText(Path.Combine(power, "runtime_status"), word);
    }

    /// <summary>Reads one of the kernel's files, unless this read is to hang first or to throw.</summary>
    private string ReadText(string path)
    {
        Interlocked.Increment(ref _startedReads);
        string text = File.ReadAllText(path);
        if (Interlocked.Exchange(ref _hangs, 0) == 1)
        {
            // It holds its caller's very thread, as a read stuck in the kernel does.
            _reached.TrySetResult();
            _letGo.Task.Wait();
        }

        // Not one of the failures the kernel gives, so the reader lets it through.
        return _readsFail ? throw new InvalidOperationException() : text;
    }
}
