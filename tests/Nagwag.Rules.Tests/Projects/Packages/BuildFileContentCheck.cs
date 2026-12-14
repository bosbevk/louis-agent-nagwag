using System.Xml.Linq;

namespace Nagwag.Rules.Tests.Projects.Packages;

/// <summary>
/// Reads one MSBuild file the build allows for what could take a package around the list: a file brought in, an SDK
/// of another maker's, a target that runs tasks, a property that steers the restore or where the list is found, a
/// version set outside the list, the list's own items anywhere else, a list item's package or version read from a
/// property, or a condition in the list that could turn its switches off. MSBuild ignores the case of a property's
/// or an item's name, so this does too.
/// </summary>
public static class BuildFileContentCheck
{
    /// <summary>.NET's plain SDK and its web one, the only two a project may build on.</summary>
    private static readonly string[] AllowedSdks = ["Microsoft.NET.Sdk", "Microsoft.NET.Sdk.Web"];

    /// <summary>The elements that bring another file into the build.</summary>
    private static readonly string[] BringingElements = ["Import", "Sdk"];

    /// <summary>The starts of the names of properties that steer the restore or what MSBuild reads around it.</summary>
    private static readonly string[] SteeringPrefixes =
        ["Restore", "ImportDirectory", "CustomBefore", "CustomAfter", "CentralPackage"];

    /// <summary>The properties that move where MSBuild finds the list or the shared build files.</summary>
    private static readonly string[] SteeringNames =
        ["DirectoryPackagesPropsPath", "DirectoryBuildPropsPath", "DirectoryBuildTargetsPath"];

    /// <summary>The items only the list may hold: a version, a package for all, a package fetched alone.</summary>
    private static readonly string[] ListItems = ["PackageVersion", "GlobalPackageReference", "PackageDownload"];

    /// <summary>The list's items that carry a package and its version: a version, a package for all.</summary>
    private static readonly string[] VersionedListItems = ["PackageVersion", "GlobalPackageReference"];

    /// <summary>The values of a list item that name its package or set its version.</summary>
    private static readonly string[] ListItemValues = ["Include", "Update", "Version"];

    /// <summary>How a value reads a property, an item or metadata, each of which can be set outside the list.</summary>
    private static readonly string[] Expansions = ["$(", "@(", "%("];

    /// <summary>The metadata that would set a package reference's own version.</summary>
    private static readonly string[] VersionNames = ["Version", "VersionOverride"];

    /// <summary>The list's two switches and the value each holds there: central management on, overrides off.</summary>
    private static readonly Dictionary<string, string> Switches = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ManagePackageVersionsCentrally"] = "true",
        ["CentralPackageVersionOverrideEnabled"] = "false"
    };

    /// <summary>What is wrong with the MSBuild file at this path, each as its path and the fault.</summary>
    public static IEnumerable<string> ProblemsOf(string root, string path)
    {
        bool isList = string.Equals(path, BuildFileWalk.PackageList, StringComparison.OrdinalIgnoreCase);
        var elements = XDocument.Load(Path.Combine(root, path)).Root!.DescendantsAndSelf().ToList();

        return BroughtInFiles(path, elements)
            .Concat(OtherSdks(path, elements))
            .Concat(Targets(path, elements))
            .Concat(ConditionsInTheList(path, isList, elements))
            .Concat(SwitchesOutsideTheList(path, isList, elements))
            .Concat(SwitchesOffInTheList(path, isList, elements))
            .Concat(SteeringProperties(path, elements))
            .Concat(ListItemsOutsideTheList(path, isList, elements))
            .Concat(VersionedReferences(path, elements))
            .Concat(ExpandedListItems(path, elements));
    }

    /// <summary>Each Import or Sdk element, which brings in a file no check reads.</summary>
    private static IEnumerable<string> BroughtInFiles(string path, List<XElement> elements) =>
        elements.Where(element => IsOneOf(element.Name.LocalName, BringingElements))
            .Select(element => $"{path}: an <{element.Name.LocalName}> element");

    /// <summary>Each Sdk attribute naming an SDK other than .NET's two.</summary>
    private static IEnumerable<string> OtherSdks(string path, List<XElement> elements) =>
        elements.SelectMany(element => element.Attributes())
            .Where(attribute => IsNamed(attribute.Name.LocalName, "Sdk") &&
                                !IsOneOf(attribute.Value.Trim(), AllowedSdks))
            .Select(attribute => $"{path}: the SDK {attribute.Value} is not {AllowedSdks[0]} or {AllowedSdks[1]}");

    /// <summary>Each Target element, where tasks that fetch, run or build could go around the list.</summary>
    private static IEnumerable<string> Targets(string path, List<XElement> elements) =>
        elements.Where(element => IsNamed(element.Name.LocalName, "Target"))
            .Select(element => $"{path}: a <{element.Name.LocalName}> element");

    /// <summary>In the list, each element that carries a condition, a Choose's When among them.</summary>
    private static IEnumerable<string> ConditionsInTheList(string path, bool isList, List<XElement> elements) =>
        elements.Where(element => isList && element.Attributes().Any(IsCondition))
            .Select(element => $"{path}: a Condition on <{element.Name.LocalName}>");

    /// <summary>Outside the list, each of the list's two switches set at all.</summary>
    private static IEnumerable<string> SwitchesOutsideTheList(string path, bool isList, List<XElement> elements) =>
        Properties(elements).Where(property => !isList && Switches.ContainsKey(property.Name.LocalName))
            .Select(property => $"{path}: sets {property.Name.LocalName} outside {BuildFileWalk.PackageList}");

    /// <summary>In the list, each switch that is missing or holds another value than its own.</summary>
    private static IEnumerable<string> SwitchesOffInTheList(string path, bool isList, List<XElement> elements) =>
        Switches.Where(change => isList && !IsSetTo(elements, change.Key, change.Value))
            .Select(change => $"{path}: {change.Key} is not set to {change.Value}");

    /// <summary>Each property but the list's two switches whose name steers the restore or where the list is.</summary>
    private static IEnumerable<string> SteeringProperties(string path, List<XElement> elements) =>
        Properties(elements).Select(property => property.Name.LocalName)
            .Where(name => !Switches.ContainsKey(name) && IsSteering(name))
            .Select(name => $"{path}: sets {name}, which steers the restore");

    /// <summary>Outside the list, each item only the list may hold.</summary>
    private static IEnumerable<string> ListItemsOutsideTheList(string path, bool isList, List<XElement> elements) =>
        Items(elements).Where(item => !isList && IsOneOf(item.Name.LocalName, ListItems))
            .Select(item => $"{path}: a {item.Name.LocalName} item outside {BuildFileWalk.PackageList}");

    /// <summary>Each package reference that sets its own version, by an attribute or a child element.</summary>
    private static IEnumerable<string> VersionedReferences(string path, List<XElement> elements) =>
        Items(elements).Where(item => IsNamed(item.Name.LocalName, "PackageReference"))
            .SelectMany(reference => reference.Attributes().Select(attribute => attribute.Name.LocalName)
                .Concat(reference.Elements().Select(child => child.Name.LocalName))
                .Where(name => IsOneOf(name, VersionNames))
                .Select(name => $"{path}: the PackageReference {PackageOf(reference)} sets {name}"));

    /// <summary>
    /// Each list item whose package or version reads a property, an item or metadata, by an attribute or a child
    /// element, so the environment or the command line could choose it.
    /// </summary>
    private static IEnumerable<string> ExpandedListItems(string path, List<XElement> elements) =>
        Items(elements).Where(item => IsOneOf(item.Name.LocalName, VersionedListItems))
            .SelectMany(item => item.Attributes().Select(attribute => (Name: attribute.Name.LocalName, attribute.Value))
                .Concat(item.Elements().Select(child => (Name: child.Name.LocalName, child.Value)))
                .Where(value => IsOneOf(value.Name, ListItemValues) && HoldsExpansion(value.Value))
                .Select(value =>
                    $"{path}: the {item.Name.LocalName} {PackageOf(item)} holds a $(, @( or %( in {value.Name}"));

    /// <summary>The value reads a property, an item or metadata somewhere in it.</summary>
    private static bool HoldsExpansion(string value) =>
        Expansions.Any(expansion => value.Contains(expansion, StringComparison.Ordinal));

    /// <summary>The switch is set at least once, and every time to this value.</summary>
    private static bool IsSetTo(List<XElement> elements, string name, string value)
    {
        var settings = Properties(elements).Where(property => IsNamed(property.Name.LocalName, name)).ToList();

        return settings.Count > 0 && settings.All(setting => IsNamed(setting.Value.Trim(), value));
    }

    /// <summary>A property name that steers the restore, by its whole name or how it starts.</summary>
    private static bool IsSteering(string name) =>
        IsOneOf(name, SteeringNames) ||
        SteeringPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

    /// <summary>A Condition attribute, whatever its case.</summary>
    private static bool IsCondition(XAttribute attribute) => IsNamed(attribute.Name.LocalName, "Condition");

    /// <summary>Each property the file sets, an element in a PropertyGroup.</summary>
    private static IEnumerable<XElement> Properties(List<XElement> elements) =>
        elements.Where(element => element.Parent is { } group && IsNamed(group.Name.LocalName, "PropertyGroup"));

    /// <summary>Each item the file names, an element in an ItemGroup.</summary>
    private static IEnumerable<XElement> Items(List<XElement> elements) =>
        elements.Where(element => element.Parent is { } group && IsNamed(group.Name.LocalName, "ItemGroup"));

    /// <summary>The package a reference names, by its Include or, failing that, its Update.</summary>
    private static string PackageOf(XElement reference) =>
        (string?)reference.Attribute("Include") ?? (string?)reference.Attribute("Update") ?? "";

    /// <summary>The two names are the same, whatever their case.</summary>
    private static bool IsNamed(string name, string other) =>
        string.Equals(name, other, StringComparison.OrdinalIgnoreCase);

    /// <summary>The name is one of these, whatever its case.</summary>
    private static bool IsOneOf(string name, string[] names) => names.Contains(name, StringComparer.OrdinalIgnoreCase);
}
