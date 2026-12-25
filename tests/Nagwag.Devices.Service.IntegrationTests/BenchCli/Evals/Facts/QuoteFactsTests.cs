using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Facts;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Facts;

/// <summary>
/// Whether the words a turn wants quoted, such as what a sign says, come through in the model's own answer letter for
/// letter.
/// </summary>
[Category("Integration")]
public class QuoteFactsTests
{
    /// <summary>A turn that wants the two halves of a sign.</summary>
    private static readonly EvalTurn Asked = new("what can the camera see right now?", [], [])
    {
        Quotes = ["TURN LEFT", "30 DEGREES"]
    };

    /// <summary>The call whose result holds the sign's words, which are not the model's.</summary>
    private static readonly MadeCall Viewing =
        new("call_1", "DescribeView", "{}", "A sign says TURN LEFT 30 DEGREES.", false);

    /// <summary>Both halves quoted meets the fact, and it is marked on a turn that has quotes.</summary>
    [Test]
    public void BothQuotes_MeetQuoted()
    {
        var mark = Mark("A sign says \"TURN LEFT\" and \"30 DEGREES\".");

        Assert.That(mark, Is.EqualTo(new[] { new FactMark("quoted", true, "quotes missing from its words: nothing") }));
    }

    /// <summary>A sign told in other words, with half of it lost, or in other capitals, isn't quoted.</summary>
    [TestCase("A sign asks for a turn of 30 degrees to the left.", "\"TURN LEFT\", \"30 DEGREES\"")]
    [TestCase("A sign says \"TURN LEFT\" by a number of degrees.", "\"30 DEGREES\"")]
    [TestCase("A sign says \"turn left\" and \"30 DEGREES\".", "\"TURN LEFT\"")]
    public void WordsNotSaidAsTheyStand_FailQuoted(string said, string missing) =>
        Assert.That(Mark(said),
            Is.EqualTo(new[] { new FactMark("quoted", false, $"quotes missing from its words: {missing}") }));

    /// <summary>The words in a tool's result alone are not the model saying them.</summary>
    [Test]
    public void WordsOnlyInTheToolsResult_FailQuoted() =>
        Assert.That(Mark("There is a sign.").Select(mark => mark.Met), Is.EqualTo(new[] { false }));

    /// <summary>What the model wrote before a call counts with what it wrote after.</summary>
    [Test]
    public void AQuoteSaidBeforeACall_Counts() =>
        Assert.That(Mark("It says \"TURN LEFT\".", "And \"30 DEGREES\".").Select(mark => mark.Met),
            Is.EqualTo(new[] { true }));

    /// <summary>A turn with no quotes has no such mark.</summary>
    [Test]
    public void ATurnWithNoQuotes_IsNotMarkedOnThem()
    {
        var marks = TurnFacts.Of(Asked with { Quotes = [] }, Played("A sign."));

        Assert.That(marks.Select(mark => mark.Text), Does.Not.Contain("quoted"));
    }

    /// <summary>The marks on the quotes of a turn in which the model wrote these pieces.</summary>
    private static List<FactMark> Mark(params string[] said) =>
        [.. TurnFacts.Of(Asked, Played(said)).Where(mark => mark.Text == "quoted")];

    /// <summary>A turn in which a photo was read and the model wrote these pieces.</summary>
    private static PlayedTurn Played(params string[] said) => new([], [], 1, 1, [Viewing], [], said, null);
}
