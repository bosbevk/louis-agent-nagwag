using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Bench.Cli.Starting.Sections;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Bench.Cli.Starting.Parts;

/// <summary>What this Eye has, as the settings say it.</summary>
/// <param name="Missing">The parts it hasn't, in their own order.</param>
public sealed record EyeParts(IReadOnlyList<EyePart> Missing)
{
    /// <summary>The section that holds them.</summary>
    public const string Section = "EyeParts";

    /// <summary>An Eye with every part.</summary>
    public static EyeParts Everything { get; } = new([]);

    /// <summary>
    /// The settings that say yes to every part. Whatever has to go by the full list lays these over a person's own.
    /// </summary>
    public static IReadOnlyDictionary<string, string?> EveryPartSettings { get; } =
        Enum.GetValues<EyePart>().ToDictionary(SettingOf, _ => (string?)"true");

    /// <summary>Which of the Eye's two sensors are there to listen to.</summary>
    public NoticingSensors Sensors =>
        (Has(EyePart.MotionSensor) ? NoticingSensors.MotionSensor : NoticingSensors.None) |
        (Has(EyePart.Radar) ? NoticingSensors.Radar : NoticingSensors.None);

    /// <summary>The setting that says whether the Eye has this part.</summary>
    public static string SettingOf(EyePart part) => $"{Section}:{part}";

    /// <summary>What these settings say the Eye has. A part nobody wrote of is there.</summary>
    /// <exception cref="DamagedSettingsException">
    /// Something written there names no part, or is neither true nor false.
    /// </exception>
    public static EyeParts ReadFrom(IConfiguration settings)
    {
        SettingsSection.RequireOnly(settings, Section, [.. Enum.GetValues<EyePart>().Select(SettingOf)]);
        return new EyeParts([.. Enum.GetValues<EyePart>().Where(part => !IsThere(settings, part))]);
    }

    /// <summary>Whether the Eye has this part.</summary>
    public bool Has(EyePart part) => !Missing.Contains(part);

    /// <summary>Whether this tool is for a part that isn't there. The presence tool serves either sensor.</summary>
    public bool Lacks(DeviceTool tool) => tool switch
    {
        DeviceTool.ThermalGetHotspots => !Has(EyePart.HeatCamera),
        DeviceTool.AudioSpeak => !Has(EyePart.Speaker),
        DeviceTool.MotionGetPresence => Sensors is NoticingSensors.None,
        _ => false
    };

    /// <summary>Whether this part of the Eye's health is one that isn't there.</summary>
    public bool Lacks(DevicePart part) => part switch
    {
        // The Eye calls its motion sensor the heat sensor.
        DevicePart.HeatSensor => !Has(EyePart.MotionSensor),
        DevicePart.Radar => !Has(EyePart.Radar),
        DevicePart.ThermalSensor => !Has(EyePart.HeatCamera),
        DevicePart.Speaker => !Has(EyePart.Speaker),
        _ => false
    };

    /// <summary>
    /// Whether this part's setting says it is there. Only true and false are taken, and a part left out is there.
    /// </summary>
    /// <exception cref="DamagedSettingsException">It holds anything else, a blank and a null too.</exception>
    private static bool IsThere(IConfiguration settings, EyePart part)
    {
        var setting = settings.GetSection(SettingOf(part));
        var isWritten = settings.GetSection(Section).GetChildren()
            .Any(written => written.Key.Equals(setting.Key, StringComparison.OrdinalIgnoreCase));
        if (!isWritten) return true;
        if (bool.TryParse(setting.Value, out var isThere)) return isThere;

        var unread = new SettingKeyHoles(setting.Path);
        throw new DamagedSettingsException(SettingUserText.EyePartUnread, unread);
    }
}
