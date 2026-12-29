using System.ComponentModel;
using LouisAgent.Abstractions.Tools;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Packs.Watch.Movements.Waking.Told;

/// <summary>
/// The tool that opens the photo of something the watchman told the person. The Eye is asked for nothing, and the AI
/// never gets the picture.
/// </summary>
/// <param name="notes">What was told.</param>
/// <param name="findMessage">
/// Which message of the person's is being answered; none when nobody says. One message opens each photo once.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public sealed class ToldPhotoTools(WatchNotes notes, Func<string?> findMessage)
{
    /// <summary>Held while a photo is opened, since a model may ask for the same one twice at once.</summary>
    private readonly SemaphoreSlim _opening = new(1, 1);

    /// <summary>The numbers whose photo opened for the message below.</summary>
    private readonly HashSet<int> _opened = [];

    private string? _message;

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

        await _opening.WaitAsync(cancellationToken);
        try
        {
            var message = findMessage();
            if (message is null || message != _message) _opened.Clear();
            _message = message;
            if (_opened.Contains(number)) return ToldPhotoWords.OpenAlready(note);

            var shown = (await notes.TryShowAsync(number, cancellationToken)).How;
            // One that didn't open may be asked for again.
            if (shown is not ShownPhoto.NotShown) _opened.Add(number);
            return ToldPhotoWords.Answer(note, shown);
        }
        finally
        {
            _opening.Release();
        }
    }
}
