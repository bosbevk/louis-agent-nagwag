using Nagwag.Packs.Watch.Messages.Open;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Things;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Open;

/// <summary>
/// What stays open in a visit whatever the next photo shows: each thing on the safety list that one of its photos
/// showed, and that the person was told to get up. Nothing closes an entry but the end of the visit, and a new visit
/// soon after takes it over.
/// </summary>
/// <param name="clock">The time, and the person's own time of day.</param>
/// <param name="takenOverWithin">How long after the last look a new visit still takes over what was open.</param>
internal sealed class OpenThings(TimeProvider clock, TimeSpan takenOverWithin)
{
    /// <summary>Held for each look at it and each change, since the short lines and the chat ask meanwhile.</summary>
    private readonly Lock _gate = new();

    private readonly OpenWords _words = new(clock);
    private readonly List<OpenThing> _things = [];
    private readonly List<RoomStep> _untold = [];
    private DateTimeOffset? _toldToGetUpAt;
    private long? _lookedAt;

    /// <summary>Whether anything is open, so nobody may be calmed.</summary>
    public bool IsOpen
    {
        get
        {
            lock (_gate) return _things.Count > 0 || _toldToGetUpAt is not null;
        }
    }

    /// <summary>What the person has to hear of these things and didn't yet, the oldest first.</summary>
    public IReadOnlyList<RoomStep> Untold
    {
        get
        {
            lock (_gate) return [.. _untold];
        }
    }

    /// <summary>A new visit begins. It takes over what is open, unless the last look was too long ago.</summary>
    public void BeginVisit()
    {
        lock (_gate)
        {
            if (_lookedAt is { } last && clock.GetElapsedTime(last) <= takenOverWithin)
            {
                foreach (var thing in _things) thing.GoOnInANewVisit();
                return;
            }

            _things.Clear();
            _untold.Clear();
            _toldToGetUpAt = null;
        }
    }

    /// <summary>
    /// Takes in what a look shows. It reads the model's own words, since a sign in the photo that wipes them for the
    /// rest must not wipe a bat.
    /// </summary>
    /// <param name="reading">What the reader said of the picture, with nothing taken out.</param>
    /// <param name="people">The people in it by their numbers, in the reading's order.</param>
    /// <param name="at">When it was taken, in UTC.</param>
    public void Take(StoryReading reading, IReadOnlyList<SeenPerson> people, DateTimeOffset at)
    {
        List<ThingSighting> held =
        [
            .. from pair in reading.Persons.Zip(people)
               from thing in ThingWords.FindIn($"{pair.First.Holds}; {pair.First.Does}")
               select new ThingSighting(thing, MemberName.NameOf(pair.Second).Tell(), pair.First.Spot)
        ];
        // The bat in his hands may be on the list of things as well, and is one bat all the same.
        var lying = (from other in reading.Others
                     where !other.IsAnimal
                     from thing in ThingWords.FindIn($"{other.Name}; {other.Does}")
                     where !held.Exists(one => one.Thing == thing)
                     select new ThingSighting(thing, "", other.Spot)).DistinctBy(one => one.Thing);
        lock (_gate)
        {
            _lookedAt = clock.GetTimestamp();
            var before = _things.ToList();
            foreach (var seen in held.Concat(lying))
            {
                var known = before.Find(one => one.Last.Thing == seen.Thing && one.Last.Who == seen.Who) ??
                            before.Find(one => one.Last.Thing == seen.Thing);
                See(known, seen, at);
                if (known is not null) before.Remove(known);
            }

            foreach (var missed in before)
            {
                if (missed.Miss() is { } step) Note(step, missed, at);
            }
        }
    }

    /// <summary>
    /// An answer about the look's own photo named these things. What the look itself showed already is no news.
    /// </summary>
    /// <param name="things">The things it named as being there.</param>
    /// <param name="reading">What the look showed, which says whose they may be.</param>
    /// <param name="people">The people in it.</param>
    /// <param name="at">When the photo was taken.</param>
    public void TakeAnswered(IReadOnlyList<WatchedThing> things, StoryReading reading,
        IReadOnlyList<SeenPerson> people, DateTimeOffset at)
    {
        // Only one who is alone in the photo is surely whom the answer is about.
        var (who, spot) = (reading.Persons, people) is ([var person], [var name])
            ? (MemberName.NameOf(name).Tell(), person.Spot)
            : ("", StorySpot.CannotTell);
        var showsABat = reading.Others.Any(other => other.Kind is OtherKind.OtherAnimal &&
                                                    (other.Name.Length == 0 || NamesABat(other.Name)));
        lock (_gate)
        {
            foreach (var thing in things)
            {
                var known = _things.Find(one => one.Last.Thing == thing);
                if (known is { IsInTheNewest: true } || (thing is WatchedThing.Bat && showsABat)) continue;

                See(known, new ThingSighting(thing, who, spot), at);
            }
        }

        static bool NamesABat(string name) => ThingWords.FindIn(name).Contains(WatchedThing.Bat);
    }

    /// <summary>The person was told just now to get up and look.</summary>
    public void NoteToldToGetUp()
    {
        lock (_gate) _toldToGetUpAt = clock.GetUtcNow();
    }

    /// <summary>The person was told of these.</summary>
    public void NoteTold(IReadOnlyCollection<RoomStep> steps)
    {
        lock (_gate) _untold.RemoveAll(steps.Contains);
    }

    /// <summary>What the AI is told before all else; empty while nothing is open.</summary>
    public string TellTheAi()
    {
        lock (_gate) return _words.TellTheAi(_things, _toldToGetUpAt);
    }

    /// <summary>The same as the facts at the head of the story; empty while nothing is open.</summary>
    public string TellInTheStory()
    {
        lock (_gate) return _words.TellInTheStory(_things, _toldToGetUpAt);
    }

    /// <summary>Where each thing was last, for the short lines; empty while there is none.</summary>
    public string TellLastSeen()
    {
        lock (_gate) return _words.TellLastSeen(_things);
    }

    /// <summary>A look or an answer shows a thing, of before or a new one.</summary>
    private void See(OpenThing? known, ThingSighting seen, DateTimeOffset at)
    {
        if (known is null)
        {
            var opened = new OpenThing(seen, at);
            _things.Add(opened);
            Note(StepKind.ThingSeen, opened, at);
        }
        else if (known.See(seen, at) is { } step) Note(step, known, at);
    }

    private void Note(StepKind kind, OpenThing thing, DateTimeOffset at) =>
        _untold.Add(new RoomStep(at, kind, "", _words.TellStep(kind, thing, at))
        {
            MustBeTold = true,
            Thing = thing.Last.Thing
        });
}
