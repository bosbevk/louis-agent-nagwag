using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Messages.Qualification;
using Nagwag.Devices.Service.Messages.Qualification.Holes;
using Nagwag.Devices.Service.Settings;

namespace Nagwag.Devices.Service.Hosting.Qualification;

/// <summary>
/// Checks the qualification's deadline as the service starts: it must be a wait the device's clock can make, or the
/// service doesn't start.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class QualificationOptionsValidator : IValidateOptions<QualificationOptions>
{
    /// <summary>Passes a deadline the clock can make, and names the range when it can't.</summary>
    public ValidateOptionsResult Validate(string? name, QualificationOptions options)
    {
        if (WaitLimits.Allows(options.Deadline))
            return ValidateOptionsResult.Success;

        var outside = new DeadlineOutsideLimitsHoles(options.Deadline, WaitLimits.Shortest, WaitLimits.Longest);
        var refusal = MessageText.Format(QualificationMessage.DeadlineOutsideLimits, outside);
        return ValidateOptionsResult.Fail(refusal);
    }
}
