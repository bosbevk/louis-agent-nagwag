namespace Nagwag.Packs.Watch.Marks.Scales;

/// <summary>
/// The way of a model that says places in thousandths of each side of the picture, whatever size it is sent or told.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record Thousandths : IPlaceWay
{
    /// <inheritdoc />
    public PlaceScale ScaleFor(int width, int height, int photoRows) =>
        new ThousandthsScale((double)ThousandthsScale.Whole * photoRows / height);
}
