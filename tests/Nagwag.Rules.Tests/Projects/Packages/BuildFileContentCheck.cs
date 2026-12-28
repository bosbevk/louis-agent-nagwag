using System.Xml.Linq;

namespace Nagwag.Rules.Tests.Projects.Packages;

/// <summary>
/// Reads one MSBuild file the build allows: what the allow-list doesn't hold, and in what it does, an SDK of another
/// maker's, a condition, the list's switches out of place or turned off, a list item's package or version read from a
/// property, a using of anything but NUnit's, a value its own rule refuses, and a project reference to anything but one
/// of our own projects. MSBuild ignores the case of a property's or an item's name, so this does too.
/// </summary>
public static class BuildFileContentCheck
{
    /// <summary>.NET's plain SDK and its web one, the only two a project may build on.</summary>
    private static readonly string[] AllowedSdks = ["Microsoft.NET.Sdk", "Microsoft.NET.Sdk.Web"];

    /// <summary>
    /// The one namespace a build file may give every file of a project; another would let them use its types unnamed.
    /// </summary>
    private const string AllowedUsing = "NUnit.Framework";

    /// <summary>How a value reads a property, an item or metadata, each of which can be set outside the list.</summary>
    private static readonly string[] Expansions = ["$(", "@(", "%("];

    /// <summary>How an Include's list splits into its parts: each trimmed, and an empty one dropped.</summary>
    private const StringSplitOptions PartsOfAList =
        StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries;

    /// <summary>The wildcards that would let a project reference match files no one named.</summary>
    private static readonly char[] Wildcards = ['*', '?'];

    /// <summary>The list's two switches and the value each holds there: central management on, overrides off.</summary>
    internal static readonly IReadOnlyDictionary<string, string> Switches =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["ManagePackageVersionsCentrally"] = "true",
            ["CentralPackageVersionOverrideEnabled"] = "false"
        };

    /// <summary>What could lead a path out of its project: a step up, a drive, or an escape for either.</summary>
    private static readonly string[] WaysOut = ["..", ":", "%"];

    /// <summary>The one project that may keep secrets on a developer's machine.</summary>
    private const string BenchCli = "src/Nagwag.Bench.Cli/Nagwag.Bench.Cli.csproj";

    /// <summary>The store it keeps them in, outside the repository.</summary>
    private const string BenchCliStore = "nagwag-bench-cli";

    /// <summary>The names whose value could touch a secret, each with its rule.</summary>
    private static readonly ValueRule[] ValueRules =
    [
        new(BuildFileAllowList.EmbeddedResource, (_, file) => IsMarkdownInsideTheProject(file),
            "a Markdown file inside its project"),
        new(BuildFileAllowList.UserSecretsId, (path, store) => path == BenchCli && store == BenchCliStore,
            $"{BenchCliStore} in Nagwag.Bench.Cli"),
        new(BuildFileAllowList.ApplicationIcon, (path, icon) => path == BenchCli && IsIconInsideTheProject(icon),
            "an .ico inside Nagwag.Bench.Cli"),
        new(BuildFileAllowList.AssemblyName, (path, name) => path == BenchCli && name == "louis-agent Eye",
            "louis-agent Eye in Nagwag.Bench.Cli"),
        new(BuildFileAllowList.PublishSingleFile, (path, _) => path == BenchCli, "set in Nagwag.Bench.Cli alone"),
        new(BuildFileAllowList.CopyOutputSymbols, (path, _) => path == BenchCli, "set in Nagwag.Bench.Cli alone"),
        new(BuildFileAllowList.ReferenceRelatedFiles, (path, _) => path == BenchCli, "set in Nagwag.Bench.Cli alone"),
        new(BuildFileAllowList.SelfContained, (path, _) => path == BenchCli, "set in Nagwag.Bench.Cli alone")
    ];

    /// <summary>What is wrong with the MSBuild file at this path, each as its path and the fault.</summary>
    public static IEnumerable<string> ProblemsOf(string root, string path, BuildFileWalk walk)
    {
        bool isList = BuildFileWalk.IsPackageList(path);
        var project = XDocument.Load(Path.Combine(root, path)).Root!;
        // The value checks read only what the allow-list holds, so nothing it names is named twice.
        var elements = BuildFileAllowList.AllowedElementsOf(path, project).ToList();

        return BuildFileAllowList.ProblemsOf(path, project)
            .Concat(ValuesOutsideTheirRule(path, elements))
            .Concat(OtherSdks(path, elements))
            .Concat(Conditions(path, elements))
            .Concat(SwitchesOutsideTheList(path, isList, elements))
            .Concat(SwitchesOffInTheList(path, isList, elements))
            .Concat(ExpandedListItems(path, elements))
            .Concat(OtherUsings(path, elements))
            .Concat(ReferencesOutsideOurProjects(root, path, walk, elements));
    }

    /// <summary>The Project's Sdk attribute, when it names an SDK other than .NET's two.</summary>
    private static IEnumerable<string> OtherSdks(string path, List<XElement> elements) =>
        elements.Where(element => element.Parent is null)
            .SelectMany(project => project.Attributes())
            .Where(attribute => BuildFileAllowList.IsNamed(attribute.Name.LocalName, BuildFileAllowList.Sdk) &&
                                !BuildFileAllowList.IsOneOf(attribute.Value.Trim(), AllowedSdks))
            .Select(attribute => $"{path}: the SDK {attribute.Value} is not {AllowedSdks[0]} or {AllowedSdks[1]}");

    /// <summary>Each element that carries a condition, which could turn it off.</summary>
    private static IEnumerable<string> Conditions(string path, List<XElement> elements) =>
        elements.Where(element => element.Attributes().Any(IsCondition))
            .Select(element => $"{path}: a Condition on <{element.Name.LocalName}>");

    /// <summary>Outside the list, each of the list's two switches set at all.</summary>
    private static IEnumerable<string> SwitchesOutsideTheList(string path, bool isList, List<XElement> elements) =>
        elements.Where(BuildFileAllowList.IsProperty)
            .Where(property => !isList && Switches.ContainsKey(property.Name.LocalName))
            .Select(property => $"{path}: sets {property.Name.LocalName} outside {BuildFileWalk.PackageList}");

    /// <summary>In the list, each switch that is missing or holds another value than its own.</summary>
    private static IEnumerable<string> SwitchesOffInTheList(string path, bool isList, List<XElement> elements) =>
        Switches.Where(change => isList && !IsSetTo(elements, change.Key, change.Value))
            .Select(change => $"{path}: {change.Key} is not set to {change.Value}");

    /// <summary>
    /// Each package version whose package or version reads a property, an item or metadata, so the environment or the
    /// command line could choose it.
    /// </summary>
    private static IEnumerable<string> ExpandedListItems(string path, List<XElement> elements) =>
        elements.Where(BuildFileAllowList.IsItem)
            .Where(item => BuildFileAllowList.IsNamed(item.Name.LocalName, BuildFileAllowList.PackageVersion))
            .SelectMany(item => item.Attributes()
                .Where(attribute =>
                    BuildFileAllowList.IsOneOf(attribute.Name.LocalName, BuildFileAllowList.PackageVersionAttributes) &&
                    HoldsExpansion(attribute.Value))
                .Select(attribute => attribute.Name.LocalName)
                .Select(name => $"{path}: the {item.Name.LocalName} {PackageOf(item)} holds a $(, @( or %( in {name}"));

    /// <summary>Each part of a using's Include but NUnit's namespace, one that reads a property among them.</summary>
    private static IEnumerable<string> OtherUsings(string path, List<XElement> elements) =>
        PartsIncludedBy(elements, BuildFileAllowList.Using)
            .Where(included => included.Part != AllowedUsing)
            .Select(included => $"{path}: the {included.Item} {included.Part} is not {AllowedUsing}");

    /// <summary>
    /// Each part of a project reference's Include that can't be read without MSBuild, or that names no project the
    /// walk found in src/ or tests/.
    /// </summary>
    private static IEnumerable<string> ReferencesOutsideOurProjects(
        string root, string path, BuildFileWalk walk, List<XElement> elements) =>
        PartsIncludedBy(elements, BuildFileAllowList.ProjectReference)
            .Select(included => ReferenceFaultOf(root, path, walk, included.Item, included.Part))
            .OfType<string>();

    /// <summary>Each part of the Include of every item of this name, with the name as the file writes it.</summary>
    private static IEnumerable<(string Item, string Part)> PartsIncludedBy(List<XElement> elements, string name) =>
        elements.Where(BuildFileAllowList.IsItem)
            .Where(item => BuildFileAllowList.IsNamed(item.Name.LocalName, name))
            .SelectMany(item => item.Attributes()
                .Where(attribute => BuildFileAllowList.IsNamed(attribute.Name.LocalName, BuildFileAllowList.Include))
                .SelectMany(include => include.Value.Split(';', PartsOfAList))
                .Select(part => (item.Name.LocalName, part)));

    /// <summary>What is wrong with one part of a project reference, if anything.</summary>
    private static string? ReferenceFaultOf(string root, string path, BuildFileWalk walk, string item, string part) =>
        part switch
        {
            _ when IsUnreadable(part) => $"{path}: the {item} {part} can't be read",
            _ when !walk.ListsProject(ReferencedPath(root, path, part)) =>
                $"{path}: the {item} {part} is not a project in src/ or tests/",
            _ => null
        };

    /// <summary>A reference part only MSBuild could read, since it expands something or holds a wildcard.</summary>
    private static bool IsUnreadable(string part) => HoldsExpansion(part) || part.IndexOfAny(Wildcards) >= 0;

    /// <summary>
    /// The path from the root of the project a reference part names, read from the referring project's folder with
    /// either slash, as MSBuild reads it on every platform.
    /// </summary>
    private static string ReferencedPath(string root, string path, string part)
    {
        string folder = Path.Combine(root, Path.GetDirectoryName(path)!);

        return RepositoryFiles.PathFromRoot(root, Path.GetFullPath(Path.Combine(folder, part.Replace('\\', '/'))));
    }

    /// <summary>The value reads a property, an item or metadata somewhere in it.</summary>
    private static bool HoldsExpansion(string value) =>
        Expansions.Any(expansion => value.Contains(expansion, StringComparison.Ordinal));

    /// <summary>Each value its rule doesn't allow in the file at this path.</summary>
    private static IEnumerable<string> ValuesOutsideTheirRule(string path, List<XElement> elements) =>
        ValueRules.SelectMany(rule => ValuesOf(elements, rule.Name)
            .Where(value => !rule.Allows(path, value))
            .Select(value => $"{path}: the {rule.Name} {value} is not allowed, only {rule.Allowed}"));

    /// <summary>Each value a file gives this name: a property's own, or each part of an item's Include.</summary>
    private static IEnumerable<string> ValuesOf(List<XElement> elements, string name) =>
        SettingsOf(elements, name).Concat(PartsIncludedBy(elements, name).Select(included => included.Part));

    /// <summary>Each value a file sets this property to.</summary>
    private static IEnumerable<string> SettingsOf(List<XElement> elements, string name) =>
        elements.Where(BuildFileAllowList.IsProperty)
            .Where(property => BuildFileAllowList.IsNamed(property.Name.LocalName, name))
            .Select(property => property.Value);

    /// <summary>The path names Markdown, and nothing in it can lead out of the project's own folder.</summary>
    private static bool IsMarkdownInsideTheProject(string file) =>
        file.EndsWith(".md", StringComparison.Ordinal) && IsInsideTheProject(file);

    /// <summary>The path names an icon, and nothing in it can lead out of the project's own folder.</summary>
    private static bool IsIconInsideTheProject(string file) =>
        file.EndsWith(".ico", StringComparison.Ordinal) && IsInsideTheProject(file);

    /// <summary>Nothing in the path can lead out of the project's own folder.</summary>
    private static bool IsInsideTheProject(string file) =>
        !file.StartsWith('/') && !file.StartsWith('\\') && !HoldsExpansion(file) && !WaysOut.Any(file.Contains);

    /// <summary>The switch is set at least once, and every time to this value.</summary>
    private static bool IsSetTo(List<XElement> elements, string name, string value)
    {
        var settings = SettingsOf(elements, name).ToList();

        return settings.Count > 0 && settings.All(setting => BuildFileAllowList.IsNamed(setting.Trim(), value));
    }

    /// <summary>A Condition attribute, whatever its case.</summary>
    private static bool IsCondition(XAttribute attribute) =>
        BuildFileAllowList.IsNamed(attribute.Name.LocalName, BuildFileAllowList.Condition);

    /// <summary>The package a list item names, by its Include.</summary>
    private static string PackageOf(XElement item) => (string?)item.Attribute(BuildFileAllowList.Include) ?? "";

    /// <summary>
    /// What a property or an item may hold: its name, whether the file at a path may give it a value, and what is
    /// allowed, in words.
    /// </summary>
    private sealed record ValueRule(string Name, Func<string, string, bool> Allows, string Allowed);
}
