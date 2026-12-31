using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Outside;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Photos;

/// <summary>
/// The picture an Eye says it just took: the address it is fetched at, its size in bytes, and the Eye's own sentence
/// about it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
internal sealed record TakenPicture(string Address, long Size, string Said)
{
    /// <summary>What the Eye told of the strip under it, or none when it told nothing that can be read.</summary>
    public StripReply? Strip { get; init; }

    /// <summary>When the Eye says it took it; none when it didn't say in a way that can be read.</summary>
    public DateTimeOffset? TakenAt { get; init; }

    /// <summary>The bytes a JPEG starts with: its start marker, and the first byte of the marker after it.</summary>
    private static ReadOnlySpan<byte> JpegStart => [0xFF, 0xD8, 0xFF];

    /// <summary>The end marker a whole JPEG finishes with.</summary>
    private static ReadOnlySpan<byte> JpegEnd => [0xFF, 0xD9];

    /// <summary>
    /// The picture in this answer of the Eye's picture tool. A refusal is a failure, and so is an answer that doesn't
    /// link to exactly one picture and tell its size.
    /// </summary>
    public static TakenPicture Of(CallToolResult answer, PhotoLimits limits)
    {
        if (answer.IsError is true) throw FailureOf(answer, limits);

        ResourceLinkBlock[] links = [.. answer.Content.OfType<ResourceLinkBlock>()];
        if (links is not [{ Size: { } size } link]) throw new PhotoFailedException(PhotoFailure.NotAPhoto);

        var told = FrameReply.FindIn(link.Meta);
        return new TakenPicture(link.Uri, size, SaidIn(answer, limits.SaidLetters))
        {
            Strip = told?.Strip,
            TakenAt = told?.TakenAtUtc
        };
    }

    /// <summary>
    /// Why this refusal gave no photo. One that says why by its code needs none of the Eye's words; any other keeps
    /// them for the log, with its code, which says how it is told.
    /// </summary>
    public static PhotoFailedException FailureOf(CallToolResult refusal, PhotoLimits limits) =>
        CodeOf(refusal) switch
        {
            ToolRefusal.StateChanged => new PhotoFailedException(PhotoFailure.CutOff),
            ToolRefusal.CameraBusy => new PhotoFailedException(PhotoFailure.CameraBusy),
            var code => new PhotoFailedException(PhotoFailure.Refused, SaidIn(refusal, limits.SaidLetters), code)
        };

    /// <summary>The code this answer was refused with, or none when it has none or is no refusal.</summary>
    public static ToolRefusal? CodeOf(CallToolResult answer) =>
        answer.IsError is true ? RefusalNote.FindIn(answer.Meta) : null;

    /// <summary>
    /// The photo in what was fetched. Anything but this one picture, a whole JPEG of the size that was told, is a
    /// failure.
    /// </summary>
    public EyePhoto ReadPhoto(ReadResourceResult fetched)
    {
        // An address is matched letter by letter, as every name of the protocol's is.
        if (fetched.Contents is not [BlobResourceContents picture] || picture.Uri != Address)
            throw new PhotoFailedException(PhotoFailure.NotAPhoto);

        return TryRead(picture, Size, Said, Strip, TakenAt) ?? throw new PhotoFailedException(PhotoFailure.NotAPhoto);
    }

    /// <summary>The photo in these bytes; none when they aren't a whole JPEG of the size that was told.</summary>
    /// <param name="picture">The bytes, as they travelled.</param>
    /// <param name="size">How many the Eye said there are.</param>
    /// <param name="said">The Eye's own sentence about it.</param>
    /// <param name="strip">What it told of the strip under it.</param>
    /// <param name="takenAt">When it says it took it.</param>
    public static EyePhoto? TryRead(BlobResourceContents picture, long size, string said, StripReply? strip,
        DateTimeOffset? takenAt)
    {
        var jpeg = Decode(picture);
        return jpeg.Length == size && jpeg.Span.StartsWith(JpegStart) && jpeg.Span.EndsWith(JpegEnd)
            ? new EyePhoto(jpeg, said) { Strip = Believe(strip, jpeg.Span), TakenAt = takenAt }
            : null;
    }

    /// <summary>
    /// What the Eye told of the strip, unless it put one on whose rows and the photo's don't make this picture's own
    /// height. A wrong count would have the photo's lowest rows, and whoever lies there, passed over as ours.
    /// </summary>
    private static StripReply? Believe(StripReply? told, ReadOnlySpan<byte> jpeg) =>
        told is { Outcome: StripOutcome.PutOn } strip
        && JpegHead.FindHeight(jpeg) != (long)strip.PhotoRows + strip.StripRows
            ? null
            : told;

    /// <summary>The Eye's words in this answer, cleaned, and no more than this many letters of them.</summary>
    private static string SaidIn(CallToolResult answer, int letters) => OutsideWords.Clean(
        string.Join(' ', answer.Content.OfType<TextContentBlock>().Select(text => text.Text)), letters);

    /// <summary>The picture's bytes, which travel as text; no bytes when that text holds none.</summary>
    private static ReadOnlyMemory<byte> Decode(BlobResourceContents picture)
    {
        try
        {
            return picture.DecodedData;
        }
        catch (FormatException)
        {
            return ReadOnlyMemory<byte>.Empty;
        }
    }
}
