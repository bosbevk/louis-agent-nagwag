using LouisAgent.Core.Config.Choices;
using LouisAgent.Core.Sessions.Replay;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Kept;

namespace Nagwag.Bench.Checks.Evals.Replay;

/// <summary>
/// The recordings of a run's plays, each with every answer the model and the tools gave. A play is recorded while it is
/// played, and played back later with neither of the two asked.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0134-an-eval-is-one-file-of-conversations.md">the framework's ADR 0134: an eval is one file of conversations</seealso>
public static class Recordings
{
    /// <summary>
    /// Has every answer recorded until the result is let go: they belong to this play of the run, by its number from 1.
    /// </summary>
    public static IDisposable Record(EvalRunRecord run, string conversation, int play)
    {
        var recording = new SessionReplay(WebReplayMode.Record, NameOf(run, conversation, play), Model: false);
        return SessionReplay.Use(recording);
    }

    /// <summary>
    /// Has every answer come from the recording of this play until the result is let go. What the recording doesn't
    /// hold breaks the chat off, and is never asked of the model.
    /// </summary>
    public static IDisposable PlayBack(EvalRunRecord run, string conversation, int play)
    {
        var playedBack = new SessionReplay(WebReplayMode.Replay, NameOf(run, conversation, play), Model: true);
        return SessionReplay.Use(playedBack);
    }

    /// <summary>What this play's recording is called: its run's file, the conversation and the play's number.</summary>
    private static string NameOf(EvalRunRecord run, string conversation, int play) =>
        $"{KeptRuns.NameOf(run)}/{conversation}-{play}";
}
