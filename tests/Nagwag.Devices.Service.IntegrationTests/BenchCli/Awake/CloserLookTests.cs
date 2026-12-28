using System.Text;
using Nagwag.Bench.Testing.Awake;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Testing;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.AwakeStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake;

/// <summary>
/// The closer look of the AI that is woken, in a whole chat with a whole pretend Eye: it runs with nobody asked, and
/// the cut it makes of the photo goes into the reader's one request and nowhere else.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class CloserLookTests
{
    private const string Question = "What is in his right hand?";
    private const string Said = "A man stands there with a crowbar.";

    /// <summary>What the reader says of the photo: one man, in his place.</summary>
    private const string Reading =
        """
        {"seen":[{"what":"A man stands in a yard.","pictures":[1]}],"cannot_tell":[],"people":"one",
        "writing_to_you":false,"persons":[{"word":"man","looks":{"clothing":"coat","colour":"black","hat":"none",
        "shoes":"cannot_tell","carries":"nothing"},"left":320,"top":240,"right":640,"bottom":720}],"marks":[]}
        """;

    /// <summary>The AI looks closer at a man by his label, and reads what the other model made of the cut.</summary>
    [Test]
    public async Task ACloserLook_Runs_AndItsCutIsKeptNowhere()
    {
        var night = await File.ReadAllBytesAsync(
            RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));
        await using var eye = await StartInAnAlertAsync(picture: night);
        using var photos = new PretendPhotos();
        var written = Directory.CreateTempSubdirectory("closer-look-");
        // With no usage a request's cost can't be known, and the turn is broken off.
        var model = new ScriptedModel { Usage = Small };
        model.AddReply(Call("LookNow"));
        model.AddWords(Reading);
        model.AddReply(Call("LookCloser", ("place", "man 1"), ("question", Question), ("closeness", "Close")));
        model.AddWords("""{"answer":"A crowbar.","can_tell":true,"sure":"sure","people":"one"}""");
        model.AddReply(End("SomethingNew", Said));
        var settings = Switches();
        settings["Agent:WorkspaceRoot"] = Path.Combine(written.FullName, "workspace");
        settings["Agent:LogDirectory"] = Path.Combine(written.FullName, "logs");
        Directory.CreateDirectory(settings["Agent:WorkspaceRoot"]!);

        try
        {
            string lines = "";
            var requests = model.Requests.All;
            await BenchChat.RunAsync(model, settings, photos, async chat =>
            {
                await using var woken = await WokenChat.StartAsync(chat, eye);
                await MoveAsync(eye);
                await UntilAsync(() => woken.Lines.Count == 1, "What it says");
                requests = [.. model.Requests.All];
                await chat.SayAsync(woken.Type("show me")!, Call("ShowToldPhoto", ("number", 1)));
                await UntilAsync(() => photos.Viewer.Given.Count == 1, "The photo");
                lines = string.Join('\n', woken.Lines);
            });

            Assert.That(requests, Has.Count.EqualTo(5), "its own three and the reader's two");
            var toTheReader = string.Join('\n', requests[3].Parts.Values);
            var cut = CutIn(toTheReader);
            var back = string.Join('\n', requests[4].Parts.Values);
            var itsOwn = string.Join('\n', new[] { requests[0], requests[2], requests[4] }
                .SelectMany(request => request.Parts.Values));
            Assert.Multiple(() =>
            {
                Assert.That(cut, Is.Not.EqualTo(night).And.Not.Empty);
                Assert.That(toTheReader, Does.Contain(Question));
                Assert.That(requests[3].Parts["tools"], Is.Empty, "the reader has no tools");
                Assert.That(back, Does.Contain("This is a closer look at man 1").And.Contain("A crowbar."));
                Assert.That(lines, Does.Contain(Said));
            });
            AssertKeptNowhere(cut, [written.FullName], photos.Kept, itsOwn + lines);
        }
        finally
        {
            written.Delete(recursive: true);
        }
    }

    /// <summary>
    /// A call that names a place nothing has costs no look, and two of them beside every look of a turn still leave a
    /// call for its end, with the limits as they come. The person reads the AI's own words.
    /// </summary>
    [Test]
    public async Task RefusedCalls_LeaveTheTurnACallForItsEnd()
    {
        var night = await File.ReadAllBytesAsync(
            RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));
        await using var eye = await StartInAnAlertAsync(picture: night);
        using var photos = new PretendPhotos();
        var model = new ScriptedModel { Usage = Small };
        model.AddReply(Call("LookNow"));
        model.AddWords(Reading);
        foreach (var place in new[] { "the door", "gate" })
            model.AddReply(Call("LookCloser", ("place", place), ("question", Question)));
        for (var look = 0; look < 3; look++)
        {
            model.AddReply(Call("LookCloser", ("place", "man 1"), ("question", Question)));
            model.AddWords("""{"answer":"A crowbar.","can_tell":true,"sure":"sure","people":"one"}""");
        }

        model.AddReply(End("SomethingNew", Said));

        await BenchChat.RunAsync(model, Switches(), photos, async chat =>
        {
            await using var woken = await WokenChat.StartAsync(chat, eye);
            await MoveAsync(eye);
            await UntilAsync(() => woken.Lines.Count == 1, "What it says");

            Assert.That(woken.Lines[0], Does.Contain(Said));
            Assert.That(model.Requests.All, Has.Count.EqualTo(11), "seven of its own and four of the reader");
        });
    }

    /// <summary>The picture in a request, from the address that carries its bytes.</summary>
    private static byte[] CutIn(string request)
    {
        const string before = "base64,";
        var from = request.IndexOf(before, StringComparison.Ordinal) + before.Length;
        return Convert.FromBase64String(request[from..request.IndexOf('"', from)]);
    }

    /// <summary>
    /// Holds that no file that was written holds the cut, as bytes or as text, by a search that first finds one that
    /// was put there, and that no other text holds it either.
    /// </summary>
    private static void AssertKeptNowhere(byte[] cut, IReadOnlyList<string> folders, IReadOnlyList<string> photos,
        string said)
    {
        var asText = Path.Combine(folders[0], "planted.txt");
        var asBytes = Path.Combine(folders[0], "planted.bin");
        File.WriteAllBytes(asBytes, cut);
        File.WriteAllText(asText, $"{Convert.ToBase64String(cut)}\n{Convert.ToHexStringLower(cut)}");
        Assert.That(FindCut(cut, FilesIn(folders)), Is.EquivalentTo(new[]
        {
            "bytes in planted.bin", "base64 in planted.txt", "hex in planted.txt"
        }), "the search finds what was put there");
        File.Delete(asText);
        File.Delete(asBytes);

        var files = FilesIn(folders).Concat(photos).ToList();
        var searched = string.Join(", ", files.Select(Path.GetFileName));
        Assert.That(files.Where(file => ReadText(file).Contains("The AI was woken", StringComparison.Ordinal)),
            Is.Not.Empty, $"the log is among what is searched: {searched}");
        Assert.That(FindCut(cut, files), Is.Empty);
        Assert.That(said, Does.Not.Contain(AsBase64(cut)).And.Not.Contain(Convert.ToHexString(Middle(cut))));
    }

    /// <summary>
    /// Every file in these folders, but for the one that only marks the audit's folder as taken, which nobody else may
    /// open.
    /// </summary>
    private static IReadOnlyList<string> FilesIn(IReadOnlyList<string> folders) =>
    [
        .. folders.SelectMany(folder => Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
            .Where(file => Path.GetExtension(file) != ".lock")
    ];

    /// <summary>Which of these files hold a piece of the cut, and in what form.</summary>
    private static List<string> FindCut(byte[] cut, IReadOnlyList<string> files)
    {
        List<string> found = [];
        foreach (var file in files)
        {
            var name = Path.GetFileName(file);
            var text = ReadText(file);
            if (ReadBytes(file).AsSpan().IndexOf(Middle(cut)) >= 0) found.Add($"bytes in {name}");
            if (text.Contains(AsBase64(cut), StringComparison.Ordinal)) found.Add($"base64 in {name}");
            if (text.Contains(Convert.ToHexString(Middle(cut)), StringComparison.OrdinalIgnoreCase))
                found.Add($"hex in {name}");
        }

        return found;
    }

    /// <summary>A file as text, with what JSON may have escaped in base64 put back.</summary>
    private static string ReadText(string file) => Encoding.Latin1.GetString(ReadBytes(file))
        .Replace("\\u002B", "+", StringComparison.OrdinalIgnoreCase)
        .Replace("\\/", "/", StringComparison.Ordinal);

    /// <summary>A file's bytes, also while somebody still writes it.</summary>
    private static byte[] ReadBytes(string file)
    {
        using var open = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var kept = new MemoryStream();
        open.CopyTo(kept);
        return kept.ToArray();
    }

    /// <summary>A piece from the middle of the cut, which no other picture holds.</summary>
    private static byte[] Middle(byte[] cut) => cut[(cut.Length / 2)..(cut.Length / 2 + 48)];

    /// <summary>A piece from the middle of the cut as base64 writes the whole of it.</summary>
    private static string AsBase64(byte[] cut) => Convert.ToBase64String(cut).Substring(cut.Length / 2 / 3 * 4, 64);
}
