using System.Collections.Concurrent;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Spotter.RfDetr.Engines;
using Nagwag.Spotter.RfDetr.Pieces;
using Nagwag.Spotter.RfDetr.Tests.Numbers;
using Nagwag.Spotter.RfDetr.Tests.Spotting;

namespace Nagwag.Spotter.RfDetr.Tests.Engines;

/// <summary>A spotter with a card and a processor that are both stand-ins, on a clock a test moves.</summary>
internal sealed class CardRig : IAsyncDisposable
{
    /// <summary>How long a test waits in real time for what happens beside the looks.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly CardEngine _card;

    public CardRig(CardLimits? cardLimits = null)
    {
        var limits = new RfDetrLimits();
        _card = new CardEngine(_ => Task.FromResult(Make(limits)), cardLimits ?? CardLimits.Default, (news, why) =>
        {
            LastCause = why;
            News.Enqueue(news);
        }, Clock);
        var processor = new LookEngine(Processor, LookPieces.ForTheProcessor, limits);
        Spotter = new RfDetrSpotter(processor, limits, Clock, _card);
    }

    public FakeTimeProvider Clock { get; } = new();

    public RfDetrSpotter Spotter { get; }

    /// <summary>The processor's model, which always finds the same person.</summary>
    public StagedModel Processor { get; } = new() { Outputs = SomebodyInTheMiddle() };

    /// <summary>Every model that was opened on the card, in order.</summary>
    public ConcurrentQueue<StagedModel> Cards { get; } = new();

    /// <summary>When each making on the card began, by the clock.</summary>
    public ConcurrentQueue<DateTimeOffset> Makings { get; } = new();

    /// <summary>What was told, in order.</summary>
    public ConcurrentQueue<CardNews> News { get; } = new();

    /// <summary>The cause that came with the last news.</summary>
    public Exception? LastCause { get; private set; }

    /// <summary>What a test does to each new model on the card, by the making's number from 1. It may throw.</summary>
    public Action<int, StagedModel> OnMake { get; set; } = (_, _) => { };

    /// <summary>Starts the card, as making a spotter does.</summary>
    public Task StartAsync(CancellationToken stop = default) => _card.StartAsync(stop);

    /// <summary>One look at a photo, the night one when none is given.</summary>
    public async Task<Spotted> LookAsync(PictureToRead? picture = null, CancellationToken stop = default) =>
        (Spotted)await Spotter.LookAsync(new PhotoToSpot(1, picture ?? SpotterRig.Photo, null), stop);

    /// <summary>Lets the clock run on, a second at a time, until this is so.</summary>
    public async Task RunUntilAsync(Func<bool> isSo)
    {
        using var stop = new CancellationTokenSource(Patience);
        while (!isSo())
        {
            // First, so what waits on the clock has begun to wait before it moves.
            await Task.Delay(10, stop.Token);
            Clock.Advance(TimeSpan.FromSeconds(1));
        }
    }

    public ValueTask DisposeAsync() => Spotter.DisposeAsync();

    /// <summary>Notes a making and gives its engine.</summary>
    private LookEngine Make(RfDetrLimits limits)
    {
        Makings.Enqueue(Clock.GetUtcNow());
        var model = new StagedModel { Outputs = SomebodyInTheMiddle() };
        OnMake(Makings.Count, model);
        Cards.Enqueue(model);
        return new LookEngine(model, LookPieces.ForTheCard, limits);
    }

    private static Outputs SomebodyInTheMiddle() => new Outputs().Box(0, 0.5, 0.5, 0.2, 0.4).Score(0, 1, 0.9);
}
