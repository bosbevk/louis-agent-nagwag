namespace Nagwag.Devices.Contract.Camera.Strip;

/// <summary>
/// What a program is told of the strip under a photo, so it can tell the photo's own rows from the picture's: first the
/// photo's, then the strip's.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record StripReply
{
    /// <summary>The most rows a strip of ours has. A reader takes more for no strip.</summary>
    public const int MostRows = 128;

    /// <summary>
    /// What became of the strip. One that was put on has rows, and so has the photo above it. Without a strip the whole
    /// picture is the photo, and both are 0. Anything else is refused.
    /// </summary>
    public StripReply(StripOutcome outcome, int stripRows, int photoRows)
    {
        var fits = outcome is StripOutcome.PutOn
            ? stripRows > 0 && photoRows > 0
            : stripRows == 0 && photoRows == 0;
        if (!fits)
            throw new ArgumentOutOfRangeException(nameof(StripRows));

        Outcome = outcome;
        StripRows = stripRows;
        PhotoRows = photoRows;
    }

    /// <summary>Whether the photo has a strip, and if not, why.</summary>
    public StripOutcome Outcome { get; }

    /// <summary>How many of the picture's rows are the strip's, the lowest ones.</summary>
    public int StripRows { get; }

    /// <summary>How many of the picture's rows are the photo's, or 0 when it has no strip.</summary>
    public int PhotoRows { get; }

    /// <summary>
    /// Whether a strip we can believe lies under the photo. The rows come from outside, so a strip higher than ours,
    /// or as high as its photo, or making a picture higher than a JPEG's 16 bits can say, counts as none.
    /// </summary>
    public bool IsUnderThePhoto() =>
        Outcome is StripOutcome.PutOn && StripRows <= MostRows && StripRows < PhotoRows
        && PhotoRows <= ushort.MaxValue - StripRows;

    /// <summary>A photo that has no strip, for this reason.</summary>
    public static StripReply WithoutStrip(StripOutcome why) => new(why, 0, 0);
}
