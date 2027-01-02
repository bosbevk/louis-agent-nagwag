using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Waking.Taking;
using Nagwag.Packs.Watch.Movements.Waking.Timing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Cutting;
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
            IsOwed = false;
        }
    }

    /// <summary>Whether a close-up was due and made way for a warning, so the next look has to ask it.</summary>
    public bool IsOwed { get; private set; }

    /// <summary>
    /// The same photo, with what a close-up shows in one person's hands. The first line about somebody never waits for
    /// that, so then the answer is still to come.
    /// </summary>
    /// <param name="asked">The photo, as the whole of it was read.</param>
    /// <param name="story">What looks, and remembers the visit.</param>
    /// <param name="thinking">How hard the reader may think.</param>
    /// <param name="tellsFirst">Whether the person is told who came as soon as the photo is read.</param>
    /// <param name="stop">The stop of the look.</param>
    public async Task<AskedPhoto> LookCloserAsync(AskedPhoto asked, StoryLook story, LeastThinking thinking,
        bool tellsFirst, CancellationToken stop)
    {
        // One that was left behind may come after the next look, or in another visit.
        stop.ThrowIfCancellationRequested();
        var (photo, read, isAsked) = (asked.Photo, asked.Reading, IsAskedOf(asked.Reading));
        // A warning is told before a close-up, which the next look then asks.
        if (story.Room.Hands.HasNewWarning(read, asked.At))
        {
            NoteOwed(isAsked);
            return asked with { Reading = PutOff(read) };
        }

        if (!isAsked || !tellsFirst || story.Room.HoldsSomebody()) return asked with { Reading = await AskAsync() };

        story.Judge?.NoteStep(photo, LookStep.HandsPutOff);
        // It goes out now, so its answer is here as soon as if the line had waited.
        return asked with { Reading = PutOff(read), Hands = AskAsync() };

        async Task<StoryReading> AskAsync()
        {
            try
            {
                var closer = await LookCloserAsync(photo, read, thinking, () => story.Passed.CheckStill(photo, stop),
                    stop);
                stop.ThrowIfCancellationRequested();
                return closer;
            }
            finally
            {
                if (isAsked) story.Judge?.NoteStep(photo, LookStep.Hands);
            }
        }
    }

    /// <summary>Whether the next look has to ask what this one left.</summary>
    private void NoteOwed(bool isOwed)
    {
        lock (_gate) IsOwed = isOwed;
    }

    /// <summary>Whether a close-up is due and somebody in this reading has a place to cut it from.</summary>
    private bool IsAskedOf(StoryReading read)
    {
        lock (_gate)
            return every > TimeSpan.Zero && !read.WritingToYou && IsDue &&
                   read.Persons.Any(person => person.Area is not null);
    }

    /// <summary>The same reading without a close-up. Nobody's hands are said to be empty.</summary>
    private StoryReading PutOff(StoryReading read) => every <= TimeSpan.Zero || read.WritingToYou
        ? read
        : read with { Persons = [.. read.Persons.Select(WithoutEmptyHands)] };

    /// <summary>
    /// The same reading, with what one person holds as a close-up shows it. Without a close-up, or when that isn't
    /// read, nobody's hands are said to be empty.
    /// </summary>
    /// <param name="photo">The photo.</param>
    /// <param name="first">What was read in the whole of it.</param>
    /// <param name="thinking">How hard the reader may think.</param>
    /// <param name="goesOut">Is called right before each request, and throws when none may go out any more.</param>
    /// <param name="stop">The stop of the look.</param>
    public async Task<StoryReading> LookCloserAsync(EyePhoto photo, StoryReading first, LeastThinking thinking,
        Action goesOut, CancellationToken stop)
    {
        if (every <= TimeSpan.Zero || first.WritingToYou) return first;

        var persons = first.Persons.Select(WithoutEmptyHands).ToArray();
        if (Pick(first.Persons) is { } index && persons[index].Area is { } area &&
            await FindAsync(photo, area, thinking, goesOut, stop) is { } hands)
            persons[index] = hands.Correct(persons[index]);
        return first with { Persons = persons };
    }

    /// <summary>Whether the last question is long enough ago.</summary>
    private bool IsDue => _last is not { } last || clock.GetElapsedTime(last) >= every;

    /// <summary>Only a close-up shows clearly enough that hands are empty, so a whole photo leaves it open.</summary>
    private static StoryPerson WithoutEmptyHands(StoryPerson person) =>
        person is { Area: not null, Holds.Length: 0 } ? person with { Holds = null } : person;

    /// <summary>What the close-up shows; none when it can't be cut or read, which costs the look nothing.</summary>
    private async Task<HandsReading?> FindAsync(EyePhoto photo, ViewArea area, LeastThinking thinking,
        Action goesOut, CancellationToken stop)
    {
        try
        {
            var closeUp = await Task.Run(() => HandsCloseUp.Cut(photo, area), stop).WaitAsync(LongestCut, clock, stop);
            return await thinking.ReadAsync(hard =>
            {
                goesOut();
                return reader.ReadHandsAsync(closeUp, hard, stop);
            });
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
            IsOwed = false;
            if (!IsDue) return null;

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
