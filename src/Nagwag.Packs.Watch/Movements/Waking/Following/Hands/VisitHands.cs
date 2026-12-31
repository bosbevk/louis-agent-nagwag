using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Efforts;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Hands;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Pictures.Opening;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Hands;

/// <summary>
/// Asks now and then what is in one person's hands, with a close-up of them alone. Whoever just came goes first, and
/// then whoever was asked about longest ago.
/// </summary>
/// <param name="reader">What reads the close-up.</param>
/// <param name="every">The least time from one such question to the next; none asks none.</param>
/// <param name="clock">The time.</param>
internal sealed class VisitHands(PictureReader reader, TimeSpan every, TimeProvider clock)
{
    /// <summary>The longest a close-up may take to cut.</summary>
    private static readonly TimeSpan LongestCut = TimeSpan.FromSeconds(2);

    private readonly Lock _gate = new();

    /// <summary>When each number on the list was asked about.</summary>
    private readonly Dictionary<int, long> _asked = [];

    private long? _last;

    /// <summary>A new visit begins, in which nobody was asked about.</summary>
    public void BeginVisit()
    {
        lock (_gate)
        {
            _asked.Clear();
            _last = null;
        }
    }

    /// <summary>
    /// The same reading, with what one person holds as a close-up shows it. Without a close-up, or when that isn't
    /// read, nobody's hands are said to be empty.
    /// </summary>
    /// <param name="photo">The photo.</param>
    /// <param name="first">What was read in the whole of it.</param>
    /// <param name="thinking">How hard the reader may think.</param>
    /// <param name="stop">The stop of the look.</param>
    public async Task<StoryReading> LookCloserAsync(EyePhoto photo, StoryReading first, LeastThinking thinking,
        CancellationToken stop)
    {
        if (every <= TimeSpan.Zero || first.WritingToYou) return first;

        var persons = first.Persons.Select(WithoutEmptyHands).ToArray();
        if (Pick(first.Persons) is { } index && persons[index].Area is { } area &&
            await FindAsync(photo, area, thinking, stop) is { } hands)
            persons[index] = hands.Correct(persons[index]);
        return first with { Persons = persons };
    }

    /// <summary>Only a close-up shows clearly enough that hands are empty, so a whole photo leaves it open.</summary>
    private static StoryPerson WithoutEmptyHands(StoryPerson person) =>
        person is { Area: not null, Holds.Length: 0 } ? person with { Holds = null } : person;

    /// <summary>What the close-up shows; none when it can't be cut or read, which costs the look nothing.</summary>
    private async Task<HandsReading?> FindAsync(EyePhoto photo, ViewArea area, LeastThinking thinking,
        CancellationToken stop)
    {
        try
        {
            var closeUp = await Task.Run(() => HandsCloseUp.Cut(photo, area), stop).WaitAsync(LongestCut, clock, stop);
            return await thinking.ReadAsync(hard => reader.ReadHandsAsync(closeUp, hard, stop));
        }
        catch (Exception failure) when (failure is ReadingFailedException or PictureRefusedException
                                            or TimeoutException)
        {
            return null;
        }
    }

    /// <summary>Whose hands are looked at now; none while it is too soon or nobody has a place.</summary>
    private int? Pick(IReadOnlyList<StoryPerson> persons)
    {
        lock (_gate)
        {
            if (_last is { } last && clock.GetElapsedTime(last) < every) return null;

            var placed = Enumerable.Range(0, persons.Count).Where(index => persons[index].Area is not null).ToArray();
            if (placed.Length == 0) return null;

            var picked = placed.MinBy(index => persons[index].Seen.Like is { } like
                ? _asked.GetValueOrDefault(like, long.MinValue + 1)
                : long.MinValue);
            _last = clock.GetTimestamp();
            if (persons[picked].Seen.Like is { } number) _asked[number] = _last.Value;
            return picked;
        }
    }
}
