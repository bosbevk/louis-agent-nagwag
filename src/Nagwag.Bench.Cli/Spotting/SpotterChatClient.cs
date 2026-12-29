using System.Runtime.CompilerServices;
using LouisAgent.Abstractions.Sessions;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.Spotting.Failures;
using Nagwag.Bench.Cli.Spotting.Wire;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Bench.Cli.Spotting;

/// <summary>
/// The spotter as the framework talks to a model: the number of a photo goes in, and its boxes come out as JSON. Only
/// the spotter's own agent is answered, so no other agent's words can ever have a photo looked at.
/// </summary>
/// <param name="spotter">What looks at a photo. Whoever made it lets it go.</param>
/// <param name="photos">Where the photo of the turn waits.</param>
/// <param name="askedBy">The name of the one agent whose turns are answered.</param>
/// <param name="model">The name its requests are counted and priced under.</param>
internal sealed class SpotterChatClient(ISpotter spotter, PhotosAtHand photos, string askedBy, string model)
    : IChatClient
{
    /// <summary>What it is, for the framework's records of a request that ended early.</summary>
    private readonly ChatClientMetadata _metadata = new(SpotterProvider.ProviderName, defaultModelId: model);

    /// <inheritdoc />
    /// <exception cref="SpotterAskException">It wasn't asked as it should be, or it couldn't look.</exception>
    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var photo = TakePhoto(messages);
        var answer = await spotter.LookAsync(photo, cancellationToken);
        if (answer is not Spotted spotted || spotted.Number != photo.Number)
            throw new SpotterAskException(SpotterAskFailure.NotSpotted, (answer as NotSpotted)?.Cause);

        return new ChatResponse(new ChatMessage(ChatRole.Assistant, SpotterReply.Write(spotted)))
        {
            ModelId = model,
            FinishReason = ChatFinishReason.Stop,
            // Said, since a request whose tokens nobody gives has an unknown cost, and this one costs nothing.
            Usage = new UsageDetails { InputTokenCount = 0, OutputTokenCount = 0 }
        };
    }

    /// <inheritdoc />
    /// <exception cref="SpotterAskException">It wasn't asked as it should be, or it couldn't look.</exception>
    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // The boxes come all at once, so there is nothing to give bit by bit.
        var response = await GetResponseAsync(messages, options, cancellationToken);
        foreach (var update in response.ToChatResponseUpdates()) yield return update;
    }

    /// <inheritdoc />
    public object? GetService(Type serviceType, object? serviceKey = null)
    {
        if (serviceKey is not null) return null;
        if (serviceType == typeof(ChatClientMetadata)) return _metadata;

        return serviceType.IsInstanceOfType(this) ? this : null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        // The spotter outlives the framework's client, and is for whoever made it.
    }

    /// <summary>Takes the photo this request asks for, once it is sure that the spotter's own agent asks.</summary>
    private PhotoToSpot TakePhoto(IEnumerable<ChatMessage> messages)
    {
        if (TurnIdentity.Current?.Name != askedBy) throw new SpotterAskException(SpotterAskFailure.AnotherAgent);

        var number = SpotterAsk.FindNumber(messages)
                     ?? throw new SpotterAskException(SpotterAskFailure.NotAPhotosNumber);
        return photos.Take(number) ?? throw new SpotterAskException(SpotterAskFailure.NoSuchPhoto);
    }
}
