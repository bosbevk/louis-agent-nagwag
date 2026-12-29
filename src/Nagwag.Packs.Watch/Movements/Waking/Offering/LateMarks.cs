using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Packs.Watch.Movements.Waking.Offering;

/// <summary>
/// Puts the marks of one turn's photo onto the offer that the visit's first word made of that same photo. The two come
/// from different readings, so either may be there first.
/// </summary>
/// <param name="parts">What the waking works with.</param>
/// <param name="movementAt">When the movement began, for the log.</param>
/// <param name="quiet">Cancelled once the person asks for quiet.</param>
/// <param name="stop">The stop of the whole watch.</param>
internal sealed class LateMarks(AwakeParts parts, DateTimeOffset movementAt, CancellationToken quiet,
    CancellationToken stop)
{
    private readonly Lock _gate = new();
    private Guid? _offer;
    private TurnEnd? _read;

    /// <summary>The first word offered the photo with this id.</summary>
    public void NoteOffered(Guid offer)
    {
        lock (_gate) _offer = offer;
        Land();
    }

    /// <summary>The turn's photo was read, and this is what the turn knows of it by now.</summary>
    public void NoteRead(TurnEnd read)
    {
        lock (_gate) _read = read;
        Land();
    }

    /// <summary>Puts them there once both are known, and has them follow a photo that is open without them.</summary>
    private void Land()
    {
        OfferedPhoto? marked;
        lock (_gate)
        {
            if (_offer is not { } offer || _read is not { Marks: { } marks } read) return;

            // A photo is read once in a turn, so this happens once.
            _offer = null;
            // The first word points at nothing by a letter, so only people get a box.
            marked = parts.Offered.TryMark(offer, marks.KeepTold(""), read.MostPeople, read.Names?.Count ?? 0);
        }

        // On its own, so neither the turn nor the person's typing waits for the drawing.
        if (marked is not null) _ = Task.Run(() => FollowAsync(marked), CancellationToken.None);
    }

    /// <summary>
    /// Opens the marked copy when the photo is open without its marks, and tells the person. Whatever goes wrong, they
    /// have the photo already.
    /// </summary>
    private async Task FollowAsync(OfferedPhoto marked)
    {
        try
        {
            using var either = CancellationTokenSource.CreateLinkedTokenSource(quiet, stop);
            if (await parts.Offered.FollowAsync(marked, either.Token) is { } shown) parts.Host.TellMarked(shown);
        }
        catch (Exception fault)
        {
            // Quiet and the end of the chat are nobody's fault.
            if (!quiet.IsCancellationRequested && !stop.IsCancellationRequested)
                parts.Log.WriteFault(movementAt, fault);
        }
    }
}
