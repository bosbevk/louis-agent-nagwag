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

    /// <summary>The SDK the project file opens with, or null when it names none.</summary>
    public string? Sdk => (string?)_project.Attribute("Sdk");

    /// <summary>Whether the project is built on the web SDK, as an ASP.NET Core program is.</summary>
    public bool UsesTheWebSdk => string.Equals(Sdk, WebSdk, StringComparison.OrdinalIgnoreCase);

    /// <summary>The project's OutputType, such as Exe, or null when it sets none.</summary>
    public string? OutputType =>
        _project.Descendants("OutputType").Select(element => element.Value.Trim()).FirstOrDefault();

    /// <summary>The names of the packages the project takes.</summary>
    public IEnumerable<string> PackageNames() =>
        _project.Descendants("PackageReference").Select(element => (string?)element.Attribute("Include") ?? "");

    /// <summary>The full paths of the projects it references, whichever slashes each was written with.</summary>
    public IEnumerable<string> ReferencedPaths() =>
        _project.Descendants("ProjectReference")
            .Select(element => (string?)element.Attribute("Include") ?? "")
            .Select(include => Path.GetFullPath(Path.Combine(Folder, include.Replace('\\', '/'))));

    /// <summary>Whether the project is a test project, which it is by taking the test SDK.</summary>
    public bool IsTestProject() => PackageNames().Contains(TestSdk);

    /// <summary>Whether the project file sets IsTestProject to false.</summary>
    public bool SetsIsTestProjectToFalse() =>
        _project.Descendants("IsTestProject")
            .Any(element => string.Equals(element.Value.Trim(), "false", StringComparison.OrdinalIgnoreCase));
}
