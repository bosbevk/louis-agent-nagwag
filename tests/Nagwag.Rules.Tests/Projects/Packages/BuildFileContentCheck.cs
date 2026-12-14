using System.Xml.Linq;

namespace Nagwag.Rules.Tests.Projects.Packages;

/// <summary>
/// Reads one MSBuild file the build allows: what the allow-list doesn't hold, and in what it does, an SDK of another
/// maker's, a condition, the list's switches out of place or turned off, a list item's package or version read from a
/// property, and a project reference to anything but one of our own projects. MSBuild ignores the case of a
/// property's or an item's name, so this does too.
/// </summary>
public static class BuildFileContentCheck
{
    /// <summary>.NET's plain SDK and its web one, the only two a project may build on.</summary>
    private static readonly string[] AllowedSdks = ["Microsoft.NET.Sdk", "Microsoft.NET.Sdk.Web"];

    /// <summary>The values of a list item that name its package or set its version.</summary>
    private static readonly string[] ListItemValues = [BuildFileAllowList.Include, "Version"];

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

    /// <summary>What is wrong with the MSBuild file at this path, each as its path and the fault.</summary>
    public static IEnumerable<string> ProblemsOf(string root, string path, BuildFileWalk walk)
    {
        bool isList = BuildFileWalk.IsPackageList(path);
        var project = XDocument.Load(Path.Combine(root, path)).Root!;
        // The value checks read only what the allow-list holds, so nothing it names is named twice.
        var elements = BuildFileAllowList.AllowedElementsOf(path, project).ToList();

        return BuildFileAllowList.ProblemsOf(path, project)
            .Concat(OtherSdks(path, elements))
            .Concat(Conditions(path, elements))
            .Concat(SwitchesOutsideTheList(path, isList, elements))
            .Concat(SwitchesOffInTheList(path, isList, elements))
            .Concat(ExpandedListItems(path, elements))
            .Concat(ReferencesOutsideOurProjects(root, path, walk, elements));
    }

    /// <summary>The Project's Sdk attribute, when it names an SDK other than .NET's two.</summary>
    private static IEnumerable<string> OtherSdks(string path, List<XElement> elements) =>
        elements.Where(element => element.Parent is null)
            .SelectMany(project => project.Attributes())
            .Where(attribute => IsNamed(attribute.Name.LocalName, BuildFileAllowList.Sdk) &&
                                !IsOneOf(attribute.Value.Trim(), AllowedSdks))
            .Select(attribute => $"{path}: the SDK {attribute.Value} is not {AllowedSdks[0]} or {AllowedSdks[1]}");

    /// <summary>Each element that carries a condition, which could turn it off.</summary>
    private static IEnumerable<string> Conditions(string path, List<XElement> elements) =>
        elements.Where(element => element.Attributes().Any(IsCondition))
            .Select(element => $"{path}: a Condition on <{element.Name.LocalName}>");

    /// <summary>Outside the list, each of the list's two switches set at all.</summary>
    private static IEnumerable<string> SwitchesOutsideTheList(string path, bool isList, List<XElement> elements) =>
        Properties(elements).Where(property => !isList && Switches.ContainsKey(property.Name.LocalName))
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
        Items(elements).Where(item => IsNamed(item.Name.LocalName, BuildFileAllowList.PackageVersion))
            .SelectMany(item => item.Attributes()
                .Where(attribute => IsOneOf(attribute.Name.LocalName, ListItemValues) &&
                                    HoldsExpansion(attribute.Value))
                .Select(attribute => attribute.Name.LocalName)
                .Select(name => $"{path}: the {item.Name.LocalName} {PackageOf(item)} holds a $(, @( or %( in {name}"));

    /// <summary>
    /// Each part of a project reference's Include that can't be read without MSBuild, or that names no project the
    /// walk found in src/ or tests/.
    /// </summary>
    private static IEnumerable<string> ReferencesOutsideOurProjects(
        string root, string path, BuildFileWalk walk, List<XElement> elements) =>
        Items(elements).Where(item => IsNamed(item.Name.LocalName, BuildFileAllowList.ProjectReference))
            .SelectMany(reference => reference.Attributes()
                .Where(attribute => IsNamed(attribute.Name.LocalName, BuildFileAllowList.Include))
                .SelectMany(include => include.Value.Split(';', PartsOfAList))
                .Select(part => ReferenceFaultOf(root, path, walk, reference.Name.LocalName, part)))
            .OfType<string>();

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

    /// <summary>The switch is set at least once, and every time to this value.</summary>
    private static bool IsSetTo(List<XElement> elements, string name, string value)
    {
        var settings = Properties(elements).Where(property => IsNamed(property.Name.LocalName, name)).ToList();

        return settings.Count > 0 && settings.All(setting => IsNamed(setting.Value.Trim(), value));
    }

    /// <summary>A Condition attribute, whatever its case.</summary>
    private static bool IsCondition(XAttribute attribute) =>
        IsNamed(attribute.Name.LocalName, BuildFileAllowList.Condition);

    /// <summary>Each property the file sets, an element in a PropertyGroup.</summary>
    private static IEnumerable<XElement> Properties(List<XElement> elements) =>
        elements.Where(element => element.Parent is { } group && IsNamed(group.Name.LocalName, "PropertyGroup"));

    /// <summary>Each item the file names, an element in an ItemGroup.</summary>
    private static IEnumerable<XElement> Items(List<XElement> elements) =>
        elements.Where(element => element.Parent is { } group && IsNamed(group.Name.LocalName, "ItemGroup"));

    /// <summary>The package a list item names, by its Include or, failing that, its Update.</summary>
    private static string PackageOf(XElement item) =>
        (string?)item.Attribute(BuildFileAllowList.Include) ?? (string?)item.Attribute("Update") ?? "";

    /// <summary>The two names are the same, whatever their case.</summary>
    private static bool IsNamed(string name, string other) =>
        string.Equals(name, other, StringComparison.OrdinalIgnoreCase);

    /// <summary>The name is one of these, whatever its case.</summary>
    private static bool IsOneOf(string name, string[] names) => names.Contains(name, StringComparer.OrdinalIgnoreCase);
}
