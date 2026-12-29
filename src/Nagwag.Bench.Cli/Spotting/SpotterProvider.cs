using LouisAgent.Core.Config;
using LouisAgent.Core.Llm.Providers;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Spotting;

namespace Nagwag.Bench.Cli.Spotting;

/// <summary>
/// The spotter as a model provider of the framework, so it is asked, logged and counted as every other model is. It
/// runs inside this program and sends nothing anywhere. A look that fails is never asked again, since the next photo
/// says more.
/// </summary>
/// <remarks>
/// Adapter (Gang of Four): what finds boxes on a photo, behind the framework's strategy for a model provider.
/// </remarks>
/// <param name="spotter">What looks at a photo. Whoever made it lets it go.</param>
/// <param name="photos">Where the photo of the turn waits.</param>
/// <param name="askedBy">The name of the one agent whose turns are answered.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0003-provider-strategies.md">the framework's ADR 0003: provider strategies</seealso>
internal sealed class SpotterProvider(ISpotter spotter, PhotosAtHand photos, string askedBy) : ILlmProvider
{
    /// <summary>The name a profile picks it by.</summary>
    public const string ProviderName = "rf-detr";

    /// <inheritdoc />
    public string Name => ProviderName;

    /// <inheritdoc />
    public IChatClient Create(LlmOptions options) => new SpotterChatClient(spotter, photos, askedBy, options.Model);
}
