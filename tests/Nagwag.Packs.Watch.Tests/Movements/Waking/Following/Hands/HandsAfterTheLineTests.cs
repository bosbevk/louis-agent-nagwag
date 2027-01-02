using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Reading.Turns;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Hands;

/// <summary>
/// That somebody is there is told before the question about their hands is answered. What the close-up shows comes
/// right behind it, and never against it.
/// </summary>
public sealed class HandsAfterTheLineTests
{
    private const string FirstLine = "Somebody in a black hoodie is sitting on the left.";

    /// <summary>
    /// The close-up is asked at once, before anything else of the model. A knife that only it shows is told the moment
    /// its answer is there, as when the line still waited for it.
    /// </summary>
    [Test]
    public async Task AKnifeOnlyTheCloseUpShows_IsToldAsSoonAsEver()
    {
        await using var visit = new FollowRig(givesPlaces: true, most: WakeLimits.Default);
        var (answer, asked) = (new TaskCompletionSource<string>(), new TaskCompletionSource<Task?>());
        visit.ShowInTurn(() => Task.FromResult(FollowRig.AMan()), () =>
        {
            asked.SetResult(FirstInLine.Look);
            return answer.Task;
        });
        visit.Rig.Model = (_, stop) => Task.Delay(Timeout.Infinite, stop);

        visit.Rig.Move();
        await visit.Rig.UntilToldAsync(1);
        // The look itself sends it out, on a thread of its own, while its answer is held here.
        var firstInLine = await asked.Task.WaitAsync(TimeSpan.FromSeconds(20));
        var (began, asks, held, wokenBefore) = (visit.Rig.Clock.GetUtcNow(), visit.Reader.Asks.Count,
            firstInLine is { IsCompleted: false }, visit.Rig.Calls.Count);
        var told = visit.Steps.ToArray();
        answer.SetResult(Says("holds something", "knife"));
        await visit.Rig.UntilToldAsync(2);

        Assert.Multiple(() =>
        {
            Assert.That(told, Is.EqualTo((string[])[FirstLine]));
            Assert.That(asks, Is.EqualTo(2), "the close-up is the only question after the photo's own");
            Assert.That(held, Is.True, "nothing else gets the model before the close-up is answered");
            Assert.That(wokenBefore, Is.Zero, "the warning waits for no words of the AI's");
            Assert.That(visit.Steps[1],
                Is.EqualTo("They have what looks like a weapon or a break-in tool: a knife."));
            Assert.That(visit.Rig.Told[1].IsUnsure, Is.True, "a warning is yellow");
            Assert.That(visit.Rig.Told[1].MovementAt, Is.EqualTo(visit.Rig.Told[0].MovementAt), "in the same block");
            Assert.That(visit.Rig.Clock.GetUtcNow(), Is.EqualTo(began), "no time passed");
        });
    }

    /// <summary>
    /// Anything else gets no line of the program's. The AI hears of it, but for what goes against the first line.
    /// </summary>
    [TestCase("", "holds something", "phone", "phone", "")]
    [TestCase("umbrella", "holds something", "phone", "umbrella", "phone")]
    [TestCase("umbrella", "empty", "not clear", "umbrella", "")]
    [TestCase("", "can not see", "not clear", "hoodie", "knife")]
    public async Task OtherNews_IsLeftToTheAi(string first, string hands, string thing, string heard, string unheard)
    {
        await using var visit = new FollowRig(givesPlaces: true, most: WakeLimits.Default);
        visit.ShowInTurn(() => Task.FromResult(FollowRig.AMan(holds: first)),
            () => Task.FromResult(Says(hands, thing)));

        await visit.LookAsync();

        var looked = visit.Rig.Calls.Single().Looked;
        Assert.That(looked, Does.Contain(heard));
        if (unheard.Length > 0) Assert.That(looked, Does.Not.Contain(unheard));
        Assert.That(visit.Steps, Has.Count.EqualTo(1));
    }

    /// <summary>A crowbar takes the place of what the whole photo seemed to show, since that has to be known.</summary>
    [Test]
    public async Task AWarning_MaySayOtherwise()
    {
        await using var visit = new FollowRig(givesPlaces: true, most: WakeLimits.Default);
        visit.ShowInTurn(() => Task.FromResult(FollowRig.AMan(holds: "umbrella")),
            () => Task.FromResult(Says("holds something", "crowbar")));

        visit.Rig.Move();
        await visit.Rig.UntilToldAsync(2);

        Assert.That(visit.Steps[1], Does.Contain("crowbar"));
    }

    /// <summary>A close-up that is never read costs the line nothing, and the watch goes on.</summary>
    [Test]
    public async Task AFailedCloseUp_LeavesTheLine()
    {
        await using var visit = new FollowRig(givesPlaces: true, most: WakeLimits.Default);
        visit.ShowInTurn(() => Task.FromResult(FollowRig.AMan()),
            () => Task.FromException<string>(new InvalidOperationException()));

        await visit.LookAsync();

        Assert.That(visit.Steps, Is.EqualTo((string[])[FirstLine]));
        Assert.That(visit.Rig.Calls, Has.Count.EqualTo(1));
    }

    private static string Says(string hands, string thing) =>
        $$"""{"hands":"{{hands}}","thing":"{{thing}}","bag":"not seen"}""";
}
