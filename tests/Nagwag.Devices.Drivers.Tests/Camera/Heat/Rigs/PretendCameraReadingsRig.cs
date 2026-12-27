using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Camera.Heat;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Rigs;

/// <summary>The pretend camera and its pretend switch as a rig.</summary>
public sealed class PretendCameraReadingsRig : ICameraReadingsRig
{
    private readonly PretendCameraHardware _camera = new();
    private readonly PretendCameraPower _power = new();
    private HungCall? _hung;

    /// <inheritdoc />
    public ICameraPower Power => _power;

    /// <inheritdoc />
    public int StartedReads => _power.StartedReads;

    /// <inheritdoc />
    public Task<CameraStill> TakeStillAsync(double? celsius)
    {
        _camera.SetSensorCelsius(celsius);
        return _camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
    }

    /// <inheritdoc />
    public void SwitchOn() => _power.Show(CameraPowerStatus.On);

    /// <inheritdoc />
    public void SwitchOff() => _power.Show(CameraPowerStatus.Off);

    /// <inheritdoc />
    public void Refuse() => _power.Show(CameraPowerStatus.NotKnown);

    /// <inheritdoc />
    public void FailReads() => _power.FailReads();

    /// <inheritdoc />
    public Task HangNextRead()
    {
        _hung = _power.HangRead();
        return _hung.Reached;
    }

    /// <inheritdoc />
    public void LetGo() => _hung?.LetGo();

    /// <summary>Lets go of a read that still hangs.</summary>
    public void Dispose() => LetGo();
}
