using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Messages.PresenceWiring;
using Nagwag.Devices.Service.Messages.PresenceWiring.Holes;

namespace Nagwag.Devices.Service.Presence.Wiring;

/// <summary>
/// Checks the presence wiring as the service starts: no pin below zero, the two pins different, and a radar port named.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class PresenceWiringOptionsValidator : IValidateOptions<PresenceWiringOptions>
{
    /// <summary>Passes a wiring that makes sense, and names each setting that doesn't.</summary>
    public ValidateOptionsResult Validate(string? name, PresenceWiringOptions options)
    {
        List<string> refusals = [];
        if (options.HeatSensorPin < 0)
            refusals.Add(HeatSensorPinRefusal(options.HeatSensorPin));
        if (options.RadarOutPin < 0)
            refusals.Add(RadarOutPinRefusal(options.RadarOutPin));
        if (options.HeatSensorPin >= 0 && options.HeatSensorPin == options.RadarOutPin)
            refusals.Add(EqualPinsRefusal(options.HeatSensorPin));
        if (string.IsNullOrWhiteSpace(options.RadarPortName))
            refusals.Add(MessageText.Template(PresenceWiringMessage.RadarPortNameBlank));

        return refusals.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(refusals);
    }

    /// <summary>Why this heat sensor pin was refused.</summary>
    private static string HeatSensorPinRefusal(int pin)
    {
        var negative = new HeatSensorPinNegativeHoles(pin);
        return MessageText.Format(PresenceWiringMessage.HeatSensorPinNegative, negative);
    }

    /// <summary>Why this radar output pin was refused.</summary>
    private static string RadarOutPinRefusal(int pin)
    {
        var negative = new RadarOutPinNegativeHoles(pin);
        return MessageText.Format(PresenceWiringMessage.RadarOutPinNegative, negative);
    }

    /// <summary>Why two lines on one pin were refused.</summary>
    private static string EqualPinsRefusal(int pin)
    {
        var equal = new PinsEqualHoles(pin);
        return MessageText.Format(PresenceWiringMessage.PinsEqual, equal);
    }
}
