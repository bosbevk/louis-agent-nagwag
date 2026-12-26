using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Measurements;

/// <summary>What a bench case came to, in the four words a run's evidence may use.</summary>
public enum BenchVerdict
{
    /// <summary>It met what was expected, and the numbers show it.</summary>
    [WireName("Passed")] Passed,

    /// <summary>It didn't meet what was expected.</summary>
    [WireName("Failed")] Failed,

    /// <summary>It ran, and what it saw can't settle the question.</summary>
    [WireName("Inconclusive")] Inconclusive,

    /// <summary>It never ran.</summary>
    [WireName("Not run")] NotRun
}
