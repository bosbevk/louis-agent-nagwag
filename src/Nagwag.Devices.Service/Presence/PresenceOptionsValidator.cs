using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Settings.Ranges;

namespace Nagwag.Devices.Service.Presence;

/// <summary>
/// Checks the presence read's deadline as the service starts: outside what it may be, the service doesn't start.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class PresenceOptionsValidator : IValidateOptions<PresenceOptions>
{
    /// <summary>Passes the deadline it may have, and names the key and that deadline for any other.</summary>
    public ValidateOptionsResult Validate(string? name, PresenceOptions options) =>
        RangeRefusal.ResultOf(
            RangeRefusal.Find(PresenceOptions.KeyOf(nameof(options.ReadDeadline)), options.ReadDeadline,
                PresenceOptions.ReadDeadlineRange));
}
