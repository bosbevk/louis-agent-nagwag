using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Spotting.Stills.Waiting;

/// <summary>How a photo of the row fared, now that its last look is over.</summary>
/// <param name="Photo">The photo.</param>
/// <param name="Waited">How long after it came in that look began.</param>
/// <param name="Took">How long that look took.</param>
/// <param name="Stopped">How many looks before it were stopped, and so done again.</param>
/// <param name="WasLookedAt">Whether the finder looked at it in the end.</param>
/// <param name="PartOfView">How many animals it found there that are part of the view.</param>
internal sealed record RowLook(EyePhoto Photo, TimeSpan Waited, TimeSpan Took, int Stopped, bool WasLookedAt,
    int PartOfView);
