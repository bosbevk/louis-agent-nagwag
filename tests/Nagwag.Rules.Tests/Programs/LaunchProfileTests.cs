using System.Text.Json;
using Nagwag.Rules.Tests.Projects;

namespace Nagwag.Rules.Tests.Programs;

/// <summary>
/// Keeps each program's launch profiles to what hosts.md allows: the environment's name for its kind of program, or a
/// setting appsettings.json names that differs between two profiles, and never a command line or an address. Each
/// fault is proved on a planted program that holds only it.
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

    /// <summary>The end of a fault naming a key no web program may set.</summary>
    private const string NotAllowedOnTheWeb =
        "which is neither ASPNETCORE_ENVIRONMENT nor a setting appsettings.json names";

    /// <summary>The end of a fault naming a key no console program may set.</summary>
    private const string NotAllowedOnAConsole =
        "which is neither DOTNET_ENVIRONMENT nor a setting appsettings.json names";

    /// <summary>A program's launch profiles, opened by name below its Properties folder.</summary>
    private const string LaunchFile = "launchSettings.json";

    /// <summary>The settings file a variable's key must be named in.</summary>
    private const string SettingsFile = "appsettings.json";

    private const string ProfilesProperty = "profiles";
    private const string VariablesProperty = "environmentVariables";

    /// <summary>The environment's name an ASP.NET Core program reads.</summary>
    private const string WebEnvironment = "ASPNETCORE_ENVIRONMENT";

    /// <summary>The environment's name any other .NET program reads.</summary>
    private const string ConsoleEnvironment = "DOTNET_ENVIRONMENT";

    /// <summary>What reaches configuration from a profile: the command line, and the addresses to listen on.</summary>
    private static readonly string[] RefusedProperties = ["commandLineArgs", "applicationUrl"];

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
        Assert.That(ProfilesOf(RepositoryFiles.FindRoot(), Service).Select(profile => profile.Name),
            Does.Contain(Service));

    /// <summary>
    /// Each kind of program may set its own environment's name, and the file is read past a comment and a trailing
    /// comma, as the SDK reads it.
    /// </summary>
    [Test]
    [TestCase(WebSdk, "ASPNETCORE_ENVIRONMENT")]
    [TestCase(PlainSdk, "DOTNET_ENVIRONMENT")]
    public void TheEnvironmentsNameForItsKind_Passes(string sdk, string environment)
    {
        string launch = $$"""
                          {
                            // The one profile.
                            "profiles": { "Run": { "environmentVariables": { "{{environment}}": "Development", }, }, },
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
                              "Front": { "environmentVariables": { "Device__Area": "front-yard" } },
                              "Back": { "environmentVariables": { {{otherProfilesArea}} } }
                            }
                          }
                          """;
        PlantProgram(Service, WebSdk, NamesTheArea, launch);

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>A command line or an address in a profile is named, since either reaches configuration.</summary>
    [Test]
    [TestCase("commandLineArgs", "--Device:Area=back-yard")]
    [TestCase("applicationUrl", "http://localhost:5000")]
    public void ARefusedProperty_IsNamed(string property, string value)
    {
        string launch = $$"""{ "profiles": { "Run": { "{{property}}": "{{value}}" } } }""";
        PlantProgram(Service, WebSdk, NamesTheArea, launch);

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"{ServiceRunSets} {property}, which reaches configuration" }));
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
    /// One program's faults, profile by profile: a property that reaches configuration, and a variable that is
    /// neither its environment's name nor a setting the file names and the profiles set apart.
    /// </summary>
    private static IEnumerable<string> FindProblems(string root, string program)
    {
        var profiles = ProfilesOf(root, program);
        var named = AppSettingsScan.NamedKeys(root, program).ToHashSet(StringComparer.OrdinalIgnoreCase);
        string environment = EnvironmentNameOf(root, program);
        string notAllowed = $"which is neither {environment} nor a setting {SettingsFile} names";

        foreach (var profile in profiles)
        {
            string sets = $"{program}: {LaunchFile}'s profile {profile.Name} sets";
            foreach (var property in profile.Body.EnumerateObject().Where(IsRefused))
                yield return $"{sets} {property.Name}, which reaches configuration";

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
    /// The program's launch profiles, each by its name, read as the SDK reads them, past comments and trailing commas.
    /// </summary>
    private static List<(string Name, JsonElement Body)> ProfilesOf(string root, string program)
    {
        string file = LaunchPath(root, program);
        if (!File.Exists(file)) return [];

        using var document = JsonDocument.Parse(File.ReadAllText(file), LenientReading);
        if (document.RootElement.ValueKind != JsonValueKind.Object ||
            !document.RootElement.TryGetProperty(ProfilesProperty, out var profiles) ||
            profiles.ValueKind != JsonValueKind.Object)
            return [];

        // Each profile is cloned, since the document it was read from is let go on the way out.
        return profiles.EnumerateObject()
            .Where(profile => profile.Value.ValueKind == JsonValueKind.Object)
            .Select(profile => (profile.Name, profile.Value.Clone()))
            .ToList();
    }

    /// <summary>
    /// A profile property that reaches configuration without appsettings.json, by any spelling, so a property the SDK
    /// passes over but another launcher might read is caught too.
    /// </summary>
    private static bool IsRefused(JsonProperty property) =>
        RefusedProperties.Contains(property.Name, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The environment variables a profile sets, each with its value. The SDK takes only text there; anything else is
    /// kept as written, so it is still compared.
    /// </summary>
    private static IEnumerable<(string Name, string Value)> VariablesOf(JsonElement profile) =>
        profile.EnumerateObject()
            .Where(property => string.Equals(property.Name, VariablesProperty, StringComparison.OrdinalIgnoreCase) &&
                               property.Value.ValueKind == JsonValueKind.Object)
            .SelectMany(property => property.Value.EnumerateObject())
            .Select(variable => (variable.Name, variable.Value.ToString()));

    /// <summary>
    /// Whether no two profiles set this setting apart, a profile without it counting as one more value.
    /// </summary>
    private static bool IsTheSameInEveryProfile(List<(string Name, JsonElement Body)> profiles, string key) =>
        profiles.Select(profile => VariablesOf(profile.Body)
                .Where(variable => string.Equals(SettingKeyOf(variable.Name), key, StringComparison.OrdinalIgnoreCase))
                .Select(variable => variable.Value)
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
        $$"""{ "profiles": { "Run": { "environmentVariables": { "{{variable}}": "{{value}}" } } } }""";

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
