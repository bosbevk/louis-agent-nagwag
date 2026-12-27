using Nagwag.Devices.Drivers.Presence.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Presence.Hardware;

/// <summary>
/// The limits the presence sensor's tests run with, so a new limit is written in one place and not in each test's own
/// set.
/// </summary>
internal static class SampleLimits
{
    /// <summary>
    /// Limits that hold together, any number changed: lines read every half second, five refused frames to a fault and
    /// three good ones to recover, and otherwise about what the device runs with.
    /// </summary>
    public static PresenceLimits Limits(TimeSpan? linesPeriod = null, TimeSpan? stuckHighBound = null,
        TimeSpan? clearingHold = null, int faultsToLatch = 3, TimeSpan? faultWindow = null, TimeSpan? staleAge = null,
        int refusedRunToFault = 5, int goodFramesToRecover = 3, TimeSpan? crossCheckBound = null,
        TimeSpan? noOneDuration = null, TimeSpan? reopenFirstDelay = null, TimeSpan? reopenMaxDelay = null,
        TimeSpan? heatLineStaleAge = null, TimeSpan? linkSilenceBound = null, TimeSpan? sightingHold = null,
        TimeSpan? lastingLow = null, TimeSpan? unreadableNoteGap = null) =>
        new(linesPeriod ?? TimeSpan.FromMilliseconds(500), stuckHighBound ?? TimeSpan.FromSeconds(10),
            clearingHold ?? TimeSpan.FromSeconds(30), faultsToLatch, faultWindow ?? TimeSpan.FromHours(24),
            staleAge ?? TimeSpan.FromSeconds(2), refusedRunToFault, goodFramesToRecover,
            crossCheckBound ?? TimeSpan.FromSeconds(8), noOneDuration ?? TimeSpan.FromSeconds(5),
            reopenFirstDelay ?? TimeSpan.FromMilliseconds(500), reopenMaxDelay ?? TimeSpan.FromSeconds(10),
            heatLineStaleAge ?? TimeSpan.FromSeconds(2), linkSilenceBound ?? TimeSpan.FromSeconds(6),
            sightingHold ?? TimeSpan.FromSeconds(2), lastingLow ?? TimeSpan.FromSeconds(1),
            unreadableNoteGap ?? TimeSpan.FromSeconds(60));
}
