using LouisAgent.Choices;
using LouisAgent.Core.Mcp;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Bench.Cli.Starting;

/// <summary>
/// Which of the Eye's tools the agent may have, and which setting holds the person's yes to them. An Eye with motors
/// and one without are two kinds, each with its own list and its own yes.
/// </summary>
/// <remarks>
/// The framework knows one server with one list and one hash, and .NET merges two lists place by place, so no setting
/// could make a list shorter. That is why the kind's own list and yes are laid over those two settings, here and
/// nowhere else.
/// </remarks>
public static class EyeTools
{
    /// <summary>The setting that names the tools only an Eye with motors has.</summary>
    public const string TurningSetting = "EyeWithMotors:Tools";

    /// <summary>The setting that holds the hash a person accepted for an Eye without motors.</summary>
    public const string FixedHashSetting = "EyeWithoutMotors:Hash";

    /// <summary>The setting that names the tools every Eye has, which is the one the framework reads.</summary>
    public static string EveryEyesSetting { get; } =
        McpServersOptions.KeyOf(BenchComposition.Eye, nameof(McpServerOptions.Tools));

    /// <summary>
    /// The setting that holds the hash a person accepted for an Eye with motors, which is the one the framework reads.
    /// </summary>
    public static string MovingHashSetting { get; } =
        McpServersOptions.KeyOf(BenchComposition.Eye, nameof(McpServerOptions.Hash));

    /// <summary>The setting that holds the hash a person accepted for this kind of Eye.</summary>
    public static string HashSettingFor(bool hasNoMotors) => hasNoMotors ? FixedHashSetting : MovingHashSetting;

    /// <summary>The tools the agent may have on this kind of Eye, by name, in the order the model gets them.</summary>
    /// <param name="settings">Where the lists are.</param>
    /// <param name="hasNoMotors">Whether the Eye itself says that it can't turn.</param>
    /// <param name="parts">What the Eye has; none gives the whole list of its kind.</param>
    public static IReadOnlyList<string> FindNames(IConfiguration settings, bool hasNoMotors, EyeParts? parts = null)
    {
        var everyEyes = ReadList(settings, EveryEyesSetting);
        var turning = hasNoMotors ? [] : ReadList(settings, TurningSetting);
        var missing = FindToolsOf(parts ?? EyeParts.Everything);
        // A name that stands in both stays twice, and the framework refuses it.
        return [.. everyEyes.Concat(turning).Where(name => !missing.Contains(name)).Order(StringComparer.Ordinal)];
    }

    /// <summary>
    /// Lays the tools of this kind of Eye and these parts, and the person's yes to them, over what the framework reads,
    /// before it reads them. Settings that name no Eye stay as they are.
    /// </summary>
    public static void LayOver(IConfigurationManager settings, bool hasNoMotors)
    {
        if (settings[McpServersOptions.KeyOf(BenchComposition.Eye, nameof(McpServerOptions.Address))] is null) return;

        var names = FindNames(settings, hasNoMotors, EyeParts.ReadFrom(settings));
        // Blank when nobody accepted this kind yet, which the framework takes as no yes at all. So the yes to the
        // other kind never stands in for it.
        if (hasNoMotors)
        {
            var yes = new Dictionary<string, string?> { [MovingHashSetting] = settings[FixedHashSetting] ?? "" };
            settings.AddInMemoryCollection(yes);
        }

        settings.Add(new WholeList(EveryEyesSetting, names));
    }

    /// <summary>The names of the tools that are for a part this Eye hasn't got.</summary>
    private static HashSet<string> FindToolsOf(EyeParts missing) =>
        Enum.GetValues<DeviceTool>().Where(missing.Lacks).Select(tool => tool.Wire())
            .ToHashSet(StringComparer.Ordinal);

    /// <summary>The names under this setting; none when it isn't there.</summary>
    private static List<string> ReadList(IConfiguration settings, string setting) =>
        settings.GetSection(setting).Get<List<string>>() ?? [];
}
