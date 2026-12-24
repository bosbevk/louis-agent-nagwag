using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Replay;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging.Runs.PlayedRuns;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Replay;

/// <summary>Which kept run is played back for the words a person types, and why there may be none.</summary>
[Category("Integration")]
[NonParallelizable]
public class AskedReplayTests
{
    /// <summary>
    /// Every play of the newest run is taken, whether that run was of this conversation or of them all.
    /// </summary>
    [Test]
    public void TheNewestRun_IsTaken_WithAllItsPlays()
    {
        using var settings = new PersonsSettings([]);
        Keep(SomeoneThere, Three);
        var newest = Keep("all", [Play("One."), Play("Two.")], Noon.AddHours(1));

        var asked = AskedReplay.From([AskedReplay.Replay, SomeoneThere]);

        Assert.That(asked.Plays, Is.Not.Null, asked.WhyNone);
        Assert.Multiple(() =>
        {
            Assert.That(asked.Plays!.File, Is.EqualTo(newest));
            Assert.That(asked.Plays.Conversation.Id, Is.EqualTo(SomeoneThere));
            Assert.That(asked.Plays.Plays.Select(play => play.Turns.Single().Played.Said.Single()),
                Is.EqualTo(new[] { "One.", "Two." }));
            Assert.That(asked.WhyNone, Is.Null);
        });
    }

    /// <summary>With no kept run the person reads how to make one, and that that one isn't free.</summary>
    [Test]
    public void WithNoKeptRun_ItSaysHowToMakeOne()
    {
        using var settings = new PersonsSettings([]);

        var why = WhyNone(SomeoneThere);

        Assert.That(why, Does.Contain($"There is no kept run of \"{SomeoneThere}\""));
        Assert.That(why, Does.Contain($"asks the real model and costs a little: evals {SomeoneThere}"));
        Assert.That(why, Does.Contain(EvalsSettings.Folder));
    }

    /// <summary>
    /// A newest run that never came to this conversation has nothing to play back, and an older one isn't taken in its
    /// place without a word.
    /// </summary>
    [Test]
    public void ARunThatNeverCameToIt_IsRefused()
    {
        using var settings = new PersonsSettings([]);
        Keep(SomeoneThere, Three);
        var newest = Keep("all", Three, Noon.AddHours(1), conversation: "pan-to-15");

        var why = WhyNone(SomeoneThere);

        Assert.That(why, Does.Contain($"holds no play of it, so nothing was played back. It is {newest}"));
    }

    /// <summary>A file that can't be read whole is refused, with where and why.</summary>
    [Test]
    public void ARunThatCantBeRead_IsRefused()
    {
        using var settings = new PersonsSettings([]);
        var file = Keep(SomeoneThere, Three);
        File.WriteAllText(file, "{}");

        var why = WhyNone(SomeoneThere);

        Assert.That(why, Does.Contain($"can't be read, so nothing was played back. It is {file}"));
    }

    /// <summary>An id that isn't in the eval file names those that are, and no id at all says how to run it.</summary>
    [Test]
    public void WithoutAnIdItKnows_ItSaysWhatThereIs()
    {
        using var settings = new PersonsSettings([]);

        Assert.That(WhyNone("move-9-degrees-right"),
            Does.Contain("There is no conversation \"move-9-degrees-right\"."));
        Assert.That(AskedReplay.From([AskedReplay.Replay]).WhyNone, Does.Contain("Bench.Checks -- replay <id>"));
    }

    /// <summary>Why there is nothing to play back of this conversation; it fails when there is something.</summary>
    private static string WhyNone(string id)
    {
        var asked = AskedReplay.From([AskedReplay.Replay, id]);

        Assert.That(asked.Plays, Is.Null);
        return asked.WhyNone!;
    }
}
