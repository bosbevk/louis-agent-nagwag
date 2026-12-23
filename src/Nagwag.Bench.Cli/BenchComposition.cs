using LouisAgent.Core.Anthropic;
using LouisAgent.Core.Config;
using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Hosting.Builder;
using LouisAgent.Core.Mcp;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Approvals;
using Nagwag.Bench.Cli.Identity;

namespace Nagwag.Bench.Cli;

/// <summary>
/// The bench's agent, put together once: Claude, a chat in the terminal, the Eye's tools over MCP, what waits for a
/// yes, and who the agent is. The program and its tests both build from here.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: a host composes through one builder</seealso>
public static class BenchComposition
{
    /// <summary>What the settings call the Eye's server, and so what its toolset is called too.</summary>
    private const string Eye = "eye";

    /// <summary>
    /// The toolsets the agent is given, by name: the Eye's alone. A program that names none gives its agent every
    /// toolset the framework has, one that runs scripts among them.
    /// </summary>
    public static IReadOnlyList<string> Toolsets { get; } = [Eye];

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
    public static void Compose(LouisAgentBuilder agent) => agent
        .Anthropic()
        .Console()
        .AddMcpServers()
        .Approvals(new AskBeforeActing(Eye))
        .AddIdentity<BenchIdentity>();
}
