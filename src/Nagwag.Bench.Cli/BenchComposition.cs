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
using Nagwag.Bench.Cli.Identity;
using Nagwag.Bench.Cli.Photos;
using Nagwag.Bench.Cli.Photos.Viewing;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Packs.Watch;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;

namespace Nagwag.Bench.Cli;

/// <summary>
/// The bench's agent, put together once: Claude, a chat in the terminal, the Eye's tools over MCP, the photo for the
/// person, what waits for a yes, and who the agent is. The program and its tests both build from here.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: a host composes through one builder</seealso>
public static class BenchComposition
{
    /// <summary>What the settings call the Eye's server, and so what its toolset is called too.</summary>
    public const string Eye = "eye";

    /// <summary>
    /// The toolsets the agent is given, by name: the Eye's, the one that shows the person a photo, the one that says
    /// what the camera sees, and the one that says how warm the Eye is. A program that names none gives its agent every
    /// toolset the framework has, one that runs scripts among them.
    /// </summary>
    public static IReadOnlyList<string> Toolsets { get; } =
        [Eye, WatchPack.Photos, WatchPack.View, WatchPack.Warmth];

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

        // The framework takes this computer's name with its closing dot too, which .NET doesn't call loopback.
        var isThisComputer = address.IsLoopback || address.DnsSafeHost == "localhost.";
        var staysHere = address.Scheme == Uri.UriSchemeHttp && isThisComputer;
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
    /// <param name="picturesGoToClaude">Whether a photo may be read by Claude, which the person's settings say.</param>
    /// <param name="reading">
    /// How having a picture read is limited, as the person's settings said when the program started.
    /// </param>
    /// <param name="photoLimits">The limits for taking a photo, read at the start.</param>
    /// <param name="health">The limits for asking how the Eye is, read at the start.</param>
    /// <param name="besides">What a test names besides, such as a model of its own.</param>
    /// <param name="hasNoMotors">
    /// Whether the Eye itself says that it can't turn, which the AI is told too. Left out it has motors, so an Eye that
    /// doesn't list the turning tools is refused, never let in.
    /// </param>
    public static void AddTo(IHostApplicationBuilder builder, PhotoFolder photos, IPhotoViewer viewer,
        Func<TextWriter> notes, bool picturesGoToClaude, ReadingLimits reading, PhotoLimits photoLimits,
        EyeHealthLimits health, Action<LouisAgentBuilder>? besides = null, bool hasNoMotors = false)
    {
        EyeTools.LayOver(builder.Configuration, hasNoMotors);

        IChatClient? counted = null;
        builder.AddLouisAgent(agent =>
        {
            var screen = new ViewerPhotoScreen(photos, viewer, notes);
            Compose(agent, screen, picturesGoToClaude ? () => counted! : null, reading, photoLimits, health,
                hasNoMotors);
            besides?.Invoke(agent);
        });

        // The framework's builder hands a pack no model, and its host does: the chat's own, with each request counted
        // and priced as the chat's are. So the framework's own host is taken out, and this one is put in its place.
        builder.Services.Replace(ServiceDescriptor.Singleton(services => AgentHost.Build(models =>
        {
            counted = models.Instance;
            return services.GetRequiredService<AgentCatalog>();
        }, services.GetRequiredService<HostServices>(), services.GetRequiredService<CoreSettings>())));
    }

    /// <summary>Names the agent's parts on the framework's builder.</summary>
    private static void Compose(LouisAgentBuilder agent, ViewerPhotoScreen screen, Func<IChatClient>? readingModel,
        ReadingLimits readingLimits, PhotoLimits photoLimits, EyeHealthLimits health, bool hasNoMotors)
    {
        agent
            .Anthropic()
            .Console()
            .AddMcpServers()
            .Approvals(new AskBeforeActing(Eye))
            .AddIdentity<BenchIdentity>();

        // Naming the servers above refuses an address that can't be right, so here there is none when the settings name
        // no Eye. There is none too for this computer's number written with a closing dot, which the framework takes
        // and we don't ask.
        var eye = FindAddressToAsk(agent.Configuration);
        agent.AddPack(new WatchPack(eye, photoLimits, screen, readingModel, readingLimits, health,
            new OneReadingAMessage().TryTake, hasNoMotors));
    }
}
