using System.Xml.Linq;

namespace Nagwag.Rules.Tests.Projects;

/// <summary>
/// One project file read as XML: the packages it takes, the projects it references as full paths, and whether it
/// says it is not a test project. Nothing is built or restored, so a planted file reads like a real one.
/// </summary>
public sealed class ProjectFile
{
    /// <summary>The package a project takes to be found and run as a test project.</summary>
    private const string TestSdk = "Microsoft.NET.Test.Sdk";

    /// <summary>The SDK an ASP.NET Core program is built on.</summary>
    private const string WebSdk = "Microsoft.NET.Sdk.Web";

    private readonly XElement _project;

    /// <summary>Keeps the path and the parsed project; read one through <c>Read</c>.</summary>
    private ProjectFile(string fullPath, XElement project)
    {
        FullPath = fullPath;
        _project = project;
    }

    /// <summary>The project file's full path.</summary>
    public string FullPath { get; }

    /// <summary>The folder the project file sits in.</summary>
    public string Folder => Path.GetDirectoryName(FullPath)!;

    /// <summary>Reads the project file at this path.</summary>
    public static ProjectFile Read(string fullPath) => new(fullPath, XDocument.Load(fullPath).Root!);

    /// <summary>Reads every project file below the root, in a walk that leaves out build output.</summary>
    public static IEnumerable<ProjectFile> ReadAll(string root) =>
        RepositoryFiles.EnumerateFiles(root, "*.csproj").Select(Read);

    /// <summary>The project's RootNamespace, or null when it sets none.</summary>
    public string? RootNamespace =>
        _project.Descendants("RootNamespace").Select(element => element.Value.Trim()).FirstOrDefault();

    /// <summary>What its built assembly is named: its own AssemblyName, or else the file's.</summary>
    public string Assembly =>
        _project.Descendants("AssemblyName").Select(element => element.Value.Trim()).FirstOrDefault() ??
        Path.GetFileNameWithoutExtension(FullPath);

    /// <summary>What a project of src/ builds its assembly as, by the project's name.</summary>
    public static string AssemblyOf(string project) => Read(Path.Combine(RepositoryFiles.FindRoot(),
        RepositoryFiles.SourceFolder, project, $"{project}.csproj")).Assembly;

    /// <summary>The SDK the project file opens with, or null when it names none.</summary>
    public string? Sdk => (string?)_project.Attribute("Sdk");

    /// <summary>Whether the project is built on the web SDK, as an ASP.NET Core program is.</summary>
    public bool UsesTheWebSdk => string.Equals(Sdk, WebSdk, StringComparison.OrdinalIgnoreCase);

    /// <summary>The project's OutputType, such as Exe, or null when it sets none.</summary>
    public string? OutputType =>
        _project.Descendants("OutputType").Select(element => element.Value.Trim()).FirstOrDefault();

    /// <summary>The names of the packages the project takes.</summary>
    public IEnumerable<string> PackageNames() => IncludedBy(_project, "PackageReference");

    /// <summary>The full paths of the projects it references, whichever slashes each was written with.</summary>
    public IEnumerable<string> ReferencedPaths() =>
        IncludedBy(_project, "ProjectReference")
            .Select(include => Path.GetFullPath(Path.Combine(Folder, include.Replace('\\', '/'))));

    /// <summary>Whether the project is a test project, which it is by taking the test SDK.</summary>
    public bool IsTestProject() => IsTestProject(_project);

    /// <summary>The same question of a project file that is already parsed.</summary>
    public static bool IsTestProject(XElement project) =>
        IncludedBy(project, "PackageReference").Contains(TestSdk, StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether the project file sets IsTestProject to false.</summary>
    public bool SetsIsTestProjectToFalse() =>
        _project.Descendants("IsTestProject")
            .Any(element => string.Equals(element.Value.Trim(), "false", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// What the items of this name include, each part of a list on its own. MSBuild ignores the case of an item's and
    /// an attribute's name, so this does too.
    /// </summary>
    private static IEnumerable<string> IncludedBy(XElement project, string item) =>
        project.Descendants()
            .Where(element => IsNamed(element.Name, item))
            .SelectMany(element => element.Attributes())
            .Where(attribute => IsNamed(attribute.Name, "Include"))
            .SelectMany(include => include.Value.Split(';',
                StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));

    /// <summary>The element or attribute has this name, whatever its case.</summary>
    private static bool IsNamed(XName name, string other) =>
        string.Equals(name.LocalName, other, StringComparison.OrdinalIgnoreCase);
}
