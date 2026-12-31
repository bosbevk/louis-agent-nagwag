using Nagwag.Spotter.RfDetr.Native;
using Nagwag.Spotter.RfDetr.Running;

namespace Nagwag.Spotter.RfDetr.Tests.Running;

/// <summary>The model is loaded, run and let go through the calls in order, with no runtime behind them.</summary>
public sealed class LoadedModelTests
{
    private static readonly string[] Frees =
        ["FreeTensor", "FreeRequest", "FreeCompiledModel", "FreeModel", "FreeCore"];

    private FakeOpenVino _calls = new();

    /// <summary>Gives each test an interface of its own.</summary>
    [SetUp]
    public void MakeTheCalls() => _calls = new FakeOpenVino();

    /// <summary>Gives its memory back.</summary>
    [TearDown]
    public void DisposeTheCalls() => _calls.Dispose();

    /// <summary>A fault is thrown with what Intel said of it, read straight after the call.</summary>
    [Test]
    public void AFailedStatus_ThrowsWithItsText()
    {
        _calls.FailsAt = "ReadModel";
        _calls.ErrorText = "the model is spoilt";

        Assert.That(
            () => Load(),
            Throws.TypeOf<OpenVinoException>()
                .With.Message.EqualTo("the model is spoilt")
                .And.Property(nameof(OpenVinoException.Status)).EqualTo(OpenVinoStatus.GeneralError));
        Assert.That(_calls.Log.SkipWhile(call => call != "ReadModel").Take(2), Is.EqualTo(
            new[] { "ReadModel", "TakeLastError" }));
    }

    /// <summary>It runs on the processor, on the threads asked for, to answer soon rather than often.</summary>
    [Test]
    public void ItAsksForTheProcessor_AndTheThreads()
    {
        using var model = Load();

        Assert.That(_calls.Compiled, Is.EqualTo("CPU INFERENCE_NUM_THREADS=4 PERFORMANCE_HINT=LATENCY"));
        Assert.That(_calls.Log, Does.Contain("SetTensor input"));
    }

    /// <summary>Fewer than one thread is no number of threads.</summary>
    [Test]
    public void NoThreads_IsRefusedBeforeAnyCall()
    {
        Assert.That(() => LoadedModel.Load(_calls, [1], 0), Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(_calls.Log, Is.Empty);
    }

    /// <summary>The numbers go in as given, and both outputs come out with their shapes.</summary>
    [Test]
    public void TheNumbers_GoIn_AndTheOutputsComeOut()
    {
        using var model = Load();
        var input = new float[3 * LoadedModel.Side * LoadedModel.Side];
        (input[0], input[^1]) = (1.5f, -2);

        var (dets, labels) = model.Run(input);

        Assert.That(_calls.RanOn, Is.EqualTo(input));
        Assert.That(dets.Shape, Is.EqualTo(new long[] { 1, 2, 4 }));
        Assert.That(dets.Numbers, Is.EqualTo(new float[] { 1, 2, 3, 4, 5, 6, 7, 8 }));
        Assert.That(labels.Shape, Is.EqualTo(new long[] { 1, 2, 1 }));
        Assert.That(labels.Numbers, Is.EqualTo(new float[] { 9, 10 }));
    }

    /// <summary>A square of another size is refused, and the model doesn't run.</summary>
    [Test]
    public void AnotherNumberOfNumbers_IsRefused()
    {
        using var model = Load();

        Assert.That(() => model.Run([1, 2, 3]), Throws.ArgumentException);
        Assert.That(_calls.Log, Does.Not.Contain("Infer"));
    }

    /// <summary>Each run gets its two outputs anew and frees both.</summary>
    [Test]
    public void EachRun_FreesItsOutputTensors()
    {
        using var model = Load();

        model.Run(new float[3 * LoadedModel.Side * LoadedModel.Side]);
        model.Run(new float[3 * LoadedModel.Side * LoadedModel.Side]);

        Assert.That(_calls.Log.Count(call => call == "GetTensor"), Is.EqualTo(4));
        Assert.That(_calls.Log.Count(call => call == "FreeTensor"), Is.EqualTo(4));
    }

    /// <summary>
    /// The scores are large enough that .NET keeps each new array of them for long, so a later run reads into the two
    /// arrays the first one made.
    /// </summary>
    [Test]
    public void ALaterRun_ReadsIntoTheSameArrays()
    {
        using var model = Load();
        var input = new float[3 * LoadedModel.Side * LoadedModel.Side];
        var (dets, labels) = model.Run(input);
        _calls.Outputs["labels"].Numbers[^1] = 7;

        var (laterDets, laterLabels) = model.Run(input);

        Assert.That(laterDets.Numbers, Is.SameAs(dets.Numbers));
        Assert.That(laterLabels.Numbers, Is.SameAs(labels.Numbers));
        Assert.That(laterLabels.Numbers, Is.EqualTo(new float[] { 9, 7 }));
    }

    /// <summary>A run that fails at any call has let go of every tensor it was given, and so has the model.</summary>
    [TestCase("Infer", 1)]
    [TestCase("GetTensor", 1)]
    [TestCase("GetElement", 2)]
    [TestCase("GetShape", 2)]
    [TestCase("GetData", 2)]
    public void AFailedRun_FreesEveryTensor(string call, int made)
    {
        var model = Load();
        _calls.FailsAt = call;

        Assert.That(
            () => model.Run(new float[3 * LoadedModel.Side * LoadedModel.Side]), Throws.TypeOf<OpenVinoException>());
        model.Dispose();

        Assert.That(_calls.Log.Count(name => name == "FreeTensor"), Is.EqualTo(made));
    }

    /// <summary>An output of other numbers, or of no possible size, is refused before a number is read.</summary>
    [TestCase(false, 2)]
    [TestCase(true, -1)]
    [TestCase(true, int.MaxValue)]
    public void AnOutputThatCantBeOurs_IsRefused_BeforeItIsRead(bool isF32, long side)
    {
        var element = isF32 ? OpenVinoElement.F32 : OpenVinoElement.Dynamic;
        _calls.Outputs["dets"] = (element, [1, side, 4], [1]);
        using var model = Load();

        Assert.That(
            () => model.Run(new float[3 * LoadedModel.Side * LoadedModel.Side]),
            Throws.TypeOf<InvalidDataException>());
        Assert.That(_calls.Log.SkipWhile(call => call != "GetTensor"), Does.Not.Contain("GetData"));
    }

    /// <summary>
    /// What was made is let go in the order that leans on nothing freed, the model with them: it is kept as long as the
    /// compiled one.
    /// </summary>
    [Test]
    public void LettingGo_FreesInOrder_AndTheModelIsKeptUntilThen()
    {
        var model = Load();
        Assert.That(_calls.Log.Where(call => call.StartsWith("Free", StringComparison.Ordinal)), Is.Empty);

        model.Dispose();
        model.Dispose();

        Assert.That(_calls.Log.Where(call => call.StartsWith("Free", StringComparison.Ordinal)), Is.EqualTo(Frees));
    }

    /// <summary>A load that fails half way frees what it had made, and no more.</summary>
    [TestCase("CreateCore", 5)]
    [TestCase("CompileModel", 3)]
    [TestCase("SetTensor", 0)]
    public void AFailedLoad_FreesWhatItMade(string call, int notMade)
    {
        _calls.FailsAt = call;

        Assert.That(() => Load(), Throws.TypeOf<OpenVinoException>());
        Assert.That(
            _calls.Log.Where(name => name.StartsWith("Free", StringComparison.Ordinal)),
            Is.EqualTo(Frees.Skip(notMade)));
    }

    /// <summary>Loads a model of a few bytes on four threads.</summary>
    private LoadedModel Load() => LoadedModel.Load(_calls, [1, 2, 3], 4);
}
