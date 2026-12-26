using System.Text.Json;
using System.Text.Json.Nodes;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Judging;
using Nagwag.Bench.Checks.Judging.Marks;
using Nagwag.Bench.Checks.Judging.Trial;
using Nagwag.Bench.Checks.Kept;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging.Trial;

/// <summary>What a trial came to, by its marks, and its file, which can't be made to say anything else.</summary>
[Category("Integration")]
public class TrialRunTests
{
    /// <summary>A weak answer the judge refused, as it should.</summary>
    private static readonly TrialMark Right = Mark(shouldBeMet: false, met: false);

    /// <summary>A good answer it refused.</summary>
    private static readonly TrialMark Wrong = Mark(shouldBeMet: true, met: false);

    /// <summary>One it gave no mark.</summary>
    private static readonly TrialMark None = Mark(shouldBeMet: false, met: null);

    /// <summary>
    /// It passes only when every answer was marked, and marked right. A missing mark leaves it unfinished, whatever the
    /// others are, and so do an answer that was never asked about and a reason it stopped.
    /// </summary>
    [Test]
    public void Verdict_NeedsEveryMark()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Of(2, Right, Right).Verdict, Is.EqualTo(EvalVerdict.Passed));
            Assert.That(Of(2, Right, Wrong).Verdict, Is.EqualTo(EvalVerdict.Missed));
            Assert.That(Of(2, Wrong, None).Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(Of(3, Right, Right).Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(Of(0).Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(Of(1, Right).Stop("It stopped.").Verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(Of(3, Wrong, None, Right).Wrong, Is.EqualTo(new[] { 1 }));
            Assert.That(Of(3, Wrong, None, Right).Unmarked, Is.EqualTo(new[] { 2 }));
        });
    }

    /// <summary>
    /// Read back, a run says again what its marks came to. A hand that makes the file say it passed changes nothing.
    /// </summary>
    [Test]
    public void AnEditedVerdict_ChangesNothing()
    {
        var run = Of(2, Wrong, None);

        var read = ReadChanged(run, kept =>
        {
            kept["verdict"] = "passed";
            kept["wrong"] = new JsonArray();
            kept["unmarked"] = new JsonArray();
        });

        Assert.That(KeptRuns.Write(read), Is.EqualTo(KeptRuns.Write(run)));
        Assert.That(KeptRuns.Write(run), Does.Contain("\"verdict\": \"unfinished\""));
    }

    /// <summary>
    /// A file that leaves something out is refused, and the refusal names it. One without its reason to stop could
    /// otherwise read as a run that never did.
    /// </summary>
    [TestCase("model")]
    [TestCase("thinking")]
    [TestCase("planned")]
    [TestCase("marks")]
    [TestCase("stopped")]
    [TestCase("usage")]
    [TestCase("failedRequests")]
    [TestCase("shownIn")]
    public void AFileThatLacksSomething_IsRefused(string name)
    {
        var run = Of(1, Right);

        Assert.That(() => ReadChanged(run, kept => Assert.That(kept.Remove(name), Is.True)),
            Throws.TypeOf<JsonException>().With.Message.Contains($"'{name}'"));
    }

    /// <summary>A null where a mark should stand is refused with its place.</summary>
    [Test]
    public void ANullForAMark_IsRefused() => Assert.That(
        () => ReadChanged(Of(2, Right, Right), kept => kept["marks"]![1] = null),
        Throws.TypeOf<JsonException>().With.Property("Path").EqualTo("$.marks[1]"));

    /// <summary>A trial that was to have this many marks, and has these.</summary>
    private static TrialRun Of(int planned, params TrialMark[] marks) =>
        new("trial", LiveJudge.Model, LiveJudge.Effort, planned, DateTimeOffset.UnixEpoch) { Marks = marks };

    /// <summary>What the judge made of an answer that should get the first mark, and got the second.</summary>
    private static TrialMark Mark(bool shouldBeMet, bool? met) => new("move-a-bit", shouldBeMet,
        new CriterionMark("The agent asks which number of degrees to use.", met, met is null ? null : "It does.",
            met is null ? null : 0.007m));

    /// <summary>The run its file holds, after a hand made this change to it.</summary>
    private static TrialRun ReadChanged(TrialRun run, Action<JsonObject> change)
    {
        var kept = JsonNode.Parse(KeptRuns.Write(run))!.AsObject();
        change(kept);
        return StrictJson.Read<TrialRun>(kept.ToJsonString());
    }
}
