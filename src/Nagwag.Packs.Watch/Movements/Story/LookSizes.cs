using Nagwag.Packs.Watch.Reading.Story;

namespace Nagwag.Packs.Watch.Movements.Story;

/// <summary>
/// Which looks of a visit may be read from a smaller copy, which is sooner. Somebody small or far may be missed in one,
/// so a look is at full size when a visit begins, after one that shows less than before, and every so often.
/// </summary>
/// <param name="fullEvery">How long looks may be small before one is at full size.</param>
/// <param name="clock">The time.</param>
internal sealed class LookSizes(TimeSpan fullEvery, TimeProvider clock)
{
    /// <summary>When the last look at full size was read; none in this visit yet.</summary>
    private long? _fullAt;

    /// <summary>Whether the next look has to be small or not; none when the time decides.</summary>
    private bool? _isNextSmall;

    /// <summary>The most people that the last look anybody could make out showed.</summary>
    private int _people;

    private bool _isSmall;

    /// <summary>Whether the last look was small and left a doubt that one at full size may settle.</summary>
    public bool IsInDoubt => _isSmall && _isNextSmall is false;

    /// <summary>A new visit begins, and its first look is at full size.</summary>
    public void BeginVisit() => (_fullAt, _isNextSmall, _people) = (null, null, 0);

    /// <summary>A look begins. Whether a smaller copy is enough for it.</summary>
    public bool BeginLook() => _isSmall =
        _isNextSmall ?? (_fullAt is { } last && clock.GetElapsedTime(last) < fullEvery);

    /// <summary>What the look showed.</summary>
    /// <param name="reading">What the reader made of it.</param>
    /// <param name="missesSomebody">Whether somebody who was there wasn't in it.</param>
    public void NoteRead(StoryReading reading, bool missesSomebody)
    {
        if (!_isSmall) _fullAt = clock.GetTimestamp();
        var showsLess = missesSomebody || reading.Count is null || reading.MostPeople == 0 ||
                        reading.MostPeople < _people;
        _isNextSmall = showsLess ? false : null;
        if (reading.Count is not null) _people = reading.MostPeople;
    }

    /// <summary>
    /// The look came to nothing. After one at full size the next is small, since a slow model may have no time for the
    /// large one, and then nobody would be seen at all.
    /// </summary>
    public void NoteFailed() => _isNextSmall = _isSmall ? null : true;
}
