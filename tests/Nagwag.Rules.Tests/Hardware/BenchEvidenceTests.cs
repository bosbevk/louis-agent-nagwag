using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Nagwag.Rules.Tests.Layout;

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

    private const string WriterFile =
        "tests/Nagwag.Devices.Drivers.IntegrationTests/Bench/Measurements/BenchMeasurements.cs";

    private const string UnreadableHeader = "a header in a shape this test can't read";
    private const string VitalsFolder = "tests/Nagwag.Devices.Drivers.IntegrationTests/Bench/Vitals/";

    private const string CaseRow = "c1,1,2026-12-21T10:30:05Z,pir,s,3,4,1,Passed\n";
    private const string VitalsRow = "pi-vitals,0,2026-12-21T10:31:00Z,cpu-thermal readings,count,12,12,0,\n";
    private const string EndRow = "pi-vitals,1,2026-12-21T10:31:02Z,vitals ended,count,12,12,0,\n";
    private const string NoHeatRead = "has pi-vitals rows, and 'vitals ended' says no heat was read";

    private const string Bad = "2026-12-22-bad";
    private const string RadarLabel = "Real radar our driver ran over";
    private const string NoRadar = $"| {RadarLabel} | none |";

    private const string LiveRadar = """
                                     | Real radar our driver ran over | LD2410C |
                                     | LD2410C's own settings | not read by our driver |
                                     | LD2410C's Bluetooth | on |
                                     | Commands our driver sent the LD2410C | none |
                                     | Hi-Link's app during the run | not opened |
                                     | Event flow | none: the runner builds no flow |
                                     """;

    private const string GoodReadme = """
                                      # Bench run
                                      ## Unit
                                      | Field | Value |
                                      | --- | --- |
                                      | Real radar our driver ran over | none |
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

    /// <summary>
    /// A good run, with its index beside it and a measurements file, passes, whether or not it kept the Pi's vitals. It
    /// may have missed some of the heat's readings.
    /// </summary>
    [TestCase(CaseRow)]
    [TestCase($"{VitalsRow}{CaseRow}{EndRow}")]
    [TestCase($"{CaseRow}pi-vitals,2,2026-12-21T10:32:02Z,vitals ended,count,30,24,-6,\n")]
    public void AGoodRunWithAnIndexAndMeasurements_Passes(string rows)
    {
        File.WriteAllText(Path.Combine(_base, Bench, "README.md"), "index");
        WriteTo(Good, "measurements.csv", $"{BenchEvidenceRules.MeasurementsHeader}\n{rows}");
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

    /// <summary>A README that doesn't say which radar ran is named, whether or not it speaks of a radar.</summary>
    [TestCase("| Board | the Pi |")]
    [TestCase("The LD2410C hung on the bench, and our driver ran over it.")]
    [TestCase("| real radar our driver ran over | none |")]
    public void AReadmeWithoutTheRadarRow_IsNamed(string instead)
    {
        PlantRun(Bad, GoodReadme.Replace(NoRadar, instead));

        AssertOnlyBadIsNamed($"row '{RadarLabel}' stands 0 times under Unit, not once");
    }

    /// <summary>The radar row counts only under Unit, and only once.</summary>
    [Test]
    public void ARadarRowTwiceOrElsewhere_IsNamed()
    {
        PlantRun("2026-12-22-elsewhere", GoodReadme.Replace(NoRadar, "The unit.").Replace("None.", NoRadar));
        PlantRun("2026-12-22-twice", GoodReadme.Replace(NoRadar, $"{NoRadar}\n{NoRadar}"));

        Assert.That(
            BenchEvidenceRules.Find(_base),
            Is.EqualTo(new[]
            {
                $"{Bench}2026-12-22-elsewhere/README.md: row '{RadarLabel}' stands 0 times under Unit, not once",
                $"{Bench}2026-12-22-twice/README.md: row '{RadarLabel}' stands 2 times under Unit, not once"
            }));
    }

    /// <summary>The radar row says one of its three words letter for letter, with nothing in a cell after it.</summary>
    [TestCase("None")]
    [TestCase("radar")]
    [TestCase("yes")]
    [TestCase("")]
    [TestCase("LD2410c")]
    [TestCase("none | LD2410C")]
    public void ARadarRowWithAnotherWord_IsNamed(string said)
    {
        PlantRun(Bad, GoodReadme.Replace(NoRadar, $"| {RadarLabel} | {said} |"));

        AssertOnlyBadIsNamed($"row '{RadarLabel}' says '{said}', not 'none' or 'LD2410C' or 'LD2450'");
    }

    /// <summary>A run our driver ran over the LD2410C is named for each of the five rows it leaves out.</summary>
    [TestCase("LD2410C's own settings")]
    [TestCase("LD2410C's Bluetooth")]
    [TestCase("Commands our driver sent the LD2410C")]
    [TestCase("Hi-Link's app during the run")]
    [TestCase("Event flow")]
    public void ALiveRadarRunWithoutOneOfItsRows_IsNamed(string label)
    {
        var kept = LiveRadar.Split('\n').Where(row => !row.StartsWith($"| {label} |"));
        PlantRun(Bad, GoodReadme.Replace(NoRadar, string.Join('\n', kept)));

        AssertOnlyBadIsNamed($"row '{label}' stands 0 times under Unit, not once");
    }

    /// <summary>A run whose row says a condition wasn't kept, or doesn't say how it was, stays named.</summary>
    [TestCase("LD2410C's own settings", "read", "'not read by our driver'")]
    [TestCase("LD2410C's Bluetooth", "off", "'on'")]
    [TestCase("Commands our driver sent the LD2410C", "one", "'none'")]
    [TestCase("Hi-Link's app during the run", "opened", "'not opened' or 'opened: …'")]
    [TestCase("Hi-Link's app during the run", "opened:", "'not opened' or 'opened: …'")]
    [TestCase("Event flow", "pretend", "'pretend: …' or 'none: …'")]
    [TestCase("Event flow", "none:", "'pretend: …' or 'none: …'")]
    [TestCase("Event flow", "real: the board", "'pretend: …' or 'none: …'")]
    public void ALiveRadarRunWithABrokenCondition_IsNamed(string label, string said, string valid)
    {
        PlantRun(Bad, GoodReadme.Replace(NoRadar, SayInLiveRadar(label, said)));

        AssertOnlyBadIsNamed($"row '{label}' says '{said}', not {valid}");
    }

    /// <summary>A run over the LD2410C with all its rows passes, in both forms of the app's and the flow's.</summary>
    [Test]
    public void ALiveRadarRunWithAllItsRows_Passes(
        [Values("not opened", "opened: the gates were set again")]
        string app,
        [Values("pretend: the test sends the board's word", "none: the runner builds no flow")]
        string flow)
    {
        string rows = SayInLiveRadar("Hi-Link's app during the run", app)
            .Replace("none: the runner builds no flow", flow);
        PlantRun("2026-12-22-live", GoodReadme.Replace(NoRadar, rows));

        Assert.That(BenchEvidenceRules.Find(_base), Is.Empty);
    }

    /// <summary>A run by hand, or over the other radar, owes none of the LD2410C's rows.</summary>
    [TestCase($"{NoRadar}\n| Sensors | the LD2410C, read by hand |")]
    [TestCase($"| {RadarLabel} | LD2450 |")]
    public void ARunOurDriverDidntRunOverTheLd2410C_OwesNoMoreRows(string rows)
    {
        PlantRun("2026-12-22-other", GoodReadme.Replace(NoRadar, rows));

        Assert.That(BenchEvidenceRules.Find(_base), Is.Empty);
    }

    /// <summary>A run older than the radar row needs none, but only where it lies, never by its name alone.</summary>
    [TestCase("2026-12-20-camera-ir-and-colour")]
    [TestCase("2026-12-20-pir-radar-baseline")]
    [TestCase("2026-12-22-pi-bracket-and-stand-pla")]
    [TestCase("2026-12-22-pir-holder-pla")]
    public void AnOlderRunsName_IsLetOffOnlyInItsOwnFolder(string name)
    {
        string silent = GoodReadme.Replace(NoRadar, "The unit.");
        PlantRun(name, silent);
        PlantRun($"../../wall-disc/bench/{name}", silent);

        Assert.That(
            BenchEvidenceRules.Find(_base),
            Is.EqualTo(new[]
            {
                $"hardware/wall-disc/bench/{name}/README.md: row '{RadarLabel}' stands 0 times under Unit, not once"
            }));
    }

    /// <summary>A verdict that is not exactly one of the four words is named.</summary>
    [TestCase("passed")]
    [TestCase("Pass")]
    [TestCase("Passed.")]
    [TestCase("Not Run")]
    [TestCase("")]
    public void AVerdictThatIsNotOneOfTheFour_IsNamed(string verdict)
    {
        PlantRun(Bad,
            GoodReadme.Replace("| C3 | soak | a day | not done | none | Not run |",
                $"| C3 | soak | a day | not done | none | {verdict} |"));

        AssertOnlyBadIsNamed($"case C3 verdict '{verdict}' is not one of the four");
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

    /// <summary>Each line that lets a run's logs in stands after the line it undoes.</summary>
    [Test]
    public void TheIgnoreList_LetsARunsLogsThrough()
    {
        string[] lines = File.ReadAllLines(Path.Combine(RepositoryFiles.FindRoot(), ".gitignore"));

        Assert.Multiple(() =>
        {
            Assert.That(Array.IndexOf(lines, "!hardware/*/bench/**/logs/"),
                Is.GreaterThan(Array.LastIndexOf(lines, "logs/")), "A run's logs folder.");
            Assert.That(Array.IndexOf(lines, "!hardware/*/bench/**/*.log"),
                Is.GreaterThan(Array.LastIndexOf(lines, "*.log")), "A run's log files.");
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

    /// <summary>
    /// A row a failed write cut short is named, whether another row was glued onto it, it lost a cell, or it is the
    /// last one and only its line end shows that something is gone. So is a last row that says no heat was ever read.
    /// </summary>
    [TestCase("c1,2,2026-12-21T10:30:06Z,pir,sc1,3,2026-12-21T10:30:07Z,pir,s,3,4,1,Passed\n",
        "row 3 has 13 cells, not 9")]
    [TestCase("c1,2,2026-12-21T10:30:06Z,pir,s,3,4,1\n", "row 3 has 8 cells, not 9")]
    [TestCase("c1,2,2026-12-21T10:30:06Z,pir,s,3,4,1,", "its last row is cut short")]
    [TestCase("pi-vitals,5,2026-12-21T10:35:02Z,vitals ended,count,60\n", "row 3 has 6 cells, not 9")]
    [TestCase("pi-vitals,5,2026-12-21T10:35:02Z,vitals ended,count,60,0,-60,\n", NoHeatRead)]
    [TestCase("pi-vitals,5,2026-12-21T10:35:02Z,vitals ended,count,60,,,\n", NoHeatRead)]
    public void AMeasurementsFileWithABadRow_IsNamed(string bad, string defect)
    {
        PlantRun(Bad);
        WriteTo(Bad, "measurements.csv", $"{BenchEvidenceRules.MeasurementsHeader}\n{CaseRow}{bad}");

        AssertOnlyBadIsNamed(defect, "measurements.csv");
    }

    /// <summary>
    /// A run that began to follow the Pi's vitals and doesn't end by saying they ended is named, whether they stopped
    /// before it or a case's row came after.
    /// </summary>
    [TestCase($"{CaseRow}{VitalsRow}")]
    [TestCase($"{VitalsRow}{EndRow}{CaseRow}")]
    public void ARunWhoseVitalsStoppedEarly_IsNamed(string rows)
    {
        PlantRun(Bad);
        WriteTo(Bad, "measurements.csv", $"{BenchEvidenceRules.MeasurementsHeader}\n{rows}");

        AssertOnlyBadIsNamed("has pi-vitals rows, and its last row isn't 'vitals ended'", "measurements.csv");
    }

    /// <summary>
    /// The sampler files its rows, and names its last one, in the very words this rule looks for. A new name on one
    /// side alone would switch the rule off, or name every good run.
    /// </summary>
    [Test]
    public void TheVitalsSampler_WritesTheNamesTheRuleLooksFor()
    {
        string root = RepositoryFiles.FindRoot();

        Assert.That(
            (ReadConstant(root, $"{VitalsFolder}PiVitalsSampler.cs", "CaseId"),
                ReadWireName(root, $"{VitalsFolder}VitalsInstrument.cs", "Ended")),
            Is.EqualTo((BenchEvidenceRules.VitalsCaseId, BenchEvidenceRules.VitalsEnded)));
    }

    /// <summary>The bench's own writer starts its file with the very line this rule asks for.</summary>
    [Test]
    public void TheBenchWriter_WritesTheEvidenceHeader() =>
        Assert.That(ReadWriterHeader(RepositoryFiles.FindRoot()), Is.EqualTo(BenchEvidenceRules.MeasurementsHeader));

    /// <summary>A writer's header is read only where it is one plain string, and is never guessed.</summary>
    [TestCase("const string Header = \"case,utc\";", "case,utc")]
    [TestCase("const string Header = $\"case,{Time}\";", UnreadableHeader)]
    [TestCase("const string Header = \"case,\" + \"utc\";", UnreadableHeader)]
    [TestCase("const string Header = Columns;", UnreadableHeader)]
    [TestCase("static string Header = \"case,utc\";", UnreadableHeader)]
    [TestCase("static string Header => \"case,utc\";", UnreadableHeader)]
    [TestCase("const string FirstLine = \"case,utc\";", UnreadableHeader)]
    public void AWritersHeader_IsReadOnlyFromOnePlainString(string member, string read)
    {
        string file = Path.Combine(_base, WriterFile);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, $"class BenchMeasurements\n{{\n    {member}\n}}");

        Assert.That(ReadWriterHeader(_base), Is.EqualTo(read));
    }

    /// <summary>The writer's header under this root, or that it can't be read.</summary>
    private static string ReadWriterHeader(string root) => ReadConstant(root, WriterFile, "Header") ?? UnreadableHeader;

    /// <summary>The text of the constant of this name in a file, or none where it isn't one plain string.</summary>
    private static string? ReadConstant(string root, string path, string name)
    {
        var constants = ReadTree(root, path).OfType<FieldDeclarationSyntax>()
            .Where(field => field.Modifiers.Any(SyntaxKind.ConstKeyword))
            .SelectMany(field => field.Declaration.Variables);
        var constant = constants.SingleOrDefault(constant => constant.Identifier.ValueText == name);

        return constant?.Initializer is { } written ? BenchGateProofTests.ReadText(written.Value) : null;
    }

    /// <summary>The wire name of this member of the enum in a file, or none where it isn't one plain string.</summary>
    private static string? ReadWireName(string root, string path, string member)
    {
        var wireName = ReadTree(root, path).OfType<EnumMemberDeclarationSyntax>()
            .Where(candidate => candidate.Identifier.ValueText == member)
            .SelectMany(found => found.DescendantNodes().OfType<AttributeSyntax>())
            .SingleOrDefault(attribute => attribute.Name.ToString() == "WireName");

        return wireName?.ArgumentList?.Arguments is [var only] ? BenchGateProofTests.ReadText(only.Expression) : null;
    }

    /// <summary>All that stands in one C# file of the tree under this root.</summary>
    private static IEnumerable<SyntaxNode> ReadTree(string root, string path) =>
        CSharpFiles.In(root).Single(file => file.Path == path).Root.DescendantNodes();

    /// <summary>This file of the bad run has this one defect, and nothing else in the tree has any.</summary>
    private void AssertOnlyBadIsNamed(string defect, string file = "README.md") =>
        Assert.That(BenchEvidenceRules.Find(_base), Is.EqualTo(new[] { $"{Bench}{Bad}/{file}: {defect}" }));

    /// <summary>The rows of a run over the LD2410C, with this one saying something else.</summary>
    private static string SayInLiveRadar(string label, string said)
    {
        string start = $"| {label} |";
        var rows = LiveRadar.Split('\n').Select(row => row.StartsWith(start) ? $"{start} {said} |" : row);
        return string.Join('\n', rows);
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
