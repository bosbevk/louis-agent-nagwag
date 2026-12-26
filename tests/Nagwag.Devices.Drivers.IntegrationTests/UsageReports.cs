using System.Runtime.CompilerServices;

namespace Nagwag.Devices.Drivers.IntegrationTests;

/// <summary>
/// Keeps these tests from telling Microsoft how they are used. Started as a program, they run on a test platform that
/// reports it unless it is told not to.
/// </summary>
internal static class UsageReports
{
    /// <summary>Switches the platform's reports off for this process, whoever starts it.</summary>
    // It runs as the assembly loads, before the program's own start, so it is set by the time the platform reads it.
    [ModuleInitializer]
    internal static void SwitchOff() => Environment.SetEnvironmentVariable("TESTINGPLATFORM_TELEMETRY_OPTOUT", "1");
}
