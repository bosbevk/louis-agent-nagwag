using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli.Starting;

namespace Nagwag.Bench.Cli.Tests.Starting;

/// <summary>
/// What becomes of a settings file a person damaged by hand. Whatever is wrong with it, the error names the file and
/// holds nothing that stands in it, however much of the error is printed.
/// </summary>
public sealed class BenchHostTests
{
    /// <summary>How each key in these files ends. None of them was ever a key.</summary>
    private const string MadeUp = "made-up-key";

    private string _folder = string.Empty;

    /// <summary>The settings file, where the builder looks for it.</summary>
    private string SettingsFile => Path.Combine(_folder, "appsettings.json");

    /// <summary>An empty folder of the test's own.</summary>
    [SetUp]
    public void MakeTheFolder() => _folder = Directory.CreateTempSubdirectory("bench-host-").FullName;

    /// <summary>The folder goes once the test is done.</summary>
    [TearDown]
    public void RemoveTheFolder() => Directory.Delete(_folder, recursive: true);

    /// <summary>
    /// A value without its quotes, by the letters .NET takes for the start of a word of its own and by another one, a
    /// file that breaks off, and a setting that stands there twice. The keys beside the fault are as safe as the one
    /// that is in it.
    /// </summary>
    [TestCase("""{ "One": tru-made-up-key, "Two": "second-made-up-key" }""", TestName = "TheStartOfTrue")]
    [TestCase("""{ "One": fal-made-up-key, "Two": "second-made-up-key" }""", TestName = "TheStartOfFalse")]
    [TestCase("""{ "One": nul-made-up-key, "Two": "second-made-up-key" }""", TestName = "TheStartOfNull")]
    [TestCase("""{ "One": sk-made-up-key, "Two": "second-made-up-key" }""", TestName = "AnotherLetter")]
    [TestCase("""{ "One": "made-up-key, "Two": "second-made-up-key" }""", TestName = "AQuoteLostAtTheEnd")]
    [TestCase("""{ "One": "made-up-key", "Two": "second-made-up-key" """, TestName = "AFileThatBreaksOff")]
    [TestCase("""{ "One": "made-up-key", "One": "second-made-up-key" }""", TestName = "ASettingTwice")]
    public void ADamagedFile_IsNamed_AndNothingInItIsTold(string damaged)
    {
        File.WriteAllText(SettingsFile, damaged);

        var stopped = Assert.Catch(() => CreateBuilder())!;

        Assert.Multiple(() =>
        {
            Assert.That(stopped.ToString(), Does.Not.Contain(MadeUp), "all of it, as a crash prints it");
            Assert.That(stopped, Is.TypeOf<DamagedSettingsException>());
            Assert.That(stopped.Message, Does.Contain(SettingsFile));
            Assert.That(stopped.Message, Does.Contain("dotnet user-secrets set"));
        });
    }

    /// <summary>
    /// With a setting that stands there twice the person reads which one, since that is how they find it.
    /// </summary>
    [Test]
    public void ASettingThatStandsThereTwice_IsNamed()
    {
        File.WriteAllText(SettingsFile, """{ "Some:Setting": "made-up-key", "Some:Setting": "second-made-up-key" }""");

        var stopped = Assert.Throws<DamagedSettingsException>(() => CreateBuilder())!;

        Assert.That(stopped.Message, Does.Contain("Some:Setting"));
    }

    /// <summary>A file with nothing wrong is read as ever.</summary>
    [Test]
    public void AWholeFile_IsRead()
    {
        File.WriteAllText(SettingsFile, """{ "Some:Setting": "its value" }""");

        using var settings = CreateBuilder().Configuration;

        Assert.That(settings["Some:Setting"], Is.EqualTo("its value"));
    }

    /// <summary>The builder on the test's own folder, outside Development so it reads nobody's secrets.</summary>
    private HostApplicationBuilder CreateBuilder()
    {
        var here = new HostApplicationBuilderSettings
        {
            ContentRootPath = _folder,
            EnvironmentName = Environments.Production
        };
        return BenchHost.CreateBuilder(here);
    }
}
