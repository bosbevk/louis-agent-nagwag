namespace Nagwag.Devices.Service.Settings;

/// <summary>
/// The waits the device's clock can make: from 1 millisecond to 4,294,967,294 milliseconds, about 49.7 days. A
/// duration setting outside them is refused as the service starts, never found out by a timer later.
/// </summary>
/// <remarks>
/// .NET gives no public constant for these, so they live here once, and a test holds them to what
/// <see cref="Task.Delay(TimeSpan, TimeProvider, CancellationToken)"/> and <see cref="PeriodicTimer"/> accept.
/// </remarks>
/// <seealso href="https://learn.microsoft.com/dotnet/api/system.threading.periodictimer.-ctor">Microsoft Learn: PeriodicTimer's period is at least 1 ms and below UInt32.MaxValue ms</seealso>
/// <seealso href="https://learn.microsoft.com/dotnet/api/system.threading.tasks.task.delay">Microsoft Learn: Task.Delay with a TimeProvider takes at most 4294967294 ms</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public static class WaitLimits
{
    /// <summary>The shortest wait a timer can make.</summary>
    public static TimeSpan Shortest { get; } = TimeSpan.FromMilliseconds(1);

    /// <summary>The longest wait a delay can make.</summary>
    public static TimeSpan Longest { get; } = TimeSpan.FromMilliseconds(4_294_967_294);

    /// <summary>Whether the clock can wait this long, both ends included.</summary>
    public static bool Allows(TimeSpan duration) => duration >= Shortest && duration <= Longest;
}
