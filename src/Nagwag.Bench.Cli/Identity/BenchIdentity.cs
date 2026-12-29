using LouisAgent.Abstractions.Packs;
using Microsoft.Extensions.FileProviders;
using Nagwag.Packs.Watch;

namespace Nagwag.Bench.Cli.Identity;

/// <summary>
/// Who the agent at the bench's terminal is: its name and its one voice.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0027-engine-identities-and-packs.md">the framework's ADR 0027: engine, identities and packs</seealso>
internal sealed class BenchIdentity : IAgentIdentity
{
    /// <summary>
    /// The prompts built into this program, one source for the whole process: once the framework has read a process's
    /// prompts, it refuses a source it hasn't seen. The AI that is woken has its voice in it too.
    /// </summary>
    internal static readonly IFileProvider SharedPrompts = EmbeddedPrompts.Of(typeof(BenchIdentity).Assembly);

    /// <summary>Its name, by which the rule for what waits for a yes knows the chat.</summary>
    public const string IdentityName = "bench";

    /// <inheritdoc />
    public string Name => IdentityName;

    /// <inheritdoc />
    public string DefaultVoice => $"{Name}/voice";

    /// <inheritdoc />
    public IFileProvider Prompts => SharedPrompts;

    /// <summary>
    /// The watch pack, which shows a photo. The Eye serves its tools over MCP, and no pack holds those.
    /// </summary>
    public IReadOnlyList<string> Packs => [WatchPack.PackName];
}
