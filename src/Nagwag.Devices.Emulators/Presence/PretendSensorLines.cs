using Nagwag.Devices.Drivers.Board;
using Nagwag.Devices.Drivers.Presence.Hardware;

namespace Nagwag.Devices.Emulators.Presence;

/// <summary>
/// The board's presence lines with no board: a pretend line on each pin, which a test sets, and the same rules the
/// real lines keep. A pin is given once, a pin that isn't usable is refused, and a read after the lines are disposed
/// throws.
/// </summary>
/// <remarks>
/// Fowler's fake, at the presence driver's lines port: the real driver is built over it unchanged, so who makes the
/// lines and who lets them go can be tested with no pin opened.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendSensorLines : ISensorLines
{
    private readonly Lock _gate = new();
    private readonly Dictionary<int, PretendSensorLine> _lines = [];
    private readonly List<int> _taken = [];
    private int _disposals;
    private int _readsAfterDisposal;

    /// <summary>The pins given so far, in the order they were taken.</summary>
    public IReadOnlyList<int> Taken
    {
        get
        {
            lock (_gate)
                return [.. _taken];
        }
    }

    /// <summary>How many times the lines were disposed.</summary>
    public int Disposals
    {
        get
        {
            lock (_gate)
                return _disposals;
        }
    }

    /// <summary>How many reads came after the lines were disposed.</summary>
    public int ReadsAfterDisposal
    {
        get
        {
            lock (_gate)
                return _readsAfterDisposal;
        }
    }

    /// <summary>The pretend line on this pin, for a test to set, whether or not it was taken yet.</summary>
    public PretendSensorLine Line(int pin)
    {
        lock (_gate)
        {
            if (_lines.TryGetValue(pin, out var line)) return line;
            return _lines[pin] = new PretendSensorLine();
        }
    }

    /// <inheritdoc />
    public ISensorLine TakeLine(int pin)
    {
        if (!UsablePins.Has(pin)) throw new ArgumentOutOfRangeException(nameof(pin), pin, null);
        lock (_gate)
        {
            // Two lines on one pin would each read the other's sensor.
            if (_taken.Contains(pin)) throw new ArgumentException(null, nameof(pin));
            _taken.Add(pin);
        }

        return new TakenLine(this, Line(pin));
    }

    /// <summary>Counts the disposal. The lines are gone from the first one on.</summary>
    public void Dispose()
    {
        lock (_gate)
            _disposals++;
    }

    /// <summary>Reads the pin's pretend line, or throws and counts the read when the lines are gone.</summary>
    private bool Read(PretendSensorLine line)
    {
        lock (_gate)
        {
            if (_disposals > 0)
            {
                _readsAfterDisposal++;
                throw new ObjectDisposedException(nameof(PretendSensorLines));
            }
        }

        return line.Read();
    }

    /// <summary>A line given to the driver: it reads through the lines, so it knows when they are gone.</summary>
    private sealed class TakenLine(PretendSensorLines owner, PretendSensorLine line) : ISensorLine
    {
        /// <inheritdoc />
        public bool Read() => owner.Read(line);
    }
}
