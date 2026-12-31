using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli;
using Nagwag.Testing;

namespace Nagwag.Bench.Testing;

/// <summary>
/// The bench's command line as it stands in the repository: the program built with the tests that run, and the folder
/// a person starts it in, which holds its committed settings.
/// </summary>
public static class BenchProgram
{
    /// <summary>The program's own folder in the repository.</summary>
    public static string Folder => RepositoryFolder.PathOf(Path.Combine("src", "Nagwag.Bench.Cli"));

    /// <summary>
    /// The built program, which <c>dotnet</c> starts, in its own output. The copy beside the tests can't start:
    /// ASP.NET Core stands in for some of its libraries there, and the program doesn't ask for ASP.NET Core.
    /// </summary>
    public static string Assembly
    {
        get
        {
            // The tests and the program are built together, so both outputs end in the same two folders.
            var built = new DirectoryInfo(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory));
            var file = Path.GetFileName(typeof(BenchComposition).Assembly.Location);
            return Path.Combine(Folder, "bin", built.Parent!.Name, built.Name, file);
        }
    }

    /// <summary>The full path of one of the program's committed files.</summary>
    public static string PathOf(string file) => Path.Combine(Folder, file);

    /// <summary>
    /// A start of the program from its own folder, read and typed to by the test, that keeps its photos in the test's
    /// folder and never touches the person's.
    /// </summary>
    /// <param name="testsFolder">A folder of the test's own, which the test removes.</param>
    /// <param name="assembly">Another program that starts this one, or none for this one.</param>
    public static ProcessStartInfo PrepareStart(string testsFolder, string? assembly = null)
    {
        var start = new ProcessStartInfo("dotnet", [assembly ?? Assembly])
        {
            RedirectStandardError = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            WorkingDirectory = Folder
        };
        Force(start, "LOCALAPPDATA", testsFolder);
        // None of what this machine says of kept photos counts, not only where they go.
        foreach (var name in start.Environment.Keys.Where(IsOfKeptPhotos).ToList())
            start.Environment.Remove(name);
        // Each start also clears away kept events that are too old, so even one that takes no photo needs this.
        Force(start, "KeptPhotos:Folder", Path.Combine(testsFolder, "events"));
        return start;
    }

    /// <summary>
    /// Sets this for the started program alone, in place of every variable that .NET would read as the same setting:
    /// with a colon or with two underscores between its parts, in any case.
    /// </summary>
    public static void Force(ProcessStartInfo start, string setting, string value)
    {
        List<string> held =
        [
            .. start.Environment.Keys.Where(name => name.Replace("__", ConfigurationPath.KeyDelimiter)
                .Equals(setting, StringComparison.OrdinalIgnoreCase))
        ];
        foreach (var name in held)
            start.Environment.Remove(name);
        start.Environment[setting.Replace(ConfigurationPath.KeyDelimiter, "__")] = value;
    }

    private static bool IsOfKeptPhotos(string name) =>
        name.StartsWith("KeptPhotos", StringComparison.OrdinalIgnoreCase);
}
