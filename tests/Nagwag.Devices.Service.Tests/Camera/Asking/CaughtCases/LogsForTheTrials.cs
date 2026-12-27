using Microsoft.Extensions.Logging;
using Nagwag.Devices.Service.Camera.Trials;

namespace Nagwag.Devices.Service.Tests.Camera.Asking.CaughtCases;

/// <summary>
/// The case that must pass, never made: its logger carries the trials' name, and no photo comes from that.
/// </summary>
internal sealed class LogsForTheTrials
{
    /// <summary>The logger, once somebody set it.</summary>
    public ILogger<CameraTrials>? Logger { get; set; }
}
