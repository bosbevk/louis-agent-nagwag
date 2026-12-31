using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.EnvironmentVariables;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Starting.Switches;

/// <summary>The one start option that names a settings file, laid over the program's own.</summary>
public sealed class SettingsFileTests
{
    private const string Pair = "pair.json";

    /// <summary>A folder with the committed settings, as a published program has them beside it.</summary>
    private string _folder = "";

    [SetUp]
    public void MakeTheFolder()
    {
        _folder = Directory.CreateTempSubdirectory("bench-laid-").FullName;
        File.Copy(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"),
            Path.Combine(_folder, "appsettings.json"));
    }

    [TearDown]
    public void RemoveTheFolder() => Directory.Delete(_folder, recursive: true);

    /// <summary>The option goes with its file wherever it stands, and what the person asks keeps its order.</summary>
    [TestCase("", null, "")]
    [TestCase("Who is there?", null, "Who is there?")]
    [TestCase("--settings pair.json", Pair, "")]
    [TestCase("--settings pair.json|--record-eye-test|C:/tests", Pair, "--record-eye-test|C:/tests")]
    [TestCase("Who is there?|--settings pair.json", Pair, "Who is there?")]
    public void TheOption_IsTakenOutOfTheArguments(string typed, string? file, string rest)
    {
        var taken = SettingsFile.TryTake(Split(typed), out var named, out var left);

        Assert.Multiple(() =>
        {
            Assert.That(taken, Is.True);
            Assert.That(named, Is.EqualTo(file));
            Assert.That(left, Is.EqualTo(Split(rest)));
        });
    }

    /// <summary>With no name after it, a blank one or a second file nobody can say which is meant.</summary>
    [TestCase("--settings")]
    [TestCase("--settings| ")]
    [TestCase("--settings one.json|--settings two.json")]
    public void TheOptionWithoutOneName_IsRefused(string typed) =>
        Assert.That(SettingsFile.TryTake(Split(typed), out _, out _), Is.False);

    /// <summary>
    /// What stands in it counts over the program's own files, also when it is given by its whole path, and under the
    /// person's secrets, the variables and the command line. What it leaves out stays as it was.
    /// </summary>
    [Test]
    public void ItsSettings_CountOverTheProgramsOwn_Alone([Values] bool byItsWholePath)
    {
        File.WriteAllText(Path.Combine(_folder, "appsettings.Production.json"),
            """{ "Awake": { "Looks": 1 }, "Llm": { "Profile": "ollama" } }""");
        File.WriteAllText(Path.Combine(_folder, Pair),
            """{ "Awake": { "Looks": 2, "ToolCalls": 7 }, "Agents": { "ManagerAgent": { "Profile": "gemma" } } }""");

        var builder = CreateBuilder(byItsWholePath ? Path.Combine(_folder, Pair) : Pair, "--Awake:ToolCalls=8");

        var settings = builder.Configuration;
        Assert.Multiple(() =>
        {
            Assert.That(settings["Awake:Looks"], Is.EqualTo("2"));
            Assert.That(settings["Agents:ManagerAgent:Profile"], Is.EqualTo("gemma"));
            Assert.That(settings["Awake:ToolCalls"], Is.EqualTo("8"));
            Assert.That(settings["Llm:Profile"], Is.EqualTo("ollama"));
        });
    }

    /// <summary>A person's secrets and the variables stand over it, so what they chose there stays.</summary>
    [Test]
    public void TheirSecrets_AndTheVariables_CountOverIt()
    {
        File.WriteAllText(Path.Combine(_folder, "secrets.json"), """{ "Llm": { "Profile": "from the secrets" } }""");
        File.WriteAllText(Path.Combine(_folder, Pair), """{ "Llm": { "Profile": "gemma" }, "Mine": "laid" }""");
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { ContentRootPath = _folder });
        var sources = builder.Configuration.Sources;
        // The place .NET gives a person's secrets, with a file of the test's own there.
        var variables = sources.ToList().FindLastIndex(IsTheVariables);
        sources.Insert(variables, new JsonConfigurationSource { Path = "secrets.json" });

        SettingsFile.AddTo(builder, Pair);

        Assert.That(builder.Configuration["Llm:Profile"], Is.EqualTo("from the secrets"));
        Assert.That(builder.Configuration["Mine"], Is.EqualTo("laid"));
        Assert.That(sources.SkipWhile(source => source is not JsonConfigurationSource { Path: Pair })
            .Count(IsTheVariables), Is.EqualTo(1));
    }

    /// <summary>Whether this is where the environment's own variables are read.</summary>
    private static bool IsTheVariables(IConfigurationSource source) =>
        source is EnvironmentVariablesConfigurationSource { Prefix: null or "" };

    /// <summary>A key in it stops the start by its name, whatever its map calls it, and what it holds is never told.
    /// </summary>
    [TestCase("""{ "Llm": { "Profiles": { "sonnet": { "ApiKey": "made-up" } } } }""", "Llm:Profiles:sonnet:ApiKey")]
    [TestCase("""{ "Agent": { "PeerKeys": { "friend": "made-up" } } }""", "Agent:PeerKeys:friend")]
    [TestCase("""{ "EyeWithoutMotors": { "Hash": "made-up" } }""", "EyeWithoutMotors:Hash")]
    [TestCase("""{ "Mine": { "ApiKey2": "made-up" } }""", "Mine:ApiKey2")]
    [TestCase("""{ "Mine": { "Passphrase": "made-up" } }""", "Mine:Passphrase")]
    [TestCase("""{ "ConnectionStrings": { "home": "made-up" } }""", "ConnectionStrings:home")]
    [TestCase("""{ "Mine": { "ConnectionString": "made-up" } }""", "Mine:ConnectionString")]
    [TestCase("""{ "Tokens": { "x": "made-up" } }""", "Tokens:x")]
    [TestCase("""{ "Mine": { "Note": " sk-made-up" } }""", "Mine:Note")]
    public void AKeyInIt_StopsTheStart_ByItsNameAlone(string held, string key)
    {
        File.WriteAllText(Path.Combine(_folder, Pair), held);

        var stopped = Assert.Throws<DamagedSettingsException>(() => CreateBuilder(Pair))!;

        Assert.That(stopped.Message, Does.StartWith($"{key} stands in the settings file"));
        Assert.That(stopped.ToString(), Does.Not.Contain("made-up"));
    }

    /// <summary>A blank under such a name holds nothing, nor does a yes or no, or how many tokens an answer has.
    /// </summary>
    [Test]
    public void ABlankKey_AYesOrNo_AndALength_StopNothing()
    {
        File.WriteAllText(Path.Combine(_folder, Pair), """
            { "Llm": { "Profiles": { "sonnet": { "ApiKey": "" } } },
              "ModelPictures": { "gemma": { "PacketAnswerTokens": 200 } },
              "McpServers": { "Servers": { "eye": { "CarriesToken": false } } } }
            """);

        Assert.That(() => CreateBuilder(Pair), Throws.Nothing);
    }

    /// <summary>A file that isn't there stops the start and is named, with where one is looked for.</summary>
    [Test]
    public void AFileThatIsntThere_IsNamed()
    {
        var stopped = Assert.Throws<DamagedSettingsException>(() => CreateBuilder("gone.json"))!;

        Assert.That(stopped.Message, Does.Contain($"There is no settings file {Path.Combine(_folder, "gone.json")}."));
    }

    /// <summary>A broken one is named too, and nothing that stands in it is told.</summary>
    [Test]
    public void ABrokenFile_IsNamed_AndNothingInItIsTold()
    {
        File.WriteAllText(Path.Combine(_folder, Pair), """{ "One": made-up-key }""");

        var stopped = Assert.Throws<DamagedSettingsException>(() => CreateBuilder(Pair))!;

        Assert.That(stopped.Message, Does.Contain(Path.Combine(_folder, Pair)));
        Assert.That(stopped.ToString(), Does.Not.Contain("made-up"));
    }

    /// <summary>It is checked as the program's own file is, so a wrong value in it stops the start.</summary>
    [Test]
    public void AWrongValueInIt_StopsTheStart()
    {
        File.WriteAllText(Path.Combine(_folder, Pair), """{ "ModelPictures": { "anthropic": { "LookSide": 9 } } }""");

        var stopped = Assert.Throws<DamagedSettingsException>(() => CreateBuilder(Pair))!;

        Assert.That(stopped.Message, Does.StartWith("ModelPictures:anthropic:LookSide is outside its range"));
    }

    /// <summary>The program's builder over the test's folder, with this file laid over it.</summary>
    private HostApplicationBuilder CreateBuilder(string laid, params string[] others)
    {
        var settings = new HostApplicationBuilderSettings
        {
            ContentRootPath = _folder,
            EnvironmentName = Environments.Production,
            Args = others
        };
        return BenchHost.CreateBuilder(out _, settings, laid);
    }

    /// <summary>The arguments a line of these stands for.</summary>
    private static string[] Split(string typed) =>
        typed.Length == 0 ? [] : [.. typed.Replace("--settings ", "--settings|").Split('|')];
}
