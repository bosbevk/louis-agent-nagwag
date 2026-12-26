using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;

/// <summary>Why a part can't be trusted for the rest of a bench run, each in the word a run's README uses.</summary>
public enum SpentReason
{
    /// <summary>Its rig hadn't stopped when the stop's deadline came.</summary>
    [WireName("StopMissedDeadline")] StopMissedDeadline,

    /// <summary>Its rig said that it couldn't stop.</summary>
    [WireName("StopFailed")] StopFailed,

    /// <summary>A call to it still ran after its rig had stopped.</summary>
    [WireName("CallStillRunning")] CallStillRunning,

    /// <summary>The runner, or a process it started, still held one of its nodes after the case.</summary>
    [WireName("HeldAfterCase")] HeldAfterCase
}
