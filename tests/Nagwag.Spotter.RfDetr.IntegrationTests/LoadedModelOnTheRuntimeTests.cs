using System.Diagnostics;
using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Spotter.RfDetr.Native;
using Nagwag.Spotter.RfDetr.Running;

namespace Nagwag.Spotter.RfDetr.IntegrationTests;

/// <summary>
/// What only a run on the real files can show: that our calls are the ones Intel's library takes, that a spoilt model
/// is an exception and no crash, that memory stays steady and that no other copy of the runtime is loaded.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public sealed class LoadedModelOnTheRuntimeTests
{
    private const int Numbers = 3 * LoadedModel.Side * LoadedModel.Side;
    private const int AllRuns = 3000;
    private const int Step = 250;

    /// <summary>10 KB a run over the last 1,500, under a tenth of the 109 KB a run that was seen.</summary>
    private const int MostMegabytesLate = 15;

    /// <summary>Room for a thread or two that comes late, and none for one handle every run.</summary>
    private const int MostHandlesLate = 50;

    private IOpenVinoCalls _calls = null!;
    private byte[] _model = [];

    /// <summary>Loads the runtime once, or skips all of this when the files aren't here.</summary>
    [OneTimeSetUp]
    public async Task LoadTheRuntime()
    {
        SpotterFiles.SkipWithoutThem();
        _model = await PinnedFileReader.ReadAsync(SpotterFiles.Folder, PinnedFiles.Model, CancellationToken.None);
        _calls = await RfDetrSpotterMaker.Real.LoadAsync(SpotterFiles.Runtime, CancellationToken.None);
    }

    /// <summary>The model is read from the array, and gives 300 boxes and their scores.</summary>
    [Test]
    public void TheModel_LoadsFromTheArray_AndGivesItsTwoOutputs()
    {
        using var model = LoadedModel.Load(_calls, _model, threads: 4);

        var (dets, labels) = model.Run(new float[Numbers]);

        Assert.That(dets.Shape.TakeLast(2), Is.EqualTo(new long[] { 300, 4 }));
        Assert.That(labels.Shape.TakeLast(2), Is.EqualTo(new long[] { 300, 91 }));
        Assert.That(dets.Numbers.Concat(labels.Numbers), Is.All.Matches<float>(float.IsFinite));
    }

    /// <summary>Half a model is refused with Intel's words, and the program goes on.</summary>
    [Test]
    public void ASpoiltArray_IsAnException_NotACrash() =>
        Assert.That(
            () => LoadedModel.Load(_calls, _model[..(_model.Length / 2)], threads: 4),
            Throws.TypeOf<OpenVinoException>().With.Message.Not.Empty);

    /// <summary>A setting's value is read as text, so one that is no number fails the compile.</summary>
    [Test]
    public void AThreadCountThatIsNoNumber_FailsTheCompile()
    {
        Assert.That(Compile("4"), Is.EqualTo(OpenVinoStatus.Ok));
        Assert.That(Compile("x"), Is.Not.EqualTo(OpenVinoStatus.Ok));
    }

    /// <summary>A thousand runs take no more memory than a few did.</summary>
    [Test]
    public void AThousandRuns_LeaveTheMemorySteady()
    {
        using var model = LoadedModel.Load(_calls, _model, threads: 4);
        var input = new float[Numbers];
        for (var run = 0; run < 20; run++)
            model.Run(input);
        var before = HeldMegabytes();

        for (var run = 0; run < 1000; run++)
            model.Run(input);
        var after = HeldMegabytes();

        TestContext.Out.WriteLine($"{before} MB before, {after} MB after a thousand runs.");
        Assert.That(after - before, Is.LessThan(100));
    }

    /// <summary>
    /// Three thousand runs, measured every 250 after a full collection, so our own garbage isn't counted. A store that
    /// fills up and stops passes; memory that grows run after run doesn't.
    /// </summary>
    [Test]
    public void ThreeThousandRuns_StopGrowing()
    {
        using var model = LoadedModel.Load(_calls, _model, threads: 4);
        var input = new float[Numbers];
        RunMany(model, input, Step);

        var measured = new Dictionary<int, Held> { [0] = Measure(0) };
        for (var runs = Step; runs <= AllRuns; runs += Step)
        {
            RunMany(model, input, Step);
            measured[runs] = Measure(runs);
        }

        var megabytes = measured[AllRuns].Megabytes - measured[AllRuns / 2].Megabytes;
        var handles = measured[AllRuns].Handles - measured[AllRuns / 2].Handles;
        TestContext.Out.WriteLine($"In the last {AllRuns / 2} runs: {megabytes} MB and {handles} handles came.");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(megabytes, Is.LessThan(MostMegabytesLate), "private memory grows with the runs");
            Assert.That(handles, Is.LessThan(MostHandlesLate), "handles grow with the runs");
        }
    }

    /// <summary>Of the runtime only our five files are in the program, from our folder.</summary>
    [Test]
    public void OfTheRuntime_OnlyOurFiveFiles_AreLoaded()
    {
        using var model = LoadedModel.Load(_calls, _model, threads: 4);
        model.Run(new float[Numbers]);

        using var process = Process.GetCurrentProcess();
        var files = process.Modules.Cast<ProcessModule>().Select(module => module.FileName).ToList();
        foreach (var file in files)
            TestContext.Out.WriteLine(file);
        var theirs = files.Where(file =>
            Path.GetFileName(file).StartsWith("openvino", StringComparison.OrdinalIgnoreCase) ||
            Path.GetFileName(file).StartsWith("tbb", StringComparison.OrdinalIgnoreCase));

        Assert.That(
            theirs, Is.EquivalentTo(PinnedFiles.Runtime.Select(pin => Path.Combine(SpotterFiles.Runtime, pin.Name)))
                .IgnoreCase);
    }

    /// <summary>The private memory the program holds now, in megabytes.</summary>
    private static long HeldMegabytes()
    {
        using var process = Process.GetCurrentProcess();
        return process.PrivateMemorySize64 / (1024 * 1024);
    }

    /// <summary>Runs the model so many times.</summary>
    private static void RunMany(LoadedModel model, float[] input, int runs)
    {
        for (var run = 0; run < runs; run++)
            model.Run(input);
    }

    /// <summary>Collects all our garbage, then writes and gives what the program holds.</summary>
    private static Held Measure(int runs)
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);

        using var process = Process.GetCurrentProcess();
        var held = new Held(process.PrivateMemorySize64 / (1024 * 1024), process.HandleCount);
        TestContext.Out.WriteLine(
            $"{runs} runs after the warm-up: {held.Megabytes} MB private, " +
            $"{process.WorkingSet64 / (1024 * 1024)} MB working set, " +
            $"{GC.GetTotalMemory(forceFullCollection: false) / (1024 * 1024)} MB .NET heap, {held.Handles} handles.");
        return held;
    }

    /// <summary>Compiles the model with this many threads, told as text, and frees what was made.</summary>
    private OpenVinoStatus Compile(string threads)
    {
        _calls.CreateCore(out var core);
        _calls.ReadModel(core, _model, out var read);
        var status = _calls.CompileModel(
            core, read, "CPU", [("INFERENCE_NUM_THREADS", threads)], out var compiled);
        if (status == OpenVinoStatus.Ok)
            _calls.FreeCompiledModel(compiled);

        _calls.FreeModel(read);
        _calls.FreeCore(core);
        return status;
    }

    /// <summary>What the program holds at one measure.</summary>
    private sealed record Held(long Megabytes, int Handles);
}
