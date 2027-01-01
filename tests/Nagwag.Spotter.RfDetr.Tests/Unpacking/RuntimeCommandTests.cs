using Nagwag.Bench.Checks.Unpacking;

namespace Nagwag.Spotter.RfDetr.Tests.Unpacking;

/// <summary>What a person gets for typing "runtime": words for what was done, and a code that says if it was.</summary>
public sealed class RuntimeCommandTests
{
    private string _data = "";

    /// <summary>Gives each test a folder for the computer's local data.</summary>
    [SetUp]
    public void MakeTheFolder() => _data = Directory.CreateTempSubdirectory("nagwag-runtime-command-").FullName;

    /// <summary>Takes it away.</summary>
    [TearDown]
    public void DeleteTheFolder() => Directory.Delete(_data, recursive: true);

    /// <summary>With no wheel named it says how, and which wheel, and ends as a run that did nothing.</summary>
    [Test]
    public async Task WithoutAWheel_ItSaysHow()
    {
        var (code, said) = await RunAsync([]);

        Assert.That(code, Is.Not.Zero);
        Assert.That(said, Does.Contain("-- runtime <wheel>")
            .And.Contain("openvino-2026.5.1-23908-cp313-cp313-win_amd64.whl")
            .And.Contain("-- runtime card <onnxruntime> <directml>"));
    }

    /// <summary>The card's two packages are refused by what they are too, and "card" alone is no wheel.</summary>
    [TestCase(true, "microsoft.ai.directml.1.15.4.nupkg, so nothing was written")]
    [TestCase(false, "-- runtime <wheel>")]
    public async Task TheCardsPackages_AreChecked(bool areNamed, string says)
    {
        var file = Path.Combine(_data, "some.nupkg");
        File.WriteAllBytes(file, [1, 2, 3]);

        var (code, said) = await RunAsync(areNamed ? ["card", file, file] : ["card"]);

        Assert.That(code, Is.Not.Zero);
        Assert.That(said, Does.Contain(says));
        Assert.That(Directory.EnumerateDirectories(_data), Is.Empty);
    }

    /// <summary>A file that isn't the wheel we know is said to be another one, and nothing is made.</summary>
    [Test]
    public async Task AnotherFile_IsSaidToBeNotTheWheel()
    {
        var file = Path.Combine(_data, "some.whl");
        File.WriteAllBytes(file, [1, 2, 3]);

        var (code, said) = await RunAsync([file]);

        Assert.That(code, Is.Not.Zero);
        Assert.That(said, Does.Contain("so nothing was written"));
        Assert.That(Directory.EnumerateDirectories(_data), Is.Empty);
    }

    /// <summary>The wheel we know is this one, from PyPI, and no other.</summary>
    [Test]
    public void TheWheel_IsTheOneFromPyPi() =>
        Assert.That(
            RuntimeCommand.WheelSha256,
            Is.EqualTo("1640e3b5c5c9b43c74ad75b6bd04da657b1302f3bab6cdb46372b3a362bb6b6d"));

    /// <summary>Runs the command with these words, and gives its code and what it wrote.</summary>
    private async Task<(int Code, string Said)> RunAsync(IReadOnlyList<string> words)
    {
        using var screen = new StringWriter();
        var code = await RuntimeCommand.RunAsync(words, _data, screen, CancellationToken.None);
        return (code, screen.ToString());
    }
}
