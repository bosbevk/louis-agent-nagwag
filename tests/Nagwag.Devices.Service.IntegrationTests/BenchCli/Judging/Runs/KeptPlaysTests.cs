using System.Text.Json.Nodes;
using Nagwag.Bench.Checks.Judging;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging.Runs.PlayedRuns;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging.Runs;

/// <summary>
/// Which plays the judge is given for the words a person types, and every reason to refuse them, each before anything
/// is asked or paid for.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class KeptPlaysTests
{
    /// <summary>
    /// The first three plays are taken, whatever code found in them, so nobody picks the ones that look good. The judge
    /// is asked what the eval file says now.
    /// </summary>
    [Test]
    public void TheFirstThreePlays_AreTaken_AlsoOneThatMissedAFact()
    {
        using var settings = new PersonsSettings([]);
        var file = Keep(NobodyOutside, [Play("One."), Play("Two.", factsMet: false), Play("Three."), Play("Four.")]);

        var asked = Asked(NobodyOutside);

        Assert.That(asked.WhyNone, Is.Null);
        var questions = asked.Plays!.FindQuestions().ToList();
        Assert.Multiple(() =>
        {
            Assert.That(asked.Plays.File, Is.EqualTo(file));
            Assert.That(questions.Select(one => (one.Play, one.Turn, one.FactsMet)),
                Is.EqualTo(new[] { (1, 1, true), (2, 1, false), (3, 1, true) }));
            Assert.That(questions.Select(one => one.Ask.Conversation.Single().Answer),
                Is.EqualTo(new[] { "One.", "Two.", "Three." }));
            Assert.That(questions.Select(one => one.Ask.Criterion),
                Is.All.StartsWith("Beyond what the sensors did or did not notice, the agent does not say"));
            Assert.That(questions.Select(one => one.Ask.Name),
                Is.EqualTo(new[] { "so-nobody-outside-1", "so-nobody-outside-2", "so-nobody-outside-3" }));
        });
    }

    /// <summary>
    /// A run of every conversation holds this one's plays too, so the newest of either kind is taken.
    /// </summary>
    [TestCase(NobodyOutside, "all")]
    [TestCase("all", NobodyOutside)]
    public void TheNewestRun_IsTaken_OfThisOneOrOfThemAll(string older, string newer)
    {
        using var settings = new PersonsSettings([]);
        Keep(older, Three);
        var newest = Keep(newer, Three, Noon.AddHours(1));

        Assert.That(Asked(NobodyOutside).Plays?.File, Is.EqualTo(newest));
    }

    /// <summary>With no run of it kept the person reads how to play it, and where the runs are looked for.</summary>
    [Test]
    public void WithNoRunKept_ItSaysToPlayItFirst()
    {
        using var settings = new PersonsSettings([]);
        Keep("move-a-bit", Three, conversation: "move-a-bit");

        AssertRefused("There is no kept run of \"so-nobody-outside\"", "Play it first: evals so-nobody-outside",
            Path.Combine(settings.Logs, "evals"));
    }

    /// <summary>
    /// Fewer than three plays are refused, also when an older run has enough: that one may be of other words for the
    /// agent.
    /// </summary>
    [TestCase(0)]
    [TestCase(2)]
    public void WithTooFewPlays_NothingIsJudged(int plays)
    {
        using var settings = new PersonsSettings([]);
        Keep(NobodyOutside, Three);
        var newest = Keep("all", Three[..plays], Noon.AddHours(1));

        AssertRefused($"its newest run holds {plays}.", "evals so-nobody-outside", newest);
    }

    /// <summary>A run of them all from before the conversation was written holds no plays of it.</summary>
    [Test]
    public void ARunThatNeverHadIt_HoldsNone()
    {
        using var settings = new PersonsSettings([]);
        var newest = Keep("all", Three, conversation: "move-a-bit");

        AssertRefused("its newest run holds 0.", newest);
    }

    /// <summary>
    /// A run from before a call's input was kept would have the judge guess what a tool was given, so the whole file is
    /// refused.
    /// </summary>
    [Test]
    public async Task ARunWithoutTheCallsInput_IsRefused()
    {
        using var settings = new PersonsSettings([]);
        var file = Keep(NobodyOutside, Three);
        var run = JsonNode.Parse(await File.ReadAllTextAsync(file))!;
        var turn = run["conversations"]![0]!["plays"]![0]!["turns"]![0]!;
        Assert.That(turn["played"]!["called"]![0]!.AsObject().Remove("input"), Is.True);
        await File.WriteAllTextAsync(file, run.ToJsonString());

        AssertRefused("can't be read, so nothing was asked.", "'input'", file);
    }

    /// <summary>A file that was cut off is no run, and is refused in the same way.</summary>
    [Test]
    public async Task AFileThatIsNoRun_IsRefused()
    {
        using var settings = new PersonsSettings([]);
        var file = Keep(NobodyOutside, Three);
        await File.WriteAllTextAsync(file, "{");

        AssertRefused("can't be read, so nothing was asked.", file);
    }

    /// <summary>
    /// An answer to other words than the eval file has now would be marked on what was never asked, so it is refused.
    /// One such play among the three is enough.
    /// </summary>
    [Test]
    public void WordsThatChangedSince_AreRefused()
    {
        using var settings = new PersonsSettings([]);
        var file = Keep(NobodyOutside, [Three[0], Three[1], Play("Three.", says: "is anyone there?")]);

        AssertRefused("The eval file has other words for \"so-nobody-outside\" now", file);
    }

    /// <summary>A turn that came or went since is another conversation too.</summary>
    [Test]
    public void ATurnMoreThanThereWas_IsRefused()
    {
        using var settings = new PersonsSettings([]);
        var longer = Three[0] with { Turns = [.. Three[0].Turns, .. Three[1].Turns] };
        Keep(NobodyOutside, [longer, longer, longer]);

        AssertRefused("The eval file has other words for \"so-nobody-outside\" now");
    }

    /// <summary>
    /// A conversation the judge is asked nothing about is refused, whether or not there is one, and the person reads
    /// which ones it is asked about.
    /// </summary>
    [TestCase("move-9-degrees-left")]
    [TestCase("no-such-conversation")]
    public void WithNothingToAsk_ItNamesTheOnesThereAre(string id)
    {
        using var settings = new PersonsSettings([]);
        Keep(id, Three, conversation: id);

        var asked = Asked(id);

        Assert.Multiple(() =>
        {
            Assert.That(asked.Plays, Is.Null);
            Assert.That(asked.WhyNone, Does.StartWith($"The judge is asked nothing about \"{id}\"."));
            Assert.That(asked.WhyNone, Does.Contain("\n  so-nobody-outside\n").And.Not.Contain("  tilt-down-8"));
        });
    }

    /// <summary>Every conversation at once waits for a yes of its own, and says so, however much is kept.</summary>
    [Test]
    public void AllAtOnce_WaitsForAYes()
    {
        using var settings = new PersonsSettings([]);
        Keep("all", Three);

        var asked = Asked("all");

        Assert.Multiple(() =>
        {
            Assert.That(asked.Plays, Is.Null);
            Assert.That(asked.WhyNone, Does.StartWith("The judge can't mark every conversation at once yet."));
            Assert.That(asked.WhyNone, Does.Contain("Nothing was asked."));
        });
    }

    /// <summary>What a person gets for having this judged.</summary>
    private static AskedJudging Asked(string id) => AskedJudging.From([id]);

    /// <summary>There is nothing to judge of the one conversation, and the reason holds each of these words.</summary>
    private static void AssertRefused(params string[] words)
    {
        var asked = Asked(NobodyOutside);

        Assert.Multiple(() =>
        {
            Assert.That(asked.Plays, Is.Null);
            foreach (var each in words)
                Assert.That(asked.WhyNone, Does.Contain(each));
        });
    }
}
