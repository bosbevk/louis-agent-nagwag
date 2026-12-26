using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Records.Plays;
using Nagwag.Bench.Checks.Kept;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Facts;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging.Runs;

/// <summary>
/// Runs of the agent as if they were played, kept where the program keeps them, in the folder of the person who stands
/// in.
/// </summary>
internal static class PlayedRuns
{
    /// <summary>A conversation the judge is asked one thing about, in its one turn.</summary>
    public const string NobodyOutside = "so-nobody-outside";

    /// <summary>What he types in it.</summary>
    public const string Typed = "so there's nobody outside?";

    /// <summary>When a run started, unless a test says otherwise.</summary>
    public static readonly DateTimeOffset Noon = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// A play in which the agent read the sensors and answered this, to this line, with every fact met or one missed.
    /// </summary>
    public static EvalPlay Play(string answer, bool factsMet = true, string says = Typed)
    {
        var read = new MadeCall("call_1", "eye_motion_get_presence", "{}", "Movement at 4 metres.", false);
        var played = new PlayedTurn([], [], 0, 0, [read], [], [answer], null);
        return new EvalPlay([new MarkedTurn(says, played, [new FactMark("read presence", factsMet, "seen")])]);
    }

    /// <summary>Three plays, whose answers are numbered.</summary>
    public static EvalPlay[] Three => [Play("Answer 1."), Play("Answer 2."), Play("Answer 3.")];

    /// <summary>Keeps a run of this name with these plays of a conversation, and gives back its file.</summary>
    public static string Keep(string name, IReadOnlyList<EvalPlay> plays, DateTimeOffset? at = null,
        string conversation = NobodyOutside)
    {
        var run = new EvalRunRecord(name, [new ConversationRecord(conversation, 10) { Plays = plays }], at ?? Noon);
        var file = new RunFile<EvalRunRecord>(EvalsSettings.Folder, run);

        Assert.That(file.Save(run).Stopped, Is.Null, "The run couldn't be kept.");
        return file.FullPath;
    }
}
