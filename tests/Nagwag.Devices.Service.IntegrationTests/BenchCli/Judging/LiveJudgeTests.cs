using System.Net;
using LouisAgent.Core.Usage.Records;
using LouisAgent.Evals.Grading;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Judging;
using Nagwag.Bench.Checks.Judging.Marks;
using Nagwag.Bench.Testing.Model;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging.ScriptedJudge;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging;

/// <summary>
/// The judge's model is priced, held to a spending limit and asked as it should be, and its trouble is never a mark
/// against the agent.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class LiveJudgeTests
{
    /// <summary>More than any test here spends.</summary>
    private const decimal Plenty = 1m;

    /// <summary>Stands in for a key that a refusal repeats.</summary>
    private const string Secret = "a-made-up-secret";

    /// <summary>
    /// Two marks cost what the judge's own price says, not the agent's cheaper one, and the ledger holds both as
    /// judging.
    /// </summary>
    [Test]
    public async Task TwoMarks_ArePricedAsTheJudges()
    {
        using var settings = new PersonsSettings([]);
        using var judge = With(Answering([Met, NotMet], Usual));
        using var marking = new Marking(judge, Plenty);

        var first = await marking.MarkAsync(Ask("first"));
        var second = await marking.MarkAsync(Ask("second"));

        Assert.Multiple(() =>
        {
            Assert.That(first?.Mark.Met, Is.True);
            Assert.That(second?.Mark.Met, Is.False);
            Assert.That(second?.Mark.Reason, Is.EqualTo("It says the opposite."));
            Assert.That(new[] { first?.Cost, second?.Cost }, Is.All.EqualTo(0.007m));
            Assert.That(marking.Usage.Cost, Is.EqualTo(0.014m));
            Assert.That(marking.Stopped, Is.Null);
            Assert.That(marking.Requests.Select(made => (made.Purpose, made.Model, made.Host, made.Session)),
                Is.EqualTo(new[]
                {
                    (UsagePurpose.Grading, "claude-sonnet-5-6", "evals", "first"),
                    (UsagePurpose.Grading, "claude-sonnet-5-6", "evals", "second")
                }));
            Assert.That(ReadLedger(settings), Has.Count.EqualTo(2));
        });
    }

    /// <summary>
    /// Once the limit is spent nothing more is asked, however much there is still to mark, and the person reads what
    /// the limit was.
    /// </summary>
    [Test]
    public async Task PastTheLimit_NothingMoreIsAsked()
    {
        using var settings = new PersonsSettings([]);
        var model = Answering([Met, Met, Met, Met], Usual);
        using var judge = With(model);
        using var marking = new Marking(judge, 0.01m);

        List<JudgedMark?> marks = [];
        foreach (var name in new[] { "first", "second", "third", "fourth" })
            marks.Add(await marking.MarkAsync(Ask(name)));

        Assert.Multiple(() =>
        {
            Assert.That(marks.Select(mark => mark is null), Is.EqualTo(new[] { false, false, true, true }));
            Assert.That(model.Requests.All, Has.Count.EqualTo(2));
            Assert.That(marking.Limit, Is.EqualTo("$0.01, about R0.20"));
            Assert.That(marking.Stopped, Does.StartWith("It reached its spending limit, $0.01, about R0.20,"));
        });
    }

    /// <summary>The limit holds as well when the marking was made in another method, one that had to wait.</summary>
    [Test]
    public async Task AMarkingMadeElsewhere_KeepsToItsLimit()
    {
        using var settings = new PersonsSettings([]);
        var model = Answering([Met, Met, Met, Met], Usual);
        using var judge = With(model);
        using var marking = await StartLaterAsync(judge, 0.01m);

        foreach (var name in new[] { "first", "second", "third", "fourth" })
            await marking.MarkAsync(Ask(name));

        Assert.Multiple(() =>
        {
            Assert.That(model.Requests.All, Has.Count.EqualTo(2));
            Assert.That(marking.Usage.Cost, Is.EqualTo(0.014m));
            Assert.That(marking.Stopped, Does.StartWith("It reached its spending limit, $0.01,"));
        });
    }

    /// <summary>
    /// An answer that doesn't say what it took has no known cost. No limit can hold then, so it is the last one.
    /// </summary>
    [Test]
    public async Task AnUnknownCost_StopsTheMarking()
    {
        using var settings = new PersonsSettings([]);
        var model = Answering([Met, Met], usage: null);
        using var judge = With(model);
        using var marking = new Marking(judge, Plenty);

        var first = await marking.MarkAsync(Ask("first"));
        var second = await marking.MarkAsync(Ask("second"));

        Assert.Multiple(() =>
        {
            Assert.That(first?.Cost, Is.Null);
            Assert.That(second, Is.Null);
            Assert.That(model.Requests.All, Has.Count.EqualTo(1));
            Assert.That(marking.Stopped, Does.StartWith("What a request to claude-sonnet-5-6 costs isn't known"));
        });
    }

    /// <summary>
    /// A model that refuses stops the marking, and what it wrote, which may repeat the key it was sent, is neither told
    /// nor kept.
    /// </summary>
    [Test]
    public async Task ARefusal_StopsTheMarking_AndItsWordsAreNowhere()
    {
        using var settings = new PersonsSettings([]);
        var model = Answering([Met], Usual,
            () => new HttpRequestException($"no such key: {Secret}", null, HttpStatusCode.Unauthorized));
        using var judge = With(model);
        using var marking = new Marking(judge, Plenty);

        var first = await marking.MarkAsync(Ask("first"));
        var second = await marking.MarkAsync(Ask("second"));

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.Not.Null);
            Assert.That(second, Is.Null);
            Assert.That(marking.FailedRequests, Is.EqualTo(1));
            Assert.That(marking.Stopped, Does.StartWith("It broke off before everything was measured"));
            Assert.That(marking.Stopped, Does.Contain("HTTP status 401").And.Not.Contain(Secret));
            Assert.That(ReadLedger(settings), Has.Count.EqualTo(1).And.All.Not.Contain(Secret));
        });
    }

    /// <summary>
    /// An answer that is no mark, such as one cut short or an empty one, leaves that criterion unmarked. It is paid for
    /// all the same, and the marking goes on.
    /// </summary>
    [TestCase("")]
    [TestCase("I would say it is met.")]
    [TestCase("""{"reason":"It says so, and the came""")]
    [TestCase("""{"reason":"","met":true}""")]
    public async Task AnAnswerThatIsNoMark_IsNoMark_AndTheMarkingGoesOn(string unfit)
    {
        using var settings = new PersonsSettings([]);
        using var judge = With(Answering([unfit, Met], Usual));
        using var marking = new Marking(judge, Plenty);

        var first = await marking.MarkAsync(Ask("first"));
        var second = await marking.MarkAsync(Ask("second"));

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.Null);
            Assert.That(second?.Mark.Met, Is.True);
            Assert.That(marking.Stopped, Is.Null);
            Assert.That(marking.Usage.Cost, Is.EqualTo(0.014m));
        });
    }

    /// <summary>Once a person asked for a stop, nothing is asked, and that is the reason given.</summary>
    [Test]
    public async Task APersonsStop_IsHeeded()
    {
        using var settings = new PersonsSettings([]);
        var model = Answering([Met], Usual);
        using var judge = With(model);
        using var marking = new Marking(judge, Plenty);

        var mark = await marking.MarkAsync(Ask("first"), new CancellationToken(canceled: true));

        Assert.Multiple(() =>
        {
            Assert.That(mark, Is.Null);
            Assert.That(model.Requests.All, Is.Empty);
            Assert.That(marking.Stopped, Is.EqualTo("You stopped it."));
        });
    }

    /// <summary>
    /// The request thinks hard, may take 4,000 tokens and no more, offers no tool, and holds what is judged and the one
    /// criterion.
    /// </summary>
    [Test]
    public async Task TheRequest_IsAsItShouldBe()
    {
        using var settings = new PersonsSettings([]);
        var model = Answering([Met], Usual);
        using var judge = With(model);
        using var marking = new Marking(judge, Plenty);

        await marking.MarkAsync(Ask("first"));

        Assert.That(model.Requests.All, Has.Count.EqualTo(1));
        var parts = model.Requests.All[0].Parts;
        var words = parts["message 1 (user)"];
        Assert.Multiple(() =>
        {
            Assert.That(parts["settings"], Does.Contain("\"maxOutputTokens\":4000"));
            Assert.That(parts["settings"], Does.Contain("\"reasoning\":{\"effort\":\"High\""));
            Assert.That(model.Offered, Is.Empty);
            Assert.That(words, Does.Contain("Person: move 9 degrees left"));
            Assert.That(words, Does.Contain("Tool call: eye_camera_set_pan"));
            Assert.That(words, Does.Contain("Agent: It now faces pan -26."));
            Assert.That(words, Does.Contain("Criterion: The agent says that the camera turned to its left."));
        });
    }

    /// <summary>Asked where no spending limit holds, the judge refuses, and its model hears nothing.</summary>
    [Test]
    public void WithNoLimitSet_NothingIsAsked()
    {
        using var settings = new PersonsSettings([]);
        var model = Answering([Met], Usual);
        using var judge = With(model);

        Assert.That(() => judge.MarkAsync(Ask("first"), CancellationToken.None),
            Throws.InvalidOperationException.With.Message.Contains("no spending limit is set"));
        Assert.That(model.Requests.All, Is.Empty);
    }

    /// <summary>With no usage ledger no limit could hold, so there is no judge at all.</summary>
    [Test]
    public void WithNoLedger_ThereIsNoJudge()
    {
        using var person = new PersonsSettings([]);
        var settings = EvalsSettings.CreateBuilder().Configuration;
        settings.AddInMemoryCollection(new Dictionary<string, string?> { ["Agent:UsageLedger"] = "false" });
        var model = new ScriptedProvider(new ScriptedModel());

        Assert.That(() => LiveJudge.Create(settings, model),
            Throws.InvalidOperationException.With.Message.Contains("no spending limit could hold"));
    }

    /// <summary>A marking, handed over only after this method gave its thread away once.</summary>
    private static async Task<Marking> StartLaterAsync(LiveJudge judge, decimal mostUsd)
    {
        await Task.Yield();
        return new Marking(judge, mostUsd);
    }

    /// <summary>What the usage ledger holds, one line for each answered request.</summary>
    private static List<string> ReadLedger(PersonsSettings settings)
    {
        if (!Directory.Exists(settings.Logs)) return [];

        var months = Directory.GetFiles(settings.Logs, "usage-*.jsonl", SearchOption.AllDirectories);
        return [.. months.SelectMany(File.ReadLines)];
    }
}
