using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Keeping.Events;
using Nagwag.Bench.Cli.Messages.Keeping.Events.Holes;
using Nagwag.Bench.Cli.Photos.Keeping.Finding.Scenes;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;
using Nagwag.Bench.Cli.Photos.Keeping.Telling;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;

namespace Nagwag.Bench.Cli.Photos.Keeping.Finding;

/// <summary>
/// Looks things up in the events on the disk, those of an earlier start too. It only ever reads, and only files with
/// our own names in folders with our own names.
/// </summary>
/// <param name="root">The folder of all events.</param>
/// <param name="clock">The person's zone, which every time is told in.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
internal sealed class KeptEvents(string root, TimeProvider clock) : IKeptEvents
{
    /// <summary>The most words that fit are shown of one event, since it can be read itself.</summary>
    private const int MostShown = 3;

    /// <inheritdoc />
    public EventLines Find(EventSearch search, CancellationToken cancellationToken)
    {
        if (EventPlace.Try(() => EventPlace.ListIn(root)) is not { } places)
            return EventLines.Of(EventLookUp.CantBeRead);

        List<string> lines = [], briefly = [];
        var (unreadable, notCounted) = (0, 0);
        foreach (var place in places.Reverse())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (place.ReadIndex() is not { } kept)
            {
                // How long it went on isn't known then, only when it began.
                if (search.Covers(place.Name.Began, place.Name.Began)) unreadable++;
                continue;
            }

            var words = new EventWords(kept, clock.LocalTimeZone);
            if (!search.Covers(place.Name.Began, words.Until)) continue;

            var visitors = new KeptVisitors(kept, search);
            var fitting = words.ListPieces().Where(piece => search.Words.Count == 0 || search.Fits(piece.Words))
                .Concat(kept.Photos.SelectMany(photo => FoundThings.ListOn(photo).Where(search.Fits)
                    .Concat(visitors.ListOn(photo)).Select(words.PieceOf(photo)))).Distinct();
            string[] shown = [.. fitting.Take(MostShown).Select(piece => piece.Tell())];
            if (search.Words.Count > 0 && shown.Length == 0) continue;

            var people = words.CountPeople();
            if (search.People is not PeopleWanted.Any && people is null) notCounted++;
            else if (search.People is PeopleWanted.Any || (people > 0) == search.People is PeopleWanted.With)
            {
                string?[] told =
                    [words.TellShortly(place.Name.Tell()), words.TellPasses(), words.TellEverybody(), .. shown];
                lines.Add(string.Join(' ', told.OfType<string>()));
                briefly.Add(TellBriefly(place.Name.Began, kept, people));
            }
        }

        return new EventLines(EventLookUp.Read, lines)
        {
            Unreadable = unreadable,
            NobodyCounted = notCounted,
            Brief = search is { Words.Count: 0, People: PeopleWanted.Any } ? BriefWords.Tell(briefly, unreadable) : null
        };
    }

    private string TellBriefly(DateTime began, KeptEvent kept, int? people)
    {
        string[] came =
        [
            .. EverybodyWords.NameAll(kept.Photos),
            .. kept.Photos.SelectMany(FoundThings.NameOn).Distinct().Select(BriefWords.AddArticle)
        ];
        return BriefWords.TellOne(began, clock.GetLocalNow().DateTime, came, people);
    }

    /// <inheritdoc />
    public EventLines Read(string name, bool asDrawing, CancellationToken cancellationToken)
    {
        if (EventPlace.Try(() => EventPlace.ListIn(root)) is not { } places)
            return EventLines.Of(EventLookUp.CantBeRead);
        // The name is only held against those that are there, and never becomes a path.
        if (places.FirstOrDefault(one => one.Name.Tell() == name.Trim()) is not { } place)
            return EventLines.Of(EventLookUp.NoSuchEvent);

        cancellationToken.ThrowIfCancellationRequested();
        if (asDrawing)
        {
            return place.Paths is { } paths && PlainScene.ReadDrawing(paths) is { } drawing
                ? new EventLines(EventLookUp.Read, [drawing])
                : EventLines.Of(EventLookUp.NoDrawing);
        }

        if (place.ReadIndex() is not { } kept) return EventLines.Of(EventLookUp.CantBeRead);

        return new EventLines(EventLookUp.Read,
            [.. new EventWords(kept, clock.LocalTimeZone).TellAll(), TellScene(place.Paths)]);
    }

    /// <summary>The scene in one line, or that there is none.</summary>
    private static string TellScene(EventPaths? paths)
    {
        if (paths is null || PlainScene.ReadJson(paths) is not { } json)
            return MessageText.Format(EventWordsText.NoScene);

        var scene = new JustWordsHoles(json);
        return MessageText.Format(EventWordsText.Scene, scene);
    }
}
