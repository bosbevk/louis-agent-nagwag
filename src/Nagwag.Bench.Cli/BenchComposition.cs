using LouisAgent.Core.Anthropic;
using LouisAgent.Core.Hosting.Builder;
using LouisAgent.Core.Mcp;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Identity;

namespace Nagwag.Bench.Cli;

/// <summary>
/// The bench's agent, put together once: Claude, a chat in the terminal, the Eye's tools over MCP, and who the agent
/// is. The program and its tests both build from here.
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

    /// <summary>Whether the settings hold a key to ask the model with; a blank one is none.</summary>
    public static bool HasModelKey(IConfiguration settings) =>
        !string.IsNullOrWhiteSpace(settings["Llm:Profiles:anthropic:ApiKey"]);

    /// <summary>
    /// Where the Eye answers, from the setting the framework calls its tools at. The framework refuses an address that
    /// can't be right as the agent is composed, so ask for it only after that.
    /// </summary>
    public static Uri EyeAddress(IConfiguration settings) =>
        new(settings[McpServersOptions.KeyOf(Eye, nameof(McpServerOptions.Address))]!);

    /// <summary>Names the agent's parts on the framework's builder, which reads the settings as it is called.</summary>
    public static void Compose(LouisAgentBuilder agent) => agent
        .Anthropic()
        .Console()
        .AddMcpServers()
        .AddIdentity<BenchIdentity>();
}
