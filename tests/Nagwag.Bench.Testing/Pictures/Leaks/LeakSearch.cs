using System.Buffers;
using Nagwag.Bench.Testing.Model;

namespace Nagwag.Bench.Testing.Pictures.Leaks;

/// <summary>Looks through all that a model was sent for anything of this photo.</summary>
/// <param name="photo">The photo's bytes, as the Eye gave them.</param>
/// <param name="folder">The full path of the folder the photos are in.</param>
public sealed class LeakSearch(byte[] photo, string folder)
{
    /// <summary>The shortest run of letters that is taken for base64, 24 bytes of a picture.</summary>
    private const int ShortestRun = 32;

    /// <summary>How many bytes in a row have to be the photo's own.</summary>
    private const int Stretch = 12;

    /// <summary>How any JPEG and any PNG begins as base64, so one that was cut or made smaller is found too.</summary>
    private static readonly string[] Beginnings = ["/9j/", "iVBORw0KGgo"];

    private static readonly SearchValues<char> Base64Letters =
        SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/");

    /// <summary>What a request holds of it: its system prompt, its settings, each tool and each message.</summary>
    public IReadOnlyList<FoundLeak> FindIn(KeptRequest request) =>
    [
        .. request.Parts.SelectMany(part => FindIn(part.Key, part.Value)),
        .. request.Parts.Where(part => part.Key.StartsWith("message ", StringComparison.Ordinal))
            .Where(part => WrittenPart.HoldsMoreThanWords(part.Value))
            .Select(part => new FoundLeak(part.Key, PhotoLeak.OtherContent))
    ];

    /// <summary>What a request holds of it, as it went over the wire.</summary>
    public IReadOnlyList<FoundLeak> FindIn(string body) => FindIn("body", body);

    /// <summary>Each kind of leak in one part, once.</summary>
    private FoundLeak[] FindIn(string part, string written) =>
        [.. WrittenPart.ReadTexts(written).SelectMany(FindInText).Distinct().Select(leak => new FoundLeak(part, leak))];

    /// <summary>Each kind of leak in one text.</summary>
    private IEnumerable<PhotoLeak> FindInText(string text)
    {
        if (Holds(text, "data:image")) yield return PhotoLeak.DataAddress;
        if (HoldsBytes(text)) yield return PhotoLeak.PictureBytes;
        if (Holds(text, "nagwag://")) yield return PhotoLeak.EyeAddress;
        if (Holds(text, Path.GetFileName(Path.TrimEndingDirectorySeparator(folder)))) yield return PhotoLeak.Folder;
        if (Holds(text, ".jpg") || Holds(text, ".jpeg")) yield return PhotoLeak.FileName;
        if (!DrawingCheck.HoldsShapesAlone(text)) yield return PhotoLeak.Drawing;
    }

    /// <summary>Whether this stands in the text, in capitals or not.</summary>
    private static bool Holds(string text, string sign) => text.Contains(sign, StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether the text holds the start of a picture, or a stretch of this one, as base64.</summary>
    private bool HoldsBytes(string text)
    {
        if (Beginnings.Any(start => text.Contains(start, StringComparison.Ordinal))) return true;

        // An address writes two of the letters in another way.
        var left = text.Replace('-', '+').Replace('_', '/').AsSpan();
        while (left.IndexOfAny(Base64Letters) is var start and >= 0)
        {
            left = left[start..];
            var length = left.IndexOfAnyExcept(Base64Letters) is var end and >= 0 ? end : left.Length;
            if (length >= ShortestRun && HoldsAStretch(left[..length])) return true;
            left = left[length..];
        }

        return false;
    }

    /// <summary>Whether these letters hold a stretch of the photo, from whichever letter it begins at.</summary>
    private bool HoldsAStretch(ReadOnlySpan<char> run)
    {
        for (var from = 0; from < 4; from++)
        {
            var whole = run[from..];
            var bytes = Convert.FromBase64String(whole[..(whole.Length / 4 * 4)].ToString());
            for (var at = 0; at + Stretch <= bytes.Length; at += Stretch)
                if (photo.AsSpan().IndexOf(bytes.AsSpan(at, Stretch)) >= 0)
                    return true;
        }

        return false;
    }
}
