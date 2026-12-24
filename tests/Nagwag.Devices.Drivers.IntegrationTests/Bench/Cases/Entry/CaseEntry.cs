using LouisAgent.Choices;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Ownership;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Cases.Entry;

/// <summary>
/// Decides whether a bench case may start, before anything of its part is built. It has no way to build a rig itself.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class CaseEntry(BenchGate gate, SpentParts spent)
{
    /// <summary>
    /// Comes back only when a case may build this rig. Otherwise it throws what NUnit reads as the case's outcome:
    /// Ignored, Inconclusive or Failed.
    /// </summary>
    public async Task EnterAsync<TRig>(HolderReads reads) where TRig : IBenchRig
    {
        // Every answer that needs no look at the device comes first.
        if (!gate.IsOpenFor(TRig.Part, out string shutBecause)) Assert.Ignore(shutBecause);
        if (spent.ReasonFor(TRig.Part) is { } first)
            Assert.Inconclusive($"spent by {first.CaseId}: {first.Reason.Wire()}");

        // Thrown and not asserted, since a failed assert among several doesn't stop the case.
        BenchBound.RefuseUnlessADeadline(TRig.QualifyDeadline, $"the qualification of {typeof(TRig).Name}");
        BenchBound.RefuseUnlessADeadline(TRig.WholeCheckDeadline, $"the check of {typeof(TRig).Name}");
        BenchBound.RefuseUnlessADeadline(TRig.StopDeadline, $"the stop of {typeof(TRig).Name}");

        var before = await reads.ReadBeforeAsync().ConfigureAwait(false);
        if (before.Verdict.Outcome != HolderVerdict.Answer.Proceed) Assert.Inconclusive(before.Explanation);
    }
}
