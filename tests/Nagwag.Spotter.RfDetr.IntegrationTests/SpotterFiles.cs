using Nagwag.Spotter.RfDetr.Files;

namespace Nagwag.Spotter.RfDetr.IntegrationTests;

/// <summary>Where the spotter's real files are kept on a computer that has them.</summary>
internal static class SpotterFiles
{
    /// <summary>
    /// The model's folder: the program's own, or the one that <c>NAGWAG_SPOTTER_FILES</c> names, so new files can be
    /// tried without touching the program's.
    /// </summary>
    public static readonly string Folder = Environment.GetEnvironmentVariable("NAGWAG_SPOTTER_FILES") ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "louis-agent Eye", "spotter");

    /// <summary>The runtime's folder.</summary>
    public static readonly string Runtime = Path.Combine(Folder, "runtime");

    /// <summary>Skips the tests that asked, when the files aren't on this computer.</summary>
    public static void SkipWithoutThem()
    {
        if (!Directory.Exists(Runtime) || !File.Exists(Path.Combine(Folder, PinnedFiles.Model.Name)))
            Assert.Ignore("The spotter's files aren't on this computer, so nothing was loaded.");
    }

    /// <summary>Skips the tests that need the graphics card's files too.</summary>
    public static void SkipWithoutTheCards()
    {
        SkipWithoutThem();
        if (!Directory.Exists(Path.Combine(Folder, "card")))
            Assert.Ignore("The graphics card's files aren't on this computer, so nothing was loaded.");
    }
}
