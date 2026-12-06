using System.Net;

namespace Nagwag.Devices.Service.Hosting;

/// <summary>
/// Knows what a loopback address is, and finds what would put the device service beyond this machine: a setting
/// before it starts, and an address it really listens on once it has.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0007-a-tool-call-carries-a-short-lived-token.md">decision record 0007: a tool call carries a short-lived token</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: a setting that opens access fails shut</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public static class LoopbackGuard
{
    /// <summary>Where Kestrel reads named endpoints, each of which it adds to those written in code.</summary>
    private const string EndpointsSection = "Kestrel:Endpoints";

    /// <summary>The host's keys that name addresses outright, or ports that stand for every address.</summary>
    private static readonly string[] AddressKeys = ["urls", "http_ports", "https_ports"];

    /// <summary>Finds the first setting that would give the server an address of its own.</summary>
    public static bool TryFindOpeningSetting(IConfiguration configuration, out string key)
    {
        // Any endpoint at all is refused, a loopback one too: the addresses live in code. A setting that is there but
        // empty still counts, so a half-made one fails shut.
        var endpoint = configuration.GetSection(EndpointsSection).AsEnumerable()
            .Where(setting => setting.Value is not null)
            .Select(setting => setting.Key)
            .Order(StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
        var hostKey = AddressKeys.FirstOrDefault(name => configuration[name] is not null);

        var found = endpoint ?? hostKey;
        key = found ?? string.Empty;
        return found is not null;
    }

    /// <summary>Finds the first address the server listens on that isn't loopback.</summary>
    public static bool TryFindOutsideAddress(IEnumerable<string> addresses, out string address)
    {
        var outside = addresses.FirstOrDefault(listening => !IsLoopback(listening));
        address = outside ?? string.Empty;
        return outside is not null;
    }

    /// <summary>
    /// Only 127.0.0.1 and [::1] themselves. A name, localhost too, is not an address the program binds, and
    /// Kestrel reads a name it doesn't know, such as * or +, as every address.
    /// </summary>
    private static bool IsLoopback(string address)
    {
        var host = BindingAddress.Parse(address).Host;
        return IPAddress.TryParse(host, out var ip)
               && (ip.Equals(IPAddress.Loopback) || ip.Equals(IPAddress.IPv6Loopback));
    }
}
