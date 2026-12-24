using LouisAgent.Abstractions.Packs;
using Microsoft.Extensions.FileProviders;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Packs.Watch;

/// <summary>
/// Nagwag's own tools for an agent, a toolset for each kind of thing they do, so a program names only those it wants.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0027-engine-identities-and-packs.md">the framework's ADR 0027: engine, identities and packs</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0028-packs-stay-convertible-to-mcp.md">the framework's ADR 0028: packs stay convertible to MCP</seealso>
public sealed class WatchPack : IAgentPack
{
    /// <summary>What an identity names the pack by.</summary>
    public const string PackName = "watch";

    /// <summary>The toolset that takes a photo and shows it to the person.</summary>
    public const string Photos = "photos";

    /// <summary>
    /// None, and one for the whole process: once the framework has read a process's prompts, it refuses a source it
    /// hasn't seen.
    /// </summary>
    private static readonly IFileProvider NoPrompts = new NullFileProvider();

    /// <summary>The tools for this Eye.</summary>
    /// <param name="eye">Where the Eye answers, or none when the settings name no Eye.</param>
    /// <param name="limits">How large a photo may be and how long it may take.</param>
    /// <param name="screen">Where the person sees a photo.</param>
    public WatchPack(Uri? eye, PhotoLimits limits, IPhotoScreen screen)
    {
        var photographer = new EyePhotographer(eye, limits);
        Toolsets =
        [
            new PackToolset(Photos, "Takes a photo with the Eye and shows it to the person", Skill: null,
                MissingSettings: _ => [], CreateTools: _ => [new PhotoTools(photographer, screen)],
                ToolTypes: [typeof(PhotoTools)])
        ];
    }

    /// <inheritdoc />
    public string Name => PackName;

    /// <inheritdoc />
    public IReadOnlyList<PackToolset> Toolsets { get; }

    /// <inheritdoc />
    public IFileProvider Prompts => NoPrompts;

    /// <inheritdoc />
    public IReadOnlyList<string> Requires => [];
}
