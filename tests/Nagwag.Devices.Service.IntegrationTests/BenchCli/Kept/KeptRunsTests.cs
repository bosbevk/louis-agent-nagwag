using System.Text.Json;
using System.Text.Json.Nodes;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Kept;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets.ScriptedBench;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Kept;

/// <summary>
/// A kept run read back. The file is one the program itself wrote, of a run with a right play, a wrong one with a call
/// that failed, and a request that broke off; each test but the first then changes it by hand.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class KeptRunsTests
{
    /// <summary>What a hand may do to a kept file so it is no run any more, and what the refusal names.</summary>
    private static readonly TestCaseData[] Slips =
    [
        Slip("an unknown name", run => run["note"] = "mine", "note"),
        Slip("an unknown name in a call", run => CallIn(run)["cameBack"] = true, "cameBack"),
        Slip("an unknown name in the cost", run => run["usage"]!["guess"] = 1, "guess"),
        LeftOut("input", CallIn),
        LeftOut("result", CallIn),
        LeftOut("failed", CallIn),
        LeftOut("photos", PlayedIn),
        LeftOut("planned", ConversationIn),
        LeftOut("plays", ConversationIn),
        LeftOut("provider", run => run),
        LeftOut("model", run => run),
        LeftOut("thinking", run => run),
        LeftOut("promptHash", run => run),
        LeftOut("stopped", run => run),
        LeftOut("usage", run => run),
        LeftOut("failedRequests", run => run),
        LeftOut("shownIn", run => run),
        LeftOut("cost", run => run["usage"]!.AsObject()),
        LeftOut("requests", run => run["usage"]!.AsObject()),
        LeftOut("code", run => run["shownIn"]!.AsObject()),
        Slip("a null for a name", run => run["name"] = null, "name"),
        Slip("a null for an input", run => CallIn(run)["input"] = null, "input"),
        Slip("a null for a play", run => ConversationIn(run)["plays"]![1] = null, "$.conversations[0].plays[1]"),
        Slip("a null for what it said", run => PlayedIn(run)["said"]![0] = null,
            "$.conversations[0].plays[0].turns[0].played.said[0]"),
        Slip("a number for an answer", run => PlayedIn(run)["asked"]![0]!["answer"] = 0, "answer"),
        Slip("a time that isn't UTC", run => run["startedAt"] = "2026-12-23T21:00:00+02:00", "startedAt")
    ];

    /// <summary>The run as the program held it when it ended.</summary>
    private EvalRunRecord _run = null!;

    /// <summary>The words of its file.</summary>
    private string _kept = "";

    /// <summary>Plays the run once, for all the tests, and keeps what its file says.</summary>
    [OneTimeSetUp]
    public async Task PlayAsync()
    {
        string hash;
        await using (var eye = await PretendEye.StartAsync())
            hash = await PersonsSettings.HashOfAsync(eye);
        using var settings = Accepted(hash);
        var model = Scripted([Right, [EyeCall.Picture, EyeCall.WarmPlaces, EyeCall.Pan(-8)]], Tokens(1000, 100),
            () => new IOException("the answer broke off"));

        (_run, _) = await RunAsync(model, [MoveNineLeft]);
        _kept = await File.ReadAllTextAsync(settings.FindRecords().Single());
    }

    /// <summary>
    /// A whole run comes back as it was: written again, it is the same text. That text is compared, since a record
    /// holds its lists by reference.
    /// </summary>
    [Test]
    public void AWholeRun_ComesBackAsItWas()
    {
        var read = Read(_kept);

        Assert.That(KeptRuns.Write(read), Is.EqualTo(_kept).And.EqualTo(KeptRuns.Write(_run)));
        var calls = read.Conversations.Single().Plays[1].Turns.Single().Played.Called;
        Assert.Multiple(() =>
        {
            Assert.That(read.StartedAt, Is.EqualTo(_run.StartedAt));
            Assert.That(read.Usage!.Cost, Is.EqualTo(_run.Usage!.Cost).And.GreaterThan(0));
            Assert.That(read.ShownIn!.Code, Is.EqualTo("ZAR"));
            Assert.That(read.Stopped, Is.EqualTo(_run.Stopped).And.Not.Empty);
            Assert.That(calls, Is.EqualTo(_run.Conversations.Single().Plays[1].Turns.Single().Played.Called));
            Assert.That(calls.Select(call => call.Failed), Is.EqualTo(new[] { false, true, false }));
            Assert.That(_kept, Does.Not.Contain("ServerToolException"), "What a tool threw is no part of the file.");
        });
    }

    /// <summary>
    /// What a run came to stands in its file for a person to read, and is worked out again when it is read. So a file
    /// someone made to say it passed still says what was measured.
    /// </summary>
    [Test]
    public void WhatItCameTo_IsWorkedOutAgain()
    {
        var read = Read(Changed(run =>
        {
            run["verdict"] = "passed";
            run["measured"] = 10;
            ConversationIn(run)["right"] = 10;
            ConversationIn(run)["verdict"] = "passed";
            ConversationIn(run)["facts"] = new JsonArray();
            ConversationIn(run)["plays"]![1]!["passed"] = true;
        }));

        var conversation = read.Conversations.Single();
        Assert.Multiple(() =>
        {
            Assert.That(read.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(read.Measured, Is.EqualTo(2));
            Assert.That(conversation.Right, Is.EqualTo(1));
            Assert.That(conversation.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(conversation.Facts, Has.Count.EqualTo(6));
            Assert.That(conversation.Plays.Select(play => play.Passed), Is.EqualTo(new[] { true, false }));
            Assert.That(KeptRuns.Write(read), Is.EqualTo(_kept), "Written again, the file is right again.");
        });
    }

    /// <summary>
    /// A turn may be cut off while the model still asks, and then its last call has no answer. That is a real play, so
    /// it is read.
    /// </summary>
    [Test]
    public void ACallThatGotNoAnswer_IsRead()
    {
        var read = Read(Changed(run => CallIn(run)["result"] = null));

        var call = read.Conversations.Single().Plays[0].Turns.Single().Played.Called[0];
        Assert.Multiple(() =>
        {
            Assert.That(call.Result, Is.Null);
            Assert.That(call.CameBack(), Is.False);
        });
    }

    /// <summary>
    /// A run that nothing stopped says so with a null, and what was never known is one too. The name is there, so the
    /// file is whole.
    /// </summary>
    [Test]
    public void ANullThatSaysThereIsNone_IsRead()
    {
        string[] mayBeNone = ["provider", "model", "thinking", "promptHash", "stopped", "usage", "shownIn"];

        var read = Read(Changed(run =>
        {
            foreach (var name in mayBeNone)
                run[name] = null;
        }));

        var none = _run with
        {
            Provider = null,
            Model = null,
            Thinking = null,
            PromptHash = null,
            Stopped = null,
            Usage = null,
            ShownIn = null
        };
        Assert.That(read.Stopped, Is.Null);
        Assert.That(KeptRuns.Write(read), Is.EqualTo(KeptRuns.Write(none)));
    }

    /// <summary>A file with a slip in it is refused whole, and the refusal names the place.</summary>
    [TestCaseSource(nameof(Slips))]
    public void AFileWithASlip_IsRefused(Action<JsonObject> slip, string named)
    {
        var wrong = Changed(slip);

        Assert.That(() => Read(wrong), Throws.TypeOf<JsonException>()
            .With.Matches<JsonException>(refusal => $"{refusal.Path} {refusal.Message}".Contains(named)));
    }

    /// <summary>A name written twice leaves two values, and nothing says which is meant, so it is refused.</summary>
    [Test]
    public void ANameWrittenTwice_IsRefused()
    {
        const string name = "\"name\": \"move-9-degrees-left\",";
        var twice = _kept.Replace(name, name + name);

        Assert.That(twice, Is.Not.EqualTo(_kept));
        Assert.That(() => Read(twice), Throws.TypeOf<JsonException>().With.Message.Contains("name"));
    }

    /// <summary>A file that says only "null" holds no run.</summary>
    [Test]
    public void AFileOfNothing_IsRefused() => Assert.That(() => Read("null"), Throws.TypeOf<JsonException>());

    /// <summary>The run that a file with these words holds.</summary>
    private static EvalRunRecord Read(string words)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, words);
            return KeptRuns.Read<EvalRunRecord>(path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>The kept file's words with this change made by hand.</summary>
    private string Changed(Action<JsonObject> change)
    {
        var run = JsonNode.Parse(_kept)!.AsObject();
        change(run);
        return run.ToJsonString();
    }

    /// <summary>A change to the kept file, shown by this name, and what its refusal must name.</summary>
    private static TestCaseData Slip(string shown, Action<JsonObject> change, string named) =>
        new TestCaseData(change, named).SetArgDisplayNames(shown);

    /// <summary>
    /// This name left out of the place it belongs in, as in a file from before the program kept it. The refusal names
    /// it as missing.
    /// </summary>
    private static TestCaseData LeftOut(string name, Func<JsonObject, JsonObject> place) =>
        Slip($"no {name}", run => Assert.That(place(run).Remove(name), Is.True), $"'{name}'");

    /// <summary>The run's one conversation.</summary>
    private static JsonObject ConversationIn(JsonObject run) => run["conversations"]![0]!.AsObject();

    /// <summary>What happened in the first play's one turn.</summary>
    private static JsonObject PlayedIn(JsonObject run) =>
        ConversationIn(run)["plays"]![0]!["turns"]![0]!["played"]!.AsObject();

    /// <summary>The first call the model made in it.</summary>
    private static JsonObject CallIn(JsonObject run) => PlayedIn(run)["called"]![0]!.AsObject();
}
