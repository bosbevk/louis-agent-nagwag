using System.Text.Json;
using Nagwag.Rules.Tests.Projects;

namespace Nagwag.Rules.Tests.Programs;

/// <summary>
/// Keeps each program's launch profiles to what hosts.md allows: the file holds only its schema and its profiles, each
/// key once, and each profile runs the program itself, as commandName Project, setting as text only the environment's
/// name for its kind of program or a setting appsettings.json names that differs between two profiles. Each fault is
/// proved on a planted program that holds only it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed class LaunchProfileTests
{
    private const string Service = "Nagwag.Devices.Service";
    private const string ConsoleProgram = "Nagwag.Brain";
    private const string WebSdk = "Microsoft.NET.Sdk.Web";
    private const string PlainSdk = "Microsoft.NET.Sdk";

    /// <summary>A program's settings that name Device:Area.</summary>
    private const string NamesTheArea = """{ "Device": { "Area": "front-yard" } }""";

    /// <summary>How a fault in the service's planted profile, Run, starts.</summary>
    private const string ServiceRunSets = $"{Service}: launchSettings.json's profile Run sets";

    /// <summary>How a fault in the service's planted file, outside its profiles, starts.</summary>
    private const string ServiceFileSets = $"{Service}: the file launchSettings.json sets";

    /// <summary>The end of a fault naming a key no web program may set.</summary>
    private const string NotAllowedOnTheWeb =
        "which is neither ASPNETCORE_ENVIRONMENT nor a setting appsettings.json names";

    /// <summary>The end of a fault naming a key no console program may set.</summary>
    private const string NotAllowedOnAConsole =
        "which is neither DOTNET_ENVIRONMENT nor a setting appsettings.json names";

    /// <summary>The end of a fault naming a key a profile may not hold.</summary>
    private const string NotAProfileKey = "which is neither commandName nor environmentVariables";

    /// <summary>The end of a fault naming a profile that doesn't run the program itself.</summary>
    private const string NotTheProject = "which must be Project";

    /// <summary>A program's launch profiles, opened by name below its Properties folder.</summary>
    private const string LaunchFile = "launchSettings.json";

    /// <summary>The settings file a variable's key must be named in.</summary>
    private const string SettingsFile = "appsettings.json";

    private const string SchemaProperty = "$schema";
    private const string ProfilesProperty = "profiles";
    private const string CommandNameProperty = "commandName";
    private const string VariablesProperty = "environmentVariables";

    /// <summary>The command that runs the program itself, the one a profile may name.</summary>
    private const string ProjectCommand = "Project";

    /// <summary>The environment's name an ASP.NET Core program reads.</summary>
    private const string WebEnvironment = "ASPNETCORE_ENVIRONMENT";

    /// <summary>The environment's name any other .NET program reads.</summary>
    private const string ConsoleEnvironment = "DOTNET_ENVIRONMENT";

    /// <summary>The keys the file may hold, matched in their exact case, as the SDK reads them.</summary>
    private static readonly string[] FileKeys = [SchemaProperty, ProfilesProperty];

    /// <summary>The keys a profile may hold, matched in their exact case, as the SDK reads them.</summary>
    private static readonly string[] ProfileKeys = [CommandNameProperty, VariablesProperty];

    /// <summary>The SDK's own way of reading the file: comments skipped and a trailing comma allowed.</summary>
    private static readonly JsonDocumentOptions LenientReading = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>Every program's profiles hold only what hosts.md allows; a failure names each fault.</summary>
    [Test]
    public void ThePrograms_LaunchWithOnlyWhatHostsAllows() =>
        Assert.That(FindProblems(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>The service's own profile is read, so the check can't pass by reading nothing.</summary>
    [Test]
    public void TheScan_FindsTheServicesProfile() =>
        Assert.That(ProfilesOf(LaunchFileOf(RepositoryFiles.FindRoot(), Service)).Select(profile => profile.Name),
            Does.Contain(Service));

    /// <summary>
    /// Each kind of program may set its own environment's name, in any case, beside the file's schema, and the file is
    /// read past a comment and a trailing comma, as the SDK reads it.
    /// </summary>
    [Test]
    [TestCase(WebSdk, "ASPNETCORE_ENVIRONMENT")]
    [TestCase(PlainSdk, "dotnet_environment")]
    public void TheEnvironmentsNameForItsKind_Passes(string sdk, string environment)
    {
        string launch = $$"""
                          {
                            "$schema": "https://json.schemastore.org/launchsettings.json",
                            // The one profile.
                            "profiles": {
                              "Run": {
                                "commandName": "Project",
                                "environmentVariables": { "{{environment}}": "Development", },
                              },
                            },
                          }
                          """;
        PlantProgram(Service, sdk, "{}", launch);

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>
    /// A named setting two profiles give different values passes, and a profile without it counts as different.
    /// </summary>
    [Test]
    [TestCase("\"Device__Area\": \"back-yard\"")]
    [TestCase("")]
    public void ANamedSettingTheProfilesDifferOn_Passes(string otherProfilesArea)
    {
        string launch = $$"""
                          {
                            "profiles": {
                              "Front": {
                                "commandName": "Project",
                                "environmentVariables": { "Device__Area": "front-yard" }
                              },
                              "Back": { "commandName": "Project", "environmentVariables": { {{otherProfilesArea}} } }
                            }
                          }
                          """;
        PlantProgram(Service, WebSdk, NamesTheArea, launch);

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>
    /// Any other key in a profile is named: a command line, an address or a folder to start in, and the variables'
    /// key spelled in another case, which the SDK doesn't read.
    /// </summary>
    [Test]
    [TestCase("commandLineArgs", "\"--Device:Area=back-yard\"")]
    [TestCase("applicationUrl", "\"http://localhost:5000\"")]
    [TestCase("workingDirectory", "\"../Nagwag.Other\"")]
    [TestCase("EnvironmentVariables", """{ "Device__Area": "back-yard" }""")]
    public void AnotherKeyInAProfile_IsNamed(string property, string value)
    {
        string launch = $$"""{ "profiles": { "Run": { "commandName": "Project", "{{property}}": {{value}} } } }""";
        PlantProgram(Service, WebSdk, NamesTheArea, launch);

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{ServiceRunSets} {property}, {NotAProfileKey}" }));
    }

    /// <summary>A profile that runs another program is named, with the program it would run.</summary>
    [Test]
    public void AnExecutableProfile_IsNamed()
    {
        const string launch =
            """{ "profiles": { "Run": { "commandName": "Executable", "executablePath": "dotnet" } } }""";
        PlantProgram(Service, WebSdk, NamesTheArea, launch);

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[]
            {
                $"{ServiceRunSets} commandName Executable, {NotTheProject}",
                $"{ServiceRunSets} executablePath, {NotAProfileKey}"
            }));
    }

    /// <summary>A profile with no command, or with Project in another case, is named: the SDK reads neither.</summary>
    [Test]
    [TestCase("", "no commandName")]
    [TestCase("\"commandName\": \"project\",", "commandName project")]
    public void AProfileThatDoesNotRunTheProject_IsNamed(string command, string fault)
    {
        string launch = $$"""{ "profiles": { "Run": { {{command}} "environmentVariables": {} } } }""";
        PlantProgram(Service, WebSdk, NamesTheArea, launch);

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{ServiceRunSets} {fault}, {NotTheProject}" }));
    }

    /// <summary>A key beside the file's schema and its profiles is named, as the file's own.</summary>
    [Test]
    public void AnotherKeyInTheFile_IsNamed()
    {
        const string launch = """{ "iisSettings": {}, "profiles": { "Run": { "commandName": "Project" } } }""";
        PlantProgram(Service, WebSdk, NamesTheArea, launch);

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[]
            {
                $"{Service}: the file {LaunchFile} sets iisSettings, which is neither $schema nor profiles"
            }));
    }

    /// <summary>A variable whose value isn't a string is named, even when the profiles set it apart.</summary>
    [Test]
    public void AVariableThatIsNotAString_IsNamed()
    {
        const string launch = """
                              {
                                "profiles": {
                                  "Front": { "commandName": "Project", "environmentVariables": { "Device__Area": 1 } },
                                  "Back": {
                                    "commandName": "Project",
                                    "environmentVariables": { "Device__Area": "back-yard" }
                                  }
                                }
                              }
                              """;
        PlantProgram(Service, WebSdk, NamesTheArea, launch);

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[]
            {
                $"{Service}: {LaunchFile}'s profile Front sets Device__Area to 1, which is not a string"
            }));
    }

    /// <summary>A file with no profiles object is named, as the SDK refuses it.</summary>
    [Test]
    [TestCase("""{ "$schema": "https://json.schemastore.org/launchsettings.json" }""", "no profiles")]
    [TestCase("""{ "profiles": [] }""", "profiles to [], which is not an object")]
    public void AFileWithoutItsProfiles_IsNamed(string launch, string fault)
    {
        PlantProgram(Service, WebSdk, NamesTheArea, launch);

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{ServiceFileSets} {fault}" }));
    }

    /// <summary>A profile that isn't an object is named, rather than passed over.</summary>
    [Test]
    public void AProfileThatIsNotAnObject_IsNamed()
    {
        PlantProgram(Service, WebSdk, NamesTheArea, """{ "profiles": { "Run": [] } }""");

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"{Service}: {LaunchFile}'s profile Run is [], which is not an object" }));
    }

    /// <summary>A profile whose variables aren't an object is named, rather than read as setting none.</summary>
    [Test]
    public void VariablesThatAreNotAnObject_AreNamed()
    {
        const string launch = """{ "profiles": { "Run": { "commandName": "Project", "environmentVariables": [] } } }""";
        PlantProgram(Service, WebSdk, NamesTheArea, launch);

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"{ServiceRunSets} environmentVariables to [], which is not an object" }));
    }

    /// <summary>A key the file gives twice is named, since the reader keeps only one of them.</summary>
    [Test]
    public void AKeyGivenTwiceInTheFile_IsNamed()
    {
        const string launch = """
                              {
                                "$schema": "https://json.schemastore.org/launchsettings.json",
                                "$schema": "https://json.schemastore.org/launchsettings.json",
                                "profiles": { "Run": { "commandName": "Project" } }
                              }
                              """;
        PlantProgram(Service, WebSdk, NamesTheArea, launch);

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{ServiceFileSets} $schema more than once" }));
    }

    /// <summary>A key a profile gives twice is named, the same value twice too.</summary>
    [Test]
    public void AKeyGivenTwiceInAProfile_IsNamed()
    {
        const string launch = """{ "profiles": { "Run": { "commandName": "Project", "commandName": "Project" } } }""";
        PlantProgram(Service, WebSdk, NamesTheArea, launch);

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{ServiceRunSets} commandName more than once" }));
    }

    /// <summary>A variable a profile gives twice is named, the same value twice too.</summary>
    [Test]
    public void AVariableGivenTwice_IsNamed()
    {
        const string launch = """
                              {
                                "profiles": {
                                  "Run": {
                                    "commandName": "Project",
                                    "environmentVariables": {
                                      "ASPNETCORE_ENVIRONMENT": "Development",
                                      "ASPNETCORE_ENVIRONMENT": "Development"
                                    }
                                  }
                                }
                              }
                              """;
        PlantProgram(Service, WebSdk, NamesTheArea, launch);

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"{ServiceRunSets} ASPNETCORE_ENVIRONMENT more than once" }));
    }

    /// <summary>A named setting behind a host's prefix is named: no prefix is stripped.</summary>
    [Test]
    public void APrefixedSetting_IsNamed()
    {
        PlantProgram(Service, WebSdk, NamesTheArea, OneProfileSetting("ASPNETCORE_Device__Area", "back-yard"));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"{ServiceRunSets} ASPNETCORE_Device__Area, {NotAllowedOnTheWeb}" }));
    }

    /// <summary>A setting the program's appsettings.json doesn't name is named.</summary>
    [Test]
    public void AnUnnamedSetting_IsNamed()
    {
        PlantProgram(Service, WebSdk, "{}", OneProfileSetting("Device__Area", "back-yard"));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"{ServiceRunSets} Device__Area, {NotAllowedOnTheWeb}" }));
    }

    /// <summary>A named setting every profile gives the same value is named, since it belongs in the file.</summary>
    [Test]
    public void ANamedSettingTheSameInEveryProfile_IsNamed()
    {
        PlantProgram(Service, WebSdk, NamesTheArea, OneProfileSetting("Device__Area", "back-yard"));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[]
            {
                $"{ServiceRunSets} Device__Area, which appsettings.json names but every profile sets the same"
            }));
    }

    /// <summary>A console program given the web host's environment name is named, with its own kind's name.</summary>
    [Test]
    public void TheOtherKindsEnvironmentName_IsNamed()
    {
        PlantProgram(ConsoleProgram, PlainSdk, "{}", OneProfileSetting("ASPNETCORE_ENVIRONMENT", "Development"));
        string fault =
            $"{ConsoleProgram}: launchSettings.json's profile Run sets ASPNETCORE_ENVIRONMENT, {NotAllowedOnAConsole}";

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { fault }));
    }

    /// <summary>Each fault in the programs' launch profiles, as a line saying what is wrong.</summary>
    private static List<string> FindProblems(string root) =>
        ProgramNames.FromHosts(root)
            .Where(program => File.Exists(LaunchPath(root, program)))
            .SelectMany(program => FindProblems(root, program))
            .ToList();

    /// <summary>
    /// One program's faults: the file's own, a profile that isn't an object, then profile by profile its own faults
    /// of shape, and a variable that is neither its environment's name nor a setting the file names and the profiles
    /// set apart.
    /// </summary>
    private static IEnumerable<string> FindProblems(string root, string program)
    {
        var launch = LaunchFileOf(root, program);
        var entries = ProfileEntriesOf(launch);
        var profiles = ProfilesOf(launch);
        var named = AppSettingsScan.NamedKeys(root, program).ToHashSet(StringComparer.OrdinalIgnoreCase);
        string environment = EnvironmentNameOf(root, program);
        string notAllowed = $"which is neither {environment} nor a setting {SettingsFile} names";

        string fileSets = $"{program}: the file {LaunchFile} sets";
        foreach (string fault in FileFaultsOf(launch))
            yield return $"{fileSets} {fault}";

        foreach (var entry in entries.Where(entry => entry.Body.ValueKind != JsonValueKind.Object))
            yield return $"{program}: {LaunchFile}'s profile {entry.Name} is {entry.Body}, which is not an object";

        foreach (var profile in profiles)
        {
            string sets = $"{program}: {LaunchFile}'s profile {profile.Name} sets";
            foreach (string fault in ShapeFaultsOf(profile.Body))
                yield return $"{sets} {fault}";

            // Configuration reads the environment's name ignoring case, and so does this.
            var variables = VariablesOf(profile.Body)
                .Where(variable => !string.Equals(variable.Name, environment, StringComparison.OrdinalIgnoreCase));
            foreach (var variable in variables)
            {
                string key = SettingKeyOf(variable.Name);
                if (!named.Contains(key))
                {
                    yield return $"{sets} {variable.Name}, {notAllowed}";
                    continue;
                }

                if (IsTheSameInEveryProfile(profiles, key))
                    yield return $"{sets} {variable.Name}, which {SettingsFile} names but every profile sets the same";
            }
        }
    }

    /// <summary>
    /// The program's launch file, read as the SDK reads it, past comments and trailing commas, or nothing when it has
    /// none.
    /// </summary>
    private static JsonElement LaunchFileOf(string root, string program)
    {
        string file = LaunchPath(root, program);
        if (!File.Exists(file)) return default;

        // Cloned, since the document it was read from is let go on the way out.
        using var document = JsonDocument.Parse(File.ReadAllText(file), LenientReading);
        return document.RootElement.Clone();
    }

    /// <summary>The launch file's profiles, each by its name, whatever it holds.</summary>
    private static List<(string Name, JsonElement Body)> ProfileEntriesOf(JsonElement launch)
    {
        if (launch.ValueKind != JsonValueKind.Object ||
            !launch.TryGetProperty(ProfilesProperty, out var profiles) ||
            profiles.ValueKind != JsonValueKind.Object)
            return [];

        return profiles.EnumerateObject().Select(profile => (profile.Name, profile.Value)).ToList();
    }

    /// <summary>The launch file's profiles that are objects, each by its name.</summary>
    private static List<(string Name, JsonElement Body)> ProfilesOf(JsonElement launch) =>
        ProfileEntriesOf(launch).Where(profile => profile.Body.ValueKind == JsonValueKind.Object).ToList();

    /// <summary>
    /// The file's own faults, each as the end of a line: a key beside its schema and profiles, a key given twice, and
    /// profiles that are missing or aren't an object.
    /// </summary>
    private static IEnumerable<string> FileFaultsOf(JsonElement launch) =>
        KeysBeside(launch, FileKeys)
            .Select(key => $"{key}, which is neither {SchemaProperty} nor {ProfilesProperty}")
            .Concat(RepeatedKeysOf(launch).Select(MoreThanOnce))
            .Concat(ProfilesFaultsOf(launch));

    /// <summary>Names a file whose profiles are missing or aren't an object, which the SDK refuses.</summary>
    private static IEnumerable<string> ProfilesFaultsOf(JsonElement launch)
    {
        if (launch.ValueKind != JsonValueKind.Object || !launch.TryGetProperty(ProfilesProperty, out var profiles))
            return [$"no {ProfilesProperty}"];

        if (profiles.ValueKind == JsonValueKind.Object) return [];

        return [$"{ProfilesProperty} to {profiles}, which is not an object"];
    }

    /// <summary>The keys of an object that aren't among those allowed, compared in their exact case.</summary>
    private static IEnumerable<string> KeysBeside(JsonElement element, string[] allowed) =>
        element.ValueKind == JsonValueKind.Object
            ? element.EnumerateObject()
                .Select(property => property.Name)
                .Where(name => !allowed.Contains(name, StringComparer.Ordinal))
            : [];

    /// <summary>The keys an object gives more than once, compared in their exact case.</summary>
    private static IEnumerable<string> RepeatedKeysOf(JsonElement element) =>
        element.ValueKind == JsonValueKind.Object
            ? element.EnumerateObject()
                .GroupBy(property => property.Name, StringComparer.Ordinal)
                .Where(sameName => sameName.Count() > 1)
                .Select(sameName => sameName.Key)
            : [];

    /// <summary>The end of a line naming a key given twice.</summary>
    private static string MoreThanOnce(string key) => $"{key} more than once";

    /// <summary>
    /// A profile's faults of shape, each as the end of a line: a command other than Project, a key beside the command
    /// and the variables, a key given twice, and the variables' own faults.
    /// </summary>
    private static IEnumerable<string> ShapeFaultsOf(JsonElement profile) =>
        CommandFaultsOf(profile)
            .Concat(KeysBeside(profile, ProfileKeys)
                .Select(key => $"{key}, which is neither {CommandNameProperty} nor {VariablesProperty}"))
            .Concat(RepeatedKeysOf(profile).Select(MoreThanOnce))
            .Concat(VariableFaultsOf(profile));

    /// <summary>
    /// The variables' faults, each as the end of a line: variables that aren't an object, a variable given twice, and
    /// one whose value isn't text.
    /// </summary>
    private static IEnumerable<string> VariableFaultsOf(JsonElement profile)
    {
        var blocks = profile.EnumerateObject().Where(property => property.Name == VariablesProperty).ToList();

        return blocks
            .Where(block => block.Value.ValueKind != JsonValueKind.Object)
            .Select(block => $"{VariablesProperty} to {block.Value}, which is not an object")
            .Concat(blocks.SelectMany(block => RepeatedKeysOf(block.Value)).Select(MoreThanOnce))
            .Concat(VariablesOf(profile)
                .Where(variable => variable.Value.ValueKind != JsonValueKind.String)
                .Select(variable => $"{variable.Name} to {variable.Value}, which is not a string"));
    }

    /// <summary>
    /// Names a profile that doesn't run the program itself. Its command must be exactly Project, the one case the SDK
    /// reads.
    /// </summary>
    private static IEnumerable<string> CommandFaultsOf(JsonElement profile)
    {
        if (!profile.TryGetProperty(CommandNameProperty, out var command))
            return [$"no {CommandNameProperty}, which must be {ProjectCommand}"];

        if (command.ValueKind == JsonValueKind.String && command.GetString() == ProjectCommand) return [];

        return [$"{CommandNameProperty} {command}, which must be {ProjectCommand}"];
    }

    /// <summary>The environment variables a profile sets, each with its value as written.</summary>
    private static IEnumerable<JsonProperty> VariablesOf(JsonElement profile) =>
        profile.EnumerateObject()
            .Where(property => property.Name == VariablesProperty && property.Value.ValueKind == JsonValueKind.Object)
            .SelectMany(property => property.Value.EnumerateObject());

    /// <summary>
    /// Whether no two profiles set this setting apart, a profile without it counting as one more value.
    /// </summary>
    private static bool IsTheSameInEveryProfile(List<(string Name, JsonElement Body)> profiles, string key) =>
        profiles.Select(profile => VariablesOf(profile.Body)
                .Where(variable => string.Equals(SettingKeyOf(variable.Name), key, StringComparison.OrdinalIgnoreCase))
                .Select(variable => variable.Value.ToString())
                .FirstOrDefault())
            .Distinct(StringComparer.Ordinal)
            .Count() == 1;

    /// <summary>The setting an environment variable reaches, its double underscores read as colons.</summary>
    private static string SettingKeyOf(string variable) => variable.Replace("__", ":", StringComparison.Ordinal);

    /// <summary>The environment's name for the program's kind: the web host's, or the console host's.</summary>
    private static string EnvironmentNameOf(string root, string program)
    {
        string project = Path.Combine(root, RepositoryFiles.SourceFolder, program, $"{program}.csproj");
        return File.Exists(project) && ProjectFile.Read(project).UsesTheWebSdk ? WebEnvironment : ConsoleEnvironment;
    }

    /// <summary>Where a program's launch profiles sit.</summary>
    private static string LaunchPath(string root, string program) =>
        Path.Combine(root, RepositoryFiles.SourceFolder, program, "Properties", LaunchFile);

    /// <summary>A launch file with one profile, Run, that sets one environment variable.</summary>
    private static string OneProfileSetting(string variable, string value) =>
        $$"""
          {
            "profiles": {
              "Run": { "commandName": "Project", "environmentVariables": { "{{variable}}": "{{value}}" } }
            }
          }
          """;

    /// <summary>Plants hosts.md naming the program, and the program's project, settings and launch profiles.</summary>
    private void PlantProgram(string program, string sdk, string settings, string launchSettings)
    {
        Plant(".claude/rules/hosts.md", $"---\npaths: [\"src/{program}/**\"]\n---\n\n# Programs\n");
        Plant($"src/{program}/{program}.csproj", $"<Project Sdk=\"{sdk}\"><PropertyGroup /></Project>");
        Plant($"src/{program}/appsettings.json", settings);
        Plant($"src/{program}/Properties/launchSettings.json", launchSettings);
    }

    /// <summary>Writes a file at this path, from the planted repository's root.</summary>
    private void Plant(string path, string text)
    {
        string file = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }
}
