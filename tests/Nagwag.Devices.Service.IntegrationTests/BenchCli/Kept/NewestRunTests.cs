using Nagwag.Bench.Checks.Kept;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Kept;

/// <summary>Which file is the newest run of a name, when there are others that look like it.</summary>
[Category("Integration")]
public class NewestRunTests
{
    /// <summary>What a test looks for: a run of this one conversation, or of all of them.</summary>
    private static readonly string[] Wanted = ["move-a-bit", "all"];

    private string _folder = "";

    /// <summary>An empty folder for each test.</summary>
    [SetUp]
    public void CreateFolder() => _folder = Directory.CreateTempSubdirectory("newest-run-").FullName;

    /// <summary>The folder goes.</summary>
    [TearDown]
    public void DeleteFolder() => Directory.Delete(_folder, recursive: true);

    /// <summary>
    /// The time in the name decides, whichever of the names it is of, and not when a file was last written.
    /// </summary>
    [TestCase("20261223-120000-move-a-bit.json", "20261223-115959-all.json")]
    [TestCase("20261223-120000-all.json", "20261223-115959-move-a-bit.json")]
    [TestCase("20270101-000000-all.json", "20261231-235959-all.json")]
    public void TheNewest_IsTaken_ByTheTimeInItsName(string newest, string older)
    {
        Keep(newest);
        Keep(older);

        Assert.That(FindNewest(), Is.EqualTo(newest));
    }

    /// <summary>
    /// A longer id that ends the same is another conversation, and what isn't a whole run is no run, however new it is.
    /// </summary>
    [TestCase("20261224-120000-do-not-move-a-bit.json")]
    [TestCase("20261224-120000-move-a-bit-more.json")]
    [TestCase("20261224-120000-trial.json")]
    [TestCase("20261224-120000-move-a-bit.json.saving")]
    [TestCase("20261224-120000-move-a-bit.log")]
    [TestCase("20261299-120000-move-a-bit.json")]
    [TestCase("copy-of-the-run-move-a-bit.json")]
    [TestCase("move-a-bit.json")]
    public void WhatOnlyLooksLikeIt_IsLeftOut(string other)
    {
        Keep(other);
        Assert.That(FindNewest(), Is.Null);

        Keep("20261223-120000-move-a-bit.json");
        Assert.That(FindNewest(), Is.EqualTo("20261223-120000-move-a-bit.json"));
    }

    /// <summary>A folder deeper down holds what the judge made, so it isn't looked in.</summary>
    [Test]
    public void AFolderBeneath_IsNotLookedIn()
    {
        Keep(Path.Combine(Directory.CreateDirectory(Path.Combine(_folder, "judged")).Name,
            "20261224-120000-move-a-bit.json"));

        Assert.That(FindNewest(), Is.Null);
    }

    /// <summary>Before the first run there is no folder, and that is no fault.</summary>
    [Test]
    public void WithNoFolder_ThereIsNone() =>
        Assert.That(KeptRuns.FindNewest(Path.Combine(_folder, "none"), Wanted), Is.Null);

    /// <summary>A file of this name.</summary>
    private void Keep(string name) => File.WriteAllText(Path.Combine(_folder, name), "");

    /// <summary>The name of the file that is found.</summary>
    private string? FindNewest() => Path.GetFileName(KeptRuns.FindNewest(_folder, Wanted));
}
