using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Lines;

/// <summary>
/// A visit's first line waits for nobody and no AI, and what the person reads of a movement from the AI takes back
/// whatever line of it still waits.
/// </summary>
public sealed class FirstLineTests
{
    /// <summary>The line is there though the Eye hasn't said yet how it is, and no look can begin.</summary>
    [Test]
    public async Task AVisitsFirstMovement_IsShownAtOnce_ThoughNobodyCanBeWoken()
    {
        await using var rig = new AwakeRig(visitIsTold: false);
        var answers = new TaskCompletionSource();
        rig.BeforeTheEyeAnswers = () => answers.Task;

        var first = rig.Move();

        Assert.That(rig.Shown.Select(news => news.When), Is.EqualTo(new[] { first }));
        answers.SetResult();
    }

    /// <summary>The AI's words tell of the movement, so nothing of it may follow them.</summary>
    [Test]
    public async Task TheAisWords_TakeBackWhatStillWaits()
    {
        await using var rig = new AwakeRig(visitIsTold: false);

        var first = rig.Move();
        await rig.UntilToldAsync(1);

        await rig.UntilAsync(() => rig.Withdrawn.Count > 0, "The lines taken back");
        Assert.That(rig.Withdrawn.Last(), Is.EqualTo((first, first)));
    }

    /// <summary>So do the program's own words, where the AI had none.</summary>
    [Test]
    public async Task TheProgramsWordsOfPeople_TakeBackWhatStillWaits()
    {
        await using var rig = new AwakeRig(visitIsTold: false);
        rig.FindNothingNew(PeopleSeen.One);

        var first = rig.Move();
        await rig.UntilToldAsync(1);

        await rig.UntilAsync(() => rig.Withdrawn.Count > 0, "The lines taken back");
        Assert.That(rig.Withdrawn.Last(), Is.EqualTo((first, first)));
    }

    /// <summary>That nobody could look says nothing of the movements after it, whose lines still come.</summary>
    [Test]
    public async Task ThatNobodyCouldLook_TakesNothingBack()
    {
        await using var rig = new AwakeRig(visitIsTold: false);
        rig.Model = (_, stop) =>
        {
            rig.Turn.NoteTrouble(NoLook.CameraBusy, eyeSaid: null, stop);
            return Task.CompletedTask;
        };

        rig.Move();
        await rig.UntilToldAsync(1);

        Assert.That(rig.Withdrawn, Is.Empty);
    }
}
