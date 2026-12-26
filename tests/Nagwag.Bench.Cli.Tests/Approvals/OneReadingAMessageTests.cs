using LouisAgent.Core.Usage.Records;
using Nagwag.Bench.Cli.Approvals;

namespace Nagwag.Bench.Cli.Tests.Approvals;

/// <summary>
/// One picture is read for each message the person types. Which message that is comes from the scope the chat opens for
/// it, so where nobody says which one it is, none is read.
/// </summary>
public sealed class OneReadingAMessageTests
{
    /// <summary>The first try of a message gets its reading, and no later one does.</summary>
    [Test]
    public void AMessage_HasOne()
    {
        var readings = new OneReadingAMessage();
        using var message = UsageScope.Begin(session: "a chat", turn: 1);

        Assert.That(new[] { readings.TryTake(), readings.TryTake(), readings.TryTake() },
            Is.EqualTo(new[] { true, false, false }));
    }

    /// <summary>The next message has one again, and so has the first message of another chat.</summary>
    [Test]
    public void TheNextMessage_HasOneAgain()
    {
        var readings = new OneReadingAMessage();

        Assert.That(
            new[] { TryIn(readings, "a chat", 1), TryIn(readings, "a chat", 2), TryIn(readings, "another", 2) },
            Is.All.True);
    }

    /// <summary>
    /// A scope opened inside the message's own, as for a tool, is still the same message. So is a second scope with its
    /// number.
    /// </summary>
    [Test]
    public void TheSameMessage_InAnotherScope_HasNoSecondOne()
    {
        var readings = new OneReadingAMessage();
        using (UsageScope.Begin(session: "a chat", turn: 1))
        {
            readings.TryTake();
            using var tool = UsageScope.Begin(UsagePurpose.Tool);

            Assert.That(readings.TryTake(), Is.False, "inside the message's own");
        }

        Assert.That(TryIn(readings, "a chat", 1), Is.False, "the number again");
    }

    /// <summary>With no scope, no session or no number nobody can tell which message it is, so there is none.</summary>
    [Test]
    public void AMessageNobodyNumbered_HasNone()
    {
        var readings = new OneReadingAMessage();

        Assert.Multiple(() =>
        {
            Assert.That(readings.TryTake(), Is.False, "no scope");
            Assert.That(TryIn(readings, "a chat", null), Is.False, "no number");
            Assert.That(TryIn(readings, null, 1), Is.False, "no session");
        });
    }

    /// <summary>Of many calls made at the same moment, one gets the reading.</summary>
    [Test]
    public void ManyTogether_GetOne()
    {
        var readings = new OneReadingAMessage();
        using var message = UsageScope.Begin(session: "a chat", turn: 1);

        var given = ParallelEnumerable.Range(0, 200).WithDegreeOfParallelism(8)
            .WithExecutionMode(ParallelExecutionMode.ForceParallelism).Count(_ => readings.TryTake());

        Assert.That(given, Is.EqualTo(1));
    }

    /// <summary>One try while the chat answers this message.</summary>
    private static bool TryIn(OneReadingAMessage readings, string? session, int? message)
    {
        using var scope = UsageScope.Begin(session: session, turn: message);
        return readings.TryTake();
    }
}
