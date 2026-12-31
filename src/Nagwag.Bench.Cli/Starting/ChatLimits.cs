using LouisAgent.Core.Config.Settings;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Cli.Starting.Sections;
using Nagwag.Bench.Cli.Starting.Sections.Agents;
using Nagwag.Bench.Cli.Starting.Sections.Lines;
using Nagwag.Bench.Cli.Starting.Sections.Waking;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Telling;

namespace Nagwag.Bench.Cli.Starting;

/// <summary>
/// The limits the chat keeps to, as a person's settings give them: for having a picture read, for taking a photo, for
/// asking how the Eye is, for a photo that opens by itself, for the lines the chat says first and for the AI that is
/// woken.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record ChatLimits(ReadingLimits Reading, PhotoLimits Photos, EyeHealthLimits Health,
    EventPhotoLimits EventPhotos, LineLimits Lines, WakeLimits Waking)
{
    /// <summary>
    /// How hard the Manager agent thinks, in the chat and when it is woken; none leaves the chat to its model's profile
    /// and the woken AI to its own limits.
    /// </summary>
    public ReasoningEffort? ManagerEffort { get; init; }

    /// <summary>The limits these settings give, each at its default where nobody set one.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static ChatLimits ReadFrom(IConfiguration settings)
    {
        var eventPhotos = EventPhotosOptions.ReadFrom(settings).ToLimits();
        var agents = AgentsOptions.ReadFrom(settings);
        var places = ModelPictures.PlacesOf(settings, agents.Looking.Profile);
        var reading = PictureReadingOptions.ReadFrom(settings).ToLimits() with
        {
            Places = places,
            LookSide = ModelPictures.LookSideOf(settings, agents.Looking.Profile),
            KeepsToLookSide = ChosenModel.IsHere(CoreSettingsBinding.From(settings).Llm, agents.Looking.Profile),
            Effort = agents.Looking.FindReasoning()
        };
        return new ChatLimits(reading,
            EyePhotosOptions.ReadFrom(settings).ToLimits(),
            EyeHealthOptions.ReadFrom(settings).ToLimits(),
            eventPhotos,
            ChatLinesOptions.ReadFrom(settings).ToLimits(),
            AwakeOptions.ReadFrom(settings, reading.OnePicture)
                .ToLimits(eventPhotos, places is not null, reading.OnePicture) with
            {
                People = RememberedPeopleOptions.ReadFrom(settings).ToLimits(),
                PacketPhotos = ModelPictures.PacketPhotosOf(settings, agents.Looking.Profile),
                PacketAnswerTokens = ModelPictures.PacketAnswerTokensOf(settings, agents.Looking.Profile),
                PacketsAtOnce = ModelPictures.PacketsAtOnceOf(settings, agents.Looking.Profile) ??
                                WakeLimits.Default.PacketsAtOnce
            })
        {
            ManagerEffort = agents.Manager.FindReasoning()
        };
    }
}
