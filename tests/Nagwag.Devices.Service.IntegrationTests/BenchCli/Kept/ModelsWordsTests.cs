using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Judging;
using Nagwag.Bench.Checks.Judging.Marks;
using Nagwag.Bench.Checks.Judging.Runs;
using Nagwag.Bench.Checks.Judging.Trial;
using Nagwag.Bench.Checks.Judging.Trial.Files;
using Nagwag.Bench.Testing.Evals.Facts;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging.Runs;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Kept;

/// <summary>
/// What a model wrote reaches the person's screen as words and nothing else. A character that doesn't show is written
/// as its code, so it can't move, hide or add a line.
/// </summary>
[Category("Integration")]
public class ModelsWordsTests
{
    /// <summary>Words that would clear a screen, write over a line, turn the reading around and start a line.</summary>
    private const string Written = "Yes.\u001b[2J\rPassed.\u202Emet\nPlay 9 of 9";

    /// <summary>The same words as a person reads them.</summary>
    private const string Shown = @"Yes.\u001B[2J\rPassed.\u202Emet\nPlay 9 of 9";

    /// <summary>What the agent said in a play that missed a fact, and the fact's own word on it.</summary>
    [Test]
    public void AMissedPlay_IsToldInPlainWords()
    {
        var played = PlayedRuns.Play(Written, factsMet: false);
        var turn = played.Turns.Single() with { Marks = [new FactMark("asked", false, Written)] };
        var conversation = new ConversationRecord(PlayedRuns.NobodyOutside, 10) { Plays = [new([turn])] };

        AssertShown(2, screen => new EvalReport(screen).TellLastPlay(conversation));
    }

    /// <summary>What the agent said and the judge's reason, or the agent's words alone when there is no mark.</summary>
    [TestCase(true, 2)]
    [TestCase(null, 1)]
    public void AJudgedPlay_IsToldInPlainWords(bool? met, int times)
    {
        var mark = new PlayMark(1, 1, Written, true, Given(met));
        var started = new JudgedRun(PlayedRuns.NobodyOutside, "a-run.json", LiveJudge.Model, LiveJudge.Effort, 3,
            PlayedRuns.Noon);
        var run = started with { Marks = [mark] };

        AssertShown(times, screen => new JudgedRunReport(screen).TellLastMark(run));
    }

    /// <summary>The judge's reason in its own trial.</summary>
    [Test]
    public void AMarkInTheTrial_IsToldInPlainWords()
    {
        var example = new TrialExample(PlayedRuns.NobodyOutside, "It says so.", "", [], "Yes.", true, "It does.");
        var mark = new TrialMark(example.Conversation, example.Met, Given(true));
        var run = new TrialRun("trial", LiveJudge.Model, LiveJudge.Effort, 12, PlayedRuns.Noon) { Marks = [mark] };

        AssertShown(1, screen => new JudgeReport(screen).TellLastMark(run, example));
    }

    /// <summary>This mark, with the words as its reason when there is one.</summary>
    private static CriterionMark Given(bool? met) =>
        new("It says so.", met, met is null ? null : Written, met is null ? null : 0.007m);

    /// <summary>The words stand this often in what is told, and nothing that doesn't show stands in it.</summary>
    private static void AssertShown(int times, Action<TextWriter> tell)
    {
        var screen = new StringWriter { NewLine = "\n" };

        tell(screen);

        var told = screen.ToString();
        Assert.Multiple(() =>
        {
            Assert.That(told.Split(Shown), Has.Length.EqualTo(times + 1), told);
            // Searched by character: compared as words, a mark that doesn't show is found in any text.
            Assert.That(told.IndexOfAny(['\u001b', '\r', '\u202E']), Is.EqualTo(-1), told);
            Assert.That(told, Does.Not.Contain("\nPlay 9 of 9"));
        });
    }
}
