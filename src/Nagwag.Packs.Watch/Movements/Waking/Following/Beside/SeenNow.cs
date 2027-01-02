using Nagwag.Packs.Watch.Movements.Waking.Lines;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Beside;

/// <summary>Has the visit go by a look as how it is now, for the short lines and for who comes next.</summary>
/// <param name="visit">The visit that goes on.</param>
/// <param name="teller">What tells the person, and knows what the sensors say.</param>
internal sealed class SeenNow(VisitBook visit, AwakeTeller teller)
{
    /// <summary>This look's photo is the newest.</summary>
    public void Note(FollowedLook look)
    {
        visit.NotePhoto();
        visit.NoteSeen(look.Seen.Reading!.People);
        teller.Signs.NoteLooked(look.Seen with
        {
            MissesSomebody = look.InRoom.MissesSomebody,
            IsEmptyToTheFinder = look.IsEmptyToTheFinder
        });
    }
}
