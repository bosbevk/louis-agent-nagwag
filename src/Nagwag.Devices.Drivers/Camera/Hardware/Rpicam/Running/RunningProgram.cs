using ThreadState = System.Diagnostics.ThreadState;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Running;

/// <summary>
/// A program that runs on the board, by the number and the name the system gives it, with what else could be read of
/// it. The line it was started with is never read.
/// </summary>
internal sealed record RunningProgram(int Id, string Name)
{
    /// <summary>When it started, in UTC, or none when that couldn't be read.</summary>
    public DateTime? StartedAtUtc { get; init; }

    /// <summary>How much memory it holds, or none when that couldn't be read.</summary>
    public long? MemoryBytes { get; init; }

    /// <summary>How each of its threads is, read only of one without memory, or empty when none could be.</summary>
    public IReadOnlyList<ThreadState> Threads { get; init; } = [];

    /// <summary>The program on one line, its number first, for the device's own log.</summary>
    public string Line => $"{Id} {Name}";

    /// <summary>
    /// Whether it is over: every thread of it has ended, and the system only keeps its name until its parent has asked
    /// how it went. It holds no camera then.
    /// </summary>
    public bool HasEnded =>
        MemoryBytes == 0 && Threads.Count > 0 && Threads.All(thread => thread is ThreadState.Terminated);

    /// <summary>
    /// Whether this is the very program that another look found: a number is given out again, so the start counts too.
    /// </summary>
    public bool IsTheSameAs(RunningProgram? other) =>
        Id == other?.Id && StartedAtUtc is { } started && started == other.StartedAtUtc;
}
