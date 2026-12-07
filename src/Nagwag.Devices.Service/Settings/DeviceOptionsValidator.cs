using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Messages.Settings;
using Nagwag.Devices.Service.Messages.Settings.Holes;

namespace Nagwag.Devices.Service.Settings;

/// <summary>
/// Checks the device's id and its area from its settings as the service starts: each must be a plain name, so it sits
/// in an address, a log line and a topic as it is, with nothing to escape, and the area must be set.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
/// <seealso href="https://www.rfc-editor.org/rfc/rfc1123#section-2.1">RFC 1123, section 2.1: a host name's labels</seealso>
public sealed class DeviceOptionsValidator : IValidateOptions<DeviceOptions>
{
    private const int MaxNameLength = 63;
    private const char Hyphen = '-';

    /// <summary>Passes an id and an area that are plain names, and names each that isn't.</summary>
    public ValidateOptionsResult Validate(string? name, DeviceOptions options)
    {
        List<string> refusals = [];
        if (!IsPlainName(options.Id))
            refusals.Add(IdRefusal(options.Id));
        if (!IsPlainName(options.Area))
            refusals.Add(AreaRefusal(options.Area));

        return refusals.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(refusals);
    }

    /// <summary>Why this id was refused.</summary>
    private static string IdRefusal(string id)
    {
        var notPlain = new DeviceIdNotPlainHoles(id);
        return MessageText.Format(SettingsMessage.DeviceIdNotPlain, notPlain);
    }

    /// <summary>Why this area was refused: none set at all, or one that isn't a plain name.</summary>
    private static string AreaRefusal(string area)
    {
        if (string.IsNullOrEmpty(area))
            return MessageText.Template(SettingsMessage.AreaMissing);

        var notPlain = new AreaNotPlainHoles(area);
        return MessageText.Format(SettingsMessage.AreaNotPlain, notPlain);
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
