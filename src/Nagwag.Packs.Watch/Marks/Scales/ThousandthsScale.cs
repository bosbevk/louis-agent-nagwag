using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Marks;

namespace Nagwag.Packs.Watch.Marks.Scales;

/// <summary>Places in thousandths of the whole picture as it was sent, a strip below the photo with it.</summary>
/// <param name="PhotoEnd">
/// At how many of them down the photo ends and a strip begins; not a whole number, and 1000 without a strip.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public sealed record ThousandthsScale(double PhotoEnd) : PlaceScale
{
    /// <summary>The number at the end of a side.</summary>
    internal const int Whole = 1000;

    /// <summary>How far into a strip a place may reach and still mean the photo's lower edge.</summary>
    private const int FurthestIntoStrip = 20;

    /// <inheritdoc />
    protected override double PhotoAcross => Whole;

    /// <inheritdoc />
    protected override double PhotoDown => PhotoEnd;

    /// <summary>Across the Eye's photo this is the 28 pixels asked of a model that counts in those.</summary>
    protected override double ShortestPlace => 12;

    /// <inheritdoc />
    protected override double Lowest => 0;

    /// <summary>The end of the side. A higher number was counted in something else, so it gives no place.</summary>
    protected override double FurthestAcross => Whole;

    /// <inheritdoc />
    protected override double FurthestDown => Math.Min(PhotoEnd + FurthestIntoStrip, Whole);

    /// <inheritdoc />
    public override string TellCounting() => MessageText.Format(MarkMessage.InThousandths);
}
