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
}
