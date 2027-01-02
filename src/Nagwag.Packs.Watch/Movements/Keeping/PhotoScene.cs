namespace Nagwag.Packs.Watch.Movements.Keeping;

/// <summary>The scene of a visit as one look at a photo left it. It holds nothing of the photo itself.</summary>
/// <param name="CaptureSequence">Which photo it was, in the camera's order.</param>
/// <param name="At">When that photo was taken, in UTC.</param>
/// <param name="IsMaybe">Whether the look leaves it open if somebody is there.</param>
/// <param name="Json">The scene as JSON.</param>
/// <param name="Text">The same in words.</param>
/// <param name="ForModel">The drawing a model may read, without the background.</param>
/// <param name="ForPerson">The person's own picture of the event, on their background. No model ever gets it.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PhotoScene(long CaptureSequence, DateTimeOffset At, bool IsMaybe, string Json, string Text,
    string ForModel, string ForPerson)
{
    /// <summary>Which photo it was, for a log say, and nothing a model said.</summary>
    public override string ToString() => $"{nameof(PhotoScene)} {CaptureSequence}";
}
