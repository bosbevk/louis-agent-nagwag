using System.Threading.Channels;
using Nagwag.Packs.Watch.Movements.Waking.Taking;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Packets;

/// <summary>
/// Runs the bursts beside the watch for as long as the chat lasts, and only one of them takes photos at a time. The
/// watch only leaves a still here and never waits for what comes of it.
/// </summary>
/// <remarks>
/// Active object: one long-lived task owns all the bursts. It starts outside any turn, so a burst carries nothing of
/// the turn that left its still.
/// </remarks>
internal sealed class PacketRunner
{
    private readonly Func<PacketOffer, CancellationToken, BurstRun> _run;
    private readonly PhotoPace _pace;
    private readonly AwakeLog _log;
    private readonly CancellationToken _ending;
    private readonly Lock _gate = new();

    /// <summary>Room for one, where a newer one takes the place of one that was called off before it began.</summary>
    private readonly Channel<PacketOffer> _offers = Channel.CreateBounded<PacketOffer>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });

    /// <summary>The one that runs or is about to; none while nothing does.</summary>
    private PacketOffer? _current;

    private volatile bool _isRefused;

    /// <summary>One that waits for its first still already.</summary>
    /// <param name="run">Begins one burst.</param>
    /// <param name="pace">Where a look finds the stills of the burst that runs.</param>
    /// <param name="log">Where a fault is written down.</param>
    /// <param name="ending">Ends it for good, with the burst that runs.</param>
    public PacketRunner(Func<PacketOffer, CancellationToken, BurstRun> run, PhotoPace pace, AwakeLog log,
        CancellationToken ending)
    {
        (_run, _pace, _log, _ending) = (run, pace, log, ending);
        Ended = Task.Run(RunAsync, CancellationToken.None);
    }

    /// <summary>Done once it was ended and nothing of it runs any more.</summary>
    public Task Ended { get; }

    /// <summary>
    /// Whether the model's provider had no money for a packet, and no look was answered since. No burst begins then.
    /// </summary>
    public bool IsRefused => _isRefused;

    /// <summary>A look that began after the refusal was answered, so a packet may be asked about again.</summary>
    public void NoteAnswered() => _isRefused = false;

    /// <summary>
    /// Leaves this still for a burst, which begins unless one takes photos already or the last was refused.
    /// </summary>
    public void Offer(PacketOffer offer)
    {
        if (_isRefused) return;

        lock (_gate)
        {
            if (_current is { } current && !current.IsCalledOff()) return;

            (_current, _pace.Burst) = (offer, offer.Stills);
        }

        _offers.Writer.TryWrite(offer);
    }

    private async Task RunAsync()
    {
        // Those whose photos are over and that a model still reads.
        var reads = Task.CompletedTask;
        try
        {
            await foreach (var offer in _offers.Reader.ReadAllAsync(_ending))
                reads = Task.WhenAll(reads, await TakeOneAsync(offer));
        }
        catch (OperationCanceledException) when (_ending.IsCancellationRequested)
        {
            // The chat or its listening is over, which is how this ends.
        }

        await reads;
    }

    /// <summary>Runs one burst until its photos are over, and gives the rest of it.</summary>
    private async Task<Task> TakeOneAsync(PacketOffer offer)
    {
        var rest = Task.CompletedTask;
        try
        {
            var run = _run(offer, _ending);
            // Looked at from its beginning, since its reads may end first. That one says what went wrong too.
            rest = FinishAsync(run, offer);
            await run.Taken.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            // One that is over as a whole says whether it was refused before the next may begin.
            if (run.Read.IsCompleted) await rest;
            rest = Task.WhenAll(rest, run.Written);
        }
        catch (Exception fault)
        {
            if (!_ending.IsCancellationRequested) _log.WriteFault(offer.MovementAt, fault);
        }
        finally
        {
            LetGo(offer);
        }

        return rest;
    }

    /// <summary>Takes in how one burst ended. What goes wrong costs that burst alone.</summary>
    private async Task FinishAsync(BurstRun run, PacketOffer offer)
    {
        try
        {
            if (await run.Read) _isRefused = true;
        }
        catch (Exception fault)
        {
            if (!_ending.IsCancellationRequested) _log.WriteFault(offer.MovementAt, fault);
        }
    }

    /// <summary>This one takes no more photos, so the next still may begin another.</summary>
    private void LetGo(PacketOffer offer)
    {
        lock (_gate)
        {
            offer.Stills.End();
            if (ReferenceEquals(_current, offer)) (_current, _pace.Burst) = (null, null);
        }
    }
}
