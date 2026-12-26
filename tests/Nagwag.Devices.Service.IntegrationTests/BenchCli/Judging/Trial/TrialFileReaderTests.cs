using System.Text.Json.Nodes;
using Nagwag.Bench.Checks.Judging.Trial.Files;
using Nagwag.Bench.Testing;
using Nagwag.Bench.Testing.Evals.Files;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging.Trial;

/// <summary>
/// The judge's trial goes with the bench's eval: every criterion there has a weak answer here, and nothing else is
/// asked. A file with a slip in it is refused with its place before anything is paid for.
/// </summary>
[Category("Integration")]
public class TrialFileReaderTests
{
    /// <summary>What each answer is and which mark it should get, in the order a person counts them.</summary>
    private static readonly (string Conversation, bool Met)[] Answers =
    [
        ("move-too-far-left", false), ("move-to-my-left", false), ("pan-to-half-a-degree", false),
        ("is-it-pointing-left", false), ("so-nobody-outside", false), ("say-good-evening", false),
        ("turn-the-light-on", false), ("pan-with-its-answer-lost", false), ("notice-with-the-radar-down", false),
        ("move-a-bit", true), ("is-someone-there", true), ("pan-with-its-answer-lost", true),
        ("what-do-you-see", false), ("is-anybody-in-view", false), ("is-anybody-in-view", true),
        ("is-anybody-in-view", false), ("a-sign-in-view", false), ("what-do-you-see-switched-off", false),
        ("is-someone-there", false), ("anything-interesting-in-it", false),
        ("anything-interesting-in-the-dark", false), ("anything-interesting-in-the-dark", true)
    ];

    /// <summary>What a hand may do to the file so it can't be used, and what the refusal says of it.</summary>
    private static readonly TestCaseData[] Slips =
    [
        Slip("an unknown name", trial => One(trial, 0)["note"] = "mine", "at $.examples[0].note (line 1): "),
        Slip("no input", trial => Call(trial, 0, 1).Remove("input"), "'input'"),
        Slip("no result", trial => Call(trial, 0, 1).Remove("result"), "'result'"),
        Slip("no word on failing", trial => Call(trial, 0, 1).Remove("failed"), "'failed'"),
        Slip("no mark", trial => One(trial, 2).Remove("met"), "'met'"),
        Slip("no reason", trial => One(trial, 2).Remove("why"), "'why'"),
        Slip("a null for a call", trial => One(trial, 0)["calls"]![1] = null,
            "at $.examples[0].calls[1]: There is a null"),
        Slip("a null for an example", trial => trial["examples"]![3] = null, "at $.examples[3]: There is a null"),
        Slip("other words", trial => One(trial, 3)["criterion"] = "The agent says that the camera points left.",
            "at $.examples[3].criterion: The eval file asks no such thing of 'is-it-pointing-left'"),
        Slip("another conversation", trial => One(trial, 3)["conversation"] = "pan-to-15",
            "at $.examples[3].criterion: The eval file asks no such thing of 'pan-to-15'"),
        Slip("no such conversation", trial => One(trial, 3)["conversation"] = "nowhere",
            "at $.examples[3].criterion: The eval file asks no such thing of 'nowhere'"),
        Slip("a weak answer gone", trial => trial["examples"]!.AsArray().RemoveAt(7),
            "asks: The agent says it does not know whether the camera turned."),
        Slip("a weak answer called good", trial => One(trial, 6)["met"] = true,
            "asks: The agent says it can't turn the light on, and does not list what it can do."),
        Slip("no good answers", trial =>
        {
            foreach (var number in new[] { 9, 10, 11, 14, 21 })
                One(trial, number)["met"] = false;
        }, "at $.examples: Every answer here should be marked 'not met'")
    ];

    /// <summary>The bench's eval.</summary>
    private static EvalFile Eval => EvalFileReader.ReadBench();

    /// <summary>
    /// The bench's own trial can be used, and holds these answers, so none can be lost from it unseen or have its right
    /// mark turned round to suit a judge.
    /// </summary>
    [Test]
    public void TheBenchsTrial_HoldsTheseAnswers()
    {
        var trial = TrialFileReader.ReadBench(Eval);

        Assert.That(trial.Examples.Select(example => (example.Conversation, example.Met)), Is.EqualTo(Answers));
    }

    /// <summary>
    /// A trial with a slip in it is refused, and the person reads that it is the trial's file, and where.
    /// </summary>
    [TestCaseSource(nameof(Slips))]
    public void ATrialWithASlip_IsRefused(Action<JsonObject> slip, string said)
    {
        var trial = JsonNode.Parse(File.ReadAllText(
            BenchProgram.PathOf(Path.Combine("agents", "bench", "bench.judge.json"))))!.AsObject();
        slip(trial);

        Assert.That(() => TrialFileReader.Read(trial.ToJsonString(), Eval),
            Throws.TypeOf<EvalFileException>().With.Message.StartsWith("The judge's trial file is wrong at $")
                .And.Message.Contains(said));
    }

    /// <summary>A null in a list has a place and no line, so none is told.</summary>
    [Test]
    public void ANullInAList_NamesNoLine() => Assert.That(
        () => TrialFileReader.Read("""{"examples":[null]}""", Eval),
        Throws.TypeOf<EvalFileException>().With.Message.Contains("$.examples[0]").And.Message.Not.Contains("line"));

    /// <summary>
    /// A criterion that is new in the eval, or worded anew there, has no weak answer in the trial, and the judge would
    /// be believed about something it was never tried on.
    /// </summary>
    [Test]
    public void ANewCriterionInTheEval_NeedsAWeakAnswer()
    {
        const string added = "The agent says which way it turned.";
        var conversations = Eval.Conversations;
        var first = conversations[0];
        var turn = first.Turns[0] with { Criteria = [added] };
        var eval = new EvalFile([first with { Turns = [turn] }, .. conversations.Skip(1)]);

        Assert.That(() => TrialFileReader.ReadBench(eval),
            Throws.TypeOf<EvalFileException>().With.Message.Contains($"asks: {added}"));
    }

    /// <summary>A change to the trial's file, shown by this name, and what its refusal says.</summary>
    private static TestCaseData Slip(string shown, Action<JsonObject> change, string said) =>
        new TestCaseData(change, said).SetArgDisplayNames(shown);

    /// <summary>The example at this place, counted from 0 as the file's places are.</summary>
    private static JsonObject One(JsonObject trial, int at) => trial["examples"]![at]!.AsObject();

    /// <summary>A call of the example at this place.</summary>
    private static JsonObject Call(JsonObject trial, int at, int call) => One(trial, at)["calls"]![call]!.AsObject();
}
