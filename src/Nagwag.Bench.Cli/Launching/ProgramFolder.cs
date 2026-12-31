using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Nagwag.Storage.Closing;
using Nagwag.Storage.Failures;

namespace Nagwag.Bench.Cli.Launching;

/// <summary>
/// The folder that holds the program's own settings and prices, however it was started: beside it once published, and
/// in its project above it when it is built from source. The folder it is started in has no say.
/// </summary>
internal static class ProgramFolder
{
    private const string Settings = "appsettings.json";

    private const string Project = "Nagwag.Bench.Cli.csproj";

    private const string LogDirectory = "Agent:LogDirectory";

    private const string Workspace = "Agent:WorkspaceRoot";

    /// <summary>The settings that name a file or a folder, each read from the program's folder unless whole.</summary>
    private static readonly string[] Paths =
    [
        "Agent:WorkspaceRoot", "Agent:LogDirectory", "Agent:PricesFile", "Agent:RatesFile", "Agent:AuditDirectory",
        "Agent:ReplayDirectory", "Agent:SkillsDirectory", "KeptPhotos:Folder"
    ];

    /// <summary>
    /// How the program's builder starts. Nobody sets an environment for a double-click, so none means Development. The
    /// person's user secrets, their key among them, are read in every environment: <c>BenchHost</c> adds them where
    /// .NET wouldn't.
    /// </summary>
    public static HostApplicationBuilderSettings BuilderSettings(string beside) => new()
    {
        ContentRootPath = Find(beside),
        EnvironmentName = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") is null
            ? Environments.Development
            : null
    };

    /// <summary>The program's folder, for one that runs from this one.</summary>
    public static string Find(string beside)
    {
        var own = Path.TrimEndingDirectorySeparator(beside);
        return File.Exists(Path.Combine(own, Settings)) ? own : FindProject(own) ?? own;
    }

    /// <summary>Whether the program's folder is its project, so it was built from source and not published.</summary>
    public static bool IsFromSource(string folder) => File.Exists(Path.Combine(folder, Project));

    /// <summary>Has each relative path of the settings mean the program's folder, and no other.</summary>
    public static void PlacePaths(IConfigurationManager settings, string folder)
    {
        foreach (var key in Paths.Where(key => !string.IsNullOrWhiteSpace(settings[key])))
            settings[key] = Path.GetFullPath(settings[key]!, folder);
    }

    /// <summary>
    /// Puts a published program's logs beside it, wherever its folder was copied to, or in the person's own private
    /// folder when it may not write there. A whole path the person set stays.
    /// </summary>
    public static void PlaceLogs(IConfigurationManager settings, string folder, string? personsData)
    {
        var set = settings[LogDirectory];
        if (IsFromSource(folder) || string.IsNullOrWhiteSpace(set) || Path.IsPathFullyQualified(set)) return;

        // A path that climbs out of a published folder was written for the source tree.
        var beside = Path.GetFullPath(set, folder);
        if (!beside.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            beside = Path.Combine(folder, "logs");

        var logs = CanWriteIn(beside) ? beside : FindPrivateLogs(personsData) ?? beside;
        settings[LogDirectory] = logs;
        KeepTheWorkspaceClearOf(settings, folder, logs);
    }

    /// <summary>
    /// The framework refuses logs inside the agent's workspace. So where the workspace is the program's folder and the
    /// logs are in it, the workspace becomes a folder of its own there.
    /// </summary>
    private static void KeepTheWorkspaceClearOf(IConfigurationManager settings, string folder, string logs)
    {
        var set = settings[Workspace];
        if (string.IsNullOrWhiteSpace(set) || !logs.StartsWith(folder, StringComparison.Ordinal)) return;
        if (Path.TrimEndingDirectorySeparator(Path.GetFullPath(set, folder)) != folder) return;

        var own = Path.Combine(folder, "workspace");
        if (CanWriteIn(own)) settings[Workspace] = own;
    }

    /// <summary>Whether a file can be made in this folder, which is made first.</summary>
    private static bool CanWriteIn(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            var probe = Path.Combine(folder, $"write-{Environment.ProcessId}.probe");
            using var made = new FileStream(probe, FileMode.Create, FileAccess.Write, FileShare.None, 1,
                FileOptions.DeleteOnClose);
            return true;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>A folder for logs beside the photos' one, closed to others as that is; none when it can't be.</summary>
    private static string? FindPrivateLogs(string? personsData)
    {
        if (personsData is null || !Path.IsPathFullyQualified(personsData)) return null;

        var theirs = Path.Combine(personsData, "louis-agent Eye", "bench-logs");
        try
        {
            PrivateFolder.Make(theirs);
            return theirs;
        }
        catch (FolderNotPrivateException)
        {
            return null;
        }
    }

    /// <summary>The project this was built from, when it stands above the build's output.</summary>
    private static string? FindProject(string output)
    {
        var above = Directory.GetParent(output);
        while (above is not null && !File.Exists(Path.Combine(above.FullName, Project)))
            above = above.Parent;
        return above?.FullName;
    }
}
