using LouisAgent.Abstractions.Messages;
using LouisAgent.Cli;
using LouisAgent.Core.Agent.Catalog;
using LouisAgent.Core.Anthropic;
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
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Bench.Cli.Photos;
using Nagwag.Bench.Cli.Photos.Viewing;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Cli.Thinking;
using Nagwag.Packs.Watch;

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
    /// what the camera sees, and the one that says how the Eye is. A program that names none gives its agent every
    /// toolset the framework has, one that runs scripts among them.
    /// </summary>
    public static IReadOnlyList<string> Toolsets { get; } =
        [Eye, WatchPack.Photos, WatchPack.View, WatchPack.Health];

    /// <summary>Whether the settings choose a model. With none there is no profile to take a key from.</summary>
    public static bool HasModel(IConfiguration settings) => CoreSettingsBinding.From(settings).Llm.Profile.Length > 0;

    /// <summary>
    /// The setting that should hold the key of the model the settings choose, when that is missing or blank; none when
    /// there is a key.
    /// </summary>
    public static string? FindMissingKey(IConfiguration settings)
    {
        var models = CoreSettingsBinding.From(settings).Llm;
        if (models.HostProfile().ApiKey is not null) return null;

        return ConfigurationPath.Combine(CoreSettingsBinding.LlmSection, nameof(LlmSettings.Profiles), models.Profile,
            nameof(LlmOptions.ApiKey));
    }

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
    /// <returns>
    /// The agent's tools for its Eye. A photo that opens by itself is taken through the same ones, since the Eye takes
    /// one at a time.
    /// </returns>
    public static WatchPack AddTo(IHostApplicationBuilder builder, PhotoFolder photos, IPhotoViewer viewer,
        Func<TextWriter> notes, bool picturesGoToTheAi, ChatLimits limits,
        Action<LouisAgentBuilder>? besides = null, bool hasNoMotors = false, bool wakes = false,
        bool canNotice = true)
    {
        EyeTools.LayOver(builder.Configuration, hasNoMotors);

        IChatClient? counted = null;
        // No address when the settings name no Eye, and when theirs can't be right, which naming the servers below then
        // refuses. There is none too for this computer's number written with a closing dot, which the framework takes
        // and we don't ask.
        var eye = FindAddressToAsk(builder.Configuration);
        var parts = EyeParts.ReadFrom(builder.Configuration);
        // The last is the same rule as the chat's first line, so the AI never says it watches where the start didn't.
        var pack = new WatchPack(eye, limits.Photos, new ViewerPhotoScreen(photos, viewer, notes),
            picturesGoToTheAi ? () => counted! : null, limits.Reading, limits.Health, new OneReadingAMessage().TryTake,
            hasNoMotors, limits.Waking, wakes, parts.Lacks,
            ChatOpening.FindWatching(picturesGoToTheAi, wakes, canNotice) == BenchUserText.Watching);
        builder.AddLouisAgent(agent =>
        {
            Compose(agent, pack);
            // After the bench's own, since the first one named is whom the person talks to.
            if (wakes) agent.AddIdentity<AwakeIdentity>();
            besides?.Invoke(agent);
        });

        // The framework's builder hands a pack no model, and its host does: the chat's own, with each request counted
        // and priced as the chat's are. So the framework's own host is taken out, and this one is put in its place.
        builder.Services.Replace(ServiceDescriptor.Singleton(services => AgentHost.Build(models =>
        {
            counted = models.Instance;
            return services.GetRequiredService<AgentCatalog>();
        }, services.GetRequiredService<HostServices>(), services.GetRequiredService<CoreSettings>())));
        return pack;
    }

    /// <summary>The AI that is woken, for a host the agent was added to with that on.</summary>
    internal static AwakeAgent MakeAwakeAgent(IServiceProvider services, WatchPack pack, ChatLimits limits) =>
        new(() => services.GetRequiredService<AgentHostContext>().Engines, pack.AwakeToolsets, limits.Waking);

    /// <summary>
    /// The model the settings choose, which is the one a photo goes to: its name as its maker calls it, and where it
    /// runs, this computer or the host in its address.
    /// </summary>
    internal static WakingHoles FindReader(IConfiguration settings)
    {
        var model = CoreSettingsBinding.From(settings).Llm.HostProfile();
        return new WakingHoles(model.Model, FindPlace(model.Endpoint));
    }

    /// <summary>Where a model at this address runs. With none it is wherever its maker has it.</summary>
    private static string FindPlace(string? endpoint)
    {
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var address))
            return MessageText.Format(BenchUserText.MakersAddress);

        return IsThisComputer(address) ? MessageText.Format(BenchUserText.ThisComputer) : address.Host;
    }

    /// <summary>Whether this address is this computer's own.</summary>
    // The framework takes this computer's name with its closing dot too, which .NET doesn't call loopback.
    private static bool IsThisComputer(Uri address) => address.IsLoopback || address.DnsSafeHost == "localhost.";

    /// <summary>
    /// Names the agent's parts on the framework's builder. The provider stands in the place of
    /// <c>agent.Anthropic()</c>, since the framework finds a provider by its name and takes one a name.
    /// </summary>
    private static void Compose(LouisAgentBuilder agent, WatchPack pack) =>
        agent
            .Provider(new UnshownThinkingProvider(AnthropicProvider.Instance))
            .Console()
            .ChatLines()
            .AddMcpServers()
            .Approvals(new AskBeforeActing(Eye))
            .AddIdentity<BenchIdentity>()
            .AddPack(pack);
}
