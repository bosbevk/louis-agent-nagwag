namespace Nagwag.Rules.Tests.Projects.Packages;

/// <summary>
/// The files below the root that steer a restore, each found by its name ignoring case: NuGet's configs, MSBuild's
/// files, a local tool manifest, a global.json and any binary a build could take around the list, as paths from the
/// root. NuGet reads nuget.config in three spellings on Linux, where a walk matches names exactly, so the names are
/// compared here instead.
/// </summary>
public sealed class BuildFileWalk
{
    /// <summary>NuGet's settings file, the one at the root naming the feeds and their mapping.</summary>
    public const string NuGetConfig = "nuget.config";

    /// <summary>The one list of packages, at the root.</summary>
    public const string PackageList = "Directory.Packages.props";

    /// <summary>The build defaults every project shares, at the root.</summary>
    private const string BuildDefaults = "Directory.Build.props";

    /// <summary>The manifest of local .NET tools, which a restore fetches as packages.</summary>
    private const string ToolManifest = "dotnet-tools.json";

    /// <summary>The SDK's settings file, which can pick the SDK and where SDKs are found, around the list.</summary>
    private const string SdkSettings = "global.json";

    /// <summary>The ending of a C# project file.</summary>
    private const string ProjectExtension = ".csproj";

    /// <summary>A project's own user file, which MSBuild reads beside the project, in a restore too.</summary>
    private const string ProjectUserEnding = ".csproj.user";

    /// <summary>
    /// How every project file's ending ends, a .proj, .vbproj, .fsproj or .sqlproj, which MSBuild builds and restores
    /// like a C# one, though all our code is C#.
    /// </summary>
    private const string AnyProjectEnding = "proj";

    /// <summary>The other endings of a file MSBuild reads, each a way to add to the build.</summary>
    private static readonly string[] BuildExtensions = [".props", ".targets", ".rsp"];

    /// <summary>The endings of a library, a program or a package, which a build could reference or restore.</summary>
    private static readonly string[] BinaryEndings = [".dll", ".exe", ".so", ".dylib", ".nupkg", ".snupkg", ".winmd"];

    private readonly IReadOnlyList<string> _paths;

    /// <summary>Keeps the paths found; walk a tree through <c>Of</c>.</summary>
    private BuildFileWalk(IReadOnlyList<string> paths) => _paths = paths;

    /// <summary>Walks below the root once, keeping each file that steers a restore, in order.</summary>
    public static BuildFileWalk Of(string root) =>
        new(RepositoryFiles.EnumerateFiles(root, "*")
            .Select(file => RepositoryFiles.PathFromRoot(root, file))
            .Where(path => IsNuGetConfig(path) || IsToolManifest(path) || IsSdkSettings(path) ||
                           IsProjectFile(path) || IsOtherBuildFile(path) || IsBinary(path))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToList());

    /// <summary>The NuGet configs at the root, where exactly one belongs.</summary>
    public IEnumerable<string> NuGetConfigsAtRoot => _paths.Where(path => IsNuGetConfig(path) && IsAtRoot(path));

    /// <summary>Every C# project file below the root.</summary>
    public IEnumerable<string> ProjectFiles => _paths.Where(IsProjectFile);

    /// <summary>The MSBuild files that may exist, the projects and the root's two, whose contents are read.</summary>
    public IEnumerable<string> AllowedBuildFiles => _paths.Where(path => IsProjectFile(path) || IsAllowedAtRoot(path));

    /// <summary>The path is one of the C# projects this walk found in src/ or tests/, spelled exactly.</summary>
    public bool ListsProject(string path) =>
        IsProjectFile(path) && _paths.Contains(path, StringComparer.Ordinal) &&
        (path.StartsWith($"{RepositoryFiles.SourceFolder}/", StringComparison.Ordinal) ||
         path.StartsWith($"{RepositoryFiles.TestsFolder}/", StringComparison.Ordinal));

    /// <summary>The path is the one list of packages at the root, whatever its case.</summary>
    public static bool IsPackageList(string path) => IsNamed(path, PackageList);

    /// <summary>Each file that may not exist, or that is missing, as its path and what is wrong.</summary>
    public IEnumerable<string> FindProblems()
    {
        foreach (string path in _paths.Where(path => IsNuGetConfig(path) && !IsAtRoot(path)))
            yield return $"{path}: a NuGet config away from the root";

        int configsAtRoot = NuGetConfigsAtRoot.Count();
        if (configsAtRoot != 1)
            yield return $"{NuGetConfig}: the root holds {configsAtRoot} NuGet configs, not one";

        foreach (string path in _paths.Where(path => IsOtherBuildFile(path) && !IsAllowedAtRoot(path)))
            yield return $"{path}: an MSBuild file other than a project and the root's two";

        if (!_paths.Any(path => IsNamed(path, PackageList)))
            yield return $"{PackageList}: none at the root";

        foreach (string path in _paths.Where(IsToolManifest))
            yield return $"{path}: a local tool manifest";

        foreach (string path in _paths.Where(IsSdkSettings))
            yield return $"{path}: a {SdkSettings}";

        foreach (string path in _paths.Where(IsBinary))
            yield return $"{path}: a binary file";
    }

    /// <summary>The file sits at the root itself, not in a folder below it.</summary>
    private static bool IsAtRoot(string path) => !path.Contains('/');

    /// <summary>The path is this name at the root, whatever its case.</summary>
    private static bool IsNamed(string path, string name) =>
        string.Equals(path, name, StringComparison.OrdinalIgnoreCase);

    /// <summary>One of the two MSBuild files, other than a project, that the root may hold.</summary>
    private static bool IsAllowedAtRoot(string path) => IsNamed(path, BuildDefaults) || IsNamed(path, PackageList);

    /// <summary>A NuGet config, in any spelling of its name.</summary>
    private static bool IsNuGetConfig(string path) =>
        string.Equals(Path.GetFileName(path), NuGetConfig, StringComparison.OrdinalIgnoreCase);

    /// <summary>A local tool manifest, in any spelling of its name.</summary>
    private static bool IsToolManifest(string path) =>
        string.Equals(Path.GetFileName(path), ToolManifest, StringComparison.OrdinalIgnoreCase);

    /// <summary>A global.json, in any spelling of its name.</summary>
    private static bool IsSdkSettings(string path) =>
        string.Equals(Path.GetFileName(path), SdkSettings, StringComparison.OrdinalIgnoreCase);

    /// <summary>A library, a program or a package, in any spelling of its ending.</summary>
    private static bool IsBinary(string path) =>
        BinaryEndings.Any(ending => path.EndsWith(ending, StringComparison.OrdinalIgnoreCase));

    /// <summary>A C# project file, in any spelling of its ending.</summary>
    public static bool IsProjectFile(string path) =>
        string.Equals(Path.GetExtension(path), ProjectExtension, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// A props, targets, response or project user file, or a project in another language, in any spelling of its
    /// ending.
    /// </summary>
    private static bool IsOtherBuildFile(string path) =>
        BuildExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase) ||
        path.EndsWith(ProjectUserEnding, StringComparison.OrdinalIgnoreCase) ||
        (Path.GetExtension(path).EndsWith(AnyProjectEnding, StringComparison.OrdinalIgnoreCase) &&
         !IsProjectFile(path));
}
