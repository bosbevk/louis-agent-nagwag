using LouisAgent.Core.Config.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Testing;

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
    /// The committed file leaves many settings blank, and a wrong blank from the environment is quoted as nothing, as
    /// they all are. Only the one that is wrong is named.
    /// </summary>
    [Test]
    public void AWrongBlankFromTheEnvironment_IsTheOnlyOneNamed()
    {
        const string variable = "Agent__UsageLedger";
        WriteTheCommittedSettings();
        var before = Environment.GetEnvironmentVariable(variable);
        try
        {
            Environment.SetEnvironmentVariable(variable, "");

            var stopped = Assert.Throws<DamagedSettingsException>(() => CreateBuilder())!;

            Assert.That(NamedIn(stopped), Is.EqualTo(new[] { "Agent:UsageLedger" }));
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, before);
        }
    }

    /// <summary>A wrong blank in the committed file itself is the one named, among the right ones.</summary>
    [Test]
    public void AWrongBlankInTheFile_IsTheOnlyOneNamed()
    {
        WriteTheCommittedSettings("\"UsageLedger\": true", "\"UsageLedger\": \"\"");

        var stopped = Assert.Throws<DamagedSettingsException>(() => CreateBuilder())!;

        Assert.That(NamedIn(stopped), Is.EqualTo(new[] { "Agent:UsageLedger" }));
    }

    /// <summary>A blank the framework's check refuses without quoting it is named by where the check says.</summary>
    [Test]
    public void ABlankAliasInTheFile_IsTheOnlyOneNamed()
    {
        WriteTheCommittedSettings("\"Alias\": \"haiku\"", "\"Alias\": \"\"");

        var stopped = Assert.Throws<DamagedSettingsException>(() => CreateBuilder())!;

        Assert.That(NamedIn(stopped), Is.EqualTo(new[] { "Llm:Profiles:anthropic:Alias" }));
    }

    /// <summary>
    /// A word that other settings hold rightly, such as off, names only the setting it is wrong for: whether .NET says
    /// where it stands, as with the first, or the framework's own check says its name before the word.
    /// </summary>
    [TestCase("Agent:ConsoleLog")]
    [TestCase("Agent:HostTimeZone")]
    [TestCase("Llm:Profiles:anthropic:CacheTtl")]
    public void AWrongWordOtherSettingsHold_NamesOnlyItsOwn(string setting)
    {
        WriteTheCommittedSettings();

        var stopped = Assert.Throws<DamagedSettingsException>(() => CreateBuilder($"--{setting}=off"))!;

        Assert.That(NamedIn(stopped), Is.EqualTo(new[] { setting }));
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
            Assert.That(stopped.Message, Does.Contain("with the publish command on the chat's page."));
            Assert.That(stopped.Message, Does.Not.Contain("Rider"));
            Assert.That(stopped.ToString(), Does.Not.Contain(MadeUp));
        });
    }

    /// <summary>A wrong number in a section of ours stops the start too, in one line that names it.</summary>
    [Test]
    public void AWrongNumberInOurOwnSection_StopsTheStart()
    {
        WriteTheCommittedSettings("\"AnswerTokens\": 4000", "\"AnswerTokens\": 8001");

        var stopped = Assert.Throws<DamagedSettingsException>(() => CreateBuilder())!;

        Assert.That(stopped.Message, Is.EqualTo(
            "PictureReading:AnswerTokens is outside its range: it may be from 1000 to 8000. " +
            "Mend it, or take it away, wherever you set it."));
    }

    /// <summary>So does what the spotter doesn't take, in either of its two sections.</summary>
    [TestCase("\"BoxScore\": 0.3", "\"BoxScore\": 0.2", "ModelSpotting:spotter:BoxScore")]
    [TestCase("\"On\": false", "\"On\": \"nee\"", "Spotter:On")]
    public void AWrongValueOfTheSpotters_StopsTheStart(string was, string planted, string named)
    {
        WriteTheCommittedSettings(was, planted);

        var stopped = Assert.Throws<DamagedSettingsException>(() => CreateBuilder())!;

        Assert.That(stopped.Message, Does.StartWith(named));
    }

    /// <summary>
    /// A file that turns wrong once the builder was made ends nothing: the program goes on with what it read, so no
    /// later reading of it stops on a value and prints it.
    /// </summary>
    [Test]
    public async Task AFileThatTurnsWrongAfterItWasRead_EndsNothing()
    {
        const string setting = "Llm:Profiles:anthropic:MaxRetries";
        WriteTheCommittedSettings();
        using var settings = CreateBuilder().Configuration;
        // Another reader of the same file, which does follow it, says when a follower would have read it again.
        var follower = new ConfigurationBuilder()
            .AddJsonFile(SettingsFile, optional: false, reloadOnChange: true).Build();
        using var following = (IDisposable)follower;

        WriteTheCommittedSettings("\"MaxRetries\": 2", "\"MaxRetries\": \"made-up-key\"");
        Assert.That(() => follower[setting], Is.EqualTo(MadeUp).After(10_000, 50));
        await Task.Delay(TimeSpan.FromSeconds(1));

        Assert.Multiple(() =>
        {
            Assert.That(settings[setting], Is.EqualTo("2"));
            Assert.That(() => CoreSettingsBinding.From(settings), Throws.Nothing);
        });
    }

    /// <summary>A bad Eye setting stops the start, naming only the key and never its value.</summary>
    /// <param name="file">The settings as written.</param>
    /// <param name="key">The setting to mend.</param>
    /// <param name="value">What the error must leave out.</param>
    [TestCase("""{ "EyePhotos": { "Time": null } }""", "EyePhotos:Time", "null")]
    [TestCase("""{ "EyeHealth": { "Extra": "hidden" } }""", "EyeHealth:Extra", "hidden")]
    [TestCase("""{ "EyeHealth": { "Patience": "00:00:16" } }""", "EyeHealth:Patience", "00:00:16")]
    [TestCase("""{ "EyePhotos": { "SaidLetters": 99 } }""", "EyePhotos:SaidLetters", "99")]
    [TestCase("""{ "EyePhotos": { "TurnWait": "00:00:19" } }""", "EyePhotos:TurnWait", "00:00:19")]
    [TestCase("""{ "EyePhotos": { "TurnWait": "00:01:01" } }""", "EyePhotos:TurnWait", "00:01:01")]
    [TestCase("""{ "EventPhotos": { "LookFor": "00:00:11" } }""", "EventPhotos:LookFor", "00:00:11")]
    public void ABadEyeSetting_StopsTheStart(string file, string key, string value)
    {
        File.WriteAllText(SettingsFile, file);

        var stopped = Assert.Throws<DamagedSettingsException>(() => CreateBuilder())!;

        Assert.That(stopped.Message, Does.Contain(key).And.Not.Contain(value));
    }

    /// <summary>
    /// A misspelt switch would stay off without a word, so one no setting takes stops the start, by its name alone.
    /// What the one that opens photos holds never does, since anything but true is off there. The old name of the one
    /// that sends them to the AI is still known, at true.
    /// </summary>
    [TestCase("""{ "Pictures": { "OpenByThemselfs": "hidden" } }""", "No setting takes Pictures:OpenByThemselfs.")]
    [TestCase("""{ "Pictures": { "OpenByThemselves": { "Extra": "hidden" } } }""",
        "No setting takes Pictures:OpenByThemselves:Extra.")]
    [TestCase("""{ "Pictures": "hidden" }""", "Pictures holds no group of settings.")]
    [TestCase("""{ "Pictures": null }""", "Pictures holds no group of settings.")]
    [TestCase("""{ "Pictures": { "GoToTheAi": false, "openbythemselves": "maybe" } }""", null)]
    [TestCase("""{ "Pictures": { "GoToClaude": true, "OpenByThemselves": null } }""", null)]
    public void AStrayPictureSetting_StopsTheStart(string file, string? said)
    {
        File.WriteAllText(SettingsFile, file);
        if (said is null)
        {
            Assert.That(() => CreateBuilder(), Throws.Nothing);
            return;
        }

        var stopped = Assert.Throws<DamagedSettingsException>(() => CreateBuilder())!;

        Assert.That(stopped.Message, Is.EqualTo($"{said} Take it away, wherever you set it."));
    }

    /// <summary>
    /// The two switches that are on when nothing is said stop the start on what nobody can read, and so does a no under
    /// the old name.
    /// </summary>
    [TestCase("""{ "Pictures": { "GoToTheAi": "hidden" } }""", "Pictures:GoToTheAi")]
    [TestCase("""{ "Pictures": { "LookByThemselves": null } }""", "Pictures:LookByThemselves")]
    [TestCase("""{ "Pictures": { "GoToClaude": false } }""", "set \"Pictures:GoToTheAi\" false")]
    public void AnUnreadSwitch_OrANoUnderTheOldName_StopsTheStart(string file, string said)
    {
        File.WriteAllText(SettingsFile, file);

        var stopped = Assert.Throws<DamagedSettingsException>(() => CreateBuilder())!;

        Assert.That(stopped.Message, Does.Contain(said).And.Not.Contain("hidden"));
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
    /// The program's own settings file in the test's folder, with one piece of it written another way when that is
    /// given, which it must hold.
    /// </summary>
    private void WriteTheCommittedSettings(string? piece = null, string? instead = null)
    {
        var committed = File.ReadAllText(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"));
        if (piece is not null) Assert.That(committed, Does.Contain(piece));
        File.WriteAllText(SettingsFile, piece is null ? committed : committed.Replace(piece, instead));
    }

    /// <summary>The settings these words name, each on a line of its own, apart from the command.</summary>
    private static List<string> NamedIn(DamagedSettingsException stopped) =>
    [
        .. stopped.Message.Split('\n')
            .Where(line => line.StartsWith("  ", StringComparison.Ordinal) && !line.Contains("dotnet "))
            .Select(line => line.Trim())
    ];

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
        return BenchHost.CreateBuilder(out _, here);
    }
}
