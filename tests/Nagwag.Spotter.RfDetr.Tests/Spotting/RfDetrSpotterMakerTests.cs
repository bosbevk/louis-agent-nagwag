using System.Security.Cryptography;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Spotter.RfDetr.Tests.Loading;
using Nagwag.Spotter.RfDetr.Tests.Running;

namespace Nagwag.Spotter.RfDetr.Tests.Spotting;

/// <summary>
/// A spotter is made only from the files the code names, with one run behind it, and the runtime is loaded once. The
/// files here are small stand-ins and nothing is really loaded.
/// </summary>
public sealed class RfDetrSpotterMakerTests
{
    private FakeOpenVino _calls = null!;
    private NotingLoader _loader = null!;
    private string _folder = "";
    private PinnedFile _model = null!;
    private RuntimeOnce _runtime = null!;

    [SetUp]
    public void MakeTheFolder()
    {
        _calls = new FakeOpenVino();
        _loader = new NotingLoader();
        _folder = Directory.CreateTempSubdirectory("nagwag-spotter-").FullName;
        var runtime = Directory.CreateDirectory(Path.Combine(_folder, "runtime")).FullName;
        _model = Stand(_folder, "model.onnx", 9);
        var pins = PinnedFiles.Runtime.Select((file, at) => Stand(runtime, file.Name, (byte)at)).ToList();
        _runtime = new RuntimeOnce(_loader, _ => _calls, pins);
    }

    [TearDown]
    public void DeleteTheFolder()
    {
        _runtime.Dispose();
        _calls.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>The model is compiled with the threads asked for and run once before anybody asks.</summary>
    [Test]
    public async Task MakingASpotter_LoadsTheRuntime_AndRunsTheModelOnce()
    {
        await using var spotter = await MakeAsync(new RfDetrLimits(threads: 2));

        Assert.That(_loader.Loaded, Has.Count.EqualTo(5));
        Assert.That(_calls.Compiled, Does.Contain("INFERENCE_NUM_THREADS=2"));
        Assert.That(_calls.Log.Count(call => call == "Infer"), Is.EqualTo(1));
        Assert.That(_calls.RanOn, Has.Length.EqualTo(3 * 384 * 384));
    }

    /// <summary>A second spotter loads no library again.</summary>
    [Test]
    public async Task TheRuntime_IsLoadedOnce_ForManySpotters()
    {
        await using var one = await MakeAsync(new RfDetrLimits());
        await using var other = await MakeAsync(new RfDetrLimits());

        Assert.That(_loader.Loaded, Has.Count.EqualTo(5));
    }

    /// <summary>One byte changed in the model and nothing is compiled.</summary>
    [Test]
    public void AModelThatIsNotOurs_MakesNoSpotter()
    {
        File.WriteAllBytes(Path.Combine(_folder, "model.onnx"), [9, 1, 2, 0]);

        Assert.That(async () => await MakeAsync(new RfDetrLimits()), Throws.TypeOf<PinnedFileException>());
        Assert.That(_calls.Log, Does.Not.Contain("CompileModel"));
    }

    /// <summary>When the first run fails, what was made is freed.</summary>
    [Test]
    public void AFailedFirstRun_FreesTheModel()
    {
        _calls.FailsAt = "Infer";

        Assert.That(async () => await MakeAsync(new RfDetrLimits()), Throws.Exception);
        Assert.That(_calls.Log, Does.Contain("FreeCore"));
    }

    /// <summary>A small stand-in file in a folder, and its pin.</summary>
    private static PinnedFile Stand(string folder, string name, byte number)
    {
        byte[] bytes = [number, 1, 2, 3];
        File.WriteAllBytes(Path.Combine(folder, name), bytes);
        return new PinnedFile(name, bytes.Length, Convert.ToHexStringLower(SHA256.HashData(bytes)));
    }

    /// <summary>A spotter from the stand-ins, with these limits.</summary>
    private Task<RfDetrSpotter> MakeAsync(RfDetrLimits limits) =>
        RfDetrSpotterMaker.MakeAsync(
            _folder, limits, _runtime, _model, new FakeTimeProvider(), CancellationToken.None);
}
