using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;

namespace Nagwag.Devices.Service.Hosting;

/// <summary>
/// Checks the device's id from its settings as the service starts: it must be a plain name, so it sits in an
/// address, a log line and a topic as it is, with nothing to escape.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
/// <seealso href="https://www.rfc-editor.org/rfc/rfc1123#section-2.1">RFC 1123, section 2.1: a host name's labels</seealso>
public sealed class DeviceOptionsValidator : IValidateOptions<DeviceOptions>
{
    private const int MaxNameLength = 63;
    private const char Hyphen = '-';

    /// <summary>Passes an id that is a plain name, and names any other.</summary>
    public ValidateOptionsResult Validate(string? name, DeviceOptions options)
    {
        if (IsPlainName(options.Id))
            return ValidateOptionsResult.Success;

        var notPlain = new DeviceIdNotPlainHoles(options.Id);
        var refusal = MessageText.Format(DeviceServiceStartMessage.DeviceIdNotPlain, notPlain);
        return ValidateOptionsResult.Fail(refusal);
    }

    /// <summary>
    /// A name of one to 63 lowercase letters, digits and hyphens, neither starting nor ending with a hyphen: a host
    /// name's label, as RFC 1123 has it, kept to lowercase.
    /// </summary>
    private static bool IsPlainName(string? id) =>
        id is { Length: >= 1 and <= MaxNameLength }
        && id[0] != Hyphen
        && id[^1] != Hyphen
        && id.All(letter => char.IsAsciiLetterLower(letter) || char.IsAsciiDigit(letter) || letter == Hyphen);
}
