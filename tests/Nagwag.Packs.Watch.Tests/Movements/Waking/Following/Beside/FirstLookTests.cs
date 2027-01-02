using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Reading.Turns;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Beside;

/// <summary>
/// Somebody new is told of before anything else is asked of the model, so only the look that finds them goes first.
/// </summary>
public sealed class FirstLookTests
{
    /// <summary>The turn's own look goes first, and not the one beside the Manager or the Manager's words.</summary>
    [Test]
    public async Task OnlyTheTurnsOwnLook_GoesFirst()
    {
        var pace = TimeSpan.FromSeconds(7);
        await using var visit = new FollowRig(most: WakeLimits.Default with
        {
            PhotoEvery = pace,
            HandsEvery = TimeSpan.Zero
        });
        List<bool> looks = [];
        visit.ShowInTurn(() => NoteAsync(like: null), () => NoteAsync(like: 1));
        bool? words = null;
        visit.Rig.Model = (_, stop) =>
        {
            words = FirstInLine.Look is not null;
            return Task.Delay(Timeout.Infinite, stop);
        };

        visit.Rig.Watch.Hear(SensorsNow.Notices);
        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => words is not null, "The Manager's turn");
        await visit.PassThePaceAsync(pace, photos: 1);
        await visit.Rig.UntilAsync(() => looks.Count > 1, "The look beside the Manager");

        Assert.That(looks, Is.EqualTo(new[] { true, false }));
        Assert.That(words, Is.False);

        Task<string> NoteAsync(int? like)
        {
            looks.Add(FirstInLine.Look is not null);
            return Task.FromResult(FollowRig.AMan(like: like));
        }
    }

    /// <summary>A look that fails is done too, or all others would wait for it for good.</summary>
    [Test]
    public void ALookThatFails_IsDone()
    {
        Task? look = null;

        Assert.ThrowsAsync<InvalidOperationException>(() => FirstInLine.RunAsync<bool>(() =>
        {
            look = FirstInLine.Look;
            throw new InvalidOperationException();
        }));

        Assert.That(look, Is.Not.Null);
        Assert.That(look!.IsCompletedSuccessfully, Is.True);
        Assert.That(FirstInLine.Look, Is.Null);
    }
}
