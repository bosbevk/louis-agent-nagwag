namespace Nagwag.Devices.Contract.Camera.Pictures.Reported;

/// <summary>
/// What the camera says of how it took one picture: where it sent the lens, what came of focus and its score, how the
/// picture was framed and what light it had. What it was asked for is the request's to say.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PictureReading
{
    /// <summary>
    /// A reading. A lens distance that is negative or isn't finite is refused, and so is a negative score.
    /// </summary>
    public PictureReading(double? lensDioptres, FocusResult focus, int? focusScore)
    {
        if (lensDioptres is { } distance && (!double.IsFinite(distance) || distance < 0))
            throw new ArgumentOutOfRangeException(nameof(LensDioptres));
        if (focusScore < 0)
            throw new ArgumentOutOfRangeException(nameof(FocusScore));

        LensDioptres = lensDioptres;
        Focus = focus;
        FocusScore = focusScore;
    }

    /// <summary>The reading of a camera that said nothing of its lens.</summary>
    public static PictureReading NotSaid { get; } = new(null, FocusResult.NotSaid, null);

    /// <summary>
    /// Where the camera sent the lens, in dioptres, or none when it didn't say. It may be nearer than a caller may ask
    /// for, since a search is the camera's own.
    /// </summary>
    public double? LensDioptres { get; }

    /// <summary>What came of focus.</summary>
    public FocusResult Focus { get; }

    /// <summary>
    /// The camera's own score of the focus, or none when it gave none. A higher one is sharper only between pictures
    /// of the same scene and framing.
    /// </summary>
    public int? FocusScore { get; }

    /// <summary>What the camera says of the picture's framing.</summary>
    public FramingReading Framing { get; init; } = FramingReading.NotSaid;

    /// <summary>What the camera says of the picture's light.</summary>
    public LightReading Light { get; init; } = LightReading.NotSaid;
}
