using Nagwag.Devices.Drivers.Board.Heat.Hardware;
using Nagwag.Devices.Emulators.Board;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Board.Heat.Rigs;

/// <summary>The pretend thermometer as a rig.</summary>
public sealed class PretendPiThermometerRig : IPiThermometerRig
{
    private readonly PretendPiThermometer _thermometer = new();
    private HungCall? _hung;

    /// <inheritdoc />
    public IPiThermometer Thermometer => _thermometer;

    /// <inheritdoc />
    public int StartedReads => _thermometer.StartedReads;

    /// <inheritdoc />
    public int AnsweredReads => _thermometer.AnsweredReads;

    /// <inheritdoc />
    public void Show(double celsius) => _thermometer.Show(celsius);

    /// <inheritdoc />
    public void Refuse() => _thermometer.Refuse();

    /// <inheritdoc />
    public void FailReads() => _thermometer.FailReads();

    /// <inheritdoc />
    public Task HangNextRead()
    {
        _hung = _thermometer.HangRead();
        return _hung.Reached;
    }

    /// <inheritdoc />
    public void LetGo() => _hung?.LetGo();

    /// <summary>Lets go of a read that still hangs.</summary>
    public void Dispose() => LetGo();
}
