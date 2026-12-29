using Nagwag.Bench.Cli.Spotting.Failures;
using Nagwag.Packs.Watch.Spotting;

namespace Nagwag.Bench.Cli.Spotting;

/// <summary>
/// The one photo the spotter is being asked about. A turn of the framework takes only text, so the text says the
/// photo's number and the photo itself waits here, in memory alone, for as long as that turn lasts.
/// </summary>
internal sealed class PhotosAtHand
{
    private readonly Lock _gate = new();
    private Held? _held;

    /// <summary>Holds this photo until what comes back is disposed, which the end of its turn does.</summary>
    /// <exception cref="SpotterAskException">The turn of another photo hasn't ended yet.</exception>
    public IDisposable Hold(PhotoToSpot photo)
    {
        lock (_gate)
        {
            if (_held is not null) throw new SpotterAskException(SpotterAskFailure.HandFull);

            return _held = new Held(this, photo);
        }
    }

    /// <summary>Gives the photo of this number out, once; none when it isn't here.</summary>
    public PhotoToSpot? Take(long number)
    {
        lock (_gate)
        {
            if (_held?.Photo is not { } photo || photo.Number != number) return null;

            _held.Photo = null;
            return photo;
        }
    }

    /// <summary>Ends one photo's stay, and never that of a later one.</summary>
    private void LetGo(Held held)
    {
        lock (_gate)
        {
            held.Photo = null;
            if (_held == held) _held = null;
        }
    }

    /// <summary>One photo's stay here. It lasts until its turn ends, also when the photo was taken before.</summary>
    private sealed class Held(PhotosAtHand hand, PhotoToSpot photo) : IDisposable
    {
        /// <summary>The photo, or none once it was given out.</summary>
        public PhotoToSpot? Photo { get; set; } = photo;

        /// <inheritdoc />
        public void Dispose() => hand.LetGo(this);
    }
}
