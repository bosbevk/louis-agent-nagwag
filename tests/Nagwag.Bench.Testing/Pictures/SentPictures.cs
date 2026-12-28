using Nagwag.Bench.Testing.Model;
using Nagwag.Devices.Service.Frames.Strip.Jpeg;

namespace Nagwag.Bench.Testing.Pictures;

/// <summary>
/// Tells which test picture a model was sent. The pretend Eye joins a strip with the time under each, so a sent picture
/// is never the same bytes as its file.
/// </summary>
public static class SentPictures
{
    /// <summary>What stands before a picture where a request is written out.</summary>
    private const string Opening = "data:image/jpeg;base64,";

    /// <summary>What a whole JPEG ends with, and nothing inside its coded data holds.</summary>
    private static ReadOnlySpan<byte> EndMark => [0xFF, 0xD9];

    /// <summary>Whether this picture is in the request, whole and with a strip under it.</summary>
    public static bool HoldsPicture(KeptRequest request, EvalPicture picture)
    {
        var photo = EvalPictures.Read(picture);
        return request.Parts.Values.SelectMany(FindJpegs).Any(sent => IsUnderAStrip(photo, sent));
    }

    /// <summary>Every picture in a part of a request, as its bytes.</summary>
    private static IEnumerable<byte[]> FindJpegs(string part) =>
        part.Split(Opening).Skip(1).Select(rest => Convert.FromBase64String(rest[..rest.IndexOf('"')]));

    /// <summary>Whether the sent picture is this photo with more rows joined on.</summary>
    private static bool IsUnderAStrip(byte[] photo, byte[] sent)
    {
        // The strip changes no coded byte of the photo but its last, which the strip's first may share.
        var head = PhotoHeadReader.Read(photo);
        var end = PhotoWalk.WalkToTheEnd(photo, head, CancellationToken.None).WholeBytes;
        var at = sent.AsSpan().IndexOf(photo.AsSpan(head.DataAt..end));
        if (at < 0) return false;

        // With no strip, no more stands after the photo's data than in its own file.
        var after = sent.AsSpan(at + end - head.DataAt);
        return after.Length > photo.Length - end && after.EndsWith(EndMark);
    }
}
