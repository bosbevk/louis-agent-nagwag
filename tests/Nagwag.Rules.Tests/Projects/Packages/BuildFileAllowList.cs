using System.Xml.Linq;

namespace Nagwag.Rules.Tests.Projects.Packages;

/// <summary>
/// Holds an MSBuild file the build allows to what Nagwag's own build files use: a Project of property groups and item
/// groups, a few properties (a hardware tool's few more, and an integration test project's one), a few items each with
/// its own attributes, and nothing inside a property or an item. A condition, the list's two switches and the
/// namespace a using brings in are the content check's, which reads their values; names ignore case.
/// </summary>
public static class BuildFileAllowList
{
    /// <summary>The attribute that names what an item takes in.</summary>
    internal const string Include = "Include";

    /// <summary>The attribute that can turn an element off, which the content check names wherever it stands.</summary>
    internal const string Condition = "Condition";

    /// <summary>The only attribute a Project may carry, which the content check holds to .NET's two SDKs.</summary>
    internal const string Sdk = "Sdk";

    /// <summary>The item only a project may hold, a reference to another of our projects.</summary>
    internal const string ProjectReference = "ProjectReference";

    /// <summary>The item that gives a whole project a namespace, which the content check holds to NUnit's.</summary>
    internal const string Using = "Using";

    /// <summary>The item only the list may hold, a package at its version.</summary>
    internal const string PackageVersion = "PackageVersion";

    /// <summary>The item that builds a file into the program, which the content check holds to Markdown.</summary>
    internal const string EmbeddedResource = "EmbeddedResource";

    /// <summary>The property that names a store of secrets, which the content check holds to one project.</summary>
    internal const string UserSecretsId = "UserSecretsId";

    /// <summary>The property that names a program's icon, which the content check holds to one project's own.</summary>
    internal const string ApplicationIcon = "ApplicationIcon";

    /// <summary>
    /// The attributes a list's package version may carry beside a condition, which name its package and set its
    /// version.
    /// </summary>
    internal const string AssemblyName = "AssemblyName";

    internal const string PublishSingleFile = "PublishSingleFile";

    internal const string CopyOutputSymbols = "CopyOutputSymbolsToPublishDirectory";

    internal const string ReferenceRelatedFiles = "AllowedReferenceRelatedFileExtensions";

    internal const string SelfContained = "SelfContained";

    internal static readonly string[] PackageVersionAttributes = [Include, "Version"];

    private const string ProjectElement = "Project";
    private const string PropertyGroup = "PropertyGroup";
    private const string ItemGroup = "ItemGroup";

    /// <summary>The attributes a Project may carry.</summary>
    private static readonly string[] ProjectAttributes = [Sdk];

    /// <summary>The two groups a Project may hold, neither with an attribute.</summary>
    private static readonly string[] Groups = [PropertyGroup, ItemGroup];

    /// <summary>The properties any build file may set.</summary>
    private static readonly string[] Properties =
    [
        "TargetFramework", "Nullable", "ImplicitUsings", "IsPackable", "Authors", "Company", "Copyright",
        "RepositoryUrl", "RepositoryType", "RootNamespace", "OutputType", "IsTestProject", "AllowUnsafeBlocks",
        UserSecretsId, "GenerateEmbeddedFilesManifest", ApplicationIcon, AssemblyName, PublishSingleFile,
        CopyOutputSymbols, ReferenceRelatedFiles, SelfContained
    ];

    /// <summary>
    /// What an integration test project may also set: NUnit's own runner, which lets the built program run its tests
    /// itself.
    /// </summary>
    private const string NUnitRunner = "EnableNUnitRunner";

    /// <summary>How the file of an integration test project ends.</summary>
    private const string IntegrationTestsEnding = ".IntegrationTests.csproj";

    /// <summary>The devices' hardware folder, where a tool that checks or draws a printed part is kept.</summary>
    private const string HardwareFolder = "hardware/";

    /// <summary>
    /// What a tool kept under hardware/ may also set: its garbage collector, its optimiser and the Windows screens a
    /// drawing tool shows. None of them steers a restore.
    /// </summary>
    private static readonly string[] HardwareToolProperties = ["ServerGarbageCollection", "Optimize", "UseWPF"];

    /// <summary>The items any build file may hold, each with the attributes it may carry.</summary>
    private static readonly Dictionary<string, string[]> Items = new(StringComparer.OrdinalIgnoreCase)
    {
        ["PackageReference"] = [Include],
        [Using] = [Include],
        ["InternalsVisibleTo"] = [Include],
        ["None"] = ["Update", "CopyToOutputDirectory", "CopyToPublishDirectory"],
        [EmbeddedResource] = [Include]
    };

    /// <summary>What in the file at this path the allow-list doesn't hold, each as its path and the fault.</summary>
    public static IEnumerable<string> ProblemsOf(string path, XElement project)
    {
        // Only the first element on a branch that doesn't fit is named; what stands inside it is not read again.
        var misfits = project.DescendantsAndSelf()
            .Where(element => !Fits(path, element) && element.Ancestors().All(above => Fits(path, above)));
        var attributes = AllowedElementsOf(path, project)
            .SelectMany(element => element.Attributes()
                .Where(attribute => !IsNamed(attribute.Name.LocalName, Condition) &&
                                    !IsOneOf(attribute.Name.LocalName, AttributesOf(path, element)))
                .Select(attribute =>
                    $"{path}: the attribute {attribute.Name.LocalName} on <{element.Name.LocalName}> is not allowed"));

        return misfits.Select(element => MisfitOf(path, element)).Concat(attributes);
    }

    /// <summary>The elements that stand where the allow-list lets them, with every element above them.</summary>
    public static IEnumerable<XElement> AllowedElementsOf(string path, XElement project) =>
        project.DescendantsAndSelf().Where(element => element.AncestorsAndSelf().All(each => Fits(path, each)));

    /// <summary>
    /// The element may stand where it is: the root a Project, a group below it, an allowed property or item in its
    /// group, and nothing deeper.
    /// </summary>
    private static bool Fits(string path, XElement element) => element.Parent switch
    {
        null => IsNamed(element.Name.LocalName, ProjectElement),
        { Parent: null } => IsOneOf(element.Name.LocalName, Groups),
        { Parent.Parent: null } group when HoldsProperties(group) => IsAllowedProperty(path, element),
        { Parent.Parent: null } => ItemAttributesOf(path, element.Name.LocalName) is not null,
        _ => false
    };

    /// <summary>The fault of the first element on its branch that doesn't fit, named by where it stands.</summary>
    private static string MisfitOf(string path, XElement element) => element.Parent switch
    {
        null or { Parent: null } => $"{path}: the element <{element.Name.LocalName}> is not allowed",
        { Parent.Parent: null } => $"{path}: the {KindOf(element)} {element.Name.LocalName} is not allowed",
        { } member =>
            $"{path}: the {KindOf(member)} {member.Name.LocalName} holds the element <{element.Name.LocalName}>"
    };

    /// <summary>The attributes an element that fits may carry beside a condition.</summary>
    private static string[] AttributesOf(string path, XElement element) => element.Parent switch
    {
        null => ProjectAttributes,
        { Parent.Parent: null } group when !HoldsProperties(group) =>
            ItemAttributesOf(path, element.Name.LocalName) ?? [],
        _ => []
    };

    /// <summary>The attributes this item may carry in the file at this path; null if it may not stand there.</summary>
    private static string[]? ItemAttributesOf(string path, string item) => item switch
    {
        _ when Items.TryGetValue(item, out string[]? attributes) => attributes,
        _ when IsNamed(item, ProjectReference) && BuildFileWalk.IsProjectFile(path) => [Include],
        _ when IsNamed(item, PackageVersion) && BuildFileWalk.IsPackageList(path) => PackageVersionAttributes,
        _ => null
    };

    /// <summary>
    /// A property any file may set, one of the list's switches, which the content check reads, or one that only a
    /// hardware tool or an integration test project may set.
    /// </summary>
    private static bool IsAllowedProperty(string path, XElement property)
    {
        string name = property.Name.LocalName;
        var project = property.AncestorsAndSelf().Last();

        return IsOneOf(name, Properties) || BuildFileContentCheck.Switches.ContainsKey(name) ||
               (IsHardwareTool(path) && IsOneOf(name, HardwareToolProperties)) ||
               (IsNamed(name, NUnitRunner) && IsIntegrationTestProject(path, project));
    }

    /// <summary>A project in tests/ that is named as an integration test project and takes the test SDK.</summary>
    private static bool IsIntegrationTestProject(string path, XElement project) =>
        path.StartsWith($"{RepositoryFiles.TestsFolder}/", StringComparison.Ordinal) &&
        path.EndsWith(IntegrationTestsEnding, StringComparison.Ordinal) && ProjectFile.IsTestProject(project);

    /// <summary>A project kept under hardware/: a tool for a printed part, never part of what ships.</summary>
    private static bool IsHardwareTool(string path) =>
        BuildFileWalk.IsProjectFile(path) && path.StartsWith(HardwareFolder, StringComparison.Ordinal);

    /// <summary>Whether a member of a group is a property or an item, by the group it stands in.</summary>
    private static string KindOf(XElement member) => IsProperty(member) ? "property" : "item";

    /// <summary>A property the file sets, an element in a PropertyGroup.</summary>
    internal static bool IsProperty(XElement element) => element.Parent is { } group && HoldsProperties(group);

    /// <summary>An item the file names, an element in an ItemGroup.</summary>
    internal static bool IsItem(XElement element) =>
        element.Parent is { } group && IsNamed(group.Name.LocalName, ItemGroup);

    /// <summary>The group is a PropertyGroup, whose members are properties.</summary>
    private static bool HoldsProperties(XElement group) => IsNamed(group.Name.LocalName, PropertyGroup);

    /// <summary>The two names are the same, whatever their case.</summary>
    internal static bool IsNamed(string name, string other) =>
        string.Equals(name, other, StringComparison.OrdinalIgnoreCase);

    /// <summary>The name is one of these, whatever its case.</summary>
    internal static bool IsOneOf(string name, string[] names) =>
        names.Contains(name, StringComparer.OrdinalIgnoreCase);
}
