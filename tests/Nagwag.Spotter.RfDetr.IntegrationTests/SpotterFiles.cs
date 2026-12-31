using Nagwag.Spotter.RfDetr.Files;

namespace Nagwag.Spotter.RfDetr.IntegrationTests;

/// <summary>Where the spotter's real files are kept on a computer that has them.</summary>
internal static class SpotterFiles
{
    /// <summary>The model's folder.</summary>
    public static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "louis-agent Eye", "spotter");

    /// <summary>The runtime's folder.</summary>
    public static readonly string Runtime = Path.Combine(Folder, "runtime");

    /// <summary>Skips the tests that asked, when the files aren't on this computer.</summary>
    public static void SkipWithoutThem()
    {
        if (!Directory.Exists(Runtime) || !File.Exists(Path.Combine(Folder, PinnedFiles.Model.Name)))
            Assert.Ignore("The spotter's files aren't on this computer, so nothing was loaded.");
    }
}
