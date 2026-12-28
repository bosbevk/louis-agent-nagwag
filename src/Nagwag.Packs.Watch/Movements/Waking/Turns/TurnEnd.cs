using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Turns;

/// <summary>How a turn of the AI ended.</summary>
/// <param name="Finding">What it said it came to; none when it never said.</param>
/// <param name="Answer">Its answer for the person, as it wrote it.</param>
/// <param name="Trouble">Why its look showed nothing; none when it saw a photo's reading, or never looked.</param>
/// <param name="EyeSaid">What the Eye said when it refused the photo; none when it didn't.</param>
/// <param name="Seen">The photo of this turn that was read; none when none was.</param>
internal sealed record TurnEnd(Finding? Finding = null, string Answer = "", NoLook? Trouble = null,
    string? EyeSaid = null, EyePhoto? Seen = null);
