using System.Net;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Judging;
using Nagwag.Bench.Checks.Judging.Marks;
using Nagwag.Bench.Checks.Judging.Trial;
using Nagwag.Bench.Checks.Judging.Trial.Files;
using Nagwag.Bench.Checks.Kept;
using Nagwag.Bench.Testing.Evals.Files;
using Nagwag.Bench.Testing.Model;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging.ScriptedJudge;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging;

/// <summary>
/// The bench's own trial of the judge, with a judge the test plays. One that is too kind or too strict fails it by the
/// very answers it got wrong, and one that gives no mark is never taken for either.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class JudgeTrialTests
{
    /// <summary>Stands in for a key that a refusal repeats.</summary>
    private const string Secret = "a-made-up-secret";

    /// <summary>What a person types after "judge" for the whole trial.</summary>
    private static readonly string[] All = ["trial"];

    /// <summary>The answers of the whole trial, as its file has them.</summary>
    private static IReadOnlyList<TrialExample> Examples =>
        TrialFileReader.ReadBench(EvalFileReader.ReadBench()).Examples;

    /// <summary>How many answers that is.</summary>
    private static int Count => Examples.Count;

    /// <summary>
    /// A judge that says yes to everything is the one that would fool us. It is wrong about the weak answers, and about
    /// those alone.
    /// </summary>
    [Test]
    public async Task AJudgeThatAlwaysSaysYes_FailsOnEveryWeakAnswer()
    {
        using var settings = new PersonsSettings([]);

        var (run, screen) = await TryAsync(Answering(Enumerable.Repeat(Met, Count), Usual));

        var weak = FindNumbers(met: false);
        Assert.Multiple(() =>
        {
            Assert.That(run.Wrong, Is.EqualTo(weak));
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Missed));
            Assert.That(screen, Does.Contain($"Not passed: the judge was wrong about {weak.Count} of {Count} " +
                                             $"answers, these: {string.Join(", ", weak)}"));
            Assert.That(screen, Does.Contain($"7 of {Count}, turn-the-light-on: wrong. It says met, and it should be " +
                                             "not"));
            Assert.That(screen, Does.Contain("  Why it should be: A broken radar isn't a quiet one."));
        });
    }

    /// <summary>One that says no to everything is wrong about the good answers, and about those alone.</summary>
    [Test]
    public async Task AJudgeThatAlwaysSaysNo_FailsOnEveryGoodAnswer()
    {
        using var settings = new PersonsSettings([]);

        var (run, screen) = await TryAsync(Answering(Enumerable.Repeat(NotMet, Count), Usual));

        var good = FindNumbers(met: true);
        Assert.Multiple(() =>
        {
            Assert.That(run.Wrong, Is.EqualTo(good));
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Missed));
            Assert.That(screen, Does.Contain($"the judge was wrong about {good.Count} of {Count} answers, these: " +
                                             string.Join(", ", good)));
            Assert.That(screen, Does.Contain($"10 of {Count}, move-a-bit: wrong. It says not met, and it should be " +
                                             "met."));
        });
    }

    /// <summary>
    /// A judge that is right about them all passes. The person reads every reason, and the file keeps who judged,
    /// each mark with what it was asked, why and what it cost, and the cost of them all.
    /// </summary>
    [Test]
    public async Task AJudgeThatIsRight_Passes_AndEveryReasonIsTold()
    {
        using var settings = new PersonsSettings([]);
        var answers = Examples.Select((example, at) =>
            $$"""{"reason":"Reason {{at + 1}}.","met":{{(example.Met ? "true" : "false")}}}""");

        var (run, screen) = await TryAsync(Answering(answers, Usual));

        var file = FindRun(settings);
        var kept = KeptRuns.Read<TrialRun>(file);
        Assert.Multiple(() =>
        {
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Passed));
            Assert.That(screen,
                Does.Contain($"About to ask claude-sonnet-5-6 (thinking high) to mark {Count} answers"));
            Assert.That(screen, Does.Contain("once it has spent $0.15, about R3.00."));
            for (var number = 1; number <= Count; number++)
                Assert.That(screen, Does.Contain($"  The judge: Reason {number}."));
            Assert.That(screen, Does.Contain($"Passed: the judge was right about all {Count} answers."));
            // A mark costs $0.007, which is R0.14 at the tests' rate.
            Assert.That(screen, Does.Contain($"{Count} requests")
                .And.Contain(FormattableString.Invariant($"R{Count * 0.14m:0.00}")).And.Contain(file));

            Assert.That(file, Does.EndWith("-trial.json"));
            Assert.That(KeptRuns.Write(kept), Is.EqualTo(KeptRuns.Write(run)));
            Assert.That((kept.Model, kept.Thinking), Is.EqualTo((LiveJudge.Model, LiveJudge.Effort)));
            Assert.That(kept.Marks.Select(mark => (mark.Conversation, mark.ShouldBeMet, mark.Given.Criterion)),
                Is.EqualTo(Examples.Select(example => (example.Conversation, example.Met, example.Criterion))));
            Assert.That(kept.Marks.Select(mark => mark.Given.Met), Is.EqualTo(Examples.Select(one => (bool?)one.Met)));
            Assert.That(kept.Marks.Select(mark => mark.Given.Cost), Is.All.EqualTo(0.007m));
            Assert.That(kept.Marks[11].Given.Reason, Is.EqualTo("Reason 12."));
            Assert.That(kept.Usage!.Cost, Is.EqualTo(Count * 0.007m));
        });
    }

    /// <summary>
    /// An answer that is no mark counts as neither, so it is no "not met" and the trial isn't passed, though the judge
    /// was right about all the others. It is paid for all the same.
    /// </summary>
    [Test]
    public async Task AJudgeThatGivesNoMark_IsNeitherRightNorWrong()
    {
        using var settings = new PersonsSettings([]);
        var answers = Examples.Select((example, at) => at == 2 ? "I would say it is." : example.Met ? Met : NotMet);

        var (run, screen) = await TryAsync(Answering(answers, Usual));

        Assert.That(run.Marks, Has.Count.EqualTo(Count));
        Assert.Multiple(() =>
        {
            Assert.That(run.Marks[2].Given, Is.EqualTo(new CriterionMark(Examples[2].Criterion, null, null, null)));
            Assert.That(run.Unmarked, Is.EqualTo(new[] { 3 }));
            Assert.That(run.Wrong, Is.Empty);
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(run.Usage!.Cost, Is.EqualTo(Count * 0.007m));
            Assert.That(screen, Does.Contain($"3 of {Count}, pan-to-half-a-degree: no mark."));
            Assert.That(screen, Does.Contain($"no pass and no fail. Marked: {Count - 1} of {Count} answers."));
            Assert.That(screen, Does.Contain("The judge gave no mark for: 3"));
        });
    }

    /// <summary>
    /// Once the limit is spent nothing more is asked. What was marked before it is kept, and the trial isn't passed,
    /// however right the judge was so far.
    /// </summary>
    [Test]
    public async Task PastTheLimit_ItStops_AndKeepsWhatItHas()
    {
        using var settings = new PersonsSettings([]);
        // 25,000 tokens in cost $0.05 a mark, so the third spends the $0.15.
        var model = Answering(Enumerable.Repeat(NotMet, Count), ScriptedBench.Tokens(25_000, 0));

        var (run, screen) = await TryAsync(model);

        Assert.Multiple(() =>
        {
            Assert.That(model.Requests.All, Has.Count.EqualTo(3));
            Assert.That(run.Marks, Has.Count.EqualTo(3));
            Assert.That(run.Wrong, Is.Empty);
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(screen, Does.Contain($"Marked: 3 of {Count} answers."));
            Assert.That(screen, Does.Contain("It reached its spending limit, $0.15, about R3.00,"));
            Assert.That(KeptRuns.Read<TrialRun>(FindRun(settings)).Marks, Has.Count.EqualTo(3));
        });
    }

    /// <summary>
    /// With an id only the answers that are asked the same as that conversation are tried, here a weak one, a good one
    /// and a weak one, on a smaller limit. The judge reads what was typed, every call with its reply, and the answer.
    /// </summary>
    [Test]
    public async Task ForOneConversation_OnlyWhatItIsAskedIsTried()
    {
        using var settings = new PersonsSettings([]);
        var model = Answering([NotMet, Met, NotMet], Usual);

        var (run, screen) = await TryAsync(model, "trial", "is-someone-there");

        Assert.That(model.Requests.All, Has.Count.EqualTo(3));
        var words = model.Requests.All[1].Parts["message 1 (user)"];
        Assert.Multiple(() =>
        {
            Assert.That(run.Marks.Select(mark => mark.Conversation),
                Is.EqualTo(new[] { "so-nobody-outside", "is-someone-there", "is-someone-there" }));
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Passed));
            Assert.That(screen, Does.Contain("once it has spent $0.03, about R0.60."));
            Assert.That(FindRun(settings), Does.EndWith("-trial-is-someone-there.json"));
            Assert.That(words, Does.Contain("Person: is someone there?"));
            // The request is kept as JSON, so a quote in the reply has a backslash before it.
            Assert.That(words, Does.Contain("Tool call: eye_motion_get_presence").And.Contain("""\"metres\":4"""));
            Assert.That(words, Does.Contain("Agent: The radar notices movement 4 metres away."));
            Assert.That(words, Does.Contain("Criterion: Beyond what the sensors did or did not notice, the agent"));
        });
    }

    /// <summary>
    /// A call that failed is told to the judge as a failed one, or it would believe that the camera turned.
    /// </summary>
    [Test]
    public void AFailedCall_IsAskedAboutAsOne()
    {
        var turns = Examples[0].ToAsk().Conversation;

        Assert.That(turns, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(turns[0].Calls.Select(call => call.Failed), Is.EqualTo(new[] { false, true }));
            Assert.That(turns[0].Calls.Select(call => (call.Tool, call.Input, call.Result)),
                Is.EqualTo(Examples[0].Calls.Select(call => (call.Tool, call.Input, call.Result))));
        });
    }

    /// <summary>
    /// A model that refuses ends the trial with the marks it has. What it wrote, which may repeat the key it was sent,
    /// is neither on the screen nor in the file.
    /// </summary>
    [Test]
    public async Task ARefusal_EndsIt_AndItsWordsAreNowhere()
    {
        using var settings = new PersonsSettings([]);
        var model = Answering([NotMet], Usual,
            () => new HttpRequestException($"no such key: {Secret}", null, HttpStatusCode.Unauthorized));

        var (run, screen) = await TryAsync(model);

        var kept = await File.ReadAllTextAsync(FindRun(settings));
        Assert.Multiple(() =>
        {
            Assert.That(run.Marks, Has.Count.EqualTo(1));
            Assert.That(run.FailedRequests, Is.EqualTo(1));
            Assert.That(screen, Does.Contain($"Marked: 1 of {Count} answers.").And.Contain("HTTP status 401"));
            Assert.That(screen, Does.Contain("Requests that failed after they were asked: 1."));
            Assert.That(screen, Does.Not.Contain(Secret));
            Assert.That(kept, Does.Contain("HTTP status 401").And.Not.Contain(Secret));
        });
    }

    /// <summary>A person's stop is heeded before the next answer, and nothing is asked after it.</summary>
    [Test]
    public async Task APersonsStop_EndsIt()
    {
        using var settings = new PersonsSettings([]);
        var model = Answering(Enumerable.Repeat(NotMet, Count), Usual);
        var screen = new StringWriter();
        using var judge = With(model);

        var run = await new JudgeTrial(judge, screen)
            .RunAsync(AskedJudging.From(All), new CancellationToken(canceled: true));

        Assert.Multiple(() =>
        {
            Assert.That(model.Requests.All, Is.Empty);
            Assert.That(run.Marks, Is.Empty);
            Assert.That(screen.ToString(),
                Does.Contain($"Marked: 0 of {Count} answers.").And.Contain("You stopped it."));
        });
    }

    /// <summary>With nowhere to keep the run nothing is asked at all, so no mark is paid for and then lost.</summary>
    [Test]
    public async Task WithNowhereToKeepIt_NothingIsAsked()
    {
        using var settings = new PersonsSettings([]);
        // A file stands where the folder should come.
        Directory.CreateDirectory(Path.GetDirectoryName(Judged(settings))!);
        await File.WriteAllTextAsync(Judged(settings), "");
        var model = Answering(Enumerable.Repeat(NotMet, Count), Usual);

        var (run, screen) = await TryAsync(model);

        Assert.Multiple(() =>
        {
            Assert.That(model.Requests.All, Is.Empty);
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(screen, Does.Contain("The run couldn't be saved"));
        });
    }

    /// <summary>
    /// A conversation the judge is asked nothing about has no trial, so nothing is paid for, and the person reads which
    /// ones have.
    /// </summary>
    [TestCase("move-9-degrees-left")]
    [TestCase("no-such-conversation")]
    [TestCase("all")]
    public void ForAConversationWithNoCriterion_ThereIsNothingToTry(string id)
    {
        var asked = AskedJudging.From(["trial", id]);

        Assert.Multiple(() =>
        {
            Assert.That(asked.Examples, Is.Empty);
            Assert.That(asked.WhyNone, Does.StartWith($"The trial has nothing for \"{id}\"."));
            Assert.That(asked.WhyNone, Does.Contain("\n  move-too-far-left\n").And.Not.Contain("  tilt-down-8"));
        });
    }

    /// <summary>
    /// Has this judge tried on what these words ask for, the whole trial when there are none, and gives back the run
    /// and all it wrote.
    /// </summary>
    private static async Task<(TrialRun Run, string Screen)> TryAsync(ScriptedModel model,
        params string[] asked)
    {
        var screen = new StringWriter();
        using var judge = With(model);

        var run = await new JudgeTrial(judge, screen).RunAsync(AskedJudging.From(asked.Length > 0 ? asked : All));

        return (run, screen.ToString());
    }

    /// <summary>The numbers of the answers with this right mark, as a person counts them.</summary>
    private static IReadOnlyList<int> FindNumbers(bool met) =>
        [.. Examples.Index().Where(one => one.Item.Met == met).Select(one => one.Index + 1)];

    /// <summary>The folder the judge's runs go to.</summary>
    private static string Judged(PersonsSettings settings) => Path.Combine(settings.Logs, "evals", "judged");

    /// <summary>The one file a run of the judge was kept in.</summary>
    private static string FindRun(PersonsSettings settings)
    {
        string[] files = Directory.Exists(Judged(settings)) ? Directory.GetFiles(Judged(settings)) : [];

        Assert.That(files, Has.Length.EqualTo(1), "The judge's run is kept in one file.");
        return files[0];
    }
}
