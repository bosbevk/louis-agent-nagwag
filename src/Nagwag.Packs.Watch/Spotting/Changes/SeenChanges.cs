using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Changes.Following;

namespace Nagwag.Packs.Watch.Spotting.Changes;

/// <summary>
/// Turns the boxes of one photo after another into what changed for a person who reads along: a person came, two
/// people now, one went from the left to the middle. It asks nobody anything, and its times are those of the photos.
/// </summary>
/// <remarks>
/// It never says that nobody is there, and a look that failed is no change. One of these lives as long as the watching
/// does, and one caller at a time hands it the answers.
/// </remarks>
public sealed class SeenChanges
{
    private readonly KindFollower _people = new(SpottedKind.Person);
    private readonly KindFollower _animals = new(SpottedKind.Animal);
    private long? _last;

    /// <summary>
    /// Takes the answer for the next photo and says what changed since the ones before, people first. One for an older
    /// photo than the last changes nothing.
    /// </summary>
    public SceneNews Take(SpotterAnswer answer)
    {
        if (answer.Number <= _last || answer is not Spotted spotted) return new SceneNews([], InView());

        _last = spotted.Number;
        SceneChange[] changes =
        [
            .. _people.Note(spotted.Boxes, [], spotted.TakenAt),
            // A person is never kept waiting by an animal's box. One thing taken for both is a person first.
            .. _animals.Note(spotted.Boxes,
                [.. spotted.Boxes.Where(box => box.Kind == SpottedKind.Person).Select(box => box.Area)],
                spotted.TakenAt)
        ];
        return new SceneNews(changes, InView());
    }

    /// <summary>Everybody in view now, people first.</summary>
    private IReadOnlyList<SeenThing> InView() => [.. _people.InView, .. _animals.InView];
}
