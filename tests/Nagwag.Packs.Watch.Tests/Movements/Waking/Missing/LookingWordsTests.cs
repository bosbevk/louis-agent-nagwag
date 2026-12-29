using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Movements.Waking.Missing;
using Nagwag.Packs.Watch.Movements.Waking.Words;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Missing;

/// <summary>What the AI hears of how the looks went, so it needn't guess what is wrong.</summary>
public sealed class LookingWordsTests
{
    private static readonly DateTimeOffset At = new(2027, 1, 10, 18, 0, 0, TimeSpan.Zero);

    /// <summary>The newest look failed: when one last worked, when this one failed, why, and that it goes on.</summary>
    [Test]
    public void AFailedLook_IsToldWithItsTimeAndReason() =>
        Assert.That(Tell(new LookingState(At, At.AddSeconds(15), NoLook.PhotoLost, TriesAgain: true)), Is.EqualTo(
            """
            The last look that worked had its photo at 18:00:00.
            The newest look failed at 18:00:15: the photo got lost on the way, which says nothing against the camera.
            Asked what is wrong, say that. Blame no part that isn't named broken here, and no part for being pretend.
            It is trying again by itself.
            """.ReplaceLineEndings("\n")));

    /// <summary>While looks work there is no word of a failure.</summary>
    [Test]
    public void ALookThatWorked_IsToldAlone() =>
        Assert.That(Tell(new LookingState(At, null, null, TriesAgain: false)),
            Is.EqualTo("The last look that worked had its photo at 18:00:00."));

    /// <summary>Nothing worked yet, and nothing goes on by itself.</summary>
    [Test]
    public void WithNoLookThatWorked_ItSaysSo() =>
        Assert.That(Tell(new LookingState(null, At, NoLook.Refused, TriesAgain: false)), Does
            .StartWith("No look by itself has worked yet in this chat.\n").And
            .EndsWith("\nIt looks again when a sensor notices something."));

    /// <summary>Each reason has words of its own, so none is told as the look alone coming to nothing.</summary>
    [Test]
    public void EachReason_HasWords() =>
        Assert.That(Enum.GetValues<NoLook>()
                .Where(why => Tell(new LookingState(null, At, why, false)).Contains("the look came to nothing")),
            Is.EquivalentTo((NoLook[])
                [NoLook.AiFailed, NoLook.DayNearlyFull, NoLook.SeesAgain, NoLook.NobodyByThen, NoLook.CreditBack]),
            "the last four are never why a look failed");

    private static string Tell(LookingState state) =>
        LookingWords.Tell(state, new FakeTimeProvider(At.AddMinutes(1)));
}
