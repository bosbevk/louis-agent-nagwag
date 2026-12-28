using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Devices.Service.Settings.Connection;

/// <summary>
/// The port the service listens on, from the device's settings. The address is no setting: it is this computer's own,
/// written in the code.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0007-a-tool-call-carries-a-short-lived-token.md">decision record 0007: a tool call carries a short-lived token</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record ConnectionOptions
{
    /// <summary>Where the setting sits in the program's configuration.</summary>
    public const string Section = "Connection";

    /// <summary>The port on this computer where the tools are served.</summary>
    public int Port { get; init; } = 5100;

    /// <summary>
    /// Never under 1024, the ports a system keeps for itself, and never 0, which would mean any port at all.
    /// </summary>
    public static AllowedRange<int> PortRange { get; } = new(1024, 65535);

    /// <summary>
    /// Adds the setting to a program, checked as it starts and before anything listens: a port outside its range, or
    /// another key beside it, stops the start.
    /// </summary>
    public static void AddTo(IServiceCollection services)
    {
        services.AddSingleton<IValidateOptions<ConnectionOptions>, ConnectionOptionsValidator>();
        services.AddOptions<ConnectionOptions>()
            .BindConfiguration(Section, binder => binder.ErrorOnUnknownConfiguration = true)
            .ValidateOnStart();
    }

    /// <summary>The key that sets this setting, such as Connection:Port.</summary>
    public static string KeyOf(string setting) => $"{Section}:{setting}";
}
