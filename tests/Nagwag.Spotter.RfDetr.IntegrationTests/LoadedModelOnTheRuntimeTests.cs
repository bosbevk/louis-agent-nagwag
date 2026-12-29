using System.Diagnostics;
using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Spotter.RfDetr.Loading;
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

    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "louis-agent Eye", "spotter");

    private static readonly string Runtime = Path.Combine(Folder, "runtime");

    private NativeOpenVino _calls = null!;
    private byte[] _model = [];

    /// <summary>Loads the runtime once, or skips all of this when the files aren't here.</summary>
    [OneTimeSetUp]
    public async Task LoadTheRuntime()
    {
        if (!Directory.Exists(Runtime) || !File.Exists(Path.Combine(Folder, PinnedFiles.Model.Name)))
            Assert.Ignore("The spotter's files aren't on this computer, so nothing was loaded.");

        _model = await PinnedFileReader.ReadAsync(Folder, PinnedFiles.Model, CancellationToken.None);
        _calls = new NativeOpenVino(await RuntimeLibraries.LoadAsync(
            Runtime, PinnedFiles.Runtime, new WindowsRuntimeLoader(), CancellationToken.None));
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
            theirs, Is.EquivalentTo(PinnedFiles.Runtime.Select(pin => Path.Combine(Runtime, pin.Name)))
                .IgnoreCase);
    }

    /// <summary>The private memory the program holds now, in megabytes.</summary>
    private static long HeldMegabytes()
    {
        using var process = Process.GetCurrentProcess();
        return process.PrivateMemorySize64 / (1024 * 1024);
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
}
