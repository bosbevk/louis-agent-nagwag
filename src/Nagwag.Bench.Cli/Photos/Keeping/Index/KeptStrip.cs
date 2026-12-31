using Nagwag.Devices.Contract.Camera.Strip;

namespace Nagwag.Bench.Cli.Photos.Keeping.Index;

/// <summary>The strip under a kept photo, so whoever reads it later knows which rows aren't the photo's.</summary>
/// <param name="StripRows">How many rows the strip has.</param>
/// <param name="PhotoRows">How many the photo above it has.</param>
internal sealed record KeptStrip(int StripRows, int PhotoRows)
{
    /// <summary>What is kept of what the Eye told; none without a strip we can believe.</summary>
    public static KeptStrip? Of(StripReply? strip) =>
        strip is not null && strip.IsUnderThePhoto() ? new KeptStrip(strip.StripRows, strip.PhotoRows) : null;

    /// <summary>The same as the Eye told it; none when somebody changed the file to what can't be.</summary>
    public StripReply? ToReply() =>
        StripRows > 0 && PhotoRows > 0 ? new StripReply(StripOutcome.PutOn, StripRows, PhotoRows) : null;
}
