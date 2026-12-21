using Nagwag.Devices.Drivers.Presence.Hardware;

namespace Nagwag.Devices.Emulators.Presence;

/// <summary>
/// A pretend output line of the presence sensor, the heat sensor's or the radar's: low until a test sets it, and a
/// read a test made fail throws, as a pin that can't be read does. It counts its reads, so a test can wait for one.
/// </summary>
/// <remarks>
/// Fowler's fake, at the presence driver's line port: the driver that will run on the farm reads it unchanged, so a
/// line stuck high or one that can't be read is proved before any sensor is wired.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendSensorLine : ISensorLine
{
    private readonly Lock _gate = new();
    private bool _high;
    private bool _fails;
    private int _reads;

    /// <summary>How many times the line was read, the reads that failed included.</summary>
    public int Reads
    {
        get
        {
            lock (_gate)
                return _reads;
        }
    }

    /// <summary>Makes the line read high or low from now on, and readable again.</summary>
    public void Set(bool high)
    {
        lock (_gate)
        {
            _high = high;
            _fails = false;
        }
    }

    /// <summary>Makes every read from now on fail, until a test sets the line again.</summary>
    public void FailReads()
    {
        lock (_gate)
            _fails = true;
    }

    /// <inheritdoc />
    public bool Read()
    {
        lock (_gate)
        {
            _reads++;
            if (_fails) throw new IOException();
            return _high;
        }
    }
}
