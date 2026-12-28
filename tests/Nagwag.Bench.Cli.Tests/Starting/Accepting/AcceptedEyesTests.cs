using Nagwag.Bench.Cli.Starting.Accepting;

namespace Nagwag.Bench.Cli.Tests.Starting.Accepting;

/// <summary>Reading the list of shipped hashes from beside the program.</summary>
[TestFixture]
public sealed class AcceptedEyesTests
{
    private string _folder = "";

    [SetUp]
    public void MakeFolder() => _folder = Directory.CreateTempSubdirectory("accepted-").FullName;

    [TearDown]
    public void RemoveFolder() => Directory.Delete(_folder, recursive: true);

    [Test]
    public void TheList_IsReadByKind()
    {
        Write("""{ "WithMotors": ["a", "b"], "WithoutMotors": ["c"] }""");

        var accepted = AcceptedEyes.ReadFrom(_folder);

        Assert.Multiple(() =>
        {
            Assert.That(accepted.For(hasNoMotors: false), Is.EqualTo(new[] { "a", "b" }));
            Assert.That(accepted.For(hasNoMotors: true), Is.EqualTo(new[] { "c" }));
        });
    }

    [TestCase(null)]
    [TestCase("not json")]
    [TestCase("null")]
    [TestCase("""{ "WithMotors": ["a"] }""")]
    [TestCase("""{ "WithMotors": null, "WithoutMotors": [] }""")]
    public void AMissingOrDamagedList_AcceptsNothing(string? text)
    {
        if (text is not null) Write(text);

        Assert.That(AcceptedEyes.ReadFrom(_folder), Is.EqualTo(AcceptedEyes.None));
    }

    private void Write(string text) => File.WriteAllText(Path.Combine(_folder, AcceptedEyes.FileName), text);
}
