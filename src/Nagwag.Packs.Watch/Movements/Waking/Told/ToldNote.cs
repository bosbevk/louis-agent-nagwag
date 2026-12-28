using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.ToldTool;
using Nagwag.Packs.Watch.Messages.ToldTool.Holes;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Packs.Watch.Movements.Waking.Told;

/// <summary>One thing the watchman told the person.</summary>
/// <param name="Number">Which one of the chat's it is, counted from one.</param>
/// <param name="At">Its time in the person's own zone, with its date once that isn't today.</param>
/// <param name="WokenBy">The sensors that noticed the movement it is about.</param>
/// <param name="Sentence">The sentence as the person read it, without its time and the offer of a photo.</param>
/// <param name="HasPhoto">Whether its photo can be opened now.</param>
/// <param name="InFull">All that was seen, when the person read only a part of it; none when they read it all.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record ToldNote(int Number, string At, NoticingSensors WokenBy, string Sentence, bool HasPhoto,
    string? InFull = null)
{
    /// <summary>
    /// These words, which hold the sentence, and after them all that was seen when the person read only a part of it.
    /// So whoever they ask can tell them the rest.
    /// </summary>
    public string AddRest(string words) =>
        InFull is null ? words : MessageText.Format(ToldToolMessage.InFull, new InFullHoles(words, InFull));
}
