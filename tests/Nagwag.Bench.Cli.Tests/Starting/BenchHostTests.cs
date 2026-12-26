using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli.Starting;

namespace Nagwag.Bench.Cli.Tests.Starting;

/// <summary>
/// What becomes of settings a person damaged by hand. Whatever is wrong, the error names the file or the setting and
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

    /// <summary>
    /// A setting that holds something it doesn't take is named, and what it holds is told nowhere in the error. The key
    /// beside it, in its right place, is as safe.
    /// </summary>
    [TestCase("Thinking")]
    [TestCase("MaxRetries")]
    [TestCase("CacheTtl")]
    [TestCase("Timeout")]
    public void AValueItsSettingDoesntTake_IsNotTold(string setting)
    {
        var name = $"Llm:Profiles:anthropic:{setting}";
        File.WriteAllText(SettingsFile, $$"""
            {
              "Llm:Profile": "anthropic",
              "Llm:Profiles:anthropic:Alias": "haiku",
              "Llm:Profiles:anthropic:ApiKey": "second-made-up-key",
              "{{name}}": "sk-Made-Up-Key"
            }
            """);

        var stopped = Assert.Catch(() => CreateBuilder())!;

        Assert.Multiple(() =>
        {
            Assert.That(stopped.ToString(), Does.Not.Contain(MadeUp).IgnoreCase, "all of it, as a crash prints it");
            Assert.That(stopped, Is.TypeOf<DamagedSettingsException>());
            Assert.That(stopped.Message, Does.Contain($"  {name}"));
            Assert.That(stopped.Message, Does.Not.Contain("anthropic:ApiKey"));
        });
    }

    /// <summary>A setting with a blank it doesn't take is the one named, and not the sections above it.</summary>
    [Test]
    public void ABlankItsSettingDoesntTake_IsTheOneNamed()
    {
        File.WriteAllText(SettingsFile,
            """{ "Llm:Profiles:mine:Alias": "mine", "Llm:Profiles:mine:MaxRetries": "" }""");

        var stopped = Assert.Throws<DamagedSettingsException>(() => CreateBuilder())!;

        var named = stopped.Message.Split('\n').Where(line => line.StartsWith("  Llm", StringComparison.Ordinal));
        Assert.That(named, Is.EqualTo(new[] { "  Llm:Profiles:mine:MaxRetries" }));
    }

    /// <summary>
    /// When it can't be told which setting is wrong, as with a model's profile that lacks its alias, the person reads
    /// where to look.
    /// </summary>
    [Test]
    public void ASettingThatCantBeNamed_IsLookedForInItsSections()
    {
        File.WriteAllText(SettingsFile, """{ "Llm:Profiles:mine:ApiKey": "made-up-key" }""");

        var stopped = Assert.Throws<DamagedSettingsException>(() => CreateBuilder())!;

        Assert.That(stopped.Message, Does.Contain("  one under Agent, Llm or Limits").And.Not.Contain(MadeUp));
    }

    /// <summary>
    /// With no settings file the person reads which folder lacks it and where to start instead, and not that a setting
    /// is wrong. Their key, which they keep elsewhere, then stands in a model's profile that has nothing else.
    /// </summary>
    [Test]
    public void WithNoFile_TheFolderIsNamed_BeforeAnySetting()
    {
        var stopped = Assert.Catch(() => CreateBuilder("--Llm:Profiles:anthropic:ApiKey=made-up-key"))!;

        Assert.Multiple(() =>
        {
            Assert.That(stopped, Is.TypeOf<DamagedSettingsException>());
            Assert.That(stopped.Message, Does.Contain($"There is no appsettings.json in {_folder},"));
            Assert.That(stopped.Message, Does.Contain("From the repository's root:\n  cd src/Nagwag.Bench.Cli\n"));
            Assert.That(stopped.Message, Does.Not.Contain("Rider"));
            Assert.That(stopped.ToString(), Does.Not.Contain(MadeUp));
        });
    }

    /// <summary>A file with nothing wrong is read as ever.</summary>
    [Test]
    public void AWholeFile_IsRead()
    {
        File.WriteAllText(SettingsFile, """{ "Some:Setting": "its value" }""");

        using var settings = CreateBuilder().Configuration;

        Assert.That(settings["Some:Setting"], Is.EqualTo("its value"));
    }

    /// <summary>
    /// The builder on the test's own folder, outside Development so it reads nobody's secrets, with these settings
    /// from outside the file.
    /// </summary>
    private HostApplicationBuilder CreateBuilder(params string[] elsewhere)
    {
        var here = new HostApplicationBuilderSettings
        {
            Args = elsewhere,
            ContentRootPath = _folder,
            EnvironmentName = Environments.Production
        };
        return BenchHost.CreateBuilder(here);
    }
}
