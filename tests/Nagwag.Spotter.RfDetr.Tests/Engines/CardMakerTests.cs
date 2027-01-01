using System.Security.Cryptography;
using Nagwag.Spotter.RfDetr.Engines;
using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Spotter.RfDetr.Loading;
using Nagwag.Spotter.RfDetr.Onnx;
using Nagwag.Spotter.RfDetr.Tests.Loading;

namespace Nagwag.Spotter.RfDetr.Tests.Engines;

/// <summary>
/// The card's engine is made only from the files the code names, with the usage data off and one look behind it. The
/// files here are small stand-ins and nothing is really loaded.
/// </summary>
public sealed class CardMakerTests
{
    private string _folder = "";
    private PinnedFile _model = null!;
    private RuntimeFiles _files = null!;

    /// <summary>Gives each test a spotter's folder with the card's files and a model.</summary>
    [SetUp]
    public void MakeTheFolder()
    {
        _folder = Directory.CreateTempSubdirectory("nagwag-card-").FullName;
        var card = Directory.CreateDirectory(Path.Combine(_folder, "card")).FullName;
        _model = Stand(_folder, "model.onnx", 9);
        _files = RuntimeFiles.Card with
        {
            Pins = [.. PinnedFiles.Card.Select((file, at) => Stand(card, file.Name, (byte)at))]
        };
    }

    /// <summary>Takes it away.</summary>
    [TearDown]
    public void DeleteTheFolder() => Directory.Delete(_folder, recursive: true);

    /// <summary>
    /// The three are loaded with the one the others lean on first, Microsoft's own code gets the one it names, and the
    /// usage data goes off before the model is opened, and after.
    /// </summary>
    [Test]
    public async Task Making_LoadsTheThree_WithTheUsageDataOff()
    {
        var (loader, calls) = (new NotingLoader(), new StagedCalls());
        using var runtime = RuntimeOf(loader, calls);

        using var engine = await MakeAsync(runtime, card: 1);

        Assert.That(loader.Loaded.Select(Path.GetFileName),
            Is.EqualTo(new[] { "DirectML.dll", "onnxruntime_providers_shared.dll", "onnxruntime.dll" }));
        Assert.That(loader.Importer?.GetName().Name, Is.EqualTo("Microsoft.ML.OnnxRuntime"));
        Assert.That(loader.Answer!("onnxruntime"), Is.EqualTo((nint)3));
        Assert.That(calls.Log, Is.EqualTo(new[] { "usage data off", "open on card 1", "usage data off" }));
        Assert.That(calls.Model.Runs, Is.EqualTo(6));
    }

    /// <summary>A DirectML something else loaded would be taken for ours by its neighbour, so it is refused.</summary>
    [Test]
    public void AnotherDirectMl_IsRefused()
    {
        var calls = new StagedCalls();
        using var runtime = RuntimeOf(new NotingLoader { Another = "DirectML.dll" }, calls);

        AssertRefused(runtime, PinnedFileFault.OtherFile);
        Assert.That(calls.Log, Is.Empty);
    }

    /// <summary>A file that is missing or has one wrong byte, and nothing is opened.</summary>
    [TestCase(true, PinnedFileFault.Missing)]
    [TestCase(false, PinnedFileFault.OtherFile)]
    public void AMissingOrWrongFile_IsRefused(bool isMissing, PinnedFileFault fault)
    {
        var file = Path.Combine(_folder, "card", "DirectML.dll");
        File.Delete(file);
        if (!isMissing) File.WriteAllBytes(file, [0, 1, 2, 4]);
        var calls = new StagedCalls();
        using var runtime = RuntimeOf(new NotingLoader(), calls);

        AssertRefused(runtime, fault);
        Assert.That(calls.Log, Is.Empty);
    }

    /// <summary>The usage data is off after a model that couldn't be opened too, or a failed first look.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public void AFailure_LeavesNothingOpen(bool atOpening)
    {
        var calls = new StagedCalls { Failure = atOpening ? new IOException() : null };
        calls.Model.OnRun = _ => throw new IOException();
        using var runtime = RuntimeOf(new NotingLoader(), calls);

        Assert.That(async () => await MakeAsync(runtime), Throws.InstanceOf<IOException>());

        Assert.That(calls.Log[^1], Is.EqualTo("usage data off"));
        Assert.That(calls.Model.IsLetGo, Is.EqualTo(!atOpening));
    }

    /// <summary>A small stand-in file in a folder, and its pin.</summary>
    private static PinnedFile Stand(string folder, string name, byte number)
    {
        byte[] bytes = [number, 1, 2, 3];
        File.WriteAllBytes(Path.Combine(folder, name), bytes);
        return new PinnedFile(name, bytes.Length, Convert.ToHexStringLower(SHA256.HashData(bytes)));
    }

    private RuntimeOnce<ICardCalls> RuntimeOf(NotingLoader loader, StagedCalls calls) =>
        new(loader, _files, _ => calls);

    private Task<LookEngine> MakeAsync(RuntimeOnce<ICardCalls> runtime, int card = 0) =>
        new CardMaker(runtime, _folder, _model, card, new RfDetrLimits()).MakeAsync(CancellationToken.None);

    /// <summary>Making is refused with this fault of DirectML's file.</summary>
    private void AssertRefused(RuntimeOnce<ICardCalls> runtime, PinnedFileFault fault) => Assert.That(
        async () => await MakeAsync(runtime),
        Throws.TypeOf<PinnedFileException>()
            .With.Property(nameof(PinnedFileException.Fault)).EqualTo(fault)
            .And.Property(nameof(PinnedFileException.FileName)).EqualTo("DirectML.dll"));
}
