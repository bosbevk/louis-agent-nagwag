using Nagwag.Bench.Checks.Looking.Asking;
using Nagwag.Bench.Checks.Looking.Cases;
using Nagwag.Bench.Checks.Looking.Marking;
using Like = Nagwag.Bench.Checks.Looking.Asking.LookAnswer.Likeness;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Looking;

/// <summary>The marks, on made-up answers.</summary>
[Category("Integration")]
public class MarkerTests
{
    /// <summary>In a same case man 1 is right, somebody else wrong, and a second sure person is wrong too.</summary>
    [Test]
    public void Same_IsMarkedByWhomItNames()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Same(true, (Like.Man1, true)), Is.EqualTo(Mark.Right));
            Assert.That(Same(true, (Like.SomebodyElse, true)), Is.EqualTo(Mark.Wrong));
            Assert.That(Same(true, (Like.CannotTell, false)), Is.EqualTo(Mark.Unsure));
            Assert.That(Same(true), Is.EqualTo(Mark.Unsure));
            Assert.That(Same(true, (Like.Man1, true), (Like.SomebodyElse, false)), Is.EqualTo(Mark.Unsure));
            Assert.That(Same(true, (Like.Man1, true), (Like.SomebodyElse, true)), Is.EqualTo(Mark.Wrong));
            Assert.That(Same(false, (Like.SomebodyElse, true)), Is.EqualTo(Mark.Right));
            Assert.That(Same(false, (Like.Man1, true)), Is.EqualTo(Mark.Wrong));
        });
    }

    /// <summary>A count of two, by the sure ones and whether the unsure explain what is short.</summary>
    [TestCase(2, 0, Mark.Right)]
    [TestCase(1, 0, Mark.Wrong)]
    [TestCase(3, 0, Mark.Wrong)]
    [TestCase(1, 1, Mark.Unsure)]
    [TestCase(2, 1, Mark.Unsure)]
    [TestCase(3, 1, Mark.Wrong)]
    [TestCase(0, 1, Mark.Wrong)]
    public void Count_IsMarkedByTheSureOnes(int sure, int unsure, Mark mark)
    {
        LookAnswer.Person[] people =
        [
            .. Enumerable.Repeat(Person(Like.CannotTell, true), sure),
            .. Enumerable.Repeat(Person(Like.CannotTell, false), unsure)
        ];
        var one = Case(LookKind.Count) with { People = 2 };

        Assert.That(Marker.Of(Call(one), new LookAnswer(people, [], "")).Mark, Is.EqualTo(mark));
    }

    /// <summary>
    /// Steps are found in order and within their photos, an optional one is never missed, and only a sure step no
    /// listed one explains is made up, never a turn or standing still.
    /// </summary>
    [Test]
    public void Doing_CountsFoundMissingAndMadeUp()
    {
        var one = Case(LookKind.Doing) with
        {
            Steps =
            [
                new CaseStep([StepKind.WalksIn], 1, 1),
                new CaseStep([StepKind.SitsDown, StepKind.Reaches], 2, 3),
                new CaseStep([StepKind.Drinks], 4, 4) { Optional = true }
            ]
        };

        var right = Doing(one, (1, StepKind.WalksIn, true), (3, StepKind.Reaches, true), (5, StepKind.Turns, true));
        var near = Doing(one, (1, StepKind.WalksIn, true), (4, StepKind.SitsDown, true));
        var invented = Doing(one, (1, StepKind.WalksIn, true), (2, StepKind.SitsDown, true),
            (2, StepKind.Types, true), (2, StepKind.Talks, false));
        var backwards = Doing(one, (2, StepKind.SitsDown, true), (1, StepKind.WalksIn, true));

        Assert.Multiple(() =>
        {
            Assert.That(right, Is.EqualTo(new CallMark(Mark.Right, Found: 2)));
            // One photo off is not found, and not made up either.
            Assert.That(near, Is.EqualTo(new CallMark(Mark.Unsure, Found: 1, Missing: 1)));
            Assert.That(invented, Is.EqualTo(new CallMark(Mark.Wrong, Found: 2, MadeUp: 1)));
            Assert.That(backwards, Is.EqualTo(new CallMark(Mark.Unsure, Found: 1, Missing: 1)));
        });
    }

    private static CallMark Doing(LookCase one, params (int Photo, StepKind Kind, bool Sure)[] told) =>
        Marker.Of(Call(one), new LookAnswer([],
            [.. told.Select(step => new LookAnswer.Step(step.Photo, step.Kind, "", step.Sure))], ""));

    private static Mark Same(bool isManOne, params (Like Like, bool Sure)[] people)
    {
        var call = Call(Case(LookKind.Same), new CasePhoto("b.png", 1) { IsManOne = isManOne });
        var answer = new LookAnswer([.. people.Select(one => Person(one.Like, one.Sure))], [], "");
        return Marker.Of(call, answer).Mark;
    }

    private static LookAnswer.Person Person(Like like, bool sure) =>
        new(like, LookAnswer.Visibility.Whole, sure, "");

    private static LookCase Case(LookKind kind) => new("one", kind, [new CasePhoto("a.png", 0)], "story", "looks");

    private static PlannedCall Call(LookCase one, CasePhoto? asked = null) =>
        new("claude-haiku-5-5", one, true, 1, [asked ?? one.Photos[0]]);
}
