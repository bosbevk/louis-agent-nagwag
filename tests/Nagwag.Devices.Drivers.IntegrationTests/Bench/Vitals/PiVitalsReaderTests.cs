namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Vitals;

/// <summary>
/// The Pi's vitals are read from the kernel's files, here a small copy of them in a temporary folder. What can't be
/// read is left empty, so it never looks like a cool Pi or a full memory.
/// </summary>
[Category("Integration")]
public sealed class PiVitalsReaderTests
{
    private const string Runner = "Nagwag.Devices.Drivers.IntegrationTests";
    private const string Service = "Nagwag.Devices.Service";
    private const string StandIn = "Nagwag.Devices.Drivers.ScriptedRpicamStill";

    private const string MemoryFile = "proc/meminfo";
    private const string CountersFile = "proc/vmstat";
    private const string PressureFile = "proc/pressure/memory";

    private string _root = "";

    /// <summary>A copy of the Pi's files, all of them there, whose processor isn't the first thermal zone.</summary>
    [SetUp]
    public void MakeTheRoot()
    {
        _root = Directory.CreateTempSubdirectory("nagwag-vitals-").FullName;
        WriteZone(0, "gpu-thermal", "99000\n");
        WriteZone(1, "cpu-thermal", "48312\n");
        Write(MemoryFile, "MemTotal:         437556 kB\nMemAvailable:     201344 kB\nSwapFree:         102396 kB\n");
        WriteCounters(pagesSwappedOut: 70, kills: 2);
        WritePressure(some: 5000, full: 3000);
    }

    /// <summary>The copy goes once the test is done.</summary>
    [TearDown]
    public void RemoveTheRoot() => Directory.Delete(_root, recursive: true);

    /// <summary>With every file there every reading has its number, and nothing else is given.</summary>
    [Test]
    public void AFullTree_GivesEveryReading()
    {
        var reader = ReaderOfTheRoot();
        reader.ReadMemory();
        WriteCounters(pagesSwappedOut: 75, kills: 3);
        WritePressure(some: 5400, full: 3150);

        Assert.Multiple(() =>
        {
            Assert.That(reader.ReadTemperature(), Is.EqualTo(48312m));
            Assert.That(reader.ReadMemory().Select(reading => (reading.Name, reading.Unit, reading.Value)),
                Is.EqualTo(new (string, string, decimal?)[]
                {
                    ("MemAvailable", "kB", 201344), ("SwapFree", "kB", 102396), ("pswpout", "pages", 5),
                    ("oom_kill", "count", 1), ("memory pressure some", "microseconds", 400),
                    ("memory pressure full", "microseconds", 150)
                }));
        });
    }

    /// <summary>
    /// The Pi's kernel may leave memory pressure switched off. Its two readings are then empty, and the others stay.
    /// </summary>
    [Test]
    public void WithoutPressure_TheOtherReadingsStay()
    {
        Directory.Delete(PathOf("proc/pressure"), recursive: true);
        var reader = ReaderOfTheRoot();
        reader.ReadMemory();
        WriteCounters(pagesSwappedOut: 75, kills: 3);

        Assert.That(reader.ReadMemory().Select(reading => (reading.Name, reading.Value)),
            Is.EqualTo(new (string, decimal?)[]
            {
                ("MemAvailable", 201344), ("SwapFree", 102396), ("pswpout", 5), ("oom_kill", 1),
                ("memory pressure some", null), ("memory pressure full", null)
            }));
    }

    /// <summary>
    /// The processor's zone is known by its type, wherever the kernel put it, and given in millidegrees.
    /// </summary>
    [Test]
    public void TheTemperature_IsOfTheProcessorsZone_NeverOfTheFirst()
    {
        WriteZone(0, "cpu-thermal", "51540\n");
        WriteZone(1, "gpu-thermal", "99000\n");
        decimal? first = ReaderOfTheRoot().ReadTemperature();

        WriteZone(0, "gpu-thermal", "99000\n");
        WriteZone(1, "cpu-thermal", "48312\n");
        decimal? second = ReaderOfTheRoot().ReadTemperature();

        Assert.That((first, second), Is.EqualTo(((decimal?)51540m, (decimal?)48312m)));
    }

    /// <summary>A temperature that isn't there, or isn't a number, is none and never 0.</summary>
    [TestCase(null)]
    [TestCase("")]
    [TestCase("hot\n")]
    public void AnUnreadableTemperature_IsNone(string? text)
    {
        var reader = ReaderOfTheRoot();
        Assert.That(reader.ReadTemperature(), Is.EqualTo(48312m), "read while its file is whole");

        if (text is null) File.Delete(PathOf("sys/class/thermal/thermal_zone1/temp"));
        else WriteZone(1, "cpu-thermal", text);

        Assert.That(reader.ReadTemperature(), Is.Null);
    }

    /// <summary>On a machine with none of these files every reading is there, and empty.</summary>
    [Test]
    public void WithoutItsFiles_EveryReadingIsEmpty()
    {
        Directory.Delete(PathOf("proc"), recursive: true);
        Directory.Delete(PathOf("sys"), recursive: true);
        var reader = ReaderOfTheRoot();

        Assert.Multiple(() =>
        {
            Assert.That(reader.ReadTemperature(), Is.Null);
            Assert.That(reader.ReadMemory().Select(reading => (reading.Name, reading.Value)),
                Is.EqualTo(new (string, decimal?)[]
                {
                    ("MemAvailable", null), ("SwapFree", null), ("pswpout", null), ("oom_kill", null),
                    ("memory pressure some", null), ("memory pressure full", null)
                }));
        });
    }

    /// <summary>
    /// The kernel counts since it started, so a counter is given as what it grew by. A time it can't be read is left
    /// empty, and the next one still holds all that came in between.
    /// </summary>
    [Test]
    public void ACounter_IsWhatItGrewBySinceItWasLastRead()
    {
        var reader = ReaderOfTheRoot();
        var given = new List<decimal?> { SwappedOut(reader) };

        WriteCounters(pagesSwappedOut: 90, kills: 2);
        given.Add(SwappedOut(reader));
        File.Delete(PathOf(CountersFile));
        given.Add(SwappedOut(reader));
        WriteCounters(pagesSwappedOut: 97, kills: 2);
        given.Add(SwappedOut(reader));

        Assert.That(given, Is.EqualTo(new decimal?[] { null, 20, null, 7 }));
    }

    /// <summary>
    /// The kernel cuts a process's name to 15 characters, which the runner, the service and the still utility's
    /// stand-in share. So a program is known by the file it runs, and the stand-in is never taken for the service.
    /// </summary>
    [Test]
    [Platform("Linux", Reason = "It needs a symbolic link, which Windows lets only an administrator make.")]
    public void AWatchedProcess_IsFoundByItsExe_NeverByItsComm()
    {
        WriteProcess(101, Runner, memory: 80000);
        WriteProcess(202, Service, memory: 90000);
        WriteProcess(303, StandIn, memory: 10000);

        var ofPrograms = ReaderOfTheRoot().ReadMemory().Where(reading => reading.Program is not null);

        Assert.That(ofPrograms.Select(reading => (reading.Name, reading.Unit, reading.Value)),
            Is.EquivalentTo(new (string, string, decimal?)[]
            {
                ($"{Runner} VmRSS", "kB", 80000), ($"{Runner} VmHWM", "kB", 80001),
                ($"{Runner} RssAnon", "kB", 80002), ($"{Runner} RssFile", "kB", 80003),
                ($"{Service} VmRSS", "kB", 90000), ($"{Service} VmHWM", "kB", 90001),
                ($"{Service} RssAnon", "kB", 90002), ($"{Service} RssFile", "kB", 90003)
            }));
    }

    /// <summary>A reader of this test's copy, which watches the runner and the service.</summary>
    private PiVitalsReader ReaderOfTheRoot() => new(_root, [Runner, Service]);

    /// <summary>The pages this reading says were swapped out.</summary>
    private static decimal? SwappedOut(PiVitalsReader reader) =>
        reader.ReadMemory().SingleOrDefault(reading => reading.Instrument == VitalsInstrument.PagesSwappedOut)?.Value;

    /// <summary>Writes a thermal zone's type and temperature.</summary>
    private void WriteZone(int number, string type, string temperature)
    {
        Write($"sys/class/thermal/thermal_zone{number}/type", $"{type}\n");
        Write($"sys/class/thermal/thermal_zone{number}/temp", temperature);
    }

    /// <summary>Writes the kernel's counters, the two that are read among others.</summary>
    private void WriteCounters(int pagesSwappedOut, int kills) =>
        Write(CountersFile, $"pswpin 12\npswpout {pagesSwappedOut}\npgfault 4021\noom_kill {kills}\n");

    /// <summary>Writes how long tasks waited for memory, beside averages that all differ from it.</summary>
    private void WritePressure(int some, int full) =>
        Write(PressureFile,
            $"""
             some avg10=1.10 avg60=2.20 avg300=3.30 total={some}
             full avg10=0.40 avg60=0.50 avg300=0.60 total={full}

             """);

    /// <summary>Writes a process that runs this program, each of its four numbers one more than the last.</summary>
    private void WriteProcess(int id, string program, int memory)
    {
        Write($"bin/{program}", "");
        Write($"proc/{id}/comm", "Nagwag.Devices.\n");
        Write($"proc/{id}/status",
            $"""
             Name:	Nagwag.Devices.
             VmHWM:	   {memory + 1} kB
             VmRSS:	   {memory} kB
             RssAnon:	   {memory + 2} kB
             RssFile:	   {memory + 3} kB

             """);
        File.CreateSymbolicLink(PathOf($"proc/{id}/exe"), PathOf($"bin/{program}"));
    }

    /// <summary>Writes a file of the copy, and the folders above it.</summary>
    private void Write(string file, string text)
    {
        string path = PathOf(file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    /// <summary>Where a file of the copy is.</summary>
    private string PathOf(string file) => Path.Combine(_root, file);
}
