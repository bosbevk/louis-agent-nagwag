using Nagwag.Testing;

namespace Nagwag.Pictures.Tests.Strip;

/// <summary>
/// The sheets of letters the Eye draws its strip from are what the two fonts beside this test draw. The Eye has no
/// drawing library, so they are drawn here and committed.
/// </summary>
public sealed class BakedLettersTests
{
    private const string UpdateVariable = "LOUIS_UPDATE_GOLDEN";
    private const string CiVariable = "CI";
    private const string Letters = "src/Nagwag.Devices.Service/Frames/Strip/Letters";

    /// <summary>
    /// Each sheet, named for the height of the strip it is made for, with the sizes of its name and its time. On a
    /// system other than Windows the edges may be drawn differently, so nothing is compared there.
    /// </summary>
    [TestCase(61, 35, 27)]
    [TestCase(34, 19, 15)]
    [TestCase(27, 16, 13)]
    [TestCase(24, 14, 13)]
    public void ASheet_IsWhatTheFontsDraw(int stripHeight, int nameSize, int timeSize)
    {
        if (!OperatingSystem.IsWindows())
            Assert.Ignore("The sheets are drawn and compared on Windows alone.");

        var path = RepositoryFolder.PathOf($"{Letters}/strip-{stripHeight}.pgm");
        var drawn = LetterDrawing.DrawSheet(nameSize, timeSize);
        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
        {
            Assert.That(Environment.GetEnvironmentVariable(CiVariable), Is.Null, "A sheet is never written on CI.");
            File.WriteAllBytes(path, drawn);
            Assert.Pass($"Wrote {path}; look at a strip drawn from it before committing.");
        }

        Assert.That(File.Exists(path), Is.True, $"No sheet {path}; run with {UpdateVariable}=1 to draw it.");
        Assert.That(File.ReadAllBytes(path).AsSpan().SequenceEqual(drawn), Is.True, $"{path} is out of date.");
    }
}
