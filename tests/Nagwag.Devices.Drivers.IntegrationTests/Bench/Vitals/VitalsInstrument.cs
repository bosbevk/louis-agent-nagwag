using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Vitals;

/// <summary>
/// What a row of the Pi's vitals tells. A wire name of one word is the kernel's own, so it finds the reading in its
/// file too, and one of several words is ours.
/// </summary>
public enum VitalsInstrument
{
    /// <summary>The highest the processor's temperature was in a minute.</summary>
    [WireName("cpu-thermal")] CpuTemperature,

    /// <summary>How many temperature readings a minute called for, and how many it got.</summary>
    [WireName("cpu-thermal readings")] TemperatureReadings,

    /// <summary>How many temperature readings were missed in one go.</summary>
    [WireName("cpu-thermal gap")] TemperatureGap,

    /// <summary>The memory a program could still get without swapping.</summary>
    [WireName("MemAvailable")] MemoryAvailable,

    /// <summary>The swap space nobody uses yet.</summary>
    [WireName("SwapFree")] SwapFree,

    /// <summary>The pages written out to swap since the reading before.</summary>
    [WireName("pswpout")] PagesSwappedOut,

    /// <summary>The processes killed for want of memory since the reading before.</summary>
    [WireName("oom_kill")] OutOfMemoryKills,

    /// <summary>How long at least one task waited for memory since the reading before.</summary>
    [WireName("memory pressure some")] MemoryPressureSome,

    /// <summary>How long every task with work to do waited for memory at once since the reading before.</summary>
    [WireName("memory pressure full")] MemoryPressureFull,

    /// <summary>The memory a process holds now.</summary>
    [WireName("VmRSS")] ResidentMemory,

    /// <summary>The most memory a process ever held.</summary>
    [WireName("VmHWM")] PeakResidentMemory,

    /// <summary>The part of a process's memory that is its own.</summary>
    [WireName("RssAnon")] AnonymousMemory,

    /// <summary>The part of a process's memory that comes from files, which processes can share.</summary>
    [WireName("RssFile")] FileMemory,

    /// <summary>The end of a run's vitals, with the temperature readings the whole run called for and got.</summary>
    [WireName("vitals ended")] Ended
}
