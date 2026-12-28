using LouisAgent.Abstractions.Guardrails.Frames;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Awake;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Notes;
using Nagwag.Packs.Watch.Movements.Waking.Told;

namespace Nagwag.Bench.Cli.Listening;

/// <summary>A person's line as the chat's AI gets it: after what the watchman told them since their last one.</summary>
internal static class ToldNotesWords
{
    /// <summary>Whose words these are, as the frame names them.</summary>
    private const string Teller = "watchman";

    /// <summary>
    /// The message for this line. What was told stands in the frame for outside words, since it comes from a model that
    /// read a picture. With nothing told it is the line itself.
    /// </summary>
    public static string PutBefore(NewNotes told, string line)
    {
        if (told.Notes.Count == 0) return line;

        var within = string.Join('\n', told.Notes.Select(Written));
        var framed = new OutsideText(new OutsideSource(OutsideSourceKind.AgentAnswer, Teller), within).Framed();
        var yours = MessageText.Format(ToldNoteText.Yours);
        if (told.LeftOut > 0)
            yours += "\n" + MessageText.Format(ToldNoteText.LeftOut, new LeftOutHoles(told.LeftOut));

        var theirs = MessageText.Format(ToldNoteText.TheirLine, new TheirLineHoles(line));
        return $"{yours}\n{framed}\n\n{theirs}";
    }

    /// <summary>One thing told, with what stands about it.</summary>
    private static string Written(ToldNote note)
    {
        var holes = new NoteHoles(note.Number, note.At, AwakePrompt.NameOf(note.WokenBy), note.Sentence);
        return note.AddRest(MessageText.Format(note.HasPhoto ? ToldNoteText.Offered : ToldNoteText.NoPhoto, holes));
    }
}
