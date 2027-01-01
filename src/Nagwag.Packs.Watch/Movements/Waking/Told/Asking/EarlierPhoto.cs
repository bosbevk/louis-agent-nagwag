using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.AskToldTool;
using Nagwag.Packs.Watch.Messages.EventTool;
using Nagwag.Packs.Watch.Messages.EventTool.Holes;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Asking;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Movements.Waking.Told.Asking;

/// <summary>
/// The one kept photo of a day that a question is about, found by what whoever it names wore. Where nothing fits there
/// is none, and nobody takes the nearest in its place.
/// </summary>
/// <param name="Photo">The photo; none when there is none to look at.</param>
/// <param name="Said">Why there is none, or what goes along with an answer about it; empty for nothing.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
internal sealed record EarlierPhoto(FoundPhoto? Photo, string Said)
{
    /// <summary>Finds it on the disk.</summary>
    /// <param name="pictures">The kept photos.</param>
    /// <param name="question">The person's question, which says who is meant.</param>
    /// <param name="day">The day, as they say it.</param>
    /// <param name="now">The time now, as the person's clock has it.</param>
    /// <param name="stop">Stops the look.</param>
    public static EarlierPhoto Find(IKeptPictures pictures, string question, string day, DateTime now,
        CancellationToken stop)
    {
        if (AskedWho.Read(question) is not { Length: > 0 } who) return None(AskToldToolMessage.NobodyNamed);
        if (!EventSearch.TryParse((day, "", ""), [who], PeopleWanted.Any, now, out var what))
            return None(EventToolMessage.NoSuchTime);
        // Without its words the search would find anybody of that day.
        if (what.LeftOutOrigin) return None(EventToolMessage.ByClothesOnly);

        var found = pictures.Find(new PhotoSearch(what), stop);
        var best = found.Photos.OrderByDescending(SomebodyHoldsSomething).ThenByDescending(SizeOfLargest)
            .FirstOrDefault();
        if (best is null) return new EarlierPhoto(null, KeptPhotoWords.TellNone(found, isForOne: false));

        var others = new HowManyHoles(found.Photos.Select(photo => photo.Event).Distinct().Count() - 1);
        return new EarlierPhoto(best,
            others.Count == 0 ? "" : MessageText.Format(AskToldToolMessage.OtherEventsToo, others));
    }

    private static EarlierPhoto None<T>(T why)
        where T : struct, Enum => new(null, MessageText.Format(why));

    private static bool SomebodyHoldsSomething(FoundPhoto photo) =>
        photo.Sight?.Story?.Persons.Any(person => person.Holds is { Length: > 0 }) is true;

    /// <summary>How much of the photo its largest person takes, since hands are a few dots on a small one.</summary>
    private static double SizeOfLargest(FoundPhoto photo) => (photo.Sight?.Boxes ?? [])
        .Where(box => box.Kind is SpottedKind.Person).Select(box => box.Area.Width * box.Area.Height)
        .DefaultIfEmpty().Max();
}
