using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Settings.Ranges;

namespace Nagwag.Devices.Service.Settings.Connection;

/// <summary>Checks as the service starts that its port is one it may have.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class ConnectionOptionsValidator : IValidateOptions<ConnectionOptions>
{
    /// <summary>Passes a port inside its range, and names the setting when it isn't.</summary>
    public ValidateOptionsResult Validate(string? name, ConnectionOptions options) =>
        RangeRefusal.ResultOf(
            RangeRefusal.Find(ConnectionOptions.KeyOf(nameof(options.Port)), options.Port,
                ConnectionOptions.PortRange));
}
