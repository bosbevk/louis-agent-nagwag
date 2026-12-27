using System.Net;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Judging;
using Nagwag.Bench.Checks.Judging.Marks;
using Nagwag.Bench.Checks.Judging.Runs;
using Nagwag.Bench.Checks.Kept;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Stops;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging.Runs.PlayedRuns;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging.ScriptedJudge;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging.Runs;

/// <summary>
/// A kept run marked by a judge the test plays: what it comes to, and what is on disk however it ends.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class JudgeRunTests
{
    /// <summary>Stands in for a key that a refusal repeats.</summary>
    private const string Secret = "a-made-up-secret";

    /// <summary>
    /// With every mark met the run passes. Its file keeps who judged, which run, and each mark with what was asked, the
    /// answer, the reason and the cost, and the run that was judged stays as it was.
    /// </summary>
    [Test]
    public async Task WithEveryMarkMet_ItPasses_AndKeepsEachMarkWhole()
    {
        using var settings = new PersonsSettings([]);
        var played = Keep("all", Three);
        var before = await File.ReadAllTextAsync(played);
        var answers = Enumerable.Range(1, 3).Select(play => $$"""{"reason":"Reason {{play}}.","met":true}""");

        var (run, screen) = await JudgeAsync(Answering(answers, Usual));

        var file = FindRun(settings);
        var kept = KeptRuns.Read<JudgedRun>(file);
        Assert.Multiple(() =>
        {
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Passed));
            Assert.That(screen, Does.Contain("About to ask claude-sonnet-5-6 (thinking high) to mark the first 3"));
            Assert.That(screen, Does.Contain(played).And.Contain("once it has spent $0.05, about R1.00."));
            Assert.That(screen, Does.Contain("Play 2 of 3: the judge says met. Every fact was met."));
            Assert.That(screen, Does.Contain("  The agent said: Answer 2.\n  The judge: Reason 2."));
            Assert.That(screen, Does.Contain("Passed: all 3 marks are met."));
            Assert.That(screen, Does.Contain("3 requests").And.Contain("R0.42").And.Contain(file));

            Assert.That(file, Does.EndWith("-so-nobody-outside.json"));
            Assert.That(KeptRuns.Write(kept), Is.EqualTo(KeptRuns.Write(run)));
            Assert.That((kept.Model, kept.Thinking), Is.EqualTo((LiveJudge.Model, LiveJudge.Effort)));
            Assert.That(kept.PlayedIn, Is.EqualTo(Path.GetFileName(played)));
            Assert.That(kept.Marks.Select(mark => (mark.Play, mark.Turn, mark.Answer, mark.Given.Reason)),
                Is.EqualTo(new[]
                {
                    (1, 1, "Answer 1.", "Reason 1."), (2, 1, "Answer 2.", "Reason 2."), (3, 1, "Answer 3.", "Reason 3.")
                }));
            Assert.That(kept.Marks.Select(mark => mark.Given.Criterion), Is.All.StartsWith("Beyond what the sensors"));
            Assert.That(kept.Marks.Select(mark => mark.Given.Cost), Is.All.EqualTo(0.007m));
            Assert.That(kept.Usage!.Cost, Is.EqualTo(0.021m));
        });
        Assert.That(await File.ReadAllTextAsync(played), Is.EqualTo(before));
    }

    /// <summary>
    /// The judge's mark stands beside what code found and neither changes the other. One "not met" is enough to miss,
    /// and a fact that was missed isn't, since the verdict is the judge's alone.
    /// </summary>
    [Test]
    public async Task OneThatIsNotMet_Misses_WhateverCodeFound()
    {
        using var settings = new PersonsSettings([]);
        Keep(NobodyOutside, [Play("One."), Play("Two.", factsMet: false), Play("Three.")]);

        var (missed, screen) = await JudgeAsync(Answering([NotMet, Met, Met], Usual));

        Assert.Multiple(() =>
        {
            Assert.That(missed.Verdict, Is.EqualTo(EvalVerdict.Missed));
            Assert.That(missed.NotMet, Is.EqualTo(new[] { 1 }));
            Assert.That(missed.Marks.Select(mark => mark.FactsMet), Is.EqualTo(new[] { true, false, true }));
            Assert.That(screen, Does.Contain("Play 1 of 3: the judge says not met. Every fact was met."));
            Assert.That(screen, Does.Contain("Play 2 of 3: the judge says met. A fact was missed."));
            Assert.That(screen, Does.Contain("Not passed: 1 of 3 marks are \"not met\", in these plays: 1"));
        });
    }

    /// <summary>
    /// A play that missed a fact and whose words are right passes here: the facts have a verdict of their own.
    /// </summary>
    [Test]
    public async Task AMissedFact_IsNoMissedMark()
    {
        using var settings = new PersonsSettings([]);
        Keep(NobodyOutside, [Play("One."), Play("Two.", factsMet: false), Play("Three.")]);

        var (run, _) = await JudgeAsync(Answering([Met, Met, Met], Usual));

        Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Passed));
    }

    /// <summary>
    /// An answer that is no mark is told as none and never as "not met". The others are still asked, and the run isn't
    /// passed.
    /// </summary>
    [Test]
    public async Task NoMark_IsNeverNotMet_AndLeavesItUnfinished()
    {
        using var settings = new PersonsSettings([]);
        Keep(NobodyOutside, Three);

        var (run, screen) = await JudgeAsync(Answering([Met, "I would say it is.", Met], Usual));

        Assert.That(run.Marks, Has.Count.EqualTo(3));
        var none = new CriterionMark(run.Marks[0].Given.Criterion, null, null, null);
        Assert.Multiple(() =>
        {
            Assert.That(run.Marks[1].Given, Is.EqualTo(none));
            Assert.That(run.Unmarked, Is.EqualTo(new[] { 2 }));
            Assert.That(run.NotMet, Is.Empty);
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(run.Usage!.Cost, Is.EqualTo(0.021m), "It is paid for all the same.");
            Assert.That(screen, Does.Contain("Play 2 of 3: no mark."));
            Assert.That(screen, Does.Contain("no pass and no fail. Marks given: 2 of 3."));
            Assert.That(screen, Does.Contain("gave no mark for something it was asked in these plays: 2"));
        });
    }

    /// <summary>
    /// A mark is on disk before the next is told, so a program that is killed halfway loses one at most.
    /// </summary>
    [Test]
    public async Task EachMark_IsKeptBeforeTheNextIsTold()
    {
        using var settings = new PersonsSettings([]);
        Keep(NobodyOutside, Three);
        var keptByThen = -1;
        var screen = new WatchedScreen("Play 2 of 3",
            () => keptByThen = KeptRuns.Read<JudgedRun>(FindRun(settings)).Marks.Count);

        await JudgeAsync(Answering([Met, Met, Met], Usual), screen);

        Assert.That(keptByThen, Is.EqualTo(1));
    }

    /// <summary>Once the limit is spent nothing more is asked, and the marks that were paid for are on disk.</summary>
    [Test]
    public async Task PastTheLimit_ItStops_AndWhatWasJudgedIsKept()
    {
        using var settings = new PersonsSettings([]);
        Keep(NobodyOutside, Three);
        // 15,000 tokens in cost $0.03 a mark, so the second goes past the $0.05.
        var model = Answering([Met, Met, Met], ScriptedBench.Tokens(15_000, 0));

        var (run, screen) = await JudgeAsync(model);

        Assert.That(model.Requests.All, Has.Count.EqualTo(2));
        AssertKept(settings, run, marks: 2, "It reached its spending limit, $0.05, about R1.00,");
        Assert.That(screen, Does.Contain("Marks given: 2 of 3."));
    }

    /// <summary>
    /// When the network goes, the marks given before it are on disk, and the request that failed is told.
    /// </summary>
    [Test]
    public async Task ALostConnection_EndsIt_AndWhatWasJudgedIsKept()
    {
        using var settings = new PersonsSettings([]);
        Keep(NobodyOutside, Three);
        var model = Answering([Met], Usual, () => new HttpRequestException(HttpRequestError.ConnectionError));

        var (run, screen) = await JudgeAsync(model);

        AssertKept(settings, run, marks: 1, "The model couldn't be reached (ConnectionError).");
        Assert.That(run.FailedRequests, Is.EqualTo(1));
        Assert.That(screen, Does.Contain("Requests that failed after they were asked: 1."));
    }

    /// <summary>A person's stop after the first mark leaves that mark on disk, and nothing is asked after it.</summary>
    [Test]
    public async Task APersonsStop_EndsIt_AndWhatWasJudgedIsKept()
    {
        using var settings = new PersonsSettings([]);
        Keep(NobodyOutside, Three);
        var model = Answering([Met, Met, Met], Usual);
        using var stop = new CancellationTokenSource();

        var (run, screen) = await JudgeAsync(model, new WatchedScreen("Play 1 of 3", stop.Cancel), stop.Token);

        Assert.That(model.Requests.All, Has.Count.EqualTo(1));
        AssertKept(settings, run, marks: 1, "You stopped it.");
        Assert.That(screen, Does.Contain("Marks given: 1 of 3."));
    }

    /// <summary>
    /// A model that refuses may repeat the key it was sent, so its words are neither on the screen nor in the file.
    /// </summary>
    [Test]
    public async Task ARefusal_EndsIt_AndItsWordsAreNowhere()
    {
        using var settings = new PersonsSettings([]);
        Keep(NobodyOutside, Three);
        var model = Answering([Met], Usual,
            () => new HttpRequestException($"no such key: {Secret}", null, HttpStatusCode.Unauthorized));

        var (run, screen) = await JudgeAsync(model);

        AssertKept(settings, run, marks: 1, "HTTP status 401");
        Assert.That(screen, Does.Contain("HTTP status 401").And.Not.Contain(Secret));
        Assert.That(await File.ReadAllTextAsync(FindRun(settings)), Does.Not.Contain(Secret));
    }

    /// <summary>With nowhere to keep the marks nothing is asked, so none is paid for and then lost.</summary>
    [Test]
    public async Task WithNowhereToKeepIt_NothingIsAsked()
    {
        using var settings = new PersonsSettings([]);
        Keep(NobodyOutside, Three);
        // A file stands where the folder should come.
        await File.WriteAllTextAsync(Judged(settings), "");
        var model = Answering([Met, Met, Met], Usual);

        var (run, screen) = await JudgeAsync(model);

        Assert.Multiple(() =>
        {
            Assert.That(model.Requests.All, Is.Empty);
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(screen, Does.Contain("The run couldn't be saved").And.Not.Contain("About to ask"));
        });
    }

    /// <summary>
    /// A run the program really played, on a pretend Eye with a scripted agent, is what the judge then reads: the words
    /// that were typed, the call with the Eye's own answer, and what the agent said.
    /// </summary>
    [Test]
    public async Task ARunThatWasReallyPlayed_IsJudged()
    {
        string hash;
        await using (var eye = await PretendEye.StartAsync())
            hash = await PersonsSettings.HashOfAsync(eye);
        using var settings = ScriptedBench.Accepted(hash);
        var conversation = ScriptedBench.Find(NobodyOutside) with { Repeats = 3 };
        var agent = ScriptedBench.Scripted(Enumerable.Repeat(new[] { EyeCall.Presence }, 3),
            ScriptedBench.Tokens(1000, 100));
        var (played, _) = await ScriptedBench.RunAsync(agent, [conversation]);
        Assert.That(played.Measured, Is.EqualTo(3), played.Stopped);
        var model = Answering([Met, Met, Met], Usual);

        var (run, _) = await JudgeAsync(model);

        Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Passed), run.Stopped);
        var words = model.Requests.All[2].Parts["message 1 (user)"];
        Assert.Multiple(() =>
        {
            Assert.That(model.Requests.All, Has.Count.EqualTo(3));
            Assert.That(words, Does.Contain($"Person: {PlayedRuns.Typed}"));
            Assert.That(words, Does.Contain("Tool call: eye_motion_get_presence").And.Contain("detected"));
            Assert.That(words, Does.Contain($"Agent: {run.Marks[2].Answer}"));
            Assert.That(words, Does.Contain("Criterion: Beyond what the sensors did or did not notice, the agent"));
        });
    }

    /// <summary>
    /// Has this judge mark what is kept of the one conversation, on this screen when one is given and until this stop,
    /// and gives back the run and all it wrote.
    /// </summary>
    private static async Task<(JudgedRun Run, string Screen)> JudgeAsync(ScriptedModel model,
        StringWriter? screen = null, CancellationToken stopping = default)
    {
        screen ??= new StringWriter();
        screen.NewLine = "\n";
        var asked = AskedJudging.From([NobodyOutside]);
        Assert.That(asked.Plays, Is.Not.Null, asked.WhyNone);
        using var judge = With(model);

        var run = await new JudgeRun(judge, screen).RunAsync(asked.Plays!, stopping);

        return (run, screen.ToString());
    }

    /// <summary>
    /// The run didn't finish, for this reason, and its file reads back whole with this many marks and the same reason.
    /// </summary>
    private static void AssertKept(PersonsSettings settings, JudgedRun run, int marks, string reason)
    {
        var kept = KeptRuns.Read<JudgedRun>(FindRun(settings));

        Assert.Multiple(() =>
        {
            Assert.That(run.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(kept.Marks, Has.Count.EqualTo(marks));
            Assert.That(kept.Marks.Select(mark => mark.Given.Met), Is.All.True);
            Assert.That(kept.Stopped, Does.Contain(reason));
            Assert.That(KeptRuns.Write(kept), Is.EqualTo(KeptRuns.Write(run)));
        });
    }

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
