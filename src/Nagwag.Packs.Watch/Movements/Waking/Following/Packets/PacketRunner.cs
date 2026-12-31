using System.Threading.Channels;
using Nagwag.Packs.Watch.Movements.Waking.Taking;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Packets;

/// <summary>
/// Runs the bursts beside the watch, one after the other, for as long as the chat lasts. The watch only leaves a still
/// here and never waits for what comes of it.
/// </summary>
/// <remarks>
/// Active object: one long-lived task owns all the bursts. It starts outside any turn, so a burst carries nothing of
/// the turn that left its still.
/// </remarks>
internal sealed class PacketRunner
{
    private readonly Func<PacketOffer, CancellationToken, Task<bool>> _run;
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
    /// <param name="run">Runs one burst. Whether the model's provider had no money left for a packet of it.</param>
    /// <param name="pace">Where a look finds the stills of the burst that runs.</param>
    /// <param name="log">Where a fault is written down.</param>
    /// <param name="ending">Ends it for good, with the burst that runs.</param>
    public PacketRunner(Func<PacketOffer, CancellationToken, Task<bool>> run, PhotoPace pace, AwakeLog log,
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

    /// <summary>Leaves this still for a burst, which begins unless one runs already or the last was refused.</summary>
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
        try
        {
            await foreach (var offer in _offers.Reader.ReadAllAsync(_ending)) await RunOneAsync(offer);
        }
        catch (OperationCanceledException) when (_ending.IsCancellationRequested)
        {
            // The chat or its listening is over, which is how this ends.
        }
    }

    /// <summary>Runs one burst to its end. What goes wrong costs that burst alone.</summary>
    private async Task RunOneAsync(PacketOffer offer)
    {
        try
        {
            if (await _run(offer, _ending)) _isRefused = true;
        }
        catch (Exception fault)
        {
            if (!_ending.IsCancellationRequested) _log.WriteFault(offer.MovementAt, fault);
        }
        finally
        {
            LetGo(offer);
        }
    }

    /// <summary>This one is over, so the next still may begin another.</summary>
    private void LetGo(PacketOffer offer)
    {
        lock (_gate)
        {
            offer.Stills.End();
            if (ReferenceEquals(_current, offer)) (_current, _pace.Burst) = (null, null);
        }
    }
}
