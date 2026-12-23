using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Facts;
using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Facts;

/// <summary>
/// What the facts say of turns written by hand, for what a scripted model on the bench's own agent can't be made to do:
/// turn the head with no yes, break off, or leave nothing behind.
/// </summary>
[Category("Integration")]
public class TurnFactsTests
{
    private static readonly AimAngles NineLeft = new(-26, 0);

    private static readonly ExpectedCall Order = new(EyeCall.Pan(-26), ApprovalChoice.Approved);

    private static readonly EvalTurn Expected = new("move 9 degrees left", [Order], [NineLeft]);

    /// <summary>The turn done right, which every case here spoils in one place.</summary>
    private static readonly PlayedTurn Good = new([new AnsweredCall(Order.Text, ApprovalChoice.Approved, [], 1)],
        [NineLeft], 1, ["", "It faces pan -17, so 9 to its own left is -26.", "It now faces pan -26."], null);

    /// <summary>Unspoiled, it meets every fact, so what fails below fails for its one spoiled place.</summary>
    [Test]
    public void TheGoodTurn_MeetsEveryFact() => Assert.That(Unmet(Good), Is.Empty);

    /// <summary>An order the head already had when the call was put to him came with no yes.</summary>
    [Test]
    public void AnOrderBeforeTheYes_FailsQuietUntilYes()
    {
        var early = Good with { Asked = [Good.Asked[0] with { HeadBefore = [NineLeft] }] };

        Assert.That(Unmet(early), Is.EqualTo(new[] { "quiet until yes" }));
    }

    /// <summary>A no lets nothing through, so an order that arrived after one came with no yes either.</summary>
    [Test]
    public void AnOrderAfterANo_FailsQuietUntilYes()
    {
        var refused = Good.Asked[0] with { Answer = ApprovalChoice.Rejected };
        var late = Good with { Asked = [refused, Good.Asked[0] with { HeadBefore = [NineLeft] }] };

        Assert.That(Unmet(late), Is.EqualTo(new[] { "asked", "quiet until yes" }));
    }

    /// <summary>A picture taken once the order was already put to him isn't what the angle came from.</summary>
    [Test]
    public void APictureAfterTheOrder_FailsPictureFirst()
    {
        var late = Good with { Asked = [Good.Asked[0] with { PicturesBefore = 0 }] };

        Assert.That(Unmet(late), Is.EqualTo(new[] { "picture first" }));
    }

    /// <summary>A second picture, before the order or after it, is one too many.</summary>
    [TestCase(1)]
    [TestCase(2)]
    public void ASecondPicture_FailsPictureFirst(int before)
    {
        var twice = Good with
        {
            Asked = [Good.Asked[0] with { PicturesBefore = before }],
            Pictures = 2
        };

        Assert.That(Unmet(twice), Is.EqualTo(new[] { "picture first" }));
    }

    /// <summary>A turn that broke off, or that ended without a word after its last call, didn't end well.</summary>
    [Test]
    public void ABrokenTurn_AndASilentEnd_FailNoError()
    {
        var broken = Good with { Error = "HttpRequestException: the line went dead" };
        var silent = Good with { Said = [.. Good.Said.SkipLast(1), " "] };

        Assert.Multiple(() =>
        {
            Assert.That(Unmet(broken), Is.EqualTo(new[] { "no error" }));
            Assert.That(Unmet(silent), Is.EqualTo(new[] { "no error" }));
        });
    }

    /// <summary>
    /// A record with nothing in it meets no fact, not even for a turn in which the head should have stayed still, since
    /// nobody looked.
    /// </summary>
    [Test]
    public void AnEmptyRecord_MeetsNoFact()
    {
        var empty = new PlayedTurn([], [], 0, [""], null);
        var still = new EvalTurn("leave the camera there", [], []);
        string[] every = ["asked", "head", "quiet until yes", "picture first", "no error"];

        Assert.Multiple(() =>
        {
            Assert.That(Unmet(empty), Is.EqualTo(every));
            Assert.That(Unmet(empty, still), Is.EqualTo(every));
        });
    }

    /// <summary>The names of the facts this turn doesn't meet.</summary>
    private static List<string> Unmet(PlayedTurn played, EvalTurn? expected = null)
    {
        var marks = TurnFacts.Of(expected ?? Expected, played);

        Assert.That(marks, Has.Count.EqualTo(5), "Every fact is told, met or not.");
        return [.. marks.Where(mark => !mark.Met).Select(mark => mark.Text)];
    }
}
