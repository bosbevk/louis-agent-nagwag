using Nagwag.Rules.Tests.Programs;

namespace Nagwag.Rules.Tests.Docs.Guides;

/// <summary>
/// Keeps the guides from putting anything but the Eye's own settings in the Eye's file on the Pi, since the Eye
/// refuses to start on a name it doesn't know. It reads only a line that holds both the file's path and the name.
/// </summary>
public sealed class EyeSettingsFileTests
{
    private const string EyesFile = "/etc/nagwag/eye.env";

    private const string EyesProgram = "Nagwag.Devices.Service";

    /// <summary>The folder a how-to lives in, under either of the folders below.</summary>
    private const string GuidesFolder = "guides";

    private static readonly string[] DocFolders = ["docs", "hardware"];

    /// <summary>
    /// Every setting a guide writes to the Eye's file or reads from it is one the Eye's own settings file names. The
    /// camera guide's switch is found too, so the scan can't pass by reading nothing.
    /// </summary>
    [Test]
    public void EveryNameAGuidePutsInTheEyesFile_IsASettingOfTheEye()
    {
        string root = RepositoryFiles.FindRoot();
        var settings = AppSettingsScan.NamedKeys(root, EyesProgram).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var put = NamesPutInTheEyesFile(root);

        var strays = put.Where(found => !settings.Contains(found.Name.Replace("__", ":")))
            .Select(found => $"{found.Guide}:{found.Line} puts {found.Name} in {EyesFile}");
        Assert.Multiple(() =>
        {
            Assert.That(put.Select(found => found.Name), Does.Contain("Bench__PicturesInWatching"));
            Assert.That(strays, Is.Empty, $"{EyesProgram} has no such setting, so the Eye would refuse to start");
        });
    }

    /// <summary>Each name the guides under docs/ and hardware/ set on a line that names the Eye's file.</summary>
    private static List<PutName> NamesPutInTheEyesFile(string root) =>
        DocFolders.SelectMany(folder => RepositoryFiles.EnumerateFiles(Path.Combine(root, folder), "*.md"))
            .Select(file => RepositoryFiles.PathFromRoot(root, file))
            .Where(path => path.Split('/').Contains(GuidesFolder))
            .Order(StringComparer.Ordinal)
            .SelectMany(guide => File.ReadLines(Path.Combine(root, guide))
                .SelectMany((text, at) => NamesSetOn(text).Select(name => new PutName(guide, at + 1, name))))
            .ToList();

    /// <summary>The settings' names, written as Section__Name=, on a line that names the Eye's file.</summary>
    private static IEnumerable<string> NamesSetOn(string line)
    {
        if (!line.Contains(EyesFile, StringComparison.Ordinal)) yield break;

        // Each "=" may end a name, so walk back from it over what a name is made of.
        for (int end = line.IndexOf('='); end >= 0; end = line.IndexOf('=', end + 1))
        {
            int start = end;
            while (start > 0 && (char.IsAsciiLetterOrDigit(line[start - 1]) || line[start - 1] == '_')) start--;

            string name = line[start..end];
            if (name.Contains("__", StringComparison.Ordinal)) yield return name;
        }
    }

    /// <summary>A name a guide puts in the Eye's file, and where it says so.</summary>
    private sealed record PutName(string Guide, int Line, string Name);
}
