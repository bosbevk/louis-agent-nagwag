using Nagwag.Packs.Watch.Movements.Recording.Finds;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Pictured;

/// <summary>
/// The picture of one visit for the person, drawn anew after each look. It remembers when the visit began and where
/// the person finder last had each animal and vehicle. No model ever gets it.
/// </summary>
/// <param name="zone">The person's own time zone.</param>
internal sealed class VisitPicture(TimeZoneInfo zone)
{
    private readonly FoundBoxes _boxes = new();
    private readonly PictureWords _words = new(zone);
    private DateTimeOffset? _began;

    /// <summary>The picture after this look.</summary>
    /// <param name="scene">The scene as it stands after it.</param>
    /// <param name="at">When its photo was taken.</param>
    /// <param name="found">What the person finder found on that photo; none while it didn't look.</param>
    public string Draw(Scene scene, DateTimeOffset at, FoundInPhoto? found)
    {
        _began ??= at;
        _boxes.Note(scene, at, found);
        return new PicturePage(scene.Background, _words).Write(scene, _boxes, _words.TellTitle(_began.Value, at));
    }
}
