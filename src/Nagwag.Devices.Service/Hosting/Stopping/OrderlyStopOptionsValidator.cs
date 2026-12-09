using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Messages.Stop;
using Nagwag.Devices.Service.Messages.Stop.Holes;
using Nagwag.Devices.Service.Settings;

namespace Nagwag.Devices.Service.Hosting.Stopping;

/// <summary>
/// Checks the orderly stop's deadline as the service starts: it must be a wait the device's clock can make, or the
/// service doesn't start.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class OrderlyStopOptionsValidator : IValidateOptions<OrderlyStopOptions>
{
    /// <summary>Passes a deadline the clock can make, and names the range when it can't.</summary>
    public ValidateOptionsResult Validate(string? name, OrderlyStopOptions options)
    {
        if (WaitLimits.Allows(options.Deadline))
            return ValidateOptionsResult.Success;

        var outside =
            new StopDeadlineOutsideLimitsHoles(options.Deadline, WaitLimits.Shortest, WaitLimits.Longest);
        var refusal = MessageText.Format(StopMessage.StopDeadlineOutsideLimits, outside);
        return ValidateOptionsResult.Fail(refusal);
    }
}
