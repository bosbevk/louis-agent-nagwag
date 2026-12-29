using LouisAgent.Abstractions.Messages;
using LouisAgent.Abstractions.Sessions;
using LouisAgent.Cli;
using LouisAgent.Cli.Looks;
using LouisAgent.Core.Agent.Catalog;
using LouisAgent.Core.Config;
using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Hosting;
using LouisAgent.Core.Hosting.Builder;
using LouisAgent.Core.Llm.Providers;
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
using Nagwag.Bench.Cli.Messages.Spotter;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Bench.Cli.Photos;
using Nagwag.Bench.Cli.Photos.Viewing;
using Nagwag.Bench.Cli.Spotting;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Cli.Thinking;
using Nagwag.Packs.Watch;
using Nagwag.Packs.Watch.Reading;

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
    /// what the camera sees, the one that says how the Eye is and the one that opens the photo of something the
    /// watchman told. A program that names none gives its agent every toolset the framework has, one that runs scripts
    /// among them.
    /// </summary>
    public static IReadOnlyList<string> Toolsets { get; } =
        [Eye, WatchPack.Photos, WatchPack.View, WatchPack.Health, WatchPack.Told];

    /// <summary>Whether the settings choose a model. With none there is no profile to take a key from.</summary>
    public static bool HasModel(IConfiguration settings) => CoreSettingsBinding.From(settings).Llm.Profile.Length > 0;

    /// <summary>
    /// The setting that should hold the key of the model the settings choose, when that is missing or blank; none when
    /// there is a key.
    /// </summary>
    public static string? FindMissingKey(IConfiguration settings)
    {
        var models = CoreSettingsBinding.From(settings).Llm;
        var model = models.HostProfile();
        if (model.ApiKey is not null) return null;

        _ = Uri.TryCreate(model.Endpoint, UriKind.Absolute, out var address);
        // A provider the program hasn't got is the chat's own stop. A test's stand-in is one, and it keeps its key.
        if (ChatProvider.Of(model.Provider)?.NeedsKey(address) == false) return null;

        return NameOfSetting(models.Profile, nameof(LlmOptions.ApiKey));
    }

    /// <summary>
    /// Why the chat can't start on the model the settings choose, in words that say which setting to mend; none when it
    /// can.
    /// </summary>
    internal static string? FindWhyNoModel(IConfiguration settings)
    {
        if (!HasModel(settings)) return MessageText.Format(SettingUserText.NoModelChosen);

        var model = CoreSettingsBinding.From(settings).Llm.HostProfile();
        if (ChatProvider.Of(model.Provider) is null)
        {
            var unknown = new UnknownProviderHoles(model.Provider, ChatProvider.Names);
            return MessageText.Format(SettingUserText.UnknownProvider, unknown);
        }

        // Before the key, so nobody is asked for one that couldn't go to this address.
        if ((FindWhyItCantTalk(settings) ?? FindWrongAddress(settings)) is { } wrong) return wrong;
        if (FindMissingKey(settings) is not { } setting) return null;

        var noKey = new NoModelKeyHoles(model.Model, setting);
        return MessageText.Format(SettingUserText.NoModelKey, noKey);
    }

    /// <summary>
    /// Why nobody can talk to the chosen model and no AI can look or judge with it, when it is one that finds people in
    /// photos and says no word; none for any other.
    /// </summary>
    public static string? FindWhyItCantTalk(IConfiguration settings) =>
        ChatProvider.Of(CoreSettingsBinding.From(settings).Llm.HostProfile().Provider) is { CanChat: false }
            ? MessageText.Format(SpotterUserText.CantTalk)
            : null;

    /// <summary>
    /// Why the chosen model can't be asked at the address its profile gives, in words that name the setting and never
    /// what stands in it; none when it can.
    /// </summary>
    public static string? FindWrongAddress(IConfiguration settings)
    {
        var models = CoreSettingsBinding.From(settings).Llm;
        if (ModelAddress.FindWrong(models.HostProfile()) is not { } why) return null;

        var address = new SettingKeyHoles(NameOfSetting(models.Profile, nameof(LlmOptions.Endpoint)));
        return MessageText.Format(why, address);
    }

    /// <summary>What a setting of this profile is called.</summary>
    internal static string NameOfSetting(string profile, string setting) =>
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
    /// <param name="picturesGoToTheAi">Whether a photo may go to the model, as the person's settings say.</param>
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
    /// <param name="spotter">
    /// What puts boxes on each photo, as an agent of its own. Left out there is none, and nothing of it is made.
    /// </param>
    /// <returns>
    /// The agent's tools for its Eye. A photo that opens by itself is taken through the same ones, since the Eye takes
    /// one at a time.
    /// </returns>
    public static WatchPack AddTo(IHostApplicationBuilder builder, PhotoFolder photos, IPhotoViewer viewer,
        Func<TextWriter> notes, bool picturesGoToTheAi, ChatLimits limits,
        Action<LouisAgentBuilder>? besides = null, bool hasNoMotors = false, bool wakes = false,
        bool canNotice = true, SpotterSetup? spotter = null)
    {
        EyeTools.LayOver(builder.Configuration, hasNoMotors);

        IChatClient? counted = null;
        // No address when the settings name no Eye, and when theirs can't be right, which naming the servers below then
        // refuses. There is none too for this computer's number written with a closing dot, which the framework takes
        // and we don't ask.
        var eye = FindAddressToAsk(builder.Configuration);
        var parts = EyeParts.ReadFrom(builder.Configuration);
        var sight = ModelPictures.SightOf(builder.Configuration,
            CoreSettingsBinding.From(builder.Configuration).Llm.Profile);
        // No picture goes to a model that can't see, whatever the person's switch says.
        var looks = picturesGoToTheAi && sight != PictureSight.No;
        // The last is the same rule as the chat's first line, so the AI never says it watches where the start didn't.
        var pack = new WatchPack(eye, limits.Photos, new ViewerPhotoScreen(photos, viewer, notes),
            looks ? () => counted! : null, limits.Reading, limits.Health, new OneReadingAMessage().TryTake,
            hasNoMotors, limits.Waking, wakes, parts.Lacks,
            ChatOpening.FindWatching(looks, wakes, canNotice) == BenchUserText.Watching, sight,
            PersonsMessage.FindNow, ModelRefusals.Of);
        builder.AddLouisAgent(agent =>
        {
            Compose(agent, pack);
            // After the bench's own, since the first one named is whom the person talks to.
            if (wakes) agent.AddIdentity<AwakeIdentity>();
            spotter?.AddTo(agent);
            besides?.Invoke(agent);
        });

        // The framework's builder hands a pack no model, and its host does: the chat's own, with each request counted
        // and priced as the chat's are. So the framework's own host is taken out, and this one is put in its place.
        builder.Services.Replace(ServiceDescriptor.Singleton(services => AgentHost.Build(models =>
        {
            counted = models.Instance;
            return services.GetRequiredService<AgentCatalog>();
        }, services.GetRequiredService<HostServices>(),
            WithTheChosenAlone(services.GetRequiredService<CoreSettings>(), spotter?.Profile))));
        return pack;
    }

    /// <summary>
    /// These settings with the profiles that were chosen alone: the chat's, and the spotter's when it is on. The
    /// framework makes a client for every profile it is given, so one nobody chose would stop the start for a key
    /// nobody needs.
    /// </summary>
    private static CoreSettings WithTheChosenAlone(CoreSettings settings, string? spotter)
    {
        var models = settings.Llm;
        if (!models.Profiles.TryGetValue(models.Profile, out var chosen)) return settings;

        var alone = new LlmSettings { Profile = models.Profile, Profiles = new() { [models.Profile] = chosen } };
        if (spotter is not null && models.Profiles.TryGetValue(spotter, out var spots)) alone.Profiles[spotter] = spots;
        return settings with { Llm = alone };
    }

    /// <summary>
    /// Has every turn from here on run as the chat's own agent, until this is disposed. The framework's chat in a
    /// terminal names nobody by itself, and the rule for a yes refuses every tool to a turn nobody named.
    /// </summary>
    public static IDisposable SpeakAsTheChat() => TurnIdentity.Use(TurnIdentity.Of(new BenchIdentity()));

    /// <summary>
    /// Opens the chat on this host, or answers the one question in the arguments, as the chat's own agent with its own
    /// toolsets.
    /// </summary>
    /// <param name="host">The host the agent was added to. This starts it and lets it go.</param>
    /// <param name="args">What the program was started with.</param>
    /// <param name="opening">What it says before the first question.</param>
    /// <param name="look">The card it opens with.</param>
    public static async Task RunChatAsync(IHost host, string[] args, string opening, CliLook look)
    {
        using var chat = SpeakAsTheChat();
        await host.RunCliAsync(args, Toolsets, opening, look);
    }

    /// <summary>The AI that is woken, for a host the agent was added to with that on.</summary>
    internal static AwakeAgent MakeAwakeAgent(IServiceProvider services, WatchPack pack, ChatLimits limits) =>
        new(() => services.GetRequiredService<AgentHostContext>().Engines, pack.AwakeToolsets, limits.Waking);

    /// <summary>Whether this address is this computer's own.</summary>
    // The framework takes this computer's name with its closing dot too, which .NET doesn't call loopback.
    internal static bool IsThisComputer(Uri address) => address.IsLoopback || address.DnsSafeHost == "localhost.";

    /// <summary>
    /// Names the agent's parts on the framework's builder. Each provider stands in the place of what
    /// <c>agent.Anthropic()</c>, <c>Ollama()</c> and <c>OpenAi()</c> name, since the framework finds a provider by its
    /// name and takes one a name.
    /// </summary>
    private static void Compose(LouisAgentBuilder agent, WatchPack pack)
    {
        foreach (var talks in ChatProvider.All.Select(one => one.Talks).OfType<ILlmProvider>())
            agent.Provider(new UnshownThinkingProvider(talks));
        agent
            .Console()
            .ChatLines()
            .AddMcpServers()
            .Approvals(new AskBeforeActing(Eye))
            .AddIdentity<BenchIdentity>()
            .AddPack(pack);
    }
}
