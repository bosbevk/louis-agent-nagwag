using LouisAgent.Abstractions.Sessions;
using LouisAgent.Core.Agent;
using LouisAgent.Core.Hosting;
using LouisAgent.Core.Sessions.Replay;
using LouisAgent.Core.Usage.Records;
using Nagwag.Bench.Cli.Spotting.Failures;
using Nagwag.Bench.Cli.Spotting.Wire;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Bench.Cli.Spotting;

/// <summary>
/// The spotter as an agent of the framework: each photo is one turn of its own, in a conversation that ends with it.
/// Its turns are nobody's in the records, since no person asked for them, and never part of the turn that wanted one.
/// </summary>
/// <param name="engines">
/// Gives where the framework makes agents. It is asked at the first photo, since there is none before the chat is open.
/// </param>
/// <param name="photos">Where the photo waits for its provider.</param>
/// <param name="profile">The profile whose model it runs on.</param>
internal sealed class SpotterAgent(Func<AgentEngineFactory> engines, PhotosAtHand photos, string profile) : ISpotter
{
    /// <summary>What its requests are booked under, apart from every other agent's.</summary>
    private readonly string _session = $"{SpotterIdentity.IdentityName}_{Guid.NewGuid():N}";

    private readonly SpotterIdentity _identity = new();
    private AgentEngine? _engine;
    private int _turns;

    /// <inheritdoc />
    /// <exception cref="SpotterAskException">
    /// A recorded run is going on, the turn of another photo hasn't ended, or the spotter couldn't look.
    /// </exception>
    public async Task<SpotterAnswer> LookAsync(PhotoToSpot photo, CancellationToken cancellationToken)
    {
        // Two photos may have the same number in two runs, so what was recorded for one could be told of another.
        if (ReplayTrial.Current is not null) throw new SpotterAskException(SpotterAskFailure.InsideATrial);

        using var held = photos.Hold(photo);
        // No toolset at all. Given as an empty list, since none given is every toolset there is.
        _engine ??= engines().GetOrCreate([], _identity.DefaultVoice, llm: profile);
        _turns++;

        using var principal = TurnPrincipal.Use(null);
        using var identity = TurnIdentity.Use(TurnIdentity.Of(_identity));
        using var usage = UsageScope.Begin(host: SpotterIdentity.IdentityName, session: _session, turn: _turns);
        var reply = await _engine.ProcessPromptAsync(_engine.StartConversation(), SpotterAsk.TextOf(photo.Number),
            cancellationToken);
        return SpotterReply.Read(reply, photo);
    }
}
