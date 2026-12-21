using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Messages.PresenceSettings;
using Nagwag.Devices.Service.Messages.PresenceSettings.Holes;
using Nagwag.Devices.Service.Settings;

namespace Nagwag.Devices.Service.Presence;

/// <summary>
/// Checks the presence read's deadline as the service starts: it must be a wait the device's clock can make, or the
/// service doesn't start.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class PresenceOptionsValidator : IValidateOptions<PresenceOptions>
{
    /// <summary>Passes a deadline the clock can make, and names the range when it can't.</summary>
    public ValidateOptionsResult Validate(string? name, PresenceOptions options)
    {
        if (WaitLimits.Allows(options.ReadDeadline))
            return ValidateOptionsResult.Success;

        var outside = new ReadDeadlineOutsideLimitsHoles(options.ReadDeadline, WaitLimits.Shortest, WaitLimits.Longest);
        var refusal = MessageText.Format(PresenceSettingsMessage.ReadDeadlineOutsideLimits, outside);
        return ValidateOptionsResult.Fail(refusal);
    }
}
