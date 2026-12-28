using Nagwag.Devices.Service.Frames.Strip.Joining;
using Nagwag.Devices.Service.Frames.Strip.Jpeg;
using Nagwag.Testing;

namespace Nagwag.Devices.Service.Tests.Frames.Strip.Drawing;

/// <summary>
/// A plain grey photo of any size the camera writes, coded with the tables of a picture already in the repository.
/// </summary>
internal static class FlatPhoto
{
    private const string Sample = "tests/Nagwag.Bench.Testing/Pictures/sign.jpg";

    /// <summary>The photo, both sides a whole number of groups.</summary>
    public static byte[] Write(int width, int height)
    {
        var sample = File.ReadAllBytes(RepositoryFolder.PathOf(Sample));
        var head = PhotoHeadReader.Read(sample);
        var writer = new BitWriter(1024 * 1024);
        writer.Copy(sample.AsSpan(0, head.HeightAt));
        writer.Copy([(byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width]);
        writer.Copy(sample.AsSpan(head.HeightAt + 4, head.DataAt - head.HeightAt - 4));

        // Every block says no change from the one before and nothing else, so the whole photo stays mid grey.
        var blocks = width / PhotoHead.GroupSide * (height / PhotoHead.GroupSide) * 6;
        for (var block = 0; block < blocks; block++)
        {
            var kind = block % 6 < 4 ? 0 : 1;
            var (first, firstLength) = head.Firsts[kind].CodeOf(0);
            var (end, endLength) = head.Rests[kind].CodeOf(CodeTable.EndOfBlock);
            writer.Put(first, firstLength);
            writer.Put(end, endLength);
        }

        return writer.End();
    }
}
