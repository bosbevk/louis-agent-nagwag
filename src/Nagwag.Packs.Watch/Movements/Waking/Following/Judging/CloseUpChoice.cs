using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Photos.Cutting;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Pictures.Opening;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging;

/// <summary>Chooses which places of a question's photos a model gets a close-up of, and cuts them.</summary>
internal static class CloseUpChoice
{
    /// <summary>
    /// At most this many close-ups: whoever only may be there, each in their turn, then other people and then animals,
    /// the surest first. Somebody who is followed from photo to photo has one, from the photo they were found the
    /// surest in.
    /// </summary>
    /// <param name="stills">The photos, with what was found on each.</param>
    /// <param name="most">The most close-ups.</param>
    /// <param name="maybes">Those who may be there.</param>
    public static IReadOnlyList<CloseUp> Cut(IReadOnlyList<(SentPhoto Sent, StillFinds Finds)> stills, int most,
        MaybePeople maybes)
    {
        var found = from still in stills
                    from box in still.Finds.Boxes
                    let person = FoundPerson.Of(still.Finds, box)
                    let turn = box.Kind is SpottedKind.Person ? maybes.FindTurn(person) : MaybePeople.NoTurn
                    orderby turn, box.Kind, box.Score descending
                    select (still.Sent, Box: box, Person: person);
        var followed = new HashSet<long>();
        var chosen = found.Where(one => one.Person.Track is not { } track || followed.Add(track)).Take(most).ToList();
        maybes.NoteCloseUps([.. chosen.Select(one => one.Person)]);
        return [.. chosen.Select(one => CutOne(one.Sent, one.Box)).OfType<CloseUp>()];
    }

    /// <summary>One close-up, or none of a photo that can't be cut, since the question can do without.</summary>
    private static CloseUp? CutOne(SentPhoto sent, SpottedBox box)
    {
        var place = box.Area;
        try
        {
            return new CloseUp(SpotCloseUp.Cut(sent.Photo, place), box.Animal?.Wire() ?? box.Kind.Wire(),
                ToPercent(box.Score), ToPercent(place.Left + (place.Width / 2)),
                ToPercent(place.Top + (place.Height / 2)), sent.Number);
        }
        catch (PictureRefusedException)
        {
            return null;
        }
    }

    private static int ToPercent(double share) => (int)Math.Round(share * 100);
}
