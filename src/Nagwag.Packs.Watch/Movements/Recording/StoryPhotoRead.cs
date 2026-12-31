using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Story;

namespace Nagwag.Packs.Watch.Movements.Recording;

/// <summary>Makes a test record from the story reader's structured observations.</summary>
internal static class StoryPhotoRead
{
    /// <summary>Associates the story's descriptions and uncertainty with their newest still.</summary>
    /// <param name="photo">The still.</param>
    /// <param name="marks">Its boxes, if any were given.</param>
    /// <param name="story">What was read, without the model's words where those may not be kept.</param>
    /// <param name="names">What the chat calls the people in it, in the reading's order.</param>
    public static WatchPhotoRead Of(EyePhoto photo, LabelledMarks? marks, StoryReading story,
        IReadOnlyList<string> names)
    {
        IEnumerable<string?> descriptions =
        [
            story.Changed,
            .. story.Persons.SelectMany(person => new[] { person.Does, person.Holds }),
            .. story.Others.Select(other => string.Join(' ', new[] { other.Name, other.Does })),
            story.CannotSee
        ];
        var explanation = string.Join('\n', descriptions.Where(text => !string.IsNullOrWhiteSpace(text)));
        return new WatchPhotoRead(photo, WatchPhotoStage.Story, marks, explanation, story.Count)
        {
            Story = story,
            Names = names
        };
    }
}
