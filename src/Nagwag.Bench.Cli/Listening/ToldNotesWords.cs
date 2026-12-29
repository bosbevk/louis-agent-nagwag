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
        string?[] ours = [TellNotes(told), TellOpened(told.Opened)];
        var before = string.Join('\n', ours.OfType<string>());
        if (before.Length == 0) return line;

        var theirs = MessageText.Format(ToldNoteText.TheirLine, new TheirLineHoles(line));
        return $"{before}\n\n{theirs}";
    }

    /// <summary>What was told, under our own words about it; none when nothing was.</summary>
    private static string? TellNotes(NewNotes told)
    {
        if (told.Notes.Count == 0) return null;

        var within = string.Join('\n', told.Notes.Select(Written));
        var framed = new OutsideText(new OutsideSource(OutsideSourceKind.AgentAnswer, Teller), within).Framed();
        var yours = MessageText.Format(ToldNoteText.Yours);
        if (told.LeftOut > 0)
            yours += "\n" + MessageText.Format(ToldNoteText.LeftOut, new LeftOutHoles(told.LeftOut));

        return $"{yours}\n{framed}";
    }

    /// <summary>Which photo the program opened for them, in our own words; none when it opened none.</summary>
    private static string? TellOpened(ToldNote? opened) => opened is null
        ? null
        : MessageText.Format(ToldNoteText.Opened, new OpenedHoles(opened.Number, opened.At));

    /// <summary>One thing told, with what stands about it.</summary>
    private static string Written(ToldNote note)
    {
        var holes = new NoteHoles(note.Number, note.At, AwakePrompt.NameOf(note.WokenBy), note.Sentence);
        return note.AddRest(MessageText.Format(note.HasPhoto ? ToldNoteText.Offered : ToldNoteText.NoPhoto, holes));
    }
}
