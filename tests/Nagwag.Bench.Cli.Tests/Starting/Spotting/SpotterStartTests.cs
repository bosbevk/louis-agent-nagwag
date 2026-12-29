using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Starting.Spotting;
using Nagwag.Bench.Cli.Tests.Spotting;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Starting.Spotting;

/// <summary>
/// The spotter opens and ends with the chat: with it off nothing of it is made, and at the end no look starts any more
/// before what is under it is let go.
/// </summary>
public sealed class SpotterStartTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>A whole path of a folder nobody has.</summary>
    private static readonly string Folder = Path.Combine(Path.GetTempPath(), "no-such-spotter");

    /// <summary>
    /// The real maker on a folder that isn't there: no file, no stop, and the words say what is missing. On another
    /// system than Windows it says that instead, before it looks for anything.
    /// </summary>
    [Test]
    public async Task TheRealModel_WithNoFiles_IsSaid_AndTheChatGoesOn()
    {
        await using var start = await SpotterStart.MakeAsync(Settings(isOn: true), isWanted: true);

        Assert.That(start.Setup, Is.Null);
        Assert.That(start.Said, Is.EqualTo("My quick check of photos is off: " +
            $"{(OperatingSystem.IsWindows() ? "its program files are missing" : "it only works on Windows for now")}" +
            ". I still look at photos as before."));
    }

    /// <summary>
    /// Off, or on where no photo could go to it, nothing is opened, loaded or said. Photos that may not go to the AI
    /// count above its own switch.
    /// </summary>
    [TestCase(false, true, TestName = "SwitchedOff_NoFileIsOpened")]
    [TestCase(true, false, TestName = "PhotosOff_NoneGoesToTheSpotter")]
    public async Task NotWanted_NothingOfItIsMade(bool isOn, bool isWanted)
    {
        var made = 0;

        await using var start = await SpotterStart.MakeAsync(Settings(isOn), isWanted, _ =>
        {
            made++;
            return Task.FromResult<ISpotter>(new PretendSpotter(TimeProvider.System));
        }, TimeProvider.System);

        Assert.That((made, start.Said, start.Setup), Is.EqualTo((0, (string?)null, (object?)null)));
        Assert.That(start.Open(() => throw new InvalidOperationException()), Is.Null);
    }

    /// <summary>
    /// Whatever is wrong with its files, the chat goes on without it and says why once, in words with no path. The log
    /// has the rest.
    /// </summary>
    [TestCase(PinnedFileFault.Missing, "rfdetr-nano.onnx", "its file isn't on this computer")]
    [TestCase(PinnedFileFault.OtherFile, "rfdetr-nano.onnx", "its file isn't the one I know")]
    [TestCase(PinnedFileFault.Unreadable, "rfdetr-nano.onnx", "I can't open its file")]
    [TestCase(PinnedFileFault.Missing, "tbb12.dll", "its program files are missing")]
    [TestCase(PinnedFileFault.OtherFile, "tbb12.dll", "its program files aren't the ones I know")]
    [TestCase(PinnedFileFault.Unreadable, "tbb12.dll", "I can't open its program files")]
    [TestCase(PinnedFileFault.ExtraFile, "a-stranger.dll",
        "there are files beside its program files that I don't know")]
    [TestCase(PinnedFileFault.OtherSystem, null, "it only works on Windows for now")]
    public async Task ARefusedFile_IsSaidOnce_AndTheChatGoesOn(PinnedFileFault fault, string? file, string why)
    {
        var log = new NotingLogger();

        await using var start = await SpotterStart.MakeAsync(Settings(isOn: true), isWanted: true,
            _ => Task.FromException<ISpotter>(new PinnedFileException(fault, file)), TimeProvider.System);
        start.Report(log);

        Assert.That(start.Setup, Is.Null);
        Assert.That(start.Said,
            Is.EqualTo($"My quick check of photos is off: {why}. I still look at photos as before."));
        Assert.That(log.Lines.Single(), Does.Contain(Folder).And.Contain($"{fault}").And.Contain(file ?? ""));
    }

    /// <summary>A fault of the runtime's own is no stop either. Its words go to the log alone.</summary>
    [Test]
    public async Task AModelThatDoesntStart_IsSaid_AndItsOwnWordsAreForTheLog()
    {
        var log = new NotingLogger();

        // Thrown before there is a task, as a fault in the first lines of the start would be.
        await using var start = await SpotterStart.MakeAsync(Settings(isOn: true), isWanted: true,
            _ => throw new InvalidDataException("a path in here"), TimeProvider.System);
        start.Report(log);

        Assert.That(start.Said, Is.EqualTo(
            "My quick check of photos is off: it didn't start, and the log says why. " +
            "I still look at photos as before."));
        Assert.That(log.Lines.Single(), Does.Contain("a path in here"));
    }

    /// <summary>One that hangs as it loads holds the chat for a set time, and is let go if it ever comes.</summary>
    [Test]
    public async Task AStartThatHangs_IsGivenUp_AndLetGoWhenItComes()
    {
        var clock = new FakeTimeProvider();
        var coming = new TaskCompletionSource<ISpotter>();
        var asked = new TaskCompletionSource();
        var making = SpotterStart.MakeAsync(Settings(isOn: true), isWanted: true, _ =>
        {
            asked.SetResult();
            return coming.Task;
        }, clock);
        await asked.Task.WaitAsync(Patience);

        // The wait may start a moment after the model was asked for, so the time goes on until it is given up.
        var began = Stopwatch.GetTimestamp();
        while (!making.IsCompleted && Stopwatch.GetElapsedTime(began) < Patience)
        {
            clock.Advance(TimeSpan.FromSeconds(30));
            await Task.Delay(10);
        }

        Assert.That(making.IsCompleted, Is.True, "The chat would still wait for it.");
        await using var start = await making;
        var late = new LetGoSpotter();
        coming.SetResult(late);

        Assert.That(start.Said, Does.StartWith("My quick check of photos is off: it took too long to start."));
        Assert.That(() => late.IsLetGo, Is.True.After(5000, 10));
    }

    /// <summary>On, it is made on its model's settings, told in one line, and asked through the agent.</summary>
    [Test]
    public async Task SwitchedOn_ItOpensWithTheChat_AndEndsWithIt()
    {
        ModelSpottingOptions? given = null;
        var spotter = new LetGoSpotter();
        var start = await SpotterStart.MakeAsync(Settings(isOn: true), isWanted: true, options =>
        {
            given = options;
            return Task.FromResult<ISpotter>(spotter);
        }, TimeProvider.System);
        using var rig = new SpotterRig(start.Setup);
        var opened = start.Open(() => rig.Engines)!;

        var found = await opened.LookAsync(Photo, CancellationToken.None);
        await start.DisposeAsync();

        Assert.Multiple(() =>
        {
            Assert.That(given?.Folder, Is.EqualTo(Folder));
            Assert.That(start.Said, Is.EqualTo("Spotter: RF-DETR, on this computer, free. It is ready, but this " +
                                               "version doesn't show it your photos yet."));
            Assert.That(found, Is.TypeOf<Spotted>());
            Assert.That(spotter.IsLetGo, Is.True);
            Assert.ThrowsAsync<ObjectDisposedException>(() => opened.LookAsync(Photo, CancellationToken.None));
        });
    }

    /// <summary>A look past its profile's own time is given up, so a model that hangs holds nobody.</summary>
    [Test]
    public async Task ALook_HasTheTimeOfItsProfile()
    {
        var spotter = new PretendSpotter(TimeProvider.System) { TakesToLook = Timeout.InfiniteTimeSpan };
        await using var start = await SpotterStart.MakeAsync(Settings(isOn: true, "00:00:01"), isWanted: true,
            _ => Task.FromResult<ISpotter>(spotter), TimeProvider.System);
        using var rig = new SpotterRig(start.Setup);

        var answer = await start.Open(() => rig.Engines)!.LookAsync(Photo, CancellationToken.None);

        Assert.That((answer as NotSpotted)?.Why, Is.EqualTo(SpotterFailure.TooSlow));
    }

    /// <summary>A whole photo.</summary>
    private static PhotoToSpot Photo { get; } =
        new(17, new PictureToRead(new byte[] { 1 }, Strip: null), DateTimeOffset.UnixEpoch, SpotterCare.AllPieces);

    /// <summary>The committed settings with the spotter on or off, and a folder and a time of its own.</summary>
    private static IConfiguration Settings(bool isOn, string time = "00:00:10") => new ConfigurationBuilder()
        .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Spotter:On"] = isOn ? "true" : "false",
            ["ModelSpotting:spotter:Folder"] = Folder,
            ["Llm:Profiles:spotter:Timeout"] = time
        })
        .Build();

    /// <summary>A log that keeps its lines.</summary>
    private sealed class NotingLogger : ILogger
    {
        /// <summary>What was written, line by line.</summary>
        public List<string> Lines { get; } = [];

        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel) => true;

        /// <inheritdoc />
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Lines.Add(formatter(state, exception));
    }

    /// <summary>A spotter that knows whether it was let go.</summary>
    private sealed class LetGoSpotter : ISpotter, IAsyncDisposable
    {
        /// <summary>Whether it was.</summary>
        public bool IsLetGo { get; private set; }

        /// <inheritdoc />
        public Task<SpotterAnswer> LookAsync(PhotoToSpot photo, CancellationToken cancellationToken) =>
            Task.FromResult<SpotterAnswer>(
                new Spotted(photo.Number, photo.TakenAt, [], CallsForALook: false, photo.Care));

        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            IsLetGo = true;
            return ValueTask.CompletedTask;
        }
    }
}
