using Nagwag.Devices.Drivers.Board.Heat.Hardware;
using Nagwag.Devices.Drivers.Board.Heat.Hardware.Sysfs;

namespace Nagwag.Devices.Drivers.Tests.Board.Heat.Rigs;

/// <summary>
/// The real thermometer as a rig, over a temporary folder laid out as the kernel's is. Only what a file can't do by
/// itself, to hang or to throw what nobody expects, is staged as it is opened.
/// </summary>
public sealed class SysfsPiThermometerRig : IPiThermometerRig
{
    /// <summary>How long, in real time, the last read may take to come back before the folder goes.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly string _folder = Directory.CreateTempSubdirectory("nagwag-heat-").FullName;
    private readonly string _temperatureFile;
    private readonly ManualResetEventSlim _mayGoOn = new();
    private TaskCompletionSource? _nextHang;
    private volatile bool _readsFail;
    private int _startedReads;
    private int _answeredReads;

    /// <summary>A Pi whose chip is at 50 °C.</summary>
    public SysfsPiThermometerRig()
    {
        string zone = Directory.CreateDirectory(Path.Combine(_folder, "thermal_zone0")).FullName;
        File.WriteAllText(Path.Combine(zone, "type"), "cpu-thermal\n");
        _temperatureFile = Path.Combine(zone, "temp");
        Thermometer = new SysfsPiThermometer(_folder, ReadText);

        Show(50);
    }

    /// <inheritdoc />
    public IPiThermometer Thermometer { get; }

    /// <inheritdoc />
    public int StartedReads => Volatile.Read(ref _startedReads);

    /// <inheritdoc />
    public int AnsweredReads => Volatile.Read(ref _answeredReads);

    /// <inheritdoc />
    public void Show(double celsius)
    {
        File.WriteAllText(_temperatureFile, $"{(long)Math.Round(celsius * 1000)}\n");
        _readsFail = false;
    }

    /// <inheritdoc />
    public void Refuse()
    {
        File.Delete(_temperatureFile);
        _readsFail = false;
    }

    /// <inheritdoc />
    public void FailReads() => _readsFail = true;

    /// <inheritdoc />
    public Task HangNextRead()
    {
        var hang = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _mayGoOn.Reset();
        Volatile.Write(ref _nextHang, hang);
        return hang.Task;
    }

    /// <inheritdoc />
    public void LetGo() => _mayGoOn.Set();

    /// <summary>Lets go of a read that still hangs, and takes the folder away once it has come back.</summary>
    public void Dispose()
    {
        LetGo();
        SpinWait.SpinUntil(() => AnsweredReads == StartedReads, Patience);
        Directory.Delete(_folder, true);
    }

    /// <summary>Reads one of the zone's files, and its temperature as the test wants that to go.</summary>
    private string ReadText(string path)
    {
        if (Path.GetFileName(path) is not "temp") return File.ReadAllText(path);

        Interlocked.Increment(ref _startedReads);
        try
        {
            HangIfAsked();
            return _readsFail ? throw new InvalidOperationException() : File.ReadAllText(path);
        }
        finally
        {
            Interlocked.Increment(ref _answeredReads);
        }
    }

    /// <summary>Holds this read until the test lets it go, when it is the one meant to hang.</summary>
    private void HangIfAsked()
    {
        if (Interlocked.Exchange(ref _nextHang, null) is not { } hang) return;

        hang.SetResult();
        _mayGoOn.Wait();
    }
}
