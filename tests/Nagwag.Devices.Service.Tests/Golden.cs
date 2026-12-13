using System.Text;

namespace Nagwag.Devices.Service.Tests;

/// <summary>
/// Holds a text to its golden file in the repository, so a change to what the model reads is made on purpose and its
/// diff is reviewed. With LOUIS_UPDATE_GOLDEN=1 it writes the file instead, except on CI, where a golden is never
/// written.
/// </summary>
internal static class Golden
{
    /// <summary>The variable that, set to 1, writes each golden instead of comparing it.</summary>
    private const string UpdateVariable = "LOUIS_UPDATE_GOLDEN";

    /// <summary>The variable a CI runner sets to true.</summary>
    private const string CiVariable = "CI";

    /// <summary>The file that marks the repository's root.</summary>
    private const string Solution = "Nagwag.slnx";

    /// <summary>UTF-8 with no byte order mark, so the file's first bytes are its text.</summary>
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    /// Fails unless <paramref name="actual"/> is the text of the golden file at <paramref name="relativePath"/>,
    /// relative to the folder holding Nagwag.slnx, both sides' line ends made <c>\n</c>; or writes it, when asked.
    /// </summary>
    public static void Match(string relativePath, string actual)
    {
        var path = Path.Combine(RepositoryRoot(), relativePath);
        var text = $"{actual.ReplaceLineEndings("\n").TrimEnd('\n')}\n";
        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
        {
            Write(path, relativePath, text);
        }

        Assert.That(File.Exists(path), Is.True,
            $"No golden file {relativePath}; run with {UpdateVariable}=1 to write it, then review it.");
        var golden = File.ReadAllText(path).ReplaceLineEndings("\n");
        var difference = FirstDifference(golden, text);
        const string rerun = $"If that is intended, rerun with {UpdateVariable}=1 and review the diff.";
        Assert.That(text, Is.EqualTo(golden), $"{relativePath} differs at {difference}\n{rerun}");
    }

    /// <summary>The first line the two texts don't share, as the golden has it and as it was made.</summary>
    private static string FirstDifference(string golden, string made)
    {
        var goldenLines = golden.Split('\n');
        var madeLines = made.Split('\n');
        var line = 0;
        while (line < goldenLines.Length && line < madeLines.Length && goldenLines[line] == madeLines[line])
        {
            line++;
        }

        return $"line {line + 1}:\n  golden {Line(goldenLines)}\n  made   {Line(madeLines)}";

        string Line(string[] lines) => line < lines.Length ? lines[line].Trim() : "(no line)";
    }

    /// <summary>Writes the golden and passes, or fails with nothing written when the run is on CI.</summary>
    private static void Write(string path, string relativePath, string text)
    {
        var onCi = string.Equals(Environment.GetEnvironmentVariable(CiVariable), "true",
            StringComparison.OrdinalIgnoreCase);
        Assert.That(onCi, Is.False,
            $"A golden is never written on CI, so {relativePath} was left as it is; unset {UpdateVariable}.");

        File.WriteAllText(path, text, Utf8);
        Assert.Pass($"Wrote {relativePath}; review its diff before committing.");
    }

    /// <summary>The folder holding Nagwag.slnx, found by climbing from where the tests run.</summary>
    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, Solution)))
        {
            folder = folder.Parent;
        }

        Assert.That(folder, Is.Not.Null, "The tests don't run inside the repository.");
        return folder!.FullName;
    }
}
