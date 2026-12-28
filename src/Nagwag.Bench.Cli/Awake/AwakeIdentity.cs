using LouisAgent.Abstractions.Packs;
using Microsoft.Extensions.FileProviders;
using Nagwag.Bench.Cli.Identity;
using Nagwag.Packs.Watch;

namespace Nagwag.Bench.Cli.Awake;

/// <summary>
/// Who the AI is when the sensors wake it: a watchman with a goal of its own, not the agent the person talks to.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0027-engine-identities-and-packs.md">the framework's ADR 0027: engine, identities and packs</seealso>
internal sealed class AwakeIdentity : IAgentIdentity
{
    /// <summary>Its name, by which the rule for what waits for a yes knows it.</summary>
    public const string IdentityName = "awake";

    /// <inheritdoc />
    public string Name => IdentityName;

    /// <inheritdoc />
    public string DefaultVoice => $"{Name}/voice";

    /// <inheritdoc />
    public IFileProvider Prompts => BenchIdentity.SharedPrompts;

    /// <inheritdoc />
    public IReadOnlyList<string> Packs => [WatchPack.PackName];

    /// <summary>The tool that tells code what its turn came to, so nothing has to be read out of its words.</summary>
    public string EndsEachAnswerWith => WatchPack.EndingTool;
}
