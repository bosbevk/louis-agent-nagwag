using LouisAgent.Core.Usage.Records;
using Nagwag.Bench.Cli.Photos;
using Nagwag.Bench.Cli.Photos.Failures;
using Nagwag.Bench.Cli.Photos.Viewing;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Pages;

namespace Nagwag.Bench.Cli.Tests.Photos.Viewing;

/// <summary>What the bench says of showing a photo, before one is taken and after, and of one that was read.</summary>
public sealed class ViewerPhotoScreenTests
{
    /// <summary>What a test hands the screen when none of its words for the person matter.</summary>
    private static readonly Func<TextWriter> NoNotes = () => TextWriter.Null;

    private static readonly EyePhoto Photo =
        new(new byte[] { 0xFF, 0xD8, 0xFF, 1, 2, 3, 0xFF, 0xD9 }, "Taken just now.");

    private string _data = "";

    /// <summary>A temporary folder stands in for the person's own data folder.</summary>
    [SetUp]
    public void MakeThePersonsFolder() => _data = Directory.CreateTempSubdirectory("bench-screen-").FullName;

    /// <summary>The folder goes, with whatever a test left in it.</summary>
    [TearDown]
    public void RemoveThePersonsFolder() => Directory.Delete(_data, recursive: true);

    /// <summary>With a viewer and a folder nothing stands in the way, and the viewer is given the kept file.</summary>
    [Test]
    public async Task APhoto_IsKept_AndGivenToTheViewer()
    {
        using var photos = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System);
        var viewer = new NotedViewer();
        var screen = new ViewerPhotoScreen(photos, viewer, NoNotes);

        var before = screen.WhyNot();
        var said = await screen.ShowAsync(Photo, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(before, Is.Null);
            Assert.That(said, Is.Null);
            Assert.That(viewer.Given, Is.EqualTo(Directory.GetFiles(_data, "*", SearchOption.AllDirectories)));
            Assert.That(viewer.Given, Has.Count.EqualTo(1));
        });
    }

    /// <summary>
    /// A photo the AI's own answer opens is said by the program to be on the screen, or not to have opened. One the
    /// program opens by itself has a line of its own, so the screen adds none.
    /// </summary>
    [TestCase(true, true, "The photo is on your screen.")]
    [TestCase(true, false, "I couldn't open that photo here.")]
    [TestCase(false, true, null)]
    public async Task APhotoTheAiOpened_IsSaidByTheProgram(bool isInAnAnswer, bool opens, string? line)
    {
        using var photos = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System);
        var notes = new StringWriter();
        var screen = new ViewerPhotoScreen(photos, new NotedViewer { Takes = opens }, () => notes);
        var shown = Photo with { Strip = null };

        using (isInAnAnswer ? UsageScope.Begin(session: "chat", turn: 1) : null)
        {
            await screen.ShowAsync(shown, CancellationToken.None);
            // Its copy with the marks has a line of its own, so nothing more is said here.
            await screen.TryShowMarkedAsync(shown, shown.Jpeg, CancellationToken.None);
        }

        var lines = notes.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Where(said => !said.Contains("has no strip"));
        Assert.That(lines, Is.EqualTo(line is null ? [] : (string[])[line]));
    }

    /// <summary>What stands in the way is told, and that this isn't Windows comes first.</summary>
    [TestCase(false, true, false, "Photos open only on Windows, so no picture was taken.")]
    [TestCase(false, false, false, "Photos open only on Windows, so no picture was taken.")]
    [TestCase(true, false, false, "This computer doesn't say where to keep a photo, so no picture was taken.")]
    [TestCase(true, true, true, "The photo folder can't be closed to others, so no picture was taken.")]
    public void WhatStandsInTheWay_IsTold(bool canOpen, bool hasAPlace, bool isInTheWay, string why)
    {
        if (isInTheWay)
        {
            // A file where the folder should be, so there is no folder to close.
            Directory.CreateDirectory(Path.Combine(_data, "louis-agent Eye"));
            File.WriteAllText(Path.Combine(_data, "louis-agent Eye", "bench-photos"), "in the way");
        }

        using var photos = PhotoFolder.Open(hasAPlace ? _data : null, leavesItsPhotos: false, TimeProvider.System);
        var screen = new ViewerPhotoScreen(photos, new NotedViewer { CanOpen = canOpen }, NoNotes);

        Assert.That(screen.WhyNot(), Is.EqualTo(why));
    }

    /// <summary>
    /// A viewer that doesn't open leaves the photo where it is, and its folder is named in the way that works for
    /// anyone, never by the path that holds the person's name.
    /// </summary>
    [Test]
    public async Task AViewerThatDoesntOpen_LeavesThePhoto_AndItsFolderIsNamed()
    {
        using var photos = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System);
        var viewer = new NotedViewer { Takes = false };

        var said = await new ViewerPhotoScreen(photos, viewer, NoNotes).ShowAsync(Photo, CancellationToken.None);

        const string expected =
            """
            The photo was saved, but their picture viewer didn't open. It is in {0}.
            The Eye says of it:
            """;
        var folder = Path.GetRelativePath(_data, Path.GetDirectoryName(viewer.Given.Single())!);
        var named = Path.Combine("louis-agent Eye", "bench-photos");
        Assert.Multiple(() =>
        {
            Assert.That(said, Is.EqualTo(expected.Replace("{0}", @"%LOCALAPPDATA%\louis-agent Eye\bench-photos")));
            Assert.That(folder, Is.EqualTo(named), "the folder that is named");
            Assert.That(File.Exists(viewer.Given.Single()), Is.True);
        });
    }

    /// <summary>A photo that can't be written isn't given to the viewer, and nothing of it stays.</summary>
    [Test]
    public async Task APhotoThatCantBeWritten_NeverReachesTheViewer()
    {
        using var photos = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System,
            path => new HalfWritten(path));
        var viewer = new NotedViewer();

        var said = await new ViewerPhotoScreen(photos, viewer, NoNotes).ShowAsync(Photo, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(photos.Fault, Is.Null, "nothing stood in the way before");
            Assert.That(said, Is.EqualTo(
                "The photo was taken, but it couldn't be saved, so it wasn't opened. The Eye says of it:"));
            Assert.That(viewer.Given, Is.Empty);
        });
    }

    /// <summary>
    /// Once whoever wanted the photo has stopped, as at the end of a chat, no window opens any more: not when they did
    /// before the photo was kept, and not when they did while it was being written.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public void AfterAStop_NoWindowOpens(bool whileItIsWritten)
    {
        using var stop = new CancellationTokenSource();
        using var photos = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System, path =>
        {
            stop.Cancel();
            return new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        });
        var viewer = new NotedViewer();
        if (!whileItIsWritten) stop.Cancel();

        Assert.That(() => new ViewerPhotoScreen(photos, viewer, NoNotes).ShowAsync(Photo, stop.Token),
            Throws.InstanceOf<OperationCanceledException>());
        Assert.That(viewer.Given, Is.Empty);
        if (!whileItIsWritten)
            Assert.That(Directory.GetFiles(_data, "*", SearchOption.AllDirectories), Is.Empty, "nothing was kept");
    }

    /// <summary>
    /// That nobody could tell whether anybody is in the photo is one fixed line, written to the notes as they are at
    /// that moment. The chat puts its own there only once it runs, long after the screen was made.
    /// </summary>
    [Test]
    public void ThatPeopleAreUnknown_IsOneLine_InTheNotesOfThatMoment()
    {
        using var photos = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System);
        var (atTheStart, now) = (new StringWriter(), new StringWriter());
        var notes = atTheStart;
        var screen = new ViewerPhotoScreen(photos, new NotedViewer(), () => notes);
        notes = now;

        screen.ShowPeopleUnknown();

        Assert.Multiple(() =>
        {
            Assert.That(now.ToString(),
                Is.EqualTo($"Couldn't tell whether anybody is in this photo.{Environment.NewLine}"));
            Assert.That(atTheStart.ToString(), Is.Empty);
        });
    }

    /// <summary>
    /// Notes that can't be written to, because what reads them is gone or they were closed, cost only the line.
    /// Nothing is thrown at the tool, which still has its reading to hand over.
    /// </summary>
    [Test]
    public void NotesThatCantBeWritten_CostOnlyTheLine([Values] bool closed)
    {
        using var photos = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System);
        var torn = new TornStream();
        var notes = new StreamWriter(torn) { AutoFlush = true };
        if (closed) notes.Dispose();
        var screen = new ViewerPhotoScreen(photos, new NotedViewer(), () => notes);

        Assert.Multiple(() =>
        {
            Assert.That(screen.ShowPeopleUnknown, Throws.Nothing);
            Assert.That(() => notes.WriteLine("Another line."),
                closed ? Throws.InstanceOf<ObjectDisposedException>() : Throws.InstanceOf<IOException>(),
                "these notes really can't be written to");
            Assert.That(torn.Refused, Is.EqualTo(closed ? 0 : 2), "the screen tried it once, and the line above too");
        });
    }

    /// <summary>
    /// Windows can refuse a write to the console with an error that is no I/O error, and that costs only the line too.
    /// </summary>
    [Test]
    public void NotesThatWindowsRefuses_CostOnlyTheLine()
    {
        using var photos = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System);
        var screen = new ViewerPhotoScreen(photos, new NotedViewer(), () => throw new UnauthorizedAccessException());

        Assert.That(screen.ShowPeopleUnknown, Throws.Nothing);
    }

    /// <summary>
    /// A photo that opened with no strip we can believe under it gets one line, which says why where the Eye did. One
    /// with its strip gets none.
    /// </summary>
    [TestCase(null, 0, 0, "This photo is from the Eye, but has no strip. The Eye didn't say why.")]
    [TestCase(StripOutcome.NotPutOn, 0, 0,
        "This photo is from the Eye, but has no strip: the Eye couldn't put it on.")]
    [TestCase(StripOutcome.PutOn, 129, 1296, "This photo is from the Eye, but has no strip. The Eye didn't say why.")]
    [TestCase(StripOutcome.PutOn, 61, 1296, null)]
    public async Task APhotoWithNoStrip_IsToldToThePerson(StripOutcome? outcome, int stripRows, int photoRows,
        string? line)
    {
        using var photos = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System);
        var notes = new StringWriter();
        var screen = new ViewerPhotoScreen(photos, new NotedViewer(), () => notes);
        var strip = outcome is { } what ? new StripReply(what, stripRows, photoRows) : null;

        await screen.ShowAsync(Photo with { Strip = strip }, CancellationToken.None);

        Assert.That(notes.ToString(), Is.EqualTo(line is null ? "" : $"{line}{Environment.NewLine}"));
    }

    /// <summary>A missing strip is said once for a photo, also when its copy with the marks opens after it.</summary>
    [Test]
    public async Task AMissingStrip_IsSaidOnceForAPhoto()
    {
        using var photos = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System);
        var notes = new StringWriter();
        IPhotoScreen screen = new ViewerPhotoScreen(photos, new NotedViewer(), () => notes);

        await screen.ShowAsync(Photo, CancellationToken.None);
        await screen.TryShowMarkedAsync(Photo, Photo.Jpeg, CancellationToken.None);

        Assert.That(notes.ToString().Split("has no strip"), Has.Length.EqualTo(2));
    }

    /// <summary>The copy with the marks is what opens, and the line of a missing strip comes with it too.</summary>
    [Test]
    public async Task ACopyWithMarks_IsWhatOpens()
    {
        byte[] marked = [0xFF, 0xD8, 0xFF, 9, 0xFF, 0xD9];
        using var photos = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System);
        var (viewer, notes) = (new NotedViewer(), new StringWriter());
        IPhotoScreen screen = new ViewerPhotoScreen(photos, viewer, () => notes);

        var isShown = await screen.TryShowMarkedAsync(Photo, marked, CancellationToken.None);

        Assert.That((isShown, viewer.Given.Count), Is.EqualTo((true, 1)));
        Assert.That(viewer.Given[0], Does.EndWith("-marked.jpg"));
        Assert.That(notes.ToString(), Does.StartWith("This photo is from the Eye, but has no strip."));
    }

    /// <summary>A copy that can't be kept or opened is a silent no, since the photo itself comes next.</summary>
    [Test]
    public async Task ACopyThatCantBeShown_IsANo([Values] bool isKept)
    {
        using var photos = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System, path =>
            isKept
                ? new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read)
                : new HalfWritten(path));
        var notes = new StringWriter();
        IPhotoScreen screen = new ViewerPhotoScreen(photos, new NotedViewer { Takes = false }, () => notes);

        var isShown = await screen.TryShowMarkedAsync(Photo, new byte[10], CancellationToken.None);

        Assert.That((isShown, notes.ToString()), Is.EqualTo((false, "")));
    }

    /// <summary>A photo that didn't open is not told of: the person has nothing in front of them.</summary>
    [Test]
    public async Task APhotoThatDidntOpen_GetsNoLineAboutItsStrip()
    {
        using var photos = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System);
        var notes = new StringWriter();
        var screen = new ViewerPhotoScreen(photos, new NotedViewer { Takes = false }, () => notes);

        await screen.ShowAsync(Photo, CancellationToken.None);

        Assert.That(notes.ToString(), Is.Empty);
    }

    /// <summary>A line about the strip that can't be written costs only the line, and the photo stays shown.</summary>
    [Test]
    public async Task ALineAboutTheStripThatCantBeWritten_CostsOnlyTheLine()
    {
        using var photos = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System);
        var screen = new ViewerPhotoScreen(photos, new NotedViewer(), () => throw new UnauthorizedAccessException());

        var said = await screen.ShowAsync(Photo, CancellationToken.None);

        Assert.That(said, Is.Null);
    }

    /// <summary>Several photos in an answer get one line, and a kept one alone none about its strip.</summary>
    [TestCase(true, "The photos are on your screen, each under its day and time.")]
    [TestCase(false, "I couldn't open those photos here.")]
    public async Task KeptPhotos_GetTheirOwnLine(bool opens, string line)
    {
        using var photos = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System);
        var notes = new StringWriter();
        var screen = new ViewerPhotoScreen(photos, new NotedViewer { Takes = opens }, () => notes);
        var kept = Photo with { IsKept = true };
        await screen.ShowAsync(kept, CancellationToken.None);

        bool isOpen;
        using (UsageScope.Begin(session: "chat", turn: 1))
            isOpen = await screen.TryShowSeveralAsync([new PagePhoto(kept, "one")], CancellationToken.None);

        Assert.That(isOpen, Is.EqualTo(opens));
        Assert.That(notes.ToString().Trim(), Is.EqualTo(line));
    }

    /// <summary>What the console's stream is once nobody reads it any more: every write fails.</summary>
    private sealed class TornStream : MemoryStream
    {
        /// <summary>How many writes it refused.</summary>
        public int Refused { get; private set; }

        /// <inheritdoc />
        public override void Write(ReadOnlySpan<byte> buffer)
        {
            Refused++;
            throw new IOException("The pipe is being closed.");
        }

        /// <inheritdoc />
        public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));
    }

    /// <summary>A viewer that opens no window and notes what it was given.</summary>
    private sealed class NotedViewer : IPhotoViewer
    {
        /// <summary>The files it was given.</summary>
        public List<string> Given { get; } = [];

        /// <summary>Whether it takes what it is given.</summary>
        public bool Takes { get; init; } = true;

        /// <inheritdoc />
        public bool CanOpen { get; init; } = true;

        /// <inheritdoc />
        public bool TryOpen(string photo)
        {
            Given.Add(photo);
            return Takes;
        }
    }
}
