namespace Nagwag.Rules.Tests.Hardware;

/// <summary>
/// Keeps Python out of hardware/: the old scripts stay in hardware/scripts/ as a record, and a printed part's source
/// is OpenSCAD, so no other .py file may sit under hardware/. Each rule is proved on a planted tree.
/// </summary>
public sealed class HardwareScriptsTests
{
    private const string HardwareFolder = "hardware";
    private const string KeptFolder = "hardware/scripts/";

    private string _base = "";

    /// <summary>Chooses the folder a test may plant its tree in.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>No Python file sits under hardware/ outside the folder that is kept as a record.</summary>
    [Test]
    public void NoPythonFile_SitsUnderHardwareOutsideItsScripts() =>
        Assert.That(FindMisplacedScripts(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>The kept folder really holds scripts, so the rule is not passing over an empty tree.</summary>
    [Test]
    public void TheKeptFolder_StillHoldsItsScripts() =>
        Assert.That(
            RepositoryFiles.EnumerateFiles(Path.Combine(RepositoryFiles.FindRoot(), HardwareFolder, "scripts"), "*.py"),
            Is.Not.Empty);

    /// <summary>A Python file in a device's folder is named with its path.</summary>
    [Test]
    public void APythonFileInADevicesFolder_IsNamed()
    {
        Plant("hardware/eye/housing.py");

        Assert.That(FindMisplacedScripts(_base), Is.EqualTo(new[] { "hardware/eye/housing.py" }));
    }

    /// <summary>A Python file deep below hardware/ is named, whatever the case of its ending.</summary>
    [Test]
    public void ADeepPythonFile_IsNamed()
    {
        Plant("hardware/eye/electronics/tools/Make.PY");

        Assert.That(FindMisplacedScripts(_base), Is.EqualTo(new[] { "hardware/eye/electronics/tools/Make.PY" }));
    }

    /// <summary>The kept folder's scripts, and an OpenSCAD file beside a device, pass.</summary>
    [Test]
    public void TheKeptScriptsAndOpenScadFiles_Pass()
    {
        Plant("hardware/scripts/housing.py");
        Plant("hardware/scripts/deeper/shapes.py");
        Plant("hardware/eye/housing.scad");
        Plant("src/Nagwag.Other/tool.py");

        Assert.That(FindMisplacedScripts(_base), Is.Empty);
    }

    /// <summary>A folder that only starts like the kept one, hardware/scripts-old/, is not the kept one.</summary>
    [Test]
    public void AFolderThatOnlyStartsLikeTheKeptOne_IsNamed()
    {
        Plant("hardware/scripts-old/a.py");

        Assert.That(FindMisplacedScripts(_base), Is.EqualTo(new[] { "hardware/scripts-old/a.py" }));
    }

    /// <summary>Every Python file under hardware/ but the kept folder's, by its path from the root.</summary>
    private static List<string> FindMisplacedScripts(string root)
    {
        string hardware = Path.Combine(root, HardwareFolder);
        if (!Directory.Exists(hardware)) return [];

        return RepositoryFiles.EnumerateFiles(hardware, "*")
            .Where(file => file.EndsWith(".py", StringComparison.OrdinalIgnoreCase))
            .Select(file => RepositoryFiles.PathFromRoot(root, file))
            .Where(path => !path.StartsWith(KeptFolder, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Writes an empty file at this path, from the planted repository's root.</summary>
    private void Plant(string path)
    {
        string file = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "");
    }
}
