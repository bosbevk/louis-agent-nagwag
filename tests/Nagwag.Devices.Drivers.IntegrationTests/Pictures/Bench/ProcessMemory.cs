using System.Diagnostics;

namespace Nagwag.Devices.Drivers.IntegrationTests.Pictures.Bench;

/// <summary>How much more memory this program took from a start on, at its highest moment and in all.</summary>
internal sealed class ProcessMemory
{
    /// <summary>The kernel's file that sets a program's own highest mark back to what it holds now.</summary>
    private const string HighestMark = "/proc/self/clear_refs";

    private readonly long? _start;
    private readonly long _allocated;

    private ProcessMemory(long? start, long allocated) => (_start, _allocated) = (start, allocated);

    /// <summary>Measures from now on, with what earlier work left behind cleared away first.</summary>
    public static ProcessMemory StartMeasuring()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        var start = TrySetMarkBack() ? ReadProgram(program => program.WorkingSet64) : (long?)null;
        return new ProcessMemory(start, GC.GetTotalAllocatedBytes(precise: true));
    }

    /// <summary>The highest it has been since, above the start, or none where the mark can't be set back.</summary>
    public decimal? FindMostMoreKibibytes() =>
        _start is { } start ? (ReadProgram(program => program.PeakWorkingSet64) - start) / 1024 : null;

    /// <summary>All that .NET handed out since, though not at one moment.</summary>
    public decimal ReadAllocatedKibibytes() => (GC.GetTotalAllocatedBytes(precise: true) - _allocated) / 1024;

    /// <summary>Sets the mark back, which only Linux can, and says whether it did.</summary>
    private static bool TrySetMarkBack()
    {
        if (!OperatingSystem.IsLinux()) return false;

        try
        {
            File.WriteAllText(HighestMark, "5");
            return true;
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>One number of this very program's, read anew.</summary>
    private static long ReadProgram(Func<Process, long> read)
    {
        using var program = Process.GetCurrentProcess();
        return read(program);
    }
}
