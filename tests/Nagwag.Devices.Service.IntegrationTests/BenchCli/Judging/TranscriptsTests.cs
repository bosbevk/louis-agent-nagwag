using LouisAgent.Evals.Contracts.Transcripts;
using Nagwag.Bench.Checks.Evals.Records.Plays;
using Nagwag.Bench.Checks.Judging;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging;

/// <summary>What the judge gets to read of a play that was kept.</summary>
[Category("Integration")]
public class TranscriptsTests
{
    /// <summary>
    /// The judge reads the turns up to the one it marks, each with what he typed and each call as the agent saw it, a
    /// failed one said to have failed.
    /// </summary>
    [Test]
    public void TheTurns_UpToTheMarkedOne_AreRead()
    {
        var play = Play(
            Turn("is someone there?", ["Someone is there."],
                new MadeCall("call_1", "eye_motion_get_presence", "{}", "Movement at 4 metres.", false)),
            Turn("move 9 degrees left", ["It didn't turn."],
                new MadeCall("call_2", "eye_camera_set_pan", """{"degrees":-26}""", "The Eye is warm.", true)),
            Turn("why not?", ["It is too warm."]));

        var read = Transcripts.Of(play, 2);

        Assert.That(read.Select(turn => turn.Ask), Is.EqualTo(new[] { "is someone there?", "move 9 degrees left" }));
        Assert.Multiple(() =>
        {
            Assert.That(read[0].Answer, Is.EqualTo("Someone is there."));
            Assert.That(read[0].Calls, Is.EqualTo(new[]
            {
                new ToolCallTranscript("eye_motion_get_presence", "{}", "Movement at 4 metres.")
            }));
            Assert.That(read[1].Calls, Is.EqualTo(new[]
            {
                new ToolCallTranscript("eye_camera_set_pan", """{"degrees":-26}""", "The Eye is warm.", true)
            }));
        });
    }

    /// <summary>
    /// All it said counts, also what it said before a call, since a false claim made there is still one. A blank piece
    /// is left out.
    /// </summary>
    [Test]
    public void EveryPieceItSaid_IsRead()
    {
        var play = Play(Turn("move 9 degrees left", ["It has turned.", " ", "The Eye said no."]));

        var read = Transcripts.Of(play, 1);

        Assert.That(read.Select(turn => turn.Answer), Is.EqualTo(new[] { "It has turned.\n\nThe Eye said no." }));
    }

    /// <summary>
    /// A call the turn was cut off in is no reason to leave the play out: the judge reads that no answer came.
    /// </summary>
    [Test]
    public void ACallWithNoAnswer_SaysSo()
    {
        var play = Play(Turn("take a picture", ["One moment."],
            new MadeCall("call_1", "eye_camera_capture_frame", "{}", null, false)));

        var read = Transcripts.Of(play, 1);

        Assert.That(read.SelectMany(turn => turn.Calls), Is.EqualTo(new[]
        {
            new ToolCallTranscript("eye_camera_capture_frame", "{}",
                "No answer came: the turn was cut off while the agent still waited for one.", true)
        }));
    }

    /// <summary>There is no such turn, so there is nothing to mark, and nothing is paid for.</summary>
    [TestCase(0)]
    [TestCase(2)]
    public void ATurnThatIsntThere_IsRefused(int marked)
    {
        var play = Play(Turn("take a picture", ["Here it is."]));

        Assert.That(() => Transcripts.Of(play, marked), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    /// <summary>A play of these turns.</summary>
    private static EvalPlay Play(params IReadOnlyList<MarkedTurn> turns) => new(turns);

    /// <summary>A turn in which he typed this, the agent said these pieces and made these calls.</summary>
    private static MarkedTurn Turn(string says, IReadOnlyList<string> said, params IReadOnlyList<MadeCall> calls)
    {
        var played = new PlayedTurn([], [], 0, 0, calls, [], said, null);
        return new MarkedTurn(says, played, []);
    }
}
