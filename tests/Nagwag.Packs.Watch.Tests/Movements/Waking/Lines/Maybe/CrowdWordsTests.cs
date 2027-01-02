using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Waking.Lines.Maybe;
using Nagwag.Packs.Watch.Reading.Story;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Lines.Maybe;

/// <summary>What the Manager says of the people in a crowd isn't told, and all else it says is.</summary>
public sealed class CrowdWordsTests
{
    private const string Words = "Man 1 waits. A dog barks at the gate. A woman is climbing the wall.";

    /// <summary>A warning stays, whoever it is about, and so does what is about no person.</summary>
    [TestCase(11, "A dog barks at the gate. A woman is climbing the wall.")]
    [TestCase(null, Words)]
    public void OfACrowd_OnlyTheWarningsStay(int? crowd, string kept)
    {
        var look = new RoomLook(DateTimeOffset.UnixEpoch, new StoryReading(11, false, [], [], "", ""), [], [], null)
        {
            CrowdOf = crowd
        };

        Assert.That(CrowdWords.TakeOutEach(Words, look), Is.EqualTo(kept));
    }
}
