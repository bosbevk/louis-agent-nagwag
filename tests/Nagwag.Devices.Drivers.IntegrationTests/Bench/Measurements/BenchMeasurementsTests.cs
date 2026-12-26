using System.Collections.Concurrent;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Measurements;

/// <summary>
/// A bench run's readings all land in its one file, each a whole line, whoever writes at the same moment. What can't be
/// kept there reaches its caller, and never lands anywhere else.
/// </summary>
[Category("Integration")]
public sealed class BenchMeasurementsTests
{
    /// <summary>The variable that names the run's folder.</summary>
    private const string FolderVariable = "NAGWAG_BENCH_OUT";

    /// <summary>What a disk with no room left tells its caller.</summary>
    private const string DiskIsFull = "the disk is full";

    /// <summary>How long a step that should end may take on a slow machine.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>How long a second row is watched to see that it stays out.</summary>
    private static readonly TimeSpan Watched = TimeSpan.FromSeconds(1);

    /// <summary>How long a held write waits when nobody lets it go, far past every other wait here.</summary>
    private static readonly TimeSpan HeldAtMost = TimeSpan.FromSeconds(60);

    /// <summary>Half past ten in the morning in UTC, told in South African time.</summary>
    private static readonly DateTimeOffset ReadAt = new(2026, 12, 21, 12, 30, 5, TimeSpan.FromHours(2));

    private readonly Dictionary<string, string?> _environment = [];
    private readonly ConcurrentQueue<(string File, FileMode Mode, string Text)> _writes = [];
    private string _folder = "";

    /// <summary>An empty folder for the run, named by its variable, and nothing written yet.</summary>
    [SetUp]
    public void MakeTheFolder()
    {
        _folder = Directory.CreateTempSubdirectory("nagwag-measurements-").FullName;
        _environment.Clear();
        _environment[FolderVariable] = _folder;
        _writes.Clear();
    }

    /// <summary>The folder goes once the test is done, with what it holds.</summary>
    [TearDown]
    public void RemoveTheFolder() => Directory.Delete(_folder, recursive: true);

    /// <summary>While one row is being written a second one waits, and only the first brings the header.</summary>
    [Test]
    public async Task TwoRows_AreNeverWrittenAtOnce_AndTheHeaderOnce()
    {
        var firstIsIn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondIsIn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var letGo = new ManualResetEventSlim();
        var writer = WriterThat((file, mode, text) =>
        {
            Record(file, mode, text);
            if (!firstIsIn.TrySetResult())
            {
                secondIsIn.TrySetResult();
                return;
            }

            letGo.Wait(HeldAtMost);
        });

        var first = AppendOnItsOwnThread(writer, Reading(1));
        var second = Task.CompletedTask;
        try
        {
            await AssertItEndsAsync(firstIsIn.Task, "the first row reaches the file");
            second = AppendOnItsOwnThread(writer, Reading(2));
            await Task.WhenAny(secondIsIn.Task, Task.Delay(Watched));

            Assert.That(secondIsIn.Task.IsCompleted, Is.False, "the second row was written beside the first");
        }
        finally
        {
            letGo.Set();
            await AssertItEndsAsync(Task.WhenAll(first, second), "both rows are written");
        }

        Assert.That(_writes, Is.EqualTo(new[]
        {
            (RunFile, FileMode.CreateNew, $"{BenchMeasurements.Header}\n{Reading(1).WriteAsLine()}"),
            (RunFile, FileMode.Append, Reading(2).WriteAsLine())
        }));
    }

    /// <summary>On a real disk three writers at once lose no row and break none.</summary>
    [Test]
    public async Task ManyRowsFromThreeProducers_AllLandWhole()
    {
        const int rowsEach = 500;
        string[] producers = ["a", "b", "c"];
        var writer = WriterThat(BenchMeasurements.WriteToDisk);

        await AssertItEndsAsync(Task.WhenAll(producers.Select(producer => RunOnItsOwnThread(() =>
        {
            for (int number = 0; number < rowsEach; number++)
                writer.Append(Reading(number) with { CaseId = producer });
        }))), "every row is written", TimeSpan.FromSeconds(60));

        Assert.That(File.Exists(RunFile), "the run's file is there");
        string[] lines = await File.ReadAllLinesAsync(RunFile);
        var rows = lines.Skip(1).Select(line => line.Split(',')).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(lines[0], Is.EqualTo(BenchMeasurements.Header));
            Assert.That(rows, Has.Count.EqualTo(producers.Length * rowsEach));
            Assert.That(rows.Where(row => row.Length != 9), Is.Empty, "rows without nine cells");
            Assert.That(rows.Where(row => !row[2].EndsWith('Z')), Is.Empty, "rows whose time isn't in UTC");
            Assert.That(rows.Select(row => (row[0], row[1])), Is.Unique);
        });
    }

    /// <summary>
    /// A file that was there before the run is another run's, so this run's rows are refused to the end, and that file
    /// is left as it was.
    /// </summary>
    [Test]
    public void AFileAlreadyThere_IsRefusedForTheRun()
    {
        const string planted = "another run's readings\n";
        File.WriteAllText(RunFile, planted);
        var writer = WriterThat(BenchMeasurements.WriteToDisk);
        string refusal = $"{RunFile} was there before";

        AssertRefusedSaying(writer, refusal);
        AssertRefusedSaying(writer, refusal);
        Assert.That(File.ReadAllText(RunFile), Is.EqualTo(planted));

        // Taken away halfway, it would leave a file that looks whole and misses the rows refused so far.
        File.Delete(RunFile);
        AssertRefusedSaying(writer, refusal);
        Assert.That(File.Exists(RunFile), Is.False);
    }

    /// <summary>
    /// A write that fails reaches whoever asked for it, and ends the run's rows: the next one is refused, from any
    /// thread, and never reaches the disk.
    /// </summary>
    [TestCase(1)]
    [TestCase(2)]
    public async Task AFailedWrite_ReachesItsCaller_AndEndsTheRunsRows(int failing)
    {
        int asked = 0;
        var writer = WriterThat((_, _, _) =>
        {
            if (++asked == failing) throw new IOException(DiskIsFull);
        });
        for (int number = 1; number < failing; number++) writer.Append(Reading(number));

        AssertRefusedSaying(writer, DiskIsFull);

        // From another thread, since the one that failed could walk back into a lock it still held.
        var next = AppendOnItsOwnThread(writer, Reading(failing + 1));
        await AssertItEndsAsync(Task.WhenAny(next), "the next row is answered");
        Assert.Multiple(() =>
        {
            Assert.That(next.Exception?.InnerException,
                Is.TypeOf<IOException>().With.Message.Contains($"couldn't be written to {RunFile}"));
            Assert.That(asked, Is.EqualTo(failing), "writes the disk was asked for");
        });
    }

    /// <summary>
    /// A row the disk cut short is the last thing in the file, so no later row is glued onto it: a cut after one
    /// character would leave a line of nine cells that looks whole.
    /// </summary>
    [Test]
    public void ATornRow_IsTheLastThingInItsFile([Values] bool onlyTheLineEndIsLost)
    {
        string torn = Reading(2).WriteAsLine()[..(onlyTheLineEndIsLost ? ^1 : 1)];
        int asked = 0;
        var writer = WriterThat((file, mode, text) =>
        {
            bool isCut = ++asked == 2;
            BenchMeasurements.WriteToDisk(file, mode, isCut ? torn : text);
            if (isCut) throw new IOException(DiskIsFull);
        });
        writer.Append(Reading(1));
        string whole = File.ReadAllText(RunFile);

        Assert.That(() => writer.Append(Reading(2)), Throws.TypeOf<IOException>());

        Assert.Multiple(() =>
        {
            AssertRefusedSaying(writer, $"couldn't be written to {RunFile}");
            Assert.That(File.ReadAllText(RunFile), Is.EqualTo($"{whole}{torn}"));
        });
    }

    /// <summary>A name that would split its row, or its line, is refused whole.</summary>
    [TestCase("a,b")]
    [TestCase("a\nb")]
    [TestCase("a\rb")]
    public void ACellWithACommaOrALineBreak_IsRefused(string text)
    {
        var writer = WriterThat(Record);
        var inTheCase = Reading(1) with { CaseId = text };
        var inTheInstrument = Reading(1) with { Instrument = text };
        var inTheUnit = Reading(1) with { Unit = text };

        Assert.Multiple(() =>
        {
            AssertRefused(writer, inTheCase);
            AssertRefused(writer, inTheInstrument);
            AssertRefused(writer, inTheUnit);
            Assert.That(_writes, Is.Empty);
        });
    }

    /// <summary>A number has its point whatever language the machine speaks, and stands under its own column.</summary>
    [Test]
    [SetCulture("de-DE")]
    public void ANumber_IsWrittenInvariant_WhateverTheCulture()
    {
        Assert.That($"{51.2m}", Is.EqualTo("51,2"), "the test runs under a language with a comma in its numbers");

        var judged = Reading(7) with
        {
            Expected = 50m,
            Observed = 51.2m,
            Verdict = BenchVerdict.Passed
        };

        Assert.That(LineOf(judged), Is.EqualTo("c1,7,2026-12-21T10:30:05.0000000Z,meter,V,50,51.2,1.2,Passed\n"));
    }

    /// <summary>What wasn't read, or was held to nothing, leaves its cell empty, and the deviation's too.</summary>
    [Test]
    public void AnUnreadValue_IsEmpty_NeverZero()
    {
        var unread = Reading(7) with { Expected = 50m };
        var sample = Reading(7) with { Observed = 51.2m };

        Assert.Multiple(() =>
        {
            Assert.That(LineOf(unread), Is.EqualTo("c1,7,2026-12-21T10:30:05.0000000Z,meter,V,50,,,\n"));
            Assert.That(LineOf(sample), Is.EqualTo("c1,7,2026-12-21T10:30:05.0000000Z,meter,V,,51.2,,\n"));
        });
    }

    /// <summary>Each verdict is written in the word a run's evidence uses for it.</summary>
    [TestCase(BenchVerdict.Passed, "Passed")]
    [TestCase(BenchVerdict.Failed, "Failed")]
    [TestCase(BenchVerdict.Inconclusive, "Inconclusive")]
    [TestCase(BenchVerdict.NotRun, "Not run")]
    public void AVerdict_IsWrittenInItsWord(BenchVerdict verdict, string word)
    {
        var judged = Reading(1) with { Verdict = verdict };

        Assert.That(LineOf(judged), Does.EndWith($",{word}\n"));
    }

    /// <summary>
    /// A folder that isn't named, or isn't there, fails the row, and nothing is written anywhere. It fails that row
    /// alone, since no file was touched.
    /// </summary>
    [TestCase(null)]
    [TestCase("")]
    [TestCase("gone")]
    public void WithoutItsFolder_TheRowFails_AndNothingIsWritten(string? folder)
    {
        _environment[FolderVariable] = folder == "gone" ? Path.Combine(_folder, folder) : folder;
        var writer = WriterThat(Record);

        Assert.That(() => writer.Append(Reading(1)),
            Throws.TypeOf<DirectoryNotFoundException>().With.Message.Contains(FolderVariable));
        Assert.That(_writes, Is.Empty);

        _environment[FolderVariable] = _folder;
        Assert.That(() => writer.Append(Reading(2)), Throws.Nothing);
        Assert.That(_writes.Select(write => write.File), Is.EqualTo(new[] { RunFile }));
    }

    /// <summary>The folder is asked for at the first row, never before, and the run then stays in it.</summary>
    [Test]
    public void TheFolder_IsReadAtTheFirstRow_AndKept()
    {
        _environment.Remove(FolderVariable);
        var writer = WriterThat(Record);

        _environment[FolderVariable] = _folder;
        writer.Append(Reading(1));
        _environment[FolderVariable] = Path.GetTempPath();
        writer.Append(Reading(2));

        Assert.That(_writes.Select(write => write.File), Is.EqualTo(new[] { RunFile, RunFile }));
    }

    /// <summary>The file this test's run writes to.</summary>
    private string RunFile => Path.Combine(_folder, "measurements.csv");

    /// <summary>A writer over this test's environment that puts its texts down this way.</summary>
    private BenchMeasurements WriterThat(Action<string, FileMode, string> writes) =>
        new(_environment.GetValueOrDefault, writes);

    /// <summary>Keeps what a writer would have put on the disk.</summary>
    private void Record(string file, FileMode mode, string text) => _writes.Enqueue((file, mode, text));

    /// <summary>A plain reading, told apart by its number.</summary>
    private static MeasurementRow Reading(int number) => new("c1", number, ReadAt, "meter", "V");

    /// <summary>What a writer puts in the file for this row, once the header is there.</summary>
    private string LineOf(MeasurementRow row)
    {
        var writer = WriterThat(Record);
        writer.Append(Reading(0));
        writer.Append(row);

        return _writes.LastOrDefault().Text;
    }

    /// <summary>A plain row isn't kept, and its caller is told this.</summary>
    private static void AssertRefusedSaying(BenchMeasurements writer, string words) =>
        Assert.That(() => writer.Append(Reading(3)), Throws.TypeOf<IOException>().With.Message.Contains(words));

    /// <summary>The row is refused for a cell the file can't hold.</summary>
    private static void AssertRefused(BenchMeasurements writer, MeasurementRow row) =>
        Assert.That(() => writer.Append(row),
            Throws.ArgumentException.With.Message.Contains("a comma or a line break"));

    /// <summary>Writes a row from a thread that does nothing else, so a row that waits holds up nobody.</summary>
    private static Task AppendOnItsOwnThread(BenchMeasurements writer, MeasurementRow row) =>
        RunOnItsOwnThread(() => writer.Append(row));

    /// <summary>Runs this on a thread of its own.</summary>
    private static Task RunOnItsOwnThread(Action work) => Task.Factory.StartNew(
        work, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

    /// <summary>Waits for work that should end, and fails by its name when it doesn't.</summary>
    private static async Task AssertItEndsAsync(Task work, string what, TimeSpan? within = null)
    {
        await Task.WhenAny(work, Task.Delay(within ?? Patience)).ConfigureAwait(false);

        Assert.That(work.IsCompleted, $"in time, {what}");
        await work.ConfigureAwait(false);
    }
}
