using System.Buffers.Binary;
using System.Net.Mime;
using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Kept;
using Nagwag.Bench.Checks.Messages.Holes.Looking;
using Nagwag.Bench.Checks.Messages.Looking;
using Nagwag.Pictures.Opening;

namespace Nagwag.Bench.Checks.Looking.Cases;

/// <summary>The cases of a folder, with their photos read and checked, so nothing is paid for a broken file.</summary>
/// <param name="Cases">The cases, in the file's order.</param>
public sealed record CaseFile(IReadOnlyList<LookCase> Cases)
{
    /// <summary>The file's name in the folder.</summary>
    public const string Name = "cases.json";

    /// <summary>The cases of this folder.</summary>
    /// <exception cref="InvalidDataException">The file or a photo can't be used; its words say why.</exception>
    public static IReadOnlyList<LookCase> Read(string folder)
    {
        try
        {
            var file = StrictJson.Read<CaseFile>(File.ReadAllText(Path.Combine(folder, Name)));
            if (file.Cases.Count == 0) throw Refuse(LookUserText.NoCases);
            var repeated = file.Cases.GroupBy(one => one.Id).Any(same => same.Count() > 1);
            if (repeated) throw Refuse(LookUserText.RepeatedId);

            return [.. file.Cases.Select(one => Check(folder, one))];
        }
        catch (Exception broken) when (broken is IOException or JsonException or UnauthorizedAccessException)
        {
            var why = new LookWhyHoles(broken.Message);
            throw new InvalidDataException(MessageText.Format(LookUserText.CasesNotRead, why));
        }
    }

    /// <summary>This case with its photos read, when it holds what its kind needs.</summary>
    private static LookCase Check(string folder, LookCase one)
    {
        var fewest = one.Kind == LookKind.Same ? 2 : 1;
        var needsSteps = one.Kind == LookKind.Doing && one.Steps.Count == 0;
        var blank = string.IsNullOrWhiteSpace(one.Story) || string.IsNullOrWhiteSpace(one.Looks);
        if (one.Photos.Count < fewest || needsSteps || blank) throw Refuse(LookUserText.CaseIncomplete, one.Id);

        return one with { Photos = [.. one.Photos.Select(photo => Load(folder, one.Id, photo))] };
    }

    /// <summary>The photo with its bytes, its size and its type.</summary>
    private static CasePhoto Load(string folder, string id, CasePhoto photo)
    {
        var bytes = File.ReadAllBytes(Path.Combine(folder, photo.File));
        var (size, type) = PictureSize.TryRead(bytes) is { } jpeg
            ? (jpeg, MediaTypeNames.Image.Jpeg)
            : (FindPngSize(bytes), MediaTypeNames.Image.Png);
        if (size is null) throw Refuse(LookUserText.PhotoNotRead, id);

        return photo with { Bytes = bytes, Width = size.Width, Height = size.Height, MediaType = type };
    }

    /// <summary>The size a PNG says it has, in its first chunk; none when these bytes are no PNG.</summary>
    private static PictureSize? FindPngSize(ReadOnlySpan<byte> png)
    {
        ReadOnlySpan<byte> signature = [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0d, 0x0a, 0x1a, 0x0a];
        if (png.Length < 24 || !png.StartsWith(signature)) return null;

        var width = BinaryPrimitives.ReadInt32BigEndian(png[16..]);
        var height = BinaryPrimitives.ReadInt32BigEndian(png[20..]);
        return width > 0 && height > 0 ? new PictureSize(width, height) : null;
    }

    /// <summary>The refusal in these words.</summary>
    private static InvalidDataException Refuse(LookUserText why, string id = "") =>
        new(MessageText.Format(why, new LookCaseHoles(id)));
}
