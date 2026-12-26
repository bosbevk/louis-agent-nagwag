using Nagwag.Packs.Watch.Photos.Describing;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Tests.Photos.Describing;

/// <summary>
/// Whether the person and the AI hear the same of a photo that was read: that the reader couldn't tell if anybody is
/// in it.
/// </summary>
public class ReadingWordsTests
{
    /// <summary>An answer that isn't on the form.</summary>
    private const PeopleSeen Undefined = (PeopleSeen)int.MaxValue;

    /// <summary>Every answer the form has, one that is added later too, and one it hasn't.</summary>
    private static IEnumerable<PeopleSeen> Answers => [.. Enum.GetValues<PeopleSeen>(), Undefined];

    /// <summary>The person is told that nobody could tell just when the AI is told it, whatever the answer.</summary>
    [TestCaseSource(nameof(Answers))]
    public void ThePersonIsTold_JustWhenTheAiIs(PeopleSeen people)
    {
        var reading = Read(people);

        var told = ReadingWords.Tell(reading, new PhotoWords("DescribeView"));

        Assert.That(ReadingWords.LeavesPeopleUnknown(reading),
            Is.EqualTo(told.Contains("It can't tell whether anybody is in it.")), told);
    }

    /// <summary>An answer nobody knows is never taken for one that says how many people there are.</summary>
    [Test]
    public void AnAnswerThatIsntOnTheForm_LeavesPeopleUnknown() =>
        Assert.That(ReadingWords.LeavesPeopleUnknown(Read(Undefined)), Is.True);

    /// <summary>A reading of a gate, with this answer about people.</summary>
    private static PictureReading Read(PeopleSeen people) =>
        new([new SeenLine("A gate.", [1])], [], people, WritingToYou: false);
}
