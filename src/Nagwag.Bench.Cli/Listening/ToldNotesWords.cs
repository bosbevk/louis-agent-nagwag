using LouisAgent.Abstractions.Guardrails.Frames;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Awake;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Notes;
using Nagwag.Packs.Watch.Movements.Waking.Told;

namespace Nagwag.Bench.Cli.Listening;

/// <summary>
/// A person's line as the chat's AI gets it: after what the watchman told them since their last one, and what he knows
/// of the visit.
/// </summary>
internal static class ToldNotesWords
{
    /// <summary>Whose words these are, as the frame names them.</summary>
    private const string Teller = "watchman";

    /// <summary>
    /// The message for this line. What was told and the visit so far each stand in the frame for outside words, since
    /// they come from a model that read a picture. With neither it is the line itself.
    /// </summary>
    public static string PutBefore(NewNotes told, string line)
    {
        List<string> parts = [];
        if (told.Notes.Count > 0) parts.Add(TellNotes(told));
        if (told.Story.Length > 0) parts.Add($"{MessageText.Format(ToldNoteText.Visit)}\n{Frame(told.Story)}");
        if (parts.Count == 0) return line;

        parts.Add(MessageText.Format(ToldNoteText.TheirLine, new TheirLineHoles(line)));
        return string.Join("\n\n", parts);
    }

    /// <summary>All that was told, the oldest first, with how many older ones are left out.</summary>
    private static string TellNotes(NewNotes told)
    {
        var yours = MessageText.Format(ToldNoteText.Yours);
        if (told.LeftOut > 0)
            yours += "\n" + MessageText.Format(ToldNoteText.LeftOut, new LeftOutHoles(told.LeftOut));

        return $"{yours}\n{Frame(string.Join('\n', told.Notes.Select(Written)))}";
    }

    private static string Frame(string words) =>
        new OutsideText(new OutsideSource(OutsideSourceKind.AgentAnswer, Teller), words).Framed();

    /// <summary>One thing told, with what stands about it.</summary>
    private static string Written(ToldNote note)
    {
        var holes = new NoteHoles(note.Number, note.At, AwakePrompt.NameOf(note.WokenBy), note.Sentence);
        return note.AddRest(MessageText.Format(note.HasPhoto ? ToldNoteText.Offered : ToldNoteText.NoPhoto, holes));
    }
}
