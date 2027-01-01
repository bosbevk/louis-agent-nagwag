using System.Security.Cryptography;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Spotter.RfDetr.Engines;
using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Spotter.RfDetr.Loading;
using Nagwag.Spotter.RfDetr.Native;
using Nagwag.Spotter.RfDetr.Pieces;
using Nagwag.Spotter.RfDetr.Tests.Engines;
using Nagwag.Spotter.RfDetr.Tests.Loading;
using Nagwag.Spotter.RfDetr.Tests.Numbers;
using Nagwag.Spotter.RfDetr.Tests.Running;
using Nagwag.Spotter.RfDetr.Warming;

namespace Nagwag.Spotter.RfDetr.Tests.Spotting;

/// <summary>
/// A spotter is made only from the files the code names, with one run behind it, and the runtime is loaded once. The
/// files here are small stand-ins and nothing is really loaded.
/// </summary>
public sealed class RfDetrSpotterMakerTests
{
    private FakeOpenVino _calls = null!;
    private FakeTimeProvider _clock = null!;
    private List<WarmUpEnd> _heard = null!;
    private NotingLoader _loader = null!;
    private string _folder = "";
    private PinnedFile _model = null!;
    private RuntimeOnce<IOpenVinoCalls> _runtime = null!;

    [SetUp]
    public void MakeTheFolder()
    {
        _calls = new FakeOpenVino();
        _clock = new FakeTimeProvider();
        _heard = [];
        Finds(new Outputs());
        _loader = new NotingLoader();
        _folder = Directory.CreateTempSubdirectory("nagwag-spotter-").FullName;
        var runtime = Directory.CreateDirectory(Path.Combine(_folder, "runtime")).FullName;
        _model = Stand(_folder, "model.onnx", 9);
        var pins = PinnedFiles.Runtime.Select((file, at) => Stand(runtime, file.Name, (byte)at)).ToList();
        _runtime = new RuntimeOnce<IOpenVinoCalls>(
            _loader, RuntimeFiles.Processor with { Pins = pins }, _ => _calls);
    }

    [TearDown]
    public void DeleteTheFolder()
    {
        _runtime.Dispose();
        _calls.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>
    /// The model is compiled with the threads asked for and run once to see that it runs. Then an empty picture goes
    /// the whole way of a photo, the view and its two pieces.
    /// </summary>
    [Test]
    public async Task MakingASpotter_LoadsTheRuntime_AndLooksAtAnEmptyPicture()
    {
        await using var spotter = await MakeAsync(new RfDetrLimits(threads: 2));

        Assert.That(_loader.Loaded, Has.Count.EqualTo(5));
        Assert.That(_calls.Compiled, Does.Contain("INFERENCE_NUM_THREADS=2"));
        Assert.That(_calls.Log.Count(call => call == "Infer"), Is.EqualTo(1 + 3));
        Assert.That(_calls.RanOn, Has.Length.EqualTo(3 * 384 * 384));
        Assert.That(_heard.Single().Why, Is.Null);
    }

    /// <summary>Something faint in the empty picture doesn't keep the same spot quiet in the first photo.</summary>
    [Test]
    public async Task WhatTheEmptyPictureShowed_IsForgotten()
    {
        Finds(new Outputs().Box(0, 0.5, 0.5, 0.2, 0.4).Score(0, 1, 0.2));
        await using var spotter = await MakeAsync(new RfDetrLimits());

        var first = (Spotted)await spotter.LookAsync(
            new PhotoToSpot(1, SpotterRig.Photo, null), CancellationToken.None);

        Assert.That(first.CallsForALook, Is.True);
    }

    /// <summary>A look at the empty picture that fails is told, and makes no spotter.</summary>
    [Test]
    public async Task AFailedFirstLook_IsTold_AndMakesNoSpotter()
    {
        _calls.OnInfer = () => _calls.FailsAt = _calls.Log.Count(call => call == "Infer") == 2 ? "Infer" : null;

        Assert.That(async () => await MakeAsync(new RfDetrLimits()), Throws.Exception);

        Assert.That(_heard.Single(), Has.Property("Why").EqualTo(SpotterFailure.Failed)
            .And.Property("Cause").Not.Null);
        Assert.That(_calls.Log, Does.Contain("FreeCore"));
    }

    /// <summary>One that takes too long is waited for no longer, and makes no spotter.</summary>
    [Test]
    public async Task AFirstLookThatHangs_IsLeft_AndMakesNoSpotter()
    {
        using var hangs = new ManualResetEventSlim();
        var isOn = new TaskCompletionSource();
        _calls.OnInfer = () =>
        {
            if (_calls.Log.Count(call => call == "Infer") != 2) return;
            isOn.SetResult();
            hangs.Wait();
        };

        var making = MakeAsync(new RfDetrLimits());
        await isOn.Task;
        // Past its time, and then past what letting go of it waits.
        while (!making.IsCompleted)
        {
            _clock.Advance(TimeSpan.FromSeconds(1));
            await Task.Delay(1);
        }

        hangs.Set();
        Assert.That(async () => await making, Throws.TypeOf<TimeoutException>());
        Assert.That(_heard.Single().Why, Is.EqualTo(SpotterFailure.TooSlow));
        Assert.That(_heard.Single().Took, Is.GreaterThanOrEqualTo(WarmUp.Longest));
    }

    /// <summary>With a card, the processor still has its own first look, and then the card takes the photos.</summary>
    [Test]
    public async Task WithACard_TheProcessorIsWarmedFirst_AndTheCardLooks()
    {
        var model = new StagedModel();
        var onTheCard = new LookEngine(model, LookPieces.ForTheCard, new RfDetrLimits());
        var card = new CardEngine(_ => Task.FromResult(onTheCard), CardLimits.Default, (_, _) => { }, _clock);
        await using var spotter = await MakeAsync(new RfDetrLimits(), card);

        await spotter.LookAsync(new PhotoToSpot(1, SpotterRig.Photo, null), CancellationToken.None);

        Assert.That((_calls.Log.Count(call => call == "Infer"), model.Runs), Is.EqualTo((1 + 3, 6)));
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
    private Task<RfDetrSpotter> MakeAsync(RfDetrLimits limits, CardEngine? card = null) =>
        RfDetrSpotterMaker.MakeAsync(
            _folder, limits, _runtime, _model, _clock, _heard.Add, card, CancellationToken.None);

    /// <summary>Makes every run from now on find these.</summary>
    private void Finds(Outputs outputs)
    {
        _calls.Outputs["dets"] = (OpenVinoElement.F32, [1, 300, 4], outputs.Dets);
        _calls.Outputs["labels"] = (OpenVinoElement.F32, [1, 300, 91], outputs.Labels);
    }
}
