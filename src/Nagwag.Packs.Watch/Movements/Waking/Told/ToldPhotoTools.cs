using System.ComponentModel;
using LouisAgent.Abstractions.Tools;

namespace Nagwag.Packs.Watch.Movements.Waking.Told;

/// <summary>
/// The tool that opens the photo of something the watchman told the person. The Eye is asked for nothing, and the AI
/// never gets the picture.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public sealed class ToldPhotoTools(WatchNotes notes)
{
    // The method's name is the tool's, and the AI knows it by that, so it has no Async at its end.

    /// <summary>Opens the photo of one thing that was told, or says why there is none.</summary>
    [Description("""
        Opens on the person's screen the photo of something you told them, with its boxes, from memory: no new picture
        is taken. Call it when they ask to be shown what you told of, or say yes to your offer of its photo. Never call
        it to show what is there now. Answers with the time and the words of what you told, never the picture itself.
        """)]
    [ToolEffect(ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true)]
    public async Task<string> ShowToldPhoto([Description("The number that stands before what you told.")] int number,
        CancellationToken cancellationToken)
    {
        var note = notes.Find(number);
        if (note is null) return ToldPhotoWords.NoSuch(number, notes.Newest());
        if (!note.HasPhoto) return ToldPhotoWords.Gone(note, notes.Newest());

        var shown = await notes.TryShowAsync(number, cancellationToken);
        return ToldPhotoWords.Answer(note, shown);
    }
}
