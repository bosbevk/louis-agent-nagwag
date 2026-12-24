using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Kept;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Replays;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Files;

namespace Nagwag.Bench.Checks.Evals.Replay;

/// <summary>What a person asked to have played back, by the words they typed after the program's name.</summary>
/// <param name="Plays">The recorded plays; none when there is nothing to play back.</param>
/// <param name="WhyNone">Why there is nothing, in words for the person.</param>
public sealed record AskedReplay(RecordedPlays? Plays, string? WhyNone = null)
{
    /// <summary>The command that plays a kept run back.</summary>
    public const string Replay = "replay";

    /// <summary>
    /// What these words ask for: the plays of one conversation, in the newest kept run that was of it or of them all.
    /// </summary>
    public static AskedReplay From(IReadOnlyList<string> args)
    {
        EvalFile eval;
        try
        {
            eval = EvalFileReader.ReadBench();
        }
        catch (EvalFileException wrong)
        {
            return new AskedReplay(null, wrong.Message);
        }

        return args switch
        {
            [Replay, var id] when eval.Find(id) is { } conversation => Find(EvalsSettings.Folder, conversation),
            [Replay, var id] => new AskedReplay(null, AskedEvals.TellUnknown(id, eval)),
            _ => new AskedReplay(null, AskedEvals.TellHowToRun(eval))
        };
    }

    /// <summary>The plays of this conversation in the newest run in this folder.</summary>
    private static AskedReplay Find(string folder, EvalConversation conversation)
    {
        var id = conversation.Id;
        if (KeptRuns.FindNewest(folder, id, EvalFile.All) is not { } file)
        {
            var nothing = new NothingToReplayHoles(id, folder);
            return new AskedReplay(null, MessageText.Format(ChecksUserText.NothingToReplay, nothing));
        }

        try
        {
            var found = new RecordedPlays(conversation, file, KeptRuns.Read<EvalRunRecord>(file));
            return found.Plays.Count > 0 ? new AskedReplay(found) : new AskedReplay(null, TellNoPlay(id, file));
        }
        catch (Exception wrong) when (wrong is JsonException or IOException or UnauthorizedAccessException)
        {
            var notRead = new ReplayedRunNotReadHoles(id, file, wrong.Message);
            return new AskedReplay(null, MessageText.Format(ChecksUserText.ReplayedRunNotRead, notRead));
        }
    }

    /// <summary>The run in this file never came to this conversation.</summary>
    private static string TellNoPlay(string id, string file)
    {
        // An older run may have come to it, but of an agent that was told other things.
        var noPlay = new NoPlayToReplayHoles(id, file);
        return MessageText.Format(ChecksUserText.NoPlayToReplay, noPlay);
    }
}
