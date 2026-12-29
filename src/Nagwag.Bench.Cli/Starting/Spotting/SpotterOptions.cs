using System.Diagnostics.CodeAnalysis;
using LouisAgent.Core.Config;
using LouisAgent.Core.Config.Settings;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Bench.Cli.Messages.Spotter;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Cli.Starting.Switches;
// The framework has one of the same name.
using SettingsSection = Nagwag.Bench.Cli.Starting.Sections.SettingsSection;

namespace Nagwag.Bench.Cli.Starting.Spotting;

/// <summary>Whether a small model checks each photo for people and animals, and which profile it runs on.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record SpotterOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Spotter";

    /// <summary>Whether it is on.</summary>
    public bool On { get; init; }

    /// <summary>The profile whose model it runs on.</summary>
    public string Profile { get; init; } = "spotter";

    /// <summary>The longest one look may take: the <c>Timeout</c> of its profile.</summary>
    public TimeSpan LookTime { get; init; }

    /// <summary>The settings, at their defaults where nobody set one.</summary>
    /// <exception cref="DamagedSettingsException">
    /// Something written there isn't taken, or it is on and its profile's model is none that finds people.
    /// </exception>
    public static SpotterOptions ReadFrom(IConfiguration settings)
    {
        var (on, named) = ($"{Section}:{nameof(On)}", $"{Section}:{nameof(Profile)}");
        SettingsSection.RequireOnly(settings, Section, on, named);
        var options = new SpotterOptions { On = SwitchWord.Read(settings, on) ?? false };
        if (settings[named] is { } own && !string.IsNullOrWhiteSpace(own))
            options = options with { Profile = own.Trim() };

        var model = CoreSettingsBinding.From(settings).Llm.Profiles.GetValueOrDefault(options.Profile);
        // Off, nothing of its profile counts, so a mistake there stops nobody.
        if (options.On) RequireSpotter(options.Profile, model, named);
        return options with { LookTime = model?.Timeout ?? options.LookTime };
    }

    /// <summary>Refuses a profile whose model can't find people, or that says what no spotter may.</summary>
    private static void RequireSpotter(string profile, [NotNull] LlmOptions? model, string named)
    {
        if (model is null || ChatProvider.Of(model.Provider) is not { CanChat: false })
            throw new DamagedSettingsException(SpotterUserText.NotASpotter, new SettingKeyHoles(named));

        // It would look as if photos went there.
        if (model.Endpoint is not null)
        {
            var address = new SettingKeyHoles(BenchComposition.NameOfSetting(profile, nameof(LlmOptions.Endpoint)));
            throw new DamagedSettingsException(SpotterUserText.HasNoAddress, address);
        }

        var range = SpotterRanges.LookTime;
        if (range.Allows(model.Timeout)) return;

        var time = new SettingRangeHoles(BenchComposition.NameOfSetting(profile, nameof(LlmOptions.Timeout)),
            $"{range.Least}", $"{range.Most}");
        throw new DamagedSettingsException(SettingUserText.SettingOutsideRange, time);
    }
}
