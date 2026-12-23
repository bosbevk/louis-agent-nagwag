using Nagwag.Bench.Cli;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli;

/// <summary>
/// The bench's command line as it stands in the repository: the program built with these tests, and the folder a
/// person starts it in, which holds its committed settings.
/// </summary>
internal static class BenchProgram
{
    /// <summary>The file that marks the repository's root.</summary>
    private const string Solution = "Nagwag.slnx";

    /// <summary>The program's own folder in the repository.</summary>
    public static string Folder => Path.Combine(FindRepositoryRoot(), "src", "Nagwag.Bench.Cli");

    /// <summary>
    /// The built program, which <c>dotnet</c> starts, in its own output. The copy beside these tests can't start:
    /// ASP.NET Core stands in for some of its libraries here, and the program doesn't ask for ASP.NET Core.
    /// </summary>
    public static string Assembly
    {
        get
        {
            // These tests and the program are built together, so both outputs end in the same two folders.
            var built = new DirectoryInfo(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory));
            var file = Path.GetFileName(typeof(BenchComposition).Assembly.Location);
            return Path.Combine(Folder, "bin", built.Parent!.Name, built.Name, file);
        }
    }

    /// <summary>The full path of one of the program's committed files.</summary>
    public static string PathOf(string file) => Path.Combine(Folder, file);

    /// <summary>The folder holding Nagwag.slnx, found by climbing from where the tests run.</summary>
    private static string FindRepositoryRoot()
    {
        var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, Solution)))
            folder = folder.Parent;

        Assert.That(folder, Is.Not.Null, "The tests don't run inside the repository.");
        return folder!.FullName;
    }
}
