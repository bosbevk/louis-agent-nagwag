using System.ComponentModel;
using System.Diagnostics;

namespace Nagwag.Bench.Checks.Timing;

/// <summary>How much processor time was used up to a moment, so a run shows whether the computer was busy.</summary>
/// <param name="Own">What this program used.</param>
/// <param name="Others">What the other programs used that may be read.</param>
public sealed record ProcessorUse(TimeSpan Own, TimeSpan Others)
{
    /// <summary>What was used until now.</summary>
    public static ProcessorUse Read()
    {
        var (own, others) = (TimeSpan.Zero, TimeSpan.Zero);
        foreach (var program in Process.GetProcesses())
        {
            using (program)
            {
                if (program.Id == Environment.ProcessId) own = ReadOne(program);
                else others += ReadOne(program);
            }
        }

        return new ProcessorUse(own, others);
    }

    /// <summary>How many cores were busy on average since an earlier moment, by this program and by others.</summary>
    public (double Own, double Others) CoresSince(ProcessorUse earlier, TimeSpan passed)
    {
        // A program that ended meanwhile takes its time along, so the others can seem to have used less than none.
        return (Math.Max(0, (Own - earlier.Own) / passed), Math.Max(0, (Others - earlier.Others) / passed));
    }

    /// <summary>What one program used; nothing when it may not be read or has just ended.</summary>
    private static TimeSpan ReadOne(Process program)
    {
        try
        {
            return program.TotalProcessorTime;
        }
        catch (Exception unread) when (unread is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            return TimeSpan.Zero;
        }
    }
}
