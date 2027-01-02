using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Photos.Keeping;
using Nagwag.Bench.Cli.Photos.Keeping.Failures;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Starting.Sections.Keeping;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping;

/// <summary>
/// The watch's photos on the disk: a folder for each event, only for the person themselves, and a disk that fails
/// costs photos and never a look.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class KeptPhotosTests : IDisposable
{
    private static readonly DateTimeOffset Began = new(2026, 12, 31, 18, 15, 3, TimeSpan.Zero);

    private readonly string _person = Directory.CreateTempSubdirectory("kept-photos-").FullName;
    private readonly List<string> _said = [];
    private readonly KeptLines _log = new();

    /// <summary>Where they go when the person set no folder.</summary>
    private string Root => Path.Combine(_person, "Documents", "louis-agent Eye", "events");

    /// <summary>The folder goes, with whatever a test left in it.</summary>
    public void Dispose() => Directory.Delete(_person, recursive: true);

    /// <summary>
    /// Each event has a folder by its local day and time, with its photos as they were taken and what was read. One
    /// whose reading never came is there too.
    /// </summary>
    [Test]
    public async Task AnEvent_IsKeptWhole_WithWhatWasRead()
    {
        string?[] files;
        var photo = Photo(1, 7, 8, 9);
        await using (var kept = Open())
        {
            await kept.KeepAsync(Event(Began), photo);
            files = [kept.FindFile(photo), kept.FindFile(Photo(1))];
            kept.NoteRead(new WatchPhotoRead(Photo(1), WatchPhotoStage.Story, null, "a man at the gate", 1));
            _ = kept.KeepAsync(Event(Began, NoticingSensors.Radar), Photo(2));
            _ = kept.KeepAsync(Event(Began.AddHours(1)), Photo(3));
        }

        var first = Path.Combine(Root, "2026-12-31", "20-15-03", "photos");
        using var index = JsonDocument.Parse(File.ReadAllText(IndexOf("20-15-03")));
        var root = index.RootElement;
        var photos = root.GetProperty("photos");
        Assert.Multiple(() =>
        {
            Assert.That(NamesIn(first), Is.EqualTo(new[] { "photo-1.jpg", "photo-2.jpg" }));
            Assert.That(File.ReadAllBytes(Path.Combine(first, "photo-1.jpg")), Is.EqualTo(new byte[] { 7, 8, 9 }));
            Assert.That(files, Is.EqualTo(new[] { Path.Combine(first, "photo-1.jpg"), null }));
            Assert.That(root.GetProperty("startedAt").GetString(), Is.EqualTo("2026-12-31T18:15:03Z"));
            Assert.That(root.GetProperty("noticedBy").GetString(), Is.EqualTo("motionSensor, radar"));
            Assert.That(root.GetProperty("lookingModel").GetString(), Is.EqualTo("looker"));
            Assert.That(photos[0].GetProperty("readings")[0].GetProperty("said").GetString(),
                Is.EqualTo("a man at the gate"));
            Assert.That(photos[1].GetProperty("readings").GetArrayLength(), Is.Zero);
            Assert.That(Directory.Exists(Path.Combine(Root, "2026-12-31", "21-15-03")), Is.True);
            Assert.That(_said, Is.Empty);
        });
    }

    /// <summary>
    /// What the person finder found stands with its photo, also where nothing was read after it, and no empty reading
    /// is written then.
    /// </summary>
    [Test]
    public async Task WhatTheFinderFound_StandsWithItsPhoto()
    {
        var box = new SpottedBox(SpottedKind.Person, new ViewArea(0.1, 0.3, 0.2, 0.6), 0.87);
        var truck = new SpottedBox(SpottedKind.Vehicle, new ViewArea(0.4, 0.5, 0.3, 0.2), 0.17)
        {
            Name = "truck"
        };
        var bag = new SpottedThing(ThingKind.Backpack, new ViewArea(0.2, 0.5, 0.1, 0.2), 0.75);
        await using (var kept = Open())
        {
            _ = kept.KeepAsync(Event(Began), Photo(1));
            kept.NoteRead(new WatchPhotoRead(Photo(1), WatchPhotoStage.Story, null, null)
            {
                Found = new FoundInPhoto([PhotoFind.Of(box)], [PhotoFind.Of(truck)], [PhotoFind.Of(bag)])
            });
        }

        using var index = JsonDocument.Parse(File.ReadAllText(IndexOf("20-15-03")));
        var photo = index.RootElement.GetProperty("photos")[0];
        Assert.That(photo.GetProperty("readings").GetArrayLength(), Is.Zero);
        Assert.That(photo.GetProperty("found")[0].GetRawText(), Does.Contain("\"person\"").And.Contain("0.87"));
        Assert.That(photo.GetProperty("found").GetArrayLength(), Is.EqualTo(1), "a vehicle is nobody");
        Assert.That(photo.GetProperty("foundVehicles")[0].GetRawText(),
            Does.Contain("\"truck\"").And.Contain("0.17"));
        Assert.That(photo.GetProperty("foundThings")[0].GetRawText(),
            Does.Contain("\"backpack\"").And.Contain("0.75").And.Contain("box"));
    }

    /// <summary>
    /// The scene of each look stands beside its photo to look up, and the newest is drawn twice: for a model and for
    /// the person. One of a photo that isn't there is left out.
    /// </summary>
    [Test]
    public async Task EachScene_IsKeptBesideItsPhoto()
    {
        await using (var kept = Open())
        {
            _ = kept.KeepAsync(Event(Began), Photo(4));
            kept.KeepScene(Scene(4, isMaybe: true, "first"));
            _ = kept.KeepAsync(Event(Began), Photo(5));
            kept.KeepScene(Scene(5, isMaybe: false, "can't"));
            kept.KeepScene(Scene(6, isMaybe: false, "of no photo"));
        }

        var folder = Path.Combine(Root, "2026-12-31", "20-15-03");
        const string expected = """
            {"scenes":[
            {"at":"2026-12-31T18:15:07Z","photo":"photo-1.jpg","certainty":"maybe",
            "json":{"new":"first"},"text":"first"},
            {"at":"2026-12-31T18:15:08Z","photo":"photo-2.jpg","certainty":"sure",
            "json":{"new":"can't"},"text":"can't"}
            ]}
            """;
        Assert.Multiple(() =>
        {
            Assert.That(File.ReadAllText(Path.Combine(folder, "agents", "scene.json")),
                Is.EqualTo(expected.ReplaceLineEndings("")));
            Assert.That(File.ReadAllText(Path.Combine(folder, "agents", "scene-for-model.svg")),
                Is.EqualTo("model can't"));
            Assert.That(File.ReadAllText(Path.Combine(folder, "scene.svg")), Is.EqualTo("person can't"));
            Assert.That(NamesIn(Path.Combine(folder, "agents")), Has.Length.EqualTo(3), "nothing half written stays");
        });
    }

    /// <summary>
    /// A line stands with its own photo and not with the newest, and one that comes once another event has begun never
    /// stands with a photo of that.
    /// </summary>
    [Test]
    public async Task ALateLine_StandsWithItsOwnPhoto_OrNotAtAll()
    {
        await using (var kept = Open())
        {
            _ = kept.KeepAsync(Event(Began), Photo(1));
            _ = kept.KeepAsync(Event(Began), Photo(2));
            kept.NoteTold(new ToldLine(Began.AddSeconds(9), "Of the first.", null, Photo(1)) { IsAside = true });
            _ = kept.KeepAsync(Event(Began.AddHours(1)), Photo(3));
            kept.NoteTold(new ToldLine(Began.AddHours(1), "Of the second.", null, Photo(2)));
            kept.NoteTold(new ToldLine(Began.AddHours(1), "Of the third.", null, Photo(3)));
        }

        Assert.That(ToldIn("20-15-03"), Is.EqualTo(new[] { ("Of the first.", 1) }));
        Assert.That(ToldIn("21-15-03"), Is.EqualTo(new[] { ("Of the third.", 1) }));
        Assert.That(StoryOf("20-15-03"), Does.Not.Contain("Of the first."), "they never read that one");
        Assert.That(StoryOf("21-15-03"), Does.Contain("Of the third."));

        string StoryOf(string time) => File.ReadAllText(Path.Combine(Root, "2026-12-31", time, "story.txt"));

        (string?, int)[] ToldIn(string time)
        {
            using var index = JsonDocument.Parse(File.ReadAllText(IndexOf(time)));
            return [.. index.RootElement.GetProperty("told").EnumerateArray()
                .Select(line => (line.GetProperty("said").GetString(), line.GetProperty("photo").GetInt32()))];
        }
    }

    /// <summary>A second start in the same second never writes into the folder of the first.</summary>
    [Test]
    public async Task AnotherEventOfTheSameSecond_HasAFolderOfItsOwn()
    {
        for (var start = 0; start < 2; start++)
        {
            await using var kept = Open();
            _ = kept.KeepAsync(Event(Began), Photo(1));
        }

        Assert.That(NamesIn(Path.Combine(Root, "2026-12-31")), Is.EqualTo(new[] { "20-15-03", "20-15-03-2" }));
    }

    /// <summary>
    /// Nobody else on the computer can open an event, in the usual folder or in one the person had already, whose own
    /// rights stay as they were.
    /// </summary>
    [Test]
    [Platform("Win")]
    [SupportedOSPlatform("windows")]
    public async Task OnlyThePersonCanOpenAnEvent([Values] bool isTheirOwnFolder)
    {
        var theirs = Path.Combine(_person, "mine");
        var before = Directory.CreateDirectory(theirs);
        LetEverybodyIn(before);
        var rights = before.GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access);

        await using (var kept = Open(folder: isTheirOwnFolder ? theirs : ""))
            _ = kept.KeepAsync(Event(Began), Photo(1));

        var root = isTheirOwnFolder ? theirs : Root;
        var folder = new DirectoryInfo(Path.Combine(root, "2026-12-31", "20-15-03"));
        Assert.Multiple(() =>
        {
            Assert.That(AllowedIn(folder.GetAccessControl()), Is.SubsetOf(ThePersonAndWindows()));
            var files = folder.GetFiles("*", SearchOption.AllDirectories);
            Assert.That(files, Has.Length.EqualTo(3));
            foreach (var one in folder.GetDirectories())
                Assert.That(AllowedIn(one.GetAccessControl()), Is.SubsetOf(ThePersonAndWindows()), one.Name);
            foreach (var file in files)
                Assert.That(AllowedIn(file.GetAccessControl()), Is.SubsetOf(ThePersonAndWindows()), file.Name);
            if (!isTheirOwnFolder)
                Assert.That(AllowedIn(new DirectoryInfo(root).GetAccessControl()), Is.SubsetOf(ThePersonAndWindows()));
            Assert.That(before.GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access),
                Is.EqualTo(rights));
        });
    }

    /// <summary>Where nothing can be written the person hears it once, and the watch never does.</summary>
    [Test]
    public async Task WhenNothingCanBeWritten_ThePersonHearsItOnce()
    {
        // A file stands where the folder should be.
        var blocked = Path.Combine(_person, "blocked");
        await File.WriteAllTextAsync(blocked, "");

        await using (var kept = Open(folder: Path.Combine(blocked, "events")))
        {
            Assert.That(await kept.KeepAsync(Event(Began), Photo(1)), Is.EqualTo(LossCause.DiskFailed));
            _ = kept.KeepAsync(Event(Began), Photo(2));
            Assert.That(() => _said.Count, Is.EqualTo(1).After(5000, 20));
        }

        Assert.That(_said, Has.Count.EqualTo(1));
        Assert.That(_said[0], Does.StartWith("I go on, but I can't keep every photo in "));
        // The log has what kind of fault each was, and nothing that says where the person keeps their things.
        Assert.That(_log.Lines, Has.Count.EqualTo(2).And.All.Matches<string>(line =>
            line.Contains("Exception)", StringComparison.Ordinal)
            && !line.Contains(_person, StringComparison.Ordinal)));
    }

    /// <summary>
    /// A photo the person asked for is marked as such, in the event that goes on or in a folder of its own.
    /// </summary>
    [Test]
    public async Task APhotoTheyAskedFor_IsMarked()
    {
        await using (var kept = Open())
        {
            _ = kept.KeepAsync(Event(Began), Photo(1));
            _ = kept.KeepAsync(Event(Began) with { IsAskedFor = true }, Photo(2));
            _ = kept.KeepAsync(Event(Began.AddHours(1), NoticingSensors.None) with { IsAskedFor = true }, Photo(3));
        }

        Assert.Multiple(() =>
        {
            Assert.That(AskedForIn("20-15-03"), Is.EqualTo(new[] { false, true }));
            Assert.That(AskedForIn("21-15-03"), Is.EqualTo(new[] { true }));
        });
    }

    /// <summary>
    /// Whoever keeps a photo hears once it is on the disk, or that the room for photos is full. What was lost stands
    /// beside the event's photos, and an event kept without that is still read.
    /// </summary>
    [Test]
    public async Task WhatBecomesOfAPhoto_IsSaid_AndWhatWasLostStandsInTheEvent()
    {
        var folder = Path.Combine(Root, "2026-12-31", "20-15-03");
        await using (var kept = Open())
        {
            Assert.That(await kept.KeepAsync(Event(Began), Photo(1)), Is.Null);
            Assert.That(File.Exists(Path.Combine(folder, "photos", "photo-1.jpg")), Is.True);
            kept.NoteLost(Event(Began), [new PhotoLoss(LossCause.Network, 3, Began, TimeSpan.FromSeconds(12))]);
        }

        var file = IndexOf("20-15-03");
        using var index = JsonDocument.Parse(await File.ReadAllTextAsync(file));
        var lost = index.RootElement.GetProperty("lost")[0];
        Assert.That((lost.GetProperty("cause").GetString(), lost.GetProperty("photos").GetInt64(),
            lost.GetProperty("at").GetString()), Is.EqualTo(("network", 3L, "2026-12-31T18:15:03Z")));

        var before = index.Deserialize<Dictionary<string, JsonElement>>()!;
        before.Remove("lost");
        await File.WriteAllTextAsync(file, JsonSerializer.Serialize(before));
        Assert.That(KeptEvent.Read(Path.Combine(folder, "agents"))?.Lost, Is.Empty);

        Assert.That(DiskFault.FindCause(DiskFault.MakeFull()), Is.EqualTo(LossCause.DiskFull));
    }

    /// <summary>A disk that hangs holds up no look: what doesn't fit in the queue is let go, and said once.</summary>
    [Test]
    public async Task ADiskThatHangs_HoldsUpNoLook()
    {
        using var isOver = new ManualResetEventSlim();
        var hangs = new TaskCompletionSource();
        await using var kept = Open();
        // The worker hangs in the line it says, as it would in a write.
        kept.Say = _ =>
        {
            hangs.SetResult();
            isOver.Wait(TimeSpan.FromSeconds(30));
        };
        await File.WriteAllTextAsync(Path.Combine(_person, "Documents"), "");
        _ = kept.KeepAsync(Event(Began), Photo(1));
        await hangs.Task.WaitAsync(TimeSpan.FromSeconds(10));

        var adding = Task.Run(() =>
        {
            for (var number = 2; number < 200; number++) _ = kept.KeepAsync(Event(Began), Photo(number));
        });

        Assert.That(await Task.WhenAny(adding, Task.Delay(TimeSpan.FromSeconds(10))), Is.SameAs(adding));
        Assert.That(await kept.KeepAsync(Event(Began), Photo(200)), Is.EqualTo(LossCause.DiskSlow));
        isOver.Set();
    }

    /// <summary>
    /// Five minutes of a photo every half second, given in packets of six, are all kept in one folder. Each packet is
    /// on the disk well before the next one would come.
    /// </summary>
    [Test]
    public async Task FiveMinutesOfFastPhotos_AreAllKept()
    {
        const int packets = 100;
        var jpeg = new byte[600_000];
        var slowest = TimeSpan.Zero;
        await using (var kept = Open())
        {
            for (var packet = 1; packet <= packets; packet++)
            {
                var began = Stopwatch.GetTimestamp();
                for (var one = 5; one >= 0; one--) _ = kept.KeepAsync(Event(Began), Photo(packet * 6 - one, jpeg));
                kept.NoteRead(new WatchPhotoRead(Photo(packet * 6), WatchPhotoStage.Action, null, "sits", 1));
                while (CountPhotos() < packet * 6 && Stopwatch.GetElapsedTime(began) < TimeSpan.FromSeconds(3))
                    await Task.Delay(1);
                var took = Stopwatch.GetElapsedTime(began);
                slowest = took > slowest ? took : slowest;
            }
        }

        await TestContext.Out.WriteLineAsync($"The slowest packet took {slowest.TotalMilliseconds:0} ms.");
        Assert.Multiple(() =>
        {
            Assert.That(slowest, Is.LessThan(TimeSpan.FromSeconds(3)));
            Assert.That(NamesIn(Path.Combine(Root, "2026-12-31")), Is.EqualTo(new[] { "20-15-03" }));
            Assert.That(CountPhotos(), Is.EqualTo(packets * 6));
            Assert.That(_said, Is.Empty);
        });

        int CountPhotos() => Directory.Exists(Root)
            ? Directory.EnumerateFiles(Root, "photo-*.jpg", SearchOption.AllDirectories).Count()
            : 0;
    }

    /// <summary>The start's line says where, how long and how much, and nothing is made for it.</summary>
    [TestCase(7, "7 days")]
    [TestCase(1, "1 day")]
    public async Task TheStartSaysWhere_AndMakesNoFolder(int days, string said)
    {
        await using var kept = Open(days: days);

        const string whose = "Photos I look at while I watch, and photos you ask for,";
        Assert.That(kept.Describe(), Is.EqualTo($"{whose} are kept in {Root}, for {said} and up to 20 GB."));
        Assert.That(Directory.Exists(Root), Is.False);
    }

    private KeptPhotos Open(string folder = "", int days = 7)
    {
        var options = new KeptPhotosOptions
        {
            Folder = folder,
            Days = days
        };
        return new KeptPhotos(options, _person, ("looker", "manager"), new TwoHoursAhead(Began))
        {
            Say = _said.Add,
            FindLog = () => _log
        };
    }

    /// <summary>Which photos of the event at this time were asked for, as its index has them.</summary>
    private bool[] AskedForIn(string time)
    {
        using var index = JsonDocument.Parse(File.ReadAllText(IndexOf(time)));
        return [.. index.RootElement.GetProperty("photos").EnumerateArray()
            .Select(photo => photo.GetProperty("askedFor").GetBoolean())];
    }

    private string IndexOf(string time) =>
        Path.Combine(Root, "2026-12-31", time, "agents", "what-it-saw.json");

    private static PhotoEvent Event(DateTimeOffset at, NoticingSensors by = NoticingSensors.MotionSensor) =>
        new(at, by);

    private static EyePhoto Photo(long number, params byte[] jpeg) => new(jpeg, "")
    {
        CaptureSequence = number,
        TakenAt = Began.AddSeconds(number)
    };

    private static PhotoScene Scene(long number, bool isMaybe, string words) => new(number,
        Began.AddSeconds(number), isMaybe, $$"""{"new":"{{words}}"}""", words, $"model {words}", $"person {words}");

    private static string[] NamesIn(string folder) =>
        [.. new DirectoryInfo(folder).GetFileSystemInfos().Select(one => one.Name).Order(StringComparer.Ordinal)];

    [SupportedOSPlatform("windows")]
    private static void LetEverybodyIn(DirectoryInfo folder)
    {
        var rights = folder.GetAccessControl();
        rights.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid, null),
            FileSystemRights.ReadAndExecute, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
            PropagationFlags.None, AccessControlType.Allow));
        folder.SetAccessControl(rights);
    }

    /// <summary>Everybody these rights let in, inherited or not.</summary>
    [SupportedOSPlatform("windows")]
    private static IEnumerable<string> AllowedIn(FileSystemSecurity rights) =>
        rights.GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier))
            .Cast<FileSystemAccessRule>().Where(rule => rule.AccessControlType is AccessControlType.Allow)
            .Select(rule => rule.IdentityReference.Value).ToList();

    [SupportedOSPlatform("windows")]
    private static string[] ThePersonAndWindows() =>
    [
        WindowsIdentity.GetCurrent().User!.Value,
        new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null).Value,
        new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null).Value
    ];

    /// <summary>A log that keeps its lines, with the words of an exception given with one.</summary>
    private sealed class KeptLines : ILogger
    {
        public ConcurrentQueue<string> Lines { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Lines.Enqueue($"{formatter(state, exception)}{exception}");
    }
}
