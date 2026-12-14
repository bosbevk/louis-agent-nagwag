using System.Text.Json.Nodes;

namespace Nagwag.Rules.Tests.Programs;

/// <summary>
/// Keeps each program's appsettings.json naming every setting its options take, at its default, with no key or section
/// none of them owns, and every BindConfiguration naming an options type's Section. Each fault is proved on a planted
/// copy of the device service's file that holds only it.
/// </summary>
public sealed class AppSettingsTests
{
    private const string Service = "Nagwag.Devices.Service";

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>Every program's file names each setting at its default; a failure names each fault.</summary>
    [Test]
    public void ThePrograms_NameEverySettingAtItsDefault() =>
        Assert.That(AppSettingsScan.FindProblems(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>The service's seven options types are found, so the check can't pass by reading nothing.</summary>
    [Test]
    public void TheScan_FindsTheServicesSevenSections() =>
        Assert.That(AppSettingsScan.OptionsTypesOf(Service), Has.Count.GreaterThanOrEqualTo(7));

    /// <summary>The service's file copied as it is passes, and a program with no file of its own isn't read.</summary>
    [Test]
    public void AnUnchangedCopy_Passes()
    {
        PlantHosts(Service, "Nagwag.Brain");
        PlantSettings(Service, CopyOfTheServicesFile());

        Assert.That(AppSettingsScan.FindProblems(_base), Is.Empty);
    }

    /// <summary>A setting the file leaves out is named, found by walking the options type.</summary>
    [Test]
    public void ASettingTheFileLeavesOut_IsNamed()
    {
        var file = CopyOfTheServicesFile();
        SectionIn(file, "Controller").Remove("SweepDwell");
        PlantService(file);

        Assert.That(AppSettingsScan.FindProblems(_base),
            Is.EqualTo(new[] { $"{Service}: Controller:SweepDwell is a setting appsettings.json doesn't name" }));
    }

    /// <summary>A key named for a property that can only be read is named, found by walking the file back.</summary>
    [Test]
    public void AKeyForAReadOnlyProperty_IsNamed()
    {
        var file = CopyOfTheServicesFile();
        SectionIn(file, "Controller")["LongestReadingGap"] = "00:00:01";
        PlantService(file);

        Assert.That(AppSettingsScan.FindProblems(_base),
            Is.EqualTo(new[]
            {
                $"{Service}: appsettings.json names Controller:LongestReadingGap, which no setting takes"
            }));
    }

    /// <summary>A key no property has is named once, by the walk back, and not again by the binder's refusal.</summary>
    [Test]
    public void AKeyNoPropertyHas_IsNamedOnce()
    {
        var file = CopyOfTheServicesFile();
        SectionIn(file, "Device")["Name"] = "gate-camera";
        PlantService(file);

        Assert.That(AppSettingsScan.FindProblems(_base),
            Is.EqualTo(new[] { $"{Service}: appsettings.json names Device:Name, which no setting takes" }));
    }

    /// <summary>A setting off its options type's default is named, with both values.</summary>
    [Test]
    public void AValueOffItsDefault_IsNamed()
    {
        var file = CopyOfTheServicesFile();
        SectionIn(file, "Controller")["SweepStepDegrees"] = 6;
        PlantService(file);

        Assert.That(AppSettingsScan.FindProblems(_base),
            Is.EqualTo(new[]
            {
                $"{Service}: appsettings.json sets Controller:SweepStepDegrees to 6, not its default 5"
            }));
    }

    /// <summary>A section no options type owns, and that isn't .NET's Logging, is named.</summary>
    [Test]
    public void ASectionNoTypeOwns_IsNamed()
    {
        var file = CopyOfTheServicesFile();
        file["Alarm"] = new JsonObject { ["Loud"] = true };
        PlantService(file);

        Assert.That(AppSettingsScan.FindProblems(_base),
            Is.EqualTo(new[] { $"{Service}: appsettings.json's section Alarm is no options type's, nor Logging" }));
    }

    /// <summary>
    /// A BindConfiguration given a literal, or a bare Section in a file that declares none, is named with its line.
    /// </summary>
    [Test]
    [TestCase("\"Controller\"")]
    [TestCase("Section")]
    public void ABindingToNoTypesSection_IsNamed(string section)
    {
        PlantService(CopyOfTheServicesFile());
        Plant($"src/{Service}/Hosting/Planted.cs",
            $"// Planted.\nservices.AddOptions<ControllerOptions>().BindConfiguration({section});\n");

        Assert.That(AppSettingsScan.FindProblems(_base),
            Is.EqualTo(new[]
            {
                $"{Service}: src/{Service}/Hosting/Planted.cs:2 binds {section}, which is no options type's Section"
            }));
    }

    /// <summary>A binding to a type's Section by the type's name, or a bare Section inside the type, passes.</summary>
    [Test]
    public void ABindingToATypesSection_Passes()
    {
        PlantService(CopyOfTheServicesFile());
        Plant($"src/{Service}/Hosting/Named.cs",
            "services.AddOptions<ControllerOptions>().BindConfiguration(ControllerOptions.Section);\n");
        Plant($"src/{Service}/Settings/Bare.cs",
            "public const string Section = \"Camera\";\nx.BindConfiguration(Section, binder => binder.X = true);\n");

        Assert.That(AppSettingsScan.FindProblems(_base), Is.Empty);
    }

    /// <summary>A program with an appsettings.json whose assembly can't be loaded is named, never skipped.</summary>
    [Test]
    public void AProgramThatCantBeLoaded_IsNamed()
    {
        PlantHosts(Service, "Nagwag.Brain");
        PlantSettings(Service, CopyOfTheServicesFile());
        Plant("src/Nagwag.Brain/appsettings.json", "{}");

        Assert.That(AppSettingsScan.FindProblems(_base),
            Is.EqualTo(new[]
            {
                "Nagwag.Brain: appsettings.json is there, but Nagwag.Rules.Tests can't load Nagwag.Brain's assembly"
            }));
    }

    /// <summary>The device service's own appsettings.json, read to be changed for one case.</summary>
    private static JsonObject CopyOfTheServicesFile()
    {
        string file = Path.Combine(RepositoryFiles.FindRoot(), RepositoryFiles.SourceFolder, Service,
            "appsettings.json");
        return JsonNode.Parse(File.ReadAllText(file))!.AsObject();
    }

    /// <summary>The object a top-level section of the file holds.</summary>
    private static JsonObject SectionIn(JsonObject file, string section) => file[section]!.AsObject();

    /// <summary>Plants hosts.md naming the service alone, and the service's file as given.</summary>
    private void PlantService(JsonObject file)
    {
        PlantHosts(Service);
        PlantSettings(Service, file);
    }

    /// <summary>Writes hosts.md with one path under src/ for each program.</summary>
    private void PlantHosts(params string[] programs)
    {
        string paths = string.Join(", ", programs.Select(program => $"\"src/{program}/**\""));
        Plant(".claude/rules/hosts.md", $"---\npaths: [{paths}]\n---\n\n# Programs\n");
    }

    /// <summary>Writes the program's appsettings.json.</summary>
    private void PlantSettings(string program, JsonObject file) =>
        Plant($"src/{program}/appsettings.json", file.ToJsonString());

    /// <summary>Writes a file at this path, from the planted repository's root.</summary>
    private void Plant(string path, string text)
    {
        string file = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }
}
