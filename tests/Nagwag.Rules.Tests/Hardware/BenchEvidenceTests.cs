namespace Nagwag.Rules.Tests.Hardware;

/// <summary>
/// Keeps every bench run folder under hardware/ in the layout the bench skill sets. Each rule is proved on a planted
/// tree that holds one good run beside the defective one, so the expected list names only the defect.
/// </summary>
public sealed class BenchEvidenceTests
{
    private const string Bench = "hardware/eye/bench/";
    private const string Good = "2026-12-21-pir-radar-live";
    private const string Photo = "photos/c1_20261221T103005Z.jpg";

    private const string GoodReadme = """
                                      # Bench run
                                      ## Unit
                                      The unit.
                                      ## Instruments
                                      None.
                                      ## Cases
                                      | Case | Stimulus | Expected | Observed | Evidence | Verdict |
                                      | --- | --- | --- | --- | --- | --- |
                                      | C1 | wave | a trigger | a trigger | `photos/c1_20261221T103005Z.jpg` | Passed |
                                      | C2 | cover | dark | withheld, ir-blocked | withheld | Inconclusive |
                                      | C3 | soak | a day | not done | none | Not run |
                                      ## Not measured
                                      Everything else.
                                      """;

    private string _base = "";

    /// <summary>Chooses the folder a test may plant its tree in, with one good run in it.</summary>
    [SetUp]
    public void MakeTheBase()
    {
        _base = TemporaryFolder.Make();
        PlantRun(Good);
    }

    /// <summary>Takes the planted tree away.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>Every run filed under hardware/ keeps the layout.</summary>
    [Test]
    public void EveryRunInTheRepository_KeepsTheLayout() =>
        Assert.That(BenchEvidenceRules.Find(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>The repository holds runs, so the rule is not passing over an empty tree.</summary>
    [Test]
    public void TheRepository_StillHoldsBenchRuns() =>
        Assert.That(
            Directory.EnumerateDirectories(Path.Combine(RepositoryFiles.FindRoot(), "hardware/eye/bench")),
            Is.Not.Empty);

    /// <summary>A good run, with its index beside it and a measurements file, passes.</summary>
    [Test]
    public void AGoodRunWithAnIndexAndMeasurements_Passes()
    {
        File.WriteAllText(Path.Combine(_base, Bench, "README.md"), "index");
        WriteTo(Good, "measurements.csv",
            $"{BenchEvidenceRules.MeasurementsHeader}\nc1,1,2026-12-21T10:30:05Z,pir,s,3,4,1,Passed\n");
        WriteTo(Good, "logs/service.log.gz", "x");
        File.AppendAllText(Path.Combine(_base, Bench, Good, "README.md"), "\n`logs/service.log.gz`");

        Assert.That(BenchEvidenceRules.Find(_base), Is.Empty);
    }

    /// <summary>A run folder not named for a real date and a lowercase slug is named by its path.</summary>
    [TestCase("pir-radar-live")]
    [TestCase("2026-13-40-pir-radar-live")]
    [TestCase("2026-12-21")]
    [TestCase("2026-12-21-Pir")]
    [TestCase("2026-12-21-pir radar")]
    public void ARunFolderWithABadName_IsNamed(string name)
    {
        PlantRun(name);

        Assert.That(BenchEvidenceRules.Find(_base), Is.EqualTo(new[] { $"{Bench}{name}: not named yyyy-MM-dd-slug" }));
    }

    /// <summary>A run with no README, or no twin-differences file, is named.</summary>
    [TestCase("README.md")]
    [TestCase("twin-differences.md")]
    public void ARunMissingARequiredFile_IsNamed(string file)
    {
        PlantRun("2026-12-22-bad");
        File.Delete(Path.Combine(_base, Bench, "2026-12-22-bad", file));

        Assert.That(
            BenchEvidenceRules.Find(_base),
            Is.EqualTo(new[] { $"{Bench}2026-12-22-bad/{file}: missing" }));
    }

    /// <summary>A README without one of the four headings is named with the heading.</summary>
    [TestCase("Unit")]
    [TestCase("Instruments")]
    [TestCase("Cases")]
    [TestCase("Not measured")]
    public void AReadmeMissingAHeading_IsNamed(string heading)
    {
        PlantRun("2026-12-22-bad", GoodReadme.Replace($"## {heading}", $"### {heading}"));

        Assert.That(
            BenchEvidenceRules.Find(_base).Where(f => f.Contains("missing heading")),
            Is.EqualTo(new[] { $"{Bench}2026-12-22-bad/README.md: missing heading {heading}" }));
    }

    /// <summary>A verdict that is not exactly one of the four words is named.</summary>
    [TestCase("passed")]
    [TestCase("Pass")]
    [TestCase("Passed.")]
    [TestCase("Not Run")]
    [TestCase("")]
    public void AVerdictThatIsNotOneOfTheFour_IsNamed(string verdict)
    {
        PlantRun("2026-12-22-bad",
            GoodReadme.Replace("| C3 | soak | a day | not done | none | Not run |",
                $"| C3 | soak | a day | not done | none | {verdict} |"));

        Assert.That(
            BenchEvidenceRules.Find(_base),
            Is.EqualTo(new[]
            {
                $"{Bench}2026-12-22-bad/README.md: case C3 verdict '{verdict}' is not one of the four"
            }));
    }

    /// <summary>A Passed row with no evidence file, or one that is not there, is named.</summary>
    [Test]
    public void APassedRowWithoutItsEvidence_IsNamed()
    {
        string noEvidence = GoodReadme.Replace($"`{Photo}`", "seen by eye");
        string missing = GoodReadme.Replace($"`{Photo}`", $"`{Photo}` `photos/gone.jpg`");
        PlantRun("2026-12-22-none", noEvidence);
        PlantRun("2026-12-22-gone", missing);

        Assert.That(
            BenchEvidenceRules.Find(_base).Where(f => f.Contains("case C1")),
            Is.EqualTo(new[]
            {
                $"{Bench}2026-12-22-gone/README.md: case C1 evidence photos/gone.jpg does not exist",
                $"{Bench}2026-12-22-none/README.md: case C1 is Passed with no evidence file"
            }));
    }

    /// <summary>A photo the README never names, and a file it names that is not there, are both named.</summary>
    [Test]
    public void AnUnnamedPhotoAndAMissingNamedFile_AreNamed()
    {
        PlantRun("2026-12-22-extra");
        WriteTo("2026-12-22-extra", "photos/other.jpg", "x");
        PlantRun("2026-12-22-gone", GoodReadme + "\n`logs/run.log` `logs/x.txt`");

        Assert.That(
            BenchEvidenceRules.Find(_base),
            Is.EqualTo(new[]
            {
                $"{Bench}2026-12-22-extra/README.md: does not name photos/other.jpg",
                $"{Bench}2026-12-22-gone/README.md: names logs/run.log, which does not exist",
                $"{Bench}2026-12-22-gone/README.md: names logs/x.txt, which does not exist"
            }));
    }

    /// <summary>A wrong file kind, a space or audio is named, each by its own reason.</summary>
    [Test]
    public void ABadFileKindNameOrAudio_IsNamed()
    {
        PlantRun("2026-12-22-bad");
        foreach (string name in new[] { "photos/notes.docx", "photos/a b.jpg", "photos/Clip.MP3", "logs/room.wav" })
            WriteTo("2026-12-22-bad", name, "x");

        Assert.That(
            BenchEvidenceRules.Find(_base).Where(f => !f.Contains("does not name")),
            Is.EqualTo(new[]
            {
                $"{Bench}2026-12-22-bad/logs/room.wav: audio is never committed",
                $"{Bench}2026-12-22-bad/photos/Clip.MP3: audio is never committed",
                $"{Bench}2026-12-22-bad/photos/a b.jpg: name has a space",
                $"{Bench}2026-12-22-bad/photos/notes.docx: extension .docx is not allowed"
            }));
    }

    /// <summary>A run keeps a text file among its logs.</summary>
    [Test]
    public void ARunsTextFile_Passes()
    {
        PlantRun("2026-12-22-text", GoodReadme + "\n`logs/show.txt`");
        WriteTo("2026-12-22-text", "logs/show.txt", "x");

        Assert.That(BenchEvidenceRules.Find(_base), Is.Empty);
    }

    /// <summary>Git takes a run's own logs, since each line that lets them in stands after the one it undoes.</summary>
    [Test]
    public void TheIgnoreList_LetsARunsLogsThrough()
    {
        string[] lines = File.ReadAllLines(Path.Combine(RepositoryFiles.FindRoot(), ".gitignore"));

        Assert.Multiple(() =>
        {
            Assert.That(Array.IndexOf(lines, "!hardware/*/bench/**/logs/"),
                Is.GreaterThan(Array.IndexOf(lines, "logs/")), "A run's logs folder.");
            Assert.That(Array.IndexOf(lines, "!hardware/*/bench/**/*.log"),
                Is.GreaterThan(Array.IndexOf(lines, "*.log")), "A run's log files.");
        });
    }

    /// <summary>The camera's own names, capitals and all, pass.</summary>
    [Test]
    public void ACameraNameWithCapitals_Passes()
    {
        string camera = "photos/2026-12-20_21-00-32_BOTH.jpg";
        PlantRun("2026-12-22-camera", GoodReadme + $"\n`{camera}`");
        WriteTo("2026-12-22-camera", camera, "x");

        Assert.That(BenchEvidenceRules.Find(_base), Is.Empty);
    }

    /// <summary>A file of exactly 5 MB passes and one byte more is named.</summary>
    [Test]
    public void AFileOverFiveMegabytes_IsNamedAndExactlyFiveIsNot()
    {
        PlantRun("2026-12-22-edge");
        Directory.CreateDirectory(Path.Combine(_base, Bench, "2026-12-22-edge/logs"));
        File.WriteAllBytes(Path.Combine(_base, Bench, "2026-12-22-edge/logs/five.log"),
            new byte[BenchEvidenceRules.MaxBytes]);
        File.AppendAllText(Path.Combine(_base, Bench, "2026-12-22-edge/README.md"), "\n`logs/five.log` `logs/six.log`");
        File.WriteAllBytes(Path.Combine(_base, Bench, "2026-12-22-edge/logs/six.log"),
            new byte[BenchEvidenceRules.MaxBytes + 1]);

        Assert.That(BenchEvidenceRules.Find(_base),
            Is.EqualTo(new[] { $"{Bench}2026-12-22-edge/logs/six.log: over 5 MB" }));
    }

    /// <summary>A measurements file with another header, or a utc without Z, is named.</summary>
    [Test]
    public void ABadMeasurementsFile_IsNamed()
    {
        string row = "c1,1,2026-12-21T10:30:05Z,pir,s,3,4,1,Passed";
        PlantRun("2026-12-22-header");
        WriteTo("2026-12-22-header", "measurements.csv", $"case_id,repeat,utc\n{row}\n");
        PlantRun("2026-12-22-zone");
        WriteTo("2026-12-22-zone", "measurements.csv",
            $"{BenchEvidenceRules.MeasurementsHeader}\n{row}\nc1,2,2026-12-21T12:30:05+02:00,pir,s,3,4,1,Passed\n");

        Assert.That(
            BenchEvidenceRules.Find(_base),
            Is.EqualTo(new[]
            {
                $"{Bench}2026-12-22-header/measurements.csv: header is not {BenchEvidenceRules.MeasurementsHeader}",
                $"{Bench}2026-12-22-zone/measurements.csv: row 3 utc does not end in Z"
            }));
    }

    /// <summary>Plants a run that keeps every rule, with this README unless another is given.</summary>
    private void PlantRun(string name, string? readme = null)
    {
        WriteTo(name, "README.md", readme ?? GoodReadme);
        WriteTo(name, "twin-differences.md", "none found");
        WriteTo(name, Photo, "x");
    }

    /// <summary>Writes a small file inside a planted run, making its folders.</summary>
    private void WriteTo(string run, string path, string text)
    {
        string file = Path.Combine(_base, Bench, run, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }
}
