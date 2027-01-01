using Nagwag.Packs.Watch.Movements.Waking.Following.Actions;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Packets;

/// <summary>
/// Has a model read the packets of one burst, counts what came of each, and ends the burst when the provider says no.
/// </summary>
/// <param name="parts">The host, which books what a packet costs with the watch's own turns.</param>
/// <param name="story">The visit's reader.</param>
/// <param name="action">Asks about a packet.</param>
/// <param name="burst">What ends, and where the counts are kept.</param>
internal sealed class PacketReading(AwakeParts parts, StoryLook story, VisitAction action, PacketBurst burst)
{
    /// <summary>The packet at the reader and the one that waits, both still read once the photos are over.</summary>
    private const int MostTakenIn = 2;

    /// <summary>Who is there in the visit the burst began in; none where no person finder looks.</summary>
    public VisitVerdicts? Visit { get; init; }

    /// <summary>Whether the model's provider had no money left for a packet.</summary>
    public bool RanOutOfCredit { get; private set; }

    /// <summary>How long what was taken in may still be read once the photos are over.</summary>
    public static TimeSpan LongestFor(VisitAction action, StoryLook story) =>
        action.LongestReadBy(story) * MostTakenIn;

    /// <summary>Has the packet read, and ends the burst when the provider says no.</summary>
    public async Task ReadAsync(VisitPacket packet, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        // Quiet itself too: the token hears of it later, and a newer look may have begun after it by then.
        burst.Quiet.ThrowIfCancellationRequested();
        // Nothing is booked for a packet no model can be asked about.
        if (!action.CanRead(story) || action.MakeQuestion(packet) is not { } question)
        {
            burst.Tally.NoteDropped(packet);
            return;
        }

        parts.Host.BeginTurn();
        try
        {
            await action.ReadPacketAsync(story, packet, question, stop, quietChanges: burst.QuietChanges, visit: Visit)
                .ConfigureAwait(false);
            burst.Tally.NoteRead();
        }
        catch (Exception failure)
        {
            burst.Tally.NoteFailed();
            if (failure is not ReadingFailedException { Why: var why }) throw;

            if (why is ReadingFailure.NoCredit) RanOutOfCredit = true;
            if (why is ReadingFailure.NoCredit or ReadingFailure.BudgetReached)
                await burst.EndAllAsync(PacketEnd.NoMoney).ConfigureAwait(false);
            if (why is ReadingFailure.BadRequest)
                await burst.EndStillsAsync(PacketEnd.NotReadable).ConfigureAwait(false);
        }
    }
}
