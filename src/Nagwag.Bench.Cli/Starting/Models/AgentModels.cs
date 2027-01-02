using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Config.Choices;
using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Pricing.Prices;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Agents;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Bench.Cli.Starting.Sections;
using Nagwag.Bench.Cli.Starting.Sections.Agents;
using Nagwag.Bench.Cli.Starting.Sections.Waking;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Packs.Watch.Reading;

namespace Nagwag.Bench.Cli.Starting.Models;

/// <summary>The models of the Eye's two agents, as the person is told of them.</summary>
/// <param name="Looking">The one every photo goes to.</param>
/// <param name="Manager">The one the person talks to, which gets no photo.</param>
public sealed record AgentModels(ChosenModel Looking, ChosenModel Manager)
{
    /// <summary>Whether photos are kept to a model on this computer.</summary>
    public bool KeepsPhotosHere { get; init; }

    /// <summary>Whether a settings file keeps them here and something that counts over it says no.</summary>
    public bool IsStayOverruled { get; init; }

    /// <summary>The models these settings choose, with what these prices say of them.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static AgentModels From(IConfiguration settings, PriceTable? prices)
    {
        var agents = AgentsOptions.ReadFrom(settings);
        return new AgentModels(ChosenModel.From(settings, agents.Looking, prices),
            WithItsEfforts(ChosenModel.From(settings, agents.Manager, prices), settings, agents.Manager))
        {
            KeepsPhotosHere = PictureConsent.StaysHere(settings),
            IsStayOverruled = PictureConsent.IsStayOverruled(settings)
        };
    }

    /// <summary>
    /// The Manager agent's model with the efforts its requests really have, in the chat and when it is woken. Where
    /// nobody set one and the model doesn't think by itself, it has none.
    /// </summary>
    private static ChosenModel WithItsEfforts(ChosenModel manager, IConfiguration settings, AgentChoice choice)
    {
        var profile = ChosenModel.OptionsOf(CoreSettingsBinding.From(settings).Llm, choice.Profile);
        var onePicture = PictureReadingOptions.ReadFrom(settings).ToLimits().OnePicture;
        var awake = AwakeOptions.ReadFrom(settings, onePicture);
        var chat = choice.Effort ?? profile.ResolveEffort();
        var isSet = (choice.Effort ?? profile.Thinking ?? awake.ManagerThinking) is not null;
        if (!isSet && chat is ThinkingEffort.Off) return manager;

        return manager with
        {
            Effort = chat,
            WokenEffort = LookSwitch.IsOn(settings)
                ? awake.ManagerThinking ?? choice.Effort ?? awake.Thinking
                : null
        };
    }

    /// <summary>
    /// What the window is called: the Manager agent's model and then the Looking agent's, so two windows can be told
    /// apart.
    /// </summary>
    public static string NameWindow(IConfiguration settings)
    {
        var agents = AgentsOptions.ReadFrom(settings);
        var models = CoreSettingsBinding.From(settings).Llm;
        var pair = new AgentPairHoles(ChosenModel.OptionsOf(models, agents.Manager.Profile).Model,
            ChosenModel.OptionsOf(models, agents.Looking.Profile).Model);
        return MessageText.Format(ModelUserText.WindowOfAPair, pair);
    }

    /// <summary>The names of those in use whose price nobody knows, each once.</summary>
    /// <param name="looks">Whether the Looking agent gets any photo.</param>
    public IReadOnlyList<string> FindUnpriced(bool looks) =>
    [
        .. new[] { looks ? Looking : Manager, Manager }.Where(model => !model.HasPrice).Select(model => model.Name)
            .Distinct()
    ];

    /// <summary>
    /// The profiles the program asks anything of by these settings. The Looking agent's is one only when a photo may
    /// go to it and it can see.
    /// </summary>
    public static IReadOnlyList<string> FindProfiles(IConfiguration settings)
    {
        var agents = AgentsOptions.ReadFrom(settings);
        var sees = ModelPictures.SightOf(settings, agents.Looking.Profile) != PictureSight.No;
        return agents.FindProfiles(looks: sees && PictureConsent.IsGiven(settings));
    }

    /// <summary>
    /// Refuses what no agent can run on, and a model that can't see where a person named it for the photos.
    /// </summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static void RequireReadable(IConfiguration settings)
    {
        var looking = AgentsOptions.ReadFrom(settings).Looking;
        // Where nobody named one, the start says that no photo goes to the chat's own, and the chat goes on.
        if (string.IsNullOrWhiteSpace(settings[AgentsOptions.LookingProfile]) ||
            ModelPictures.SightOf(settings, looking.Profile) != PictureSight.No) return;

        var blind = new SettingKeyHoles(AgentsOptions.LookingProfile);
        throw new DamagedSettingsException(SettingUserText.LookingAgentCantSee, blind);
    }
}
