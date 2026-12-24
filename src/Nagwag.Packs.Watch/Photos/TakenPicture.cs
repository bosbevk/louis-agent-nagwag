using System.Globalization;
using System.Text;
using ModelContextProtocol.Protocol;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Photos;

/// <summary>
/// The picture an Eye says it just took: the address it is fetched at, its size in bytes, and the Eye's own sentence
/// about it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
internal sealed record TakenPicture(string Address, long Size, string Said)
{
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
        var said = SaidIn(answer, limits.SaidLetters);
        if (answer.IsError is true) throw new PhotoFailedException(PhotoFailure.Refused, said);

        ResourceLinkBlock[] links = [.. answer.Content.OfType<ResourceLinkBlock>()];
        return links is [{ Size: { } size } link]
            ? new TakenPicture(link.Uri, size, said)
            : throw new PhotoFailedException(PhotoFailure.NotAPhoto);
    }

    /// <summary>
    /// The photo in what was fetched. Anything but this one picture, a whole JPEG of the size that was told, is a
    /// failure.
    /// </summary>
    public EyePhoto ReadPhoto(ReadResourceResult fetched)
    {
        // An address is matched letter by letter, as every name of the protocol's is.
        if (fetched.Contents is not [BlobResourceContents picture] || picture.Uri != Address)
            throw new PhotoFailedException(PhotoFailure.NotAPhoto);

        var jpeg = Decode(picture);
        return jpeg.Length == Size && jpeg.Span.StartsWith(JpegStart) && jpeg.Span.EndsWith(JpegEnd)
            ? new EyePhoto(jpeg, Said)
            : throw new PhotoFailedException(PhotoFailure.NotAPhoto);
    }

    /// <summary>
    /// The Eye's words in this answer, no more than this many letters of them, with a space for each character that
    /// would drive a screen instead of being read.
    /// </summary>
    private static string SaidIn(CallToolResult answer, int letters)
    {
        var words = string.Join(' ', answer.Content.OfType<TextContentBlock>().Select(text => text.Text));
        // Counted by code point, since .NET keeps some of those as two and the cut must not fall between them.
        return string.Concat(words.EnumerateRunes().Take(letters)
            .Select(letter => IsHidden(letter) ? " " : letter.ToString()));
    }

    /// <summary>Whether a character has no look of its own: it moves the line, colours it or turns it round.</summary>
    private static bool IsHidden(Rune letter) => Rune.GetUnicodeCategory(letter) is UnicodeCategory.Control
        or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;

    /// <summary>The picture's bytes, which travel as text.</summary>
    private static ReadOnlyMemory<byte> Decode(BlobResourceContents picture)
    {
        try
        {
            return picture.DecodedData;
        }
        catch (FormatException)
        {
            throw new PhotoFailedException(PhotoFailure.NotAPhoto);
        }
    }
}
