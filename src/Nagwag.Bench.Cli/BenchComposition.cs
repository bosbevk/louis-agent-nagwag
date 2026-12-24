using LouisAgent.Core.Anthropic;
using LouisAgent.Core.Config;
using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Hosting.Builder;
using LouisAgent.Core.Mcp;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Approvals;
using Nagwag.Bench.Cli.Identity;
using Nagwag.Bench.Cli.Photos;
using Nagwag.Bench.Cli.Photos.Viewing;
using Nagwag.Packs.Watch;
using Nagwag.Packs.Watch.Photos;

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
    /// The toolsets the agent is given, by name: the Eye's, and the one that shows the person a photo. A program that
    /// names none gives its agent every toolset the framework has, one that runs scripts among them.
    /// </summary>
    public static IReadOnlyList<string> Toolsets { get; } = [Eye, WatchPack.Photos];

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
    /// Where the Eye answers, from the setting the framework calls its tools at; none when the settings name no Eye.
    /// The framework refuses an address that can't be right as the agent is composed, so ask for it only after that.
    /// </summary>
    public static Uri? EyeAddress(IConfiguration settings) =>
        settings[McpServersOptions.KeyOf(Eye, nameof(McpServerOptions.Address))] is { } address
            ? new Uri(address)
            : null;

    /// <summary>Names the agent's parts on the framework's builder, which reads the settings as it is called.</summary>
    /// <param name="agent">The framework's builder.</param>
    /// <param name="photos">Where a photo the person asked for is kept. Whoever opened it closes it.</param>
    /// <param name="viewer">What opens such a photo for them.</param>
    public static void Compose(LouisAgentBuilder agent, PhotoFolder photos, IPhotoViewer viewer)
    {
        agent
            .Anthropic()
            .Console()
            .AddMcpServers()
            .Approvals(new AskBeforeActing(Eye))
            .AddIdentity<BenchIdentity>();

        // Read only now: naming the servers above refuses an address that can't be right.
        var eye = EyeAddress(agent.Configuration);
        var screen = new ViewerPhotoScreen(photos, viewer);
        agent.AddPack(new WatchPack(eye, PhotoLimits.Default, screen));
    }
}
