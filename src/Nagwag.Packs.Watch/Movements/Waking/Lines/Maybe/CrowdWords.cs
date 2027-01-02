using System.Text.RegularExpressions;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;

namespace Nagwag.Packs.Watch.Movements.Waking.Lines.Maybe;

/// <summary>Leaves out of an AI's words what they say of each one of a crowd, since one line tells of all.</summary>
internal static partial class CrowdWords
{
    /// <summary>These words without that, but with every warning; all of them when there is no crowd.</summary>
    public static string TakeOutEach(string words, RoomLook look) => !look.IsOfAll
        ? words
        : string.Join(' ', Ends.Split(words)
            .Select(part => BorneOutWords.Warns(part) ? part : PeoplesWords.TakeOut(part))
            .Where(part => part.Length > 0));

    /// <summary>Where a sentence ends.</summary>
    [GeneratedRegex(@"(?<=[.!?])\s+")]
    private static partial Regex Ends { get; }
}
