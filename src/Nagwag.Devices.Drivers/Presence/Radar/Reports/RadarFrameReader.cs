using System.Runtime.InteropServices;

namespace Nagwag.Devices.Drivers.Presence.Radar.Reports;

/// <summary>
/// Turns the radar's serial bytes, however they arrive, into the reports whose frames pass every check, and counts
/// what it refused. One reader loop feeds it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class RadarFrameReader
{
    private readonly List<byte> _pending = [];
    private readonly Dictionary<FrameRefusal, int> _refusals = [];

    // Bytes skipped after a refusal, or in a run of junk already counted, are not counted again.
    private bool _skipIsCounted;

    /// <summary>How many times the reader refused what it was sent, for any reason.</summary>
    public int RefusedCount => _refusals.Values.Sum();

    /// <summary>Takes the bytes that just arrived and gives back every report they completed, in order.</summary>
    public IReadOnlyList<RadarReport> Read(ReadOnlySpan<byte> arrived)
    {
        _pending.AddRange(arrived);

        var reports = new List<RadarReport>();
        var used = 0;
        while (TryReadNext(ref used, reports))
        {
            // Each pass reads one frame, or past what came before one.
        }

        // What is left is a frame, or a header's first bytes, still waiting for the rest.
        _pending.RemoveRange(0, used);
        return reports;
    }

    /// <summary>How many times the reader refused for this reason.</summary>
    public int CountOf(FrameRefusal refusal) => _refusals.GetValueOrDefault(refusal);

    /// <summary>
    /// Reads past one frame, or past the junk before one, and says whether there is more to read before the next
    /// bytes arrive.
    /// </summary>
    private bool TryReadNext(ref int used, List<RadarReport> reports)
    {
        var rest = CollectionsMarshal.AsSpan(_pending)[used..];

        // With no header in sight, keep only the last bytes that could start one.
        var headerAt = rest.IndexOf(ReportFrameLayout.Header);
        if (headerAt < 0)
        {
            used += Skip(rest.Length - ReportFrameLayout.CountHeaderStartAtEnd(rest));
            return false;
        }

        used += Skip(headerAt);
        rest = rest[headerAt..];
        _skipIsCounted = false;

        if (rest.Length < ReportFrameLayout.StartLength) return false;

        // A wrong data type or length is refused at once, so a length that is too big is never waited for.
        if (ReportFrameLayout.FindStartRefusal(rest) is { } startRefusal) return Refuse(startRefusal, ref used);
        if (rest.Length < ReportFrameLayout.FrameLength) return false;

        var frame = rest[..ReportFrameLayout.FrameLength];
        if (ReportFrameLayout.FindRefusal(frame) is { } refusal) return Refuse(refusal, ref used);

        reports.Add(ReportFrameLayout.ReportOf(frame));
        used += ReportFrameLayout.FrameLength;
        return true;
    }

    /// <summary>Counts a refused frame and moves one byte past its header, to look for the next one.</summary>
    private bool Refuse(FrameRefusal refusal, ref int used)
    {
        Count(refusal);
        _skipIsCounted = true;

        // A broken length can't be trusted to say where the frame ends, so the hunt starts just past its header's
        // first byte, and a header that fell inside a frame cut short is still found.
        used += 1;
        return true;
    }

    /// <summary>Skips bytes that belong to no frame, counting a new run of them once.</summary>
    private int Skip(int count)
    {
        if (count == 0 || _skipIsCounted) return count;

        Count(FrameRefusal.OutOfSync);
        _skipIsCounted = true;
        return count;
    }

    /// <summary>Adds one to a refusal's count.</summary>
    private void Count(FrameRefusal refusal) => _refusals[refusal] = CountOf(refusal) + 1;
}
