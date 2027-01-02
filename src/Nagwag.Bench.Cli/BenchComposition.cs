using LouisAgent.Abstractions.Messages;
using LouisAgent.Cli;
using LouisAgent.Core.Agent.Catalog;
using LouisAgent.Core.Config;
using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Hosting;
using LouisAgent.Core.Hosting.Builder;
using LouisAgent.Core.Mcp;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli.Approvals;
using Nagwag.Bench.Cli.Awake;
using Nagwag.Bench.Cli.Identity;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes;
using Nagwag.Bench.Cli.Messages.Holes.Models;
using Nagwag.Bench.Cli.Messages.Holes.Sections;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Bench.Cli.Photos;
using Nagwag.Bench.Cli.Photos.Viewing;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Cli.Starting.Sections.Agents;
using Nagwag.Bench.Cli.Thinking;
using Nagwag.Packs.Watch;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;

namespace Nagwag.Bench.Cli;

/// <summary>
/// The bench's agent, put together once: its model, a chat in the terminal, the Eye's tools over MCP, the photo for the
/// person, what waits for a yes, and who the agent is. The program and its tests both build from here.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: a host composes through one builder</seealso>
public static class BenchComposition
{
    /// <summary>What the settings call the Eye's server, and so what its toolset is called too.</summary>
    public const string Eye = "eye";

    /// <summary>
    /// The toolsets the agent is given, by name: the Eye's, the one that shows the person a photo, the one that says
    /// what the camera sees, the one that says how the Eye is, the one that opens the photo of something the watchman
    /// told and the one that looks things up in the kept events. A program that names none gives its agent every
    /// toolset the framework has, one that runs scripts among them.
    /// </summary>
    public static IReadOnlyList<string> Toolsets { get; } =
        [Eye, WatchPack.Photos, WatchPack.View, WatchPack.Health, WatchPack.Told, WatchPack.Events];

    /// <summary>Whether the settings choose a model. With none there is no profile to take a key from.</summary>
    public static bool HasModel(IConfiguration settings) => CoreSettingsBinding.From(settings).Llm.Profile.Length > 0;

    /// <summary>
    /// The setting that should hold the key of a model one of the agents asks, when that is missing or blank; none when
    /// each has its key.
    /// </summary>
    public static string? FindMissingKey(IConfiguration settings) => FindKeyless(settings) is { } profile
        ? NameOfSetting(profile, nameof(LlmOptions.ApiKey))
        : null;

    /// <summary>The first profile the agents ask that lacks the key it needs; none when none does.</summary>
    private static string? FindKeyless(IConfiguration settings)
    {
        var models = CoreSettingsBinding.From(settings).Llm;
        return AgentModels.FindProfiles(settings).FirstOrDefault(profile =>
        {
            var model = ChosenModel.OptionsOf(models, profile);
            _ = Uri.TryCreate(model.Endpoint, UriKind.Absolute, out var address);
            // A provider the program hasn't got is the chat's own stop. A test's stand-in is one, and it keeps its key.
            return model.ApiKey is null && ChatProvider.Of(model.Provider)?.NeedsKey(address) != false;
        });
    }

    /// <summary>
    /// Why the chat can't start on the models the settings choose, in words that say which setting to mend; none when
    /// it can.
    /// </summary>
    internal static string? FindWhyNoModel(IConfiguration settings)
    {
        if (!HasModel(settings)) return MessageText.Format(SettingUserText.NoModelChosen);

        var models = CoreSettingsBinding.From(settings).Llm;
        // Both agents' here, though no photo may go out now: what finds people in a photo is no agent's model.
        foreach (var profile in AgentsOptions.ReadFrom(settings).FindProfiles(looks: true))
        {
            var given = ChosenModel.OptionsOf(models, profile).Provider;
            if (ChatProvider.Of(given) is not null) continue;

            var unknown = new UnknownProviderHoles(given, ChatProvider.Names);
            return MessageText.Format(SettingUserText.UnknownProvider, unknown);
        }

        // The host refuses it too, where it makes the client. Here it is told before anything is asked of the Eye.
        if (PictureConsent.IsGiven(settings) && PictureConsent.FindWhyNotTo(settings, models,
                AgentsOptions.ReadFrom(settings).Looking.Profile) is { } leaves) return leaves;

        // Before the key, so nobody is asked for one that couldn't go to this address.
        if (FindWrongAddress(settings) is { } wrong) return wrong;
        if (FindKeyless(settings) is not { } keyless) return null;

        var noKey = new NoModelKeyHoles(ChosenModel.OptionsOf(models, keyless).Model,
            NameOfSetting(keyless, nameof(LlmOptions.ApiKey)));
        return MessageText.Format(SettingUserText.NoModelKey, noKey);
    }

    /// <summary>
    /// Why a model one of the agents asks can't be asked at the address its profile gives, in words that name the
    /// setting and never what stands in it; none when each can.
    /// </summary>
    public static string? FindWrongAddress(IConfiguration settings)
    {
        var models = CoreSettingsBinding.From(settings).Llm;
        foreach (var profile in AgentModels.FindProfiles(settings))
        {
            if (ModelAddress.FindWrong(ChosenModel.OptionsOf(models, profile)) is not { } why) continue;

            var address = new SettingKeyHoles(NameOfSetting(profile, nameof(LlmOptions.Endpoint)));
            return MessageText.Format(why, address);
        }

        return null;
    }

    /// <summary>What a setting of this profile is called.</summary>
    private static string NameOfSetting(string profile, string setting) =>
        ConfigurationPath.Combine(CoreSettingsBinding.LlmSection, nameof(LlmSettings.Profiles), profile, setting);

    /// <summary>
    /// Where the Eye may be asked something, from the setting the framework calls its tools at. None unless that is a
    /// whole address, with no user or password in it, on this computer or over https, since the Eye is asked how it is
    /// before the framework has checked it.
    /// </summary>
    public static Uri? FindAddressToAsk(IConfiguration settings)
    {
        var given = settings[McpServersOptions.KeyOf(Eye, nameof(McpServerOptions.Address))];
        if (!Uri.TryCreate(given, UriKind.Absolute, out var address) || address.UserInfo.Length > 0) return null;

        var staysHere = address.Scheme == Uri.UriSchemeHttp && IsThisComputer(address);
        return staysHere || address.Scheme == Uri.UriSchemeHttps ? address : null;
    }

    /// <summary>Adds the agent to this program, which reads the settings as it is called.</summary>
    /// <param name="builder">The program's host builder.</param>
    /// <param name="photos">Where a photo the person asked for is kept. Whoever opened it closes it.</param>
    /// <param name="viewer">What opens such a photo for them.</param>
    /// <param name="notes">
    /// Where the program tells them something while a tool still runs. It is asked each time, since a chat may put a
    /// writer of its own in the console's place once it has started.
    /// </param>
    /// <param name="picturesGoToTheAi">
    /// Whether a photo may go to the Looking agent's model, as the person's settings say. None goes to the Manager's.
    /// </param>
    /// <param name="limits">The chat's limits, as the person's settings said when the program started.</param>
    /// <param name="besides">What a test names besides, such as a model of its own.</param>
    /// <param name="hasNoMotors">
    /// Whether the Eye itself says that it can't turn, which the AI is told too. Left out it has motors, so an Eye that
    /// doesn't list the turning tools is refused, never let in.
    /// </param>
    /// <param name="wakes">
    /// Whether the AI is woken for what the sensors notice. Left out it isn't, and nothing of that is made.
    /// </param>
    /// <param name="canNotice">
    /// Whether the Eye has a sensor that can notice anybody, so the AI never says it watches where none can.
    /// </param>
    /// <param name="recordTestRead">Where to record reads for the test a person started, if they started one.</param>
    /// <param name="spotter">What finds people before a model looks; none, and the model looks alone.</param>
    /// <param name="keeper">What keeps the watch's photos and those a person asks for; none keeps none.</param>
    /// <param name="isMeasured">
    /// Whether a program measures the chat, so a model that can't be reached ends it. Left out, a person reads so.
    /// </param>
    /// <param name="whenUnreached">Hears each time a person reads that; left out, nobody does.</param>
    /// <returns>
    /// The agent's tools for its Eye. A photo that opens by itself is taken through the same ones, since the Eye takes
    /// one at a time.
    /// </returns>
    public static WatchPack AddTo(IHostApplicationBuilder builder, PhotoFolder photos, IPhotoViewer viewer,
        Func<TextWriter> notes, bool picturesGoToTheAi, ChatLimits limits,
        Action<LouisAgentBuilder>? besides = null, bool hasNoMotors = false, bool wakes = false,
        bool canNotice = true, Action<WatchPhotoRead>? recordTestRead = null, FittedSpotter? spotter = null,
        IPhotoKeeper? keeper = null, bool isMeasured = false, Action? whenUnreached = null)
    {
        EyeTools.LayOver(builder.Configuration, hasNoMotors);

        IChatClient? counted = null;
        // No address when the settings name no Eye, and when theirs can't be right, which naming the servers below then
        // refuses. There is none too for this computer's number written with a closing dot, which the framework takes
        // and we don't ask.
        var eye = FindAddressToAsk(builder.Configuration);
        var parts = EyeParts.ReadFrom(builder.Configuration);
        var agents = AgentsOptions.ReadFrom(builder.Configuration);
        var sight = ModelPictures.SightOf(builder.Configuration, agents.Looking.Profile);
        // No picture goes to a model that can't see, whatever the person's switch says.
        var looks = picturesGoToTheAi && sight != PictureSight.No;
        // The last is the same rule as the chat's first line, so the AI never says it watches where the start didn't.
        var pack = new WatchPack(eye, limits.Photos, new ViewerPhotoScreen(photos, viewer, notes),
            looks ? () => counted! : null, limits.Reading, limits.Health, new OneReadingAMessage().TryTake,
            hasNoMotors, limits.Waking, wakes, parts.Lacks,
            ChatOpening.FindWatching(looks, wakes, canNotice) == BenchUserText.Watching, sight,
            PersonsMessage.FindNow, ModelRefusals.Of)
        {
            RecordTestRead = recordTestRead,
            Spotter = spotter,
            PhotoKeeper = keeper
        };
        builder.AddLouisAgent(agent =>
        {
            Compose(agent, pack, limits.ManagerEffort, isMeasured, whenUnreached ?? (() => { }),
                ModelServers.FindManagerPlaces(builder.Configuration, agents, looks));
            // After the bench's own, since the first one named is whom the person talks to.
            if (wakes) agent.AddIdentity<AwakeIdentity>();
            besides?.Invoke(agent);
        });

        // The framework's builder hands a pack no model, and its host does: the Looking agent's, with each request
        // counted and priced as the chat's are. So the framework's own host is taken out, and this one is put in its
        // place.
        builder.Services.Replace(ServiceDescriptor.Singleton(services =>
        {
            var chosen = WithTheChosenAlone(services.GetRequiredService<CoreSettings>(), agents, looks);
            return AgentHost.Build(models =>
            {
                // Every photo goes out by this client, so where photos stay here none is made that leads elsewhere.
                var leaves = PictureConsent.FindWhyNotTo(builder.Configuration, chosen.Llm, agents.Looking.Profile);
                if (looks && leaves is not null) throw new DamagedSettingsException(leaves);

                counted = looks && agents.Looking.Profile != agents.Manager.Profile
                    ? models.Named(agents.Looking.Profile)
                    : models.Instance;
                return services.GetRequiredService<AgentCatalog>();
            }, services.GetRequiredService<HostServices>(), chosen);
        }));
        return pack;
    }

    /// <summary>
    /// These settings with the agents' profiles alone, the chat on the Manager's. The framework makes a client for
    /// every profile it is given, so a profile nobody asks would stop the start for a key nobody needs.
    /// </summary>
    private static CoreSettings WithTheChosenAlone(CoreSettings settings, AgentsOptions agents, bool looks)
    {
        var profiles = settings.Llm.Profiles;
        if (!profiles.ContainsKey(agents.Manager.Profile)) return settings;

        var alone = new LlmSettings
        {
            Profile = agents.Manager.Profile,
            Profiles = agents.FindProfiles(looks).ToDictionary(profile => profile, profile => profiles[profile])
        };
        return settings with { Llm = alone };
    }

    /// <summary>The AI that is woken, for a host the agent was added to with that on.</summary>
    internal static AwakeAgent MakeAwakeAgent(IServiceProvider services, WatchPack pack, ChatLimits limits) =>
        new(() => services.GetRequiredService<AgentHostContext>().Engines, pack.AwakeToolsets, limits.Waking,
            limits.WokenEffort);

    /// <summary>Whether this address is this computer's own.</summary>
    // The framework takes this computer's name with its closing dot too, which .NET doesn't call loopback.
    internal static bool IsThisComputer(Uri address) => address.IsLoopback || address.DnsSafeHost == "localhost.";

    /// <summary>
    /// Names the agent's parts on the framework's builder. Each provider stands in the place of what
    /// <c>agent.Anthropic()</c>, <c>Ollama()</c> and <c>OpenAi()</c> name, since the framework finds a provider by its
    /// name and takes one a name.
    /// </summary>
    private static void Compose(LouisAgentBuilder agent, WatchPack pack, ReasoningEffort? managerEffort,
        bool isMeasured, Action whenUnreached, int managerAtOnce)
    {
        foreach (var provider in ChatProvider.All)
            agent.Provider(new UnshownThinkingProvider(provider.Provider)
            {
                ManagerEffort = managerEffort,
                TellLastSeen = pack.Notes.TellLastSeen,
                TellShownLately = pack.Notes.TellShownLately,
                TellSeen = pack.Notes.TellSeen,
                NameByClothes = words => AwakeWords.NameByClothes(words, pack.People),
                IsOfKeptAlone = () => pack.Notes.IsOfKeptAlone,
                IsWatching = () => pack.Watching is WatchCondition.On,
                WhenUnreached = whenUnreached,
                IsMeasured = isMeasured,
                HasOwnServer = provider.NeedsAddress,
                ManagerAtOnce = managerAtOnce
            });
        agent
            .Console()
            .ChatLines()
            .AddMcpServers()
            .Approvals(new AskBeforeActing(Eye, () => pack.Notes.IsOfKeptAlone))
            .AddIdentity<BenchIdentity>()
            .AddPack(pack);
    }
}
