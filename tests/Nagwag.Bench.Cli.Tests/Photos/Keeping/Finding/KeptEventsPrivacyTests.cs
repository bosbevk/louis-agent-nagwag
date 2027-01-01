using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Finding;

/// <summary>
/// What never leaves the computer through the look-up: a photo, the person's own drawing, the background of their
/// place, a path, and anything outside the folder of events. Looking changes nothing there either.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class KeptEventsPrivacyTests : IDisposable
{
    private const string Head = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 75">""";

    /// <summary>What stands before and after the scene of one look, as the program writes it.</summary>
    private const string Before =
        """{"scenes":[{"at":"2026-12-31T18:15:04Z","photo":"photo-1.jpg","certainty":"sure","json":""";

    private const string After = ""","text":"a yard"}]}""";

    private readonly WrittenEvents _written = new();

    /// <inheritdoc />
    public void Dispose() => _written.Dispose();

    /// <summary>Neither tool gives a photo, a photo's file, a path or the person's own drawing.</summary>
    [Test]
    public async Task NeitherTool_GivesAPhotoAPathOrThePersonsDrawing()
    {
        await _written.WriteAsync();
        PlantScene("scene.json", $$"""{{Before}}{"place":"the drive"}{{After}}""");
        PlantScene("scene-for-model.svg", $"""{Head}<text x="1" y="2">the drive</text></svg>""");
        PlantScene("scene.svg", $"""{Head}<text x="1" y="2">MY-OWN-HOUSE</text></svg>""");

        var tools = new EventTools(() => _written.Events);
        string[] given =
        [
            await tools.FindEvents(), await tools.ReadEvent(WrittenEvents.Name),
            await tools.ReadEvent(WrittenEvents.Name, drawing: true)
        ];

        Assert.Multiple(() =>
        {
            Assert.That(given[1], Does.Contain("""Scene: {"place":"the drive"}"""));
            Assert.That(given[2], Does.Contain("the drive"));
            foreach (var secret in new[]
                     {
                         WrittenEvents.PhotoBytes, Convert.ToBase64String(WrittenEvents.Photo(1).Jpeg.Span), ".jpg",
                         "MY-OWN-HOUSE", _written.Root, "scene.svg", "what-it-saw"
                     })
                Assert.That(given, Has.None.Contains(secret));
            // Whatever a photo or a model said stands inside the frame.
            foreach (var (answer, words) in given.Zip(["photos 2", "man 1", "the drive"]))
                Assert.That(answer.IndexOf(words, StringComparison.Ordinal),
                    Is.GreaterThan(answer.IndexOf("<outside-text kind=\"tool-result\"", StringComparison.Ordinal))
                        .And.LessThan(answer.IndexOf("</outside-text", StringComparison.Ordinal)));
        });
    }

    /// <summary>With only the person's own drawing there, no drawing is given at all.</summary>
    [Test]
    public async Task OnlyThePersonsDrawing_IsNoDrawing()
    {
        await _written.WriteAsync();
        PlantScene("scene.svg", $"""{Head}<text x="1" y="2">MY-OWN-HOUSE</text></svg>""");

        var read = _written.Events.Read(WrittenEvents.Name, asDrawing: true, CancellationToken.None);

        Assert.That((read.How, read.Lines.Count), Is.EqualTo((EventLookUp.NoDrawing, 0)));
    }

    /// <summary>The figures, ways and words of a drawing are given as they are.</summary>
    [Test]
    public async Task TheFiguresWaysAndWords_AreGiven()
    {
        const string figure = """<g id="P1"><title>man 1</title><circle cx="1" cy="2" r="3" fill="#aabbcc" />""" +
                              """<rect x="1" y="2" width="3" height="4" fill="none" stroke-dasharray="1" /></g>""";
        const string way = """<g id="P1-way"><path fill="none" stroke="#000" d="M1 2 3.5 4M5 6" /></g>""";
        const string drawing = $"""{Head}{way}{figure}<text x="1" y="2" font-size="1.8">20:15 he waves</text></svg>""";
        await _written.WriteAsync();
        PlantScene("scene-for-model.svg", drawing);

        Assert.That(_written.Read(asDrawing: true), Is.EqualTo(drawing));
    }

    /// <summary>The place's background, a picture, an address or a script in the drawing is left out of it.</summary>
    [TestCase("""<g id="background"><rect x="1" y="1" width="2" height="2" fill="#abc"/><text>LEAK</text></g>""")]
    [TestCase("""<g id="Background-2"><text>LEAK</text></g>""")]
    [TestCase("""<g><text>LEAK</text></g>""")]
    [TestCase("""<g id="P1"><g id="background"><text>LEAK</text></g></g>""")]
    [TestCase("""<g id="P1"><path d="M1 1 2 2" id="LEAK"/></g>""")]
    [TestCase("""<g id="P1-way"><path d="M1 1 C LEAK"/></g>""", "<path")]
    [TestCase("""<image href="data:image/jpeg;base64,LEAK"/>""")]
    [TestCase("""<g id="P1"><image href="LEAK.jpg"/></g>""")]
    [TestCase("""<g id="P1"><rect x="1" fill="url(LEAK)" style="LEAK" href="LEAK" onclick="LEAK"/></g>""")]
    [TestCase("""<text>data:image/jpeg;base64,LEAK</text>""")]
    [TestCase("""<text>C:\Users\LEAK</text>""")]
    [TestCase("""<script>LEAK</script>""")]
    [TestCase("""<foreignObject><text>LEAK</text></foreignObject>""")]
    [TestCase("""<style>LEAK</style><!-- LEAK --><?LEAK LEAK?>""")]
    public async Task AnythingElseInTheDrawing_IsLeftOut(string part, string stays = "")
    {
        await _written.WriteAsync();
        PlantScene("scene-for-model.svg", $"{Head}{part}<text>20:15</text></svg>");

        var drawing = _written.Read(asDrawing: true);

        Assert.That(drawing, Does.Contain("20:15").And.Contain(stays).And.Not.Contain("LEAK"));
    }

    /// <summary>A file with a picture, a path or an address in it, or that is no scene, is given in no part.</summary>
    [TestCase("scene.json", $$"""{{Before}}{"ground":"data:image/png;base64,LEAK"}{{After}}""")]
    [TestCase("scene.json", $$"""{{Before}}{"LEAK":[{"photo":"C:\\Users\\me\\photo-1.jpg"}]}{{After}}""")]
    [TestCase("scene.json", $$"""{{Before}}{"from":"file:///LEAK"}{{After}}""")]
    [TestCase("scene.json", $"{Before}\"LEAK\"{After}")]
    [TestCase("scene.json", """{"place":"LEAK"}""")]
    [TestCase("scene.json", """{"scenes":[null]}""")]
    [TestCase("scene.json", "LEAK")]
    [TestCase("scene-for-model.svg", """<!DOCTYPE svg [<!ENTITY a SYSTEM "file:///LEAK">]><svg>&a;</svg>""")]
    [TestCase("scene-for-model.svg", "<html><text>LEAK</text></html>")]
    public async Task AFileThatIsNoPlainScene_IsNotGiven(string file, string text)
    {
        await _written.WriteAsync();
        PlantScene(file, text);

        AssertNoScene();
    }

    /// <summary>
    /// A long text, or a lot of short ones, could be a picture written out as letters, so neither is given.
    /// </summary>
    [TestCase(1001, 1, 0)]
    [TestCase(900, 80, 80)]
    public async Task ALotOfText_IsNotGiven(int letters, int inTheScene, int inTheDrawing)
    {
        await _written.WriteAsync();
        var piece = new string('A', letters);
        var pieces = string.Join(',', Enumerable.Repeat($"\"{piece}\"", inTheScene));
        PlantScene("scene.json", $$"""{{Before}}{"LEAK":[{{pieces}}]}{{After}}""");
        var drawn = string.Concat(Enumerable.Repeat($"<text>LEAK{piece}</text>", inTheDrawing));
        if (inTheDrawing > 0) PlantScene("scene-for-model.svg", $"{Head}{drawn}</svg>");

        AssertNoScene();
    }

    /// <summary>No name leads anywhere but to an event that is there.</summary>
    [TestCase("..")]
    [TestCase("../outside 20-15-03")]
    [TestCase("2026-12-31/20-15-03")]
    [TestCase("2026-12-31 ../../outside")]
    [TestCase("2026-12-31 20-15-03/../20-15-03")]
    [TestCase("/etc")]
    [TestCase("C:\\Windows")]
    [TestCase("beach 20-15-03")]
    [TestCase("")]
    public async Task AnotherName_FindsNothing(string name)
    {
        await _written.WriteAsync();
        _written.Plant("../outside", "20-15-03", "{}");
        _written.Plant("beach", "20-15-03", "{}");

        foreach (var asDrawing in new[] { false, true })
        {
            var read = _written.Events.Read(name, asDrawing, CancellationToken.None);
            Assert.That((read.How, read.Lines.Count), Is.EqualTo((EventLookUp.NoSuchEvent, 0)));
        }
    }

    /// <summary>A day, an event or all of the folder that is only a link to elsewhere isn't followed.</summary>
    [TestCase("2027-01-01", "20-15-03", 2)]
    [TestCase("2027-01-01", "", 1)]
    public async Task ALinkedFolder_IsNotFollowed(string day, string time, int depth)
    {
        await _written.WriteAsync();
        var target = depth == 2 ? _written.Folder : Path.GetDirectoryName(_written.Folder)!;
        if (depth == 2) Directory.CreateDirectory(Path.Combine(_written.Root, day));
        FolderLink.Make(Path.Combine(_written.Root, day, time).TrimEnd(Path.DirectorySeparatorChar), target);

        var read = _written.Events.Read($"{day} 20-15-03", asDrawing: false, CancellationToken.None);

        Assert.That(read.How, Is.EqualTo(EventLookUp.NoSuchEvent));
        Assert.That(FindAll().Lines, Has.Count.EqualTo(1));
    }

    /// <summary>A file that is only a link to elsewhere isn't read, whichever of the three it is.</summary>
    [TestCase("scene.json", $$"""{{Before}}{"place":"LEAK"}{{After}}""")]
    [TestCase("scene-for-model.svg", $"{Head}</svg>")]
    [TestCase("what-it-saw.json", null)]
    public async Task ALinkedFile_IsNotRead(string file, string? text)
    {
        await _written.WriteAsync();
        var (link, elsewhere) = (Path.Combine(_written.Agents, file), Path.Combine(_written.Root, "elsewhere"));
        if (text is null) File.Move(link, elsewhere);
        else await File.WriteAllTextAsync(elsewhere, text);
        try
        {
            File.CreateSymbolicLink(link, elsewhere);
        }
        catch (IOException refused)
        {
            Assert.Ignore($"This computer lets nobody make a link to a file here: {refused.GetType().Name}.");
        }

        if (text is not null) AssertNoScene();
        else Assert.That(_written.Events.Read(WrittenEvents.Name, false, CancellationToken.None).How,
            Is.EqualTo(EventLookUp.CantBeRead));
    }

    /// <summary>Looking things up writes, removes and changes nothing.</summary>
    [Test]
    public async Task Looking_ChangesNothing()
    {
        await _written.WriteAsync();
        PlantScene("scene.json", "{}");
        var before = ListFiles();

        FindAll();
        _written.Read();
        _written.Read(asDrawing: true);
        _written.Read("2026-01-01 00-00-00");

        Assert.That(ListFiles(), Is.EqualTo(before));
    }

    /// <summary>
    /// Somebody who reads an event all the time never costs a photo that comes in meanwhile, nor what is read of it.
    /// </summary>
    [Test]
    [Repeat(5)]
    public async Task AReader_NeverCostsAPhoto()
    {
        await _written.WriteAsync();
        using var over = new CancellationTokenSource();
        var reading = Task.Run(() =>
        {
            while (!over.IsCancellationRequested) _written.Read();
        });

        var folder = _written.Agents;
        var failed = 0;
        for (var turn = 0; turn < 200; turn++)
        {
            try
            {
                KeptEvent.Read(folder)!.Write(folder, isFirst: false);
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                failed++;
            }
        }

        await over.CancelAsync();
        await reading;
        Assert.That(failed, Is.Zero);
    }

    private EventLines FindAll()
    {
        EventSearch.TryParse(("", "", ""), [], PeopleWanted.Any, default, out var search);
        return _written.Events.Find(search, CancellationToken.None);
    }

    private void AssertNoScene()
    {
        Assert.That(_written.Read(), Does.Contain("No scene that can be read is kept").And.Not.Contain("LEAK"));
        var drawing = _written.Events.Read(WrittenEvents.Name, asDrawing: true, CancellationToken.None);
        Assert.That((drawing.How, drawing.Lines.Count), Is.EqualTo((EventLookUp.NoDrawing, 0)));
    }

    /// <summary>Writes one of the three files of the scene. The person's own drawing lies at the top.</summary>
    private void PlantScene(string file, string text) =>
        File.WriteAllText(Path.Combine(file == "scene.svg" ? _written.Folder : _written.Agents, file), text);

    /// <summary>
    /// Every file and folder there, with when each file was last written and how long it is. Windows writes a folder's
    /// own time a moment late, so that isn't compared.
    /// </summary>
    private string[] ListFiles() =>
    [
        .. new DirectoryInfo(_written.Root).EnumerateFileSystemInfos("*", SearchOption.AllDirectories)
            .Select(one => one is FileInfo file
                ? $"{file.FullName} {file.LastWriteTimeUtc:O} {file.Length}"
                : one.FullName).Order()
    ];
}
