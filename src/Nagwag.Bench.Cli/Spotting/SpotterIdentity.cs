using LouisAgent.Abstractions.Packs;
using Microsoft.Extensions.FileProviders;
using Nagwag.Bench.Cli.Identity;

namespace Nagwag.Bench.Cli.Spotting;

/// <summary>
/// Who the spotter is: an agent beside the chat's own, with no tools and nothing to say about itself. What looks at a
/// photo reads no words, so its voice is a file with nothing below its header.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0027-engine-identities-and-packs.md">the framework's ADR 0027: engine, identities and packs</seealso>
internal sealed class SpotterIdentity : IAgentIdentity
{
    /// <summary>Its name, by which its provider knows that a request is its own.</summary>
    public const string IdentityName = "spotter";

    /// <inheritdoc />
    public string Name => IdentityName;

    /// <inheritdoc />
    public string DefaultVoice => $"{Name}/voice";

    /// <inheritdoc />
    public IFileProvider Prompts => BenchIdentity.SharedPrompts;

    /// <summary>None, so no tool can ever reach it.</summary>
    public IReadOnlyList<string> Packs => [];
}
