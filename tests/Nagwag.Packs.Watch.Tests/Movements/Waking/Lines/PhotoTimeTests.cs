using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Lines;

/// <summary>A line about a photo carries that photo's time, whenever the movements before it began.</summary>
[TestFixture]
public class PhotoTimeTests
{
    /// <summary>
    /// Three movements over two minutes wait for one look. What is told of its photo has the photo's time, in the AI's
    /// words and in the program's own.
    /// </summary>
    [TestCase(Finding.SomethingNew)]
    [TestCase(Finding.NothingNew)]
    public async Task ALineAboutAPhoto_CarriesThePhotosTime_NotTheOldestMovements(Finding finding)
    {
        await using var rig = new AwakeRig();
        var room = new TaskCompletionSource();
        rig.Person = async stop =>
        {
            await room.Task.WaitAsync(stop);
            return true;
        };
        var taken = default(DateTimeOffset);
        rig.Model = async (_, stop) =>
        {
            var photo = rig.Turn.TakePhoto(stop)!;
            Assert.That(await photo.MayAskAsync(stop), Is.True);
            photo.NoteAsked();
            taken = rig.Clock.GetUtcNow();
            rig.Turn.NoteSeen(EventPhotosRig.APhoto with { TakenAt = taken },
                new PictureReading([], [], PeopleSeen.One, WritingToYou: false), stop);
            rig.Turn.TryConclude(finding, finding is Finding.NothingNew ? "" : "A man is at the gate.", stop);
        };

        var first = rig.Move();
        rig.MoveAfter(minutes: 1);
        rig.MoveAfter(minutes: 1);
        room.SetResult();
        await rig.UntilToldAsync(1);

        Assert.That(taken - first, Is.GreaterThanOrEqualTo(TimeSpan.FromMinutes(2)));
        Assert.That(rig.Told[0].At, Is.EqualTo(taken));
    }
}
