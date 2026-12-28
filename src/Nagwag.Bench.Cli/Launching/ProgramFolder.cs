using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Nagwag.Bench.Cli.Launching;

/// <summary>
/// The folder that holds the program's own settings and prices, however it was started: beside it once published, and
/// in its project above it when it is built from source. The folder it is started in has no say.
/// </summary>
internal static class ProgramFolder
{
    private const string Settings = "appsettings.json";

    private const string Project = "Nagwag.Bench.Cli.csproj";

    /// <summary>The settings that name a file or a folder, each read from the program's folder unless whole.</summary>
    private static readonly string[] Paths =
    [
        "Agent:WorkspaceRoot", "Agent:LogDirectory", "Agent:PricesFile", "Agent:RatesFile", "Agent:AuditDirectory",
        "Agent:ReplayDirectory", "Agent:SkillsDirectory"
    ];

    /// <summary>
    /// How the program's builder starts. Nobody sets an environment for a double-click, and the person's user secrets,
    /// their key among them, are read only in Development, so that is what none means.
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

    /// <summary>Has each relative path of the settings mean the program's folder, and no other.</summary>
    public static void PlacePaths(IConfigurationManager settings, string folder)
    {
        foreach (var key in Paths.Where(key => !string.IsNullOrWhiteSpace(settings[key])))
            settings[key] = Path.GetFullPath(settings[key]!, folder);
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
