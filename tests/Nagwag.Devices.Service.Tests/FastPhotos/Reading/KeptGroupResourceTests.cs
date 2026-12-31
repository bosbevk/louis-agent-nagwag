using System.Text.Json;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Kept.Reading;
using Nagwag.Devices.Service.FastPhotos.Reading;
using Nagwag.Devices.Service.Kept;
using Nagwag.Devices.Service.Tests.Kept;

namespace Nagwag.Devices.Service.Tests.FastPhotos.Reading;

/// <summary>How a program reads a watch's photos: a few at a time, by their weight, and as often as it likes.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public sealed class KeptGroupResourceTests
{
    private const string All = "nagwag://camera/eye-1/watch";

    /// <summary>
    /// Of four heavy photos one read gives the two that fit, the same two when it is asked again, and the next two
    /// after them. The facts come first, and each photo has the name its facts give it.
    /// </summary>
    [Test]
    public async Task HeavyPhotos_AreReadAFewAtATime_AndAgainWhenAskedAgain()
    {
        using var scene = new KeptScene();
        for (var photo = 0; photo < 4; photo++) scene.AddDrawn(KeptScene.MiB * 3 / 2);
        var resource = ResourceOver(scene);
        await using var mcp = await InMemoryMcp.StartAsync([], [resource]);

        var first = await mcp.Client.ReadResourceAsync(All);
        var again = await mcp.Client.ReadResourceAsync(All);
        var next = await mcp.Client.ReadResourceAsync($"{All}/{scene.Start}/2");

        Assert.Multiple(() =>
        {
            Assert.That(NamesIn(first), Is.EqualTo(new[] { $"{All}#{scene.Start}/1", $"{All}#{scene.Start}/2" }));
            Assert.That(NamesIn(again), Is.EqualTo(NamesIn(first)));
            Assert.That(NamesIn(next), Is.EqualTo(new[] { $"{All}#{scene.Start}/3", $"{All}#{scene.Start}/4" }));
            Assert.That(FactsIn(first).Pictures.Select(one => one.Number.Place), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(FactsIn(first).ReadUpTo, Is.EqualTo(scene.NumberAt(2)));
        });
    }

    /// <summary>One photo heavier than a whole answer is still given, or no read would ever get past it.</summary>
    [Test]
    public async Task OnePhotoTooHeavyForAnAnswer_IsGivenAlone()
    {
        using var scene = new KeptScene();
        scene.AddDrawn(KeptGroupResource.MostBytes + 1);
        scene.AddDrawn();
        var resource = ResourceOver(scene);
        await using var mcp = await InMemoryMcp.StartAsync([], [resource]);

        Assert.That(NamesIn(await mcp.Client.ReadResourceAsync(All)), Is.EqualTo(new[] { $"{All}#{scene.Start}/1" }));
    }

    /// <summary>The resource over this queue.</summary>
    private static KeptGroupResource ResourceOver(KeptScene scene) =>
        new(scene.Pictures, KeptLimits.Default, new KeptAddress("eye-1"), new AnswerTurn(TimeProvider.System));

    /// <summary>The names of the photos in an answer, each of which is a JPEG.</summary>
    private static IEnumerable<string> NamesIn(ReadResourceResult read) =>
        read.Contents.Skip(1).Cast<BlobResourceContents>().Where(one => one.MimeType == "image/jpeg")
            .Select(one => one.Uri);

    /// <summary>The facts an answer begins with.</summary>
    private static KeptGroupReply FactsIn(ReadResourceResult read) =>
        JsonSerializer.Deserialize<KeptGroupReply>(((TextResourceContents)read.Contents[0]).Text, WatchWire.Options)!;
}
