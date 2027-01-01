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
    /// they come from a model that read a picture. With nothing told and no look made it is the line itself.
    /// </summary>
    public static string PutBefore(NewNotes told, string line)
    {
        // The photo they have open stands last, right before their line, since that line may well be about it.
        string?[] ours =
        [
            TellNotes(told), TellVisit(told.Story), TellNewestLook(told), TellSeenNow(told),
            told.IsEyeAway ? MessageText.Format(ToldNoteText.EyeAway) : null, TellOpened(told.Opened)
        ];
        string[] before = [.. ours.OfType<string>()];
        if (before.Length == 0) return line;

        var theirs = MessageText.Format(ToldNoteText.TheirLine, new TheirLineHoles(line));
        return string.Join("\n\n", [.. before, theirs]);
    }

    /// <summary>The visit so far, under our own words about it; none when no look was made since.</summary>
    private static string? TellVisit(string story) =>
        story.Length == 0 ? null : $"{MessageText.Format(ToldNoteText.Visit)}\n{Frame(story)}";

    /// <summary>How old the newest look is, in our own words; none before the first look.</summary>
    private static string? TellNewestLook(NewNotes told) => told.LookedAt.Length == 0
        ? null
        : MessageText.Format(ToldNoteText.NewestLook, new NewestLookHoles(told.LookedAt, told.Now));

    /// <summary>Who that look showed, while it is so new that it is of now; none else.</summary>
    private static string? TellSeenNow(NewNotes told) => told.SeenNow.Length == 0
        ? null
        : MessageText.Format(ToldNoteText.SeenNow, new SeenNowHoles(told.SeenNow));

    /// <summary>
    /// All that was told, the oldest first, under our own words about it, with how many older ones are left out; none
    /// when nothing was.
    /// </summary>
    private static string? TellNotes(NewNotes told)
    {
        if (told.Notes.Count == 0) return null;

        var yours = MessageText.Format(ToldNoteText.Yours);
        if (told.LeftOut > 0)
            yours += "\n" + MessageText.Format(ToldNoteText.LeftOut, new LeftOutHoles(told.LeftOut));

        return $"{yours}\n{Frame(string.Join('\n', told.Notes.Select(Written)))}";
    }

    private static string Frame(string words) =>
        new OutsideText(new OutsideSource(OutsideSourceKind.AgentAnswer, Teller), words).Framed();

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
