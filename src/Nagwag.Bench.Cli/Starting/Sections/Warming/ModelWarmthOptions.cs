using System.Globalization;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Bench.Cli.Starting.Sections.Warming;

/// <summary>
/// Whether a model is asked something tiny so it is loaded before anybody comes, how often, and how long it is to stay
/// loaded after that. Each model has its own, under its profile's name.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record ModelWarmthOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "ModelWarmth";

    // Fields, since .NET's binder asks the settings for a property, a static one too.
    private static readonly AllowedRange<TimeSpan> AskEveryRange =
        new(TimeSpan.FromSeconds(30), TimeSpan.FromHours(1));

    private static readonly AllowedRange<TimeSpan> StayLoadedRange =
        new(TimeSpan.FromMinutes(1), TimeSpan.FromHours(2));

    /// <summary>Whether this model is asked. Nobody can tell that a model is free and near, so unset is no.</summary>
    public bool Warm { get; init; }

    /// <summary>How long after one ask ends until the next.</summary>
    public TimeSpan AskEvery { get; init; } = TimeSpan.FromMinutes(4);

    /// <summary>
    /// How long the model's server is asked to keep it loaded after each ask. It has to be longer than the time between
    /// two asks, and is what is left of it once the last chat ended.
    /// </summary>
    public TimeSpan StayLoaded { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>Each setting and its range.</summary>
    private static IReadOnlyList<SettingRule<ModelWarmthOptions>> Rules =>
    [
        SettingRule<ModelWarmthOptions>.ForSwitch(nameof(Warm)),
        SettingRule<ModelWarmthOptions>.For(nameof(AskEvery), options => options.AskEvery, AskEveryRange),
        SettingRule<ModelWarmthOptions>.For(nameof(StayLoaded), options => options.StayLoaded, StayLoadedRange)
    ];

    /// <summary>This profile's settings, at their defaults where nobody set one.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static ModelWarmthOptions ReadFrom(IConfiguration settings, string profile)
    {
        var name = ConfigurationPath.Combine(Section, profile);
        var options = SettingsSection.Read(settings, name, Rules);
        if (options.StayLoaded > options.AskEvery) return options;

        // A model let go before it is asked again would be loaded anew each time, or not be there when a look comes.
        var least = options.AskEvery + TimeSpan.FromSeconds(1);
        var room = new SettingRoomHoles(ConfigurationPath.Combine(name, nameof(StayLoaded)),
            ConfigurationPath.Combine(name, nameof(AskEvery)), string.Create(CultureInfo.InvariantCulture, $"{least}"));
        throw new DamagedSettingsException(room);
    }

    /// <summary>Reads every profile's settings, so a wrong one is told at the start.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static void RequireReadable(IConfiguration settings)
    {
        foreach (var profile in settings.GetSection(Section).GetChildren())
            ReadFrom(settings, profile.Key);
    }
}
