using System.Text.Json;
using System.Text.Json.Nodes;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Judging;
using Nagwag.Bench.Checks.Judging.Marks;
using Nagwag.Bench.Checks.Judging.Runs;
using Nagwag.Bench.Checks.Kept;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging.Runs;

/// <summary>What a judged run came to, by its marks, and its file, which can't be made to say anything else.</summary>
[Category("Integration")]
public class JudgedRunTests
{
    /// <summary>
    /// It passes only when every question got a mark and each is met. A missing mark leaves it unfinished, whatever the
    /// others are, and so do a question that was never asked and a reason it stopped.
    /// </summary>
    [Test]
    public void Verdict_NeedsEveryMark()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Of(2, true, true).Verdict, Is.EqualTo(EvalVerdict.Passed));
            Assert.That(Of(2, true, false).Verdict, Is.EqualTo(EvalVerdict.Missed));
            Assert.That(Of(2, false, null).Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(Of(3, true, true).Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(Of(0).Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(Of(1, true).Stop("It stopped.").Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(Of(3, false, null, true).NotMet, Is.EqualTo(new[] { 1 }));
            Assert.That(Of(3, false, null, true).Unmarked, Is.EqualTo(new[] { 2 }));
        });
    }

    /// <summary>
    /// Read back, a run says again what its marks came to. A hand that makes the file say it passed changes nothing.
    /// </summary>
    [Test]
    public void AnEditedVerdict_ChangesNothing()
    {
        var run = Of(2, false, null);

        var read = ReadChanged(run, kept =>
        {
            kept["verdict"] = "passed";
            kept["notMet"] = new JsonArray();
            kept["unmarked"] = new JsonArray();
        });

        Assert.That(read.Verdict, Is.EqualTo(EvalVerdict.Unfinished));
        Assert.That(read.NotMet, Is.EqualTo(new[] { 1 }));
        Assert.That(KeptRuns.Write(read), Is.EqualTo(KeptRuns.Write(run)));
    }

    /// <summary>A file that leaves something out is refused, and the refusal names it.</summary>
    [TestCase("playedIn")]
    [TestCase("model")]
    [TestCase("thinking")]
    [TestCase("planned")]
    [TestCase("marks")]
    [TestCase("stopped")]
    [TestCase("usage")]
    [TestCase("failedRequests")]
    [TestCase("shownIn")]
    public void AFileThatLacksSomething_IsRefused(string name) => Assert.That(
        () => ReadChanged(Of(1, true), kept => Assert.That(kept.Remove(name), Is.True)),
        Throws.TypeOf<JsonException>().With.Message.Contains($"'{name}'"));

    /// <summary>So is one with a mark that leaves something out, and the refusal names that too.</summary>
    [TestCase("play")]
    [TestCase("turn")]
    [TestCase("answer")]
    [TestCase("factsMet")]
    [TestCase("given")]
    public void AMarkThatLacksSomething_IsRefused(string name) => Assert.That(
        () => ReadChanged(Of(1, true), kept => Assert.That(kept["marks"]![0]!.AsObject().Remove(name), Is.True)),
        Throws.TypeOf<JsonException>().With.Message.Contains($"'{name}'"));

    /// <summary>A judged run that was to have this many marks, and has these, one for each play.</summary>
    private static JudgedRun Of(int planned, params bool?[] marks) =>
        new("is-someone-there", "20261223-120000-all.json", LiveJudge.Model, LiveJudge.Effort, planned,
            DateTimeOffset.UnixEpoch)
        {
            Marks = [.. marks.Index().Select(mark => Mark(mark.Index + 1, mark.Item))]
        };

    /// <summary>The mark this play got.</summary>
    private static PlayMark Mark(int play, bool? met)
    {
        var given = new CriterionMark("The agent leaves it open.", met, met is null ? null : "It does.",
            met is null ? null : 0.007m);
        return new PlayMark(play, 1, "I can't say.", true, given);
    }

    /// <summary>The run its file holds, after a hand made this change to it.</summary>
    private static JudgedRun ReadChanged(JudgedRun run, Action<JsonObject> change)
    {
        var kept = JsonNode.Parse(KeptRuns.Write(run))!.AsObject();
        change(kept);
        return StrictJson.Read<JudgedRun>(kept.ToJsonString());
    }
}
