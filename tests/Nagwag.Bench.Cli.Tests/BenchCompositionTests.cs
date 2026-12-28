using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Hosting;
using LouisAgent.Core.Mcp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Photos;
using Nagwag.Bench.Cli.Photos.Viewing;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests;

/// <summary>What the composition says of the settings before anything is started on them.</summary>
public sealed class BenchCompositionTests
{
    /// <summary>Where the committed settings' one model takes its key from.</summary>
    private const string CommittedKey = "Llm:Profiles:anthropic:ApiKey";

    /// <summary>Where a model of the person's own takes its key from.</summary>
    private const string OwnKey = "Llm:Profiles:mine:ApiKey";

    /// <summary>Where the settings say the Eye answers.</summary>
    private const string AddressSetting = "McpServers:Servers:eye:Address";

    /// <summary>The chat's limits as they are when nobody set one.</summary>
    private static readonly ChatLimits Untouched =
        new(ReadingLimits.Default, PhotoLimits.Default, EyeHealthLimits.Default, EventPhotoLimits.Default,
            LineLimits.Default, WakeLimits.Default);

    /// <summary>
    /// The key is looked for where the chosen model takes it from, and that setting is the one named when it is
    /// missing or blank. Another model's key doesn't count.
    /// </summary>
    /// <param name="profile">The model the settings choose, one of the two they describe.</param>
    /// <param name="setting">Where a key is set.</param>
    /// <param name="key">What stands in for a person's key, or nothing when the setting isn't there at all.</param>
    /// <param name="missing">The setting to name, or nothing when there is a key to ask the model with.</param>
    [TestCase("anthropic", CommittedKey, null, CommittedKey, TestName = "AMissingKey_IsNamed")]
    [TestCase("anthropic", CommittedKey, "  ", CommittedKey, TestName = "ABlankKey_IsNamed")]
    [TestCase("anthropic", CommittedKey, "not-a-real-key", null, TestName = "AKeyThatIsSet_IsAKey")]
    [TestCase("mine", OwnKey, "not-a-real-key", null, TestName = "AnotherModelsOwnKey_IsAKey")]
    [TestCase("mine", CommittedKey, "not-a-real-key", OwnKey, TestName = "AnotherModel_WithoutItsKey_IsNamed")]
    public void TheMissingKey_IsTheChosenModels(string profile, string setting, string? key, string? missing)
    {
        var settings = new ConfigurationBuilder()
            .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Llm:Profile"] = profile,
                ["Llm:Profiles:mine:Alias"] = "mine",
                [setting] = key
            })
            .Build();

        Assert.Multiple(() =>
        {
            Assert.That(BenchComposition.FindMissingKey(settings), Is.EqualTo(missing));
            // The framework, which hands the key to the model, reads the same settings the same way.
            Assert.That(CoreSettingsBinding.From(settings).Llm.HostProfile().ApiKey is null,
                Is.EqualTo(missing is not null));
        });
    }

    /// <summary>
    /// The Eye is read where the framework calls its tools, so what the program says of an Eye is said of the one that
    /// gets the orders, on the committed address and on another alike.
    /// </summary>
    [Test]
    public void TheEyesAddress_IsTheOneTheFrameworkCallsItAt()
    {
        var committed = new ConfigurationBuilder()
            .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
            .Build();
        var moved = new ConfigurationBuilder()
            .AddConfiguration(committed)
            .AddInMemoryCollection(new Dictionary<string, string?> { [AddressSetting] = "http://127.0.0.1:6200/mcp" })
            .Build();

        Assert.Multiple(() =>
        {
            Assert.That(BenchComposition.FindAddressToAsk(committed), Is.EqualTo(FrameworksAddress(committed)));
            Assert.That(BenchComposition.FindAddressToAsk(moved), Is.EqualTo(new Uri("http://127.0.0.1:6200/mcp")));
            Assert.That(FrameworksAddress(moved), Is.EqualTo(new Uri("http://127.0.0.1:6200/mcp")));
        });
    }

    /// <summary>
    /// The Eye is asked how it is before the framework has checked its address, so only at one that is safe to ask: a
    /// whole one with no user or password in it, on this computer or over https.
    /// </summary>
    /// <param name="address">What a person's settings give, or nothing when they name no Eye.</param>
    /// <param name="asked">Whether the Eye there is asked.</param>
    [TestCase("http://localhost:5100/mcp", true)]
    [TestCase("http://[::1]:5100/mcp", true)]
    [TestCase("http://localhost.:5100/mcp", true, TestName = "ThisComputersName_WithItsClosingDot_IsAsked")]
    [TestCase("http://LocalHost.:5100/mcp", true, TestName = "ThatName_InAnyCase_IsAsked")]
    [TestCase("http://localhost..:5100/mcp", false, TestName = "TwoClosingDots_AreNeverAsked")]
    [TestCase("http://localhost.example:5100/mcp", false, TestName = "ANameThatOnlyBeginsSo_IsNeverAsked")]
    [TestCase("http://someone:word@localhost.:5100/mcp", false, TestName = "TheDottedName_WithAPassword_IsNeverAsked")]
    [TestCase("https://eye.example/mcp", true)]
    [TestCase("http://eye.example/mcp", false, TestName = "PlainHttp_ToAnotherMachine_IsNeverAsked")]
    [TestCase("http://someone:word@127.0.0.1:5100/mcp", false, TestName = "AnAddressWithAPassword_IsNeverAsked")]
    [TestCase("https://someone@eye.example/mcp", false, TestName = "AnAddressWithAUser_IsNeverAsked")]
    [TestCase("ftp://127.0.0.1/mcp", false)]
    [TestCase("127.0.0.1:5100/mcp", false)]
    [TestCase("/mcp", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public void TheEye_IsAsked_OnlyAtAnAddressThatIsSafe(string? address, bool asked)
    {
        var settings = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [AddressSetting] = address })
            .Build();

        Assert.That(BenchComposition.FindAddressToAsk(settings), Is.EqualTo(asked ? new Uri(address!) : null));
    }

    /// <summary>
    /// A photo goes to the model the settings choose, and the person reads which that is and where it runs, whoever
    /// made it.
    /// </summary>
    [TestCase(null, null, "claude-haiku-5-5", "api.anthropic.com")]
    [TestCase("a-model", "http://127.0.0.1:11434", "a-model", "this computer")]
    [TestCase("a-model", "http://localhost.:11434/v1", "a-model", "this computer")]
    [TestCase("a-model", "https://models.example:8443/v1", "a-model", "models.example")]
    [TestCase("a-model", "", "a-model", "its maker's own address")]
    public void TheReader_IsTheModelOfTheSettings(string? model, string? address, string name, string place)
    {
        var changed = new Dictionary<string, string?>();
        if (model is not null) changed["Llm:Profiles:anthropic:Model"] = model;
        if (address is not null) changed["Llm:Profiles:anthropic:Endpoint"] = address;
        var settings = new ConfigurationBuilder()
            .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
            .AddInMemoryCollection(changed).Build();

        Assert.That(BenchComposition.FindReader(settings), Is.EqualTo(new WakingHoles(name, place)));
    }

    /// <summary>
    /// The agent's host is registered once, whether or not a picture may go to the AI, so nobody who asks for every one
    /// of them starts a second.
    /// </summary>
    [Test]
    public void TheHost_IsRegisteredOnce([Values] bool picturesGoToTheAi)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Configuration.AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"));
        // With no place for them no folder is made or cleared.
        using var photos = PhotoFolder.Open(null, leavesItsPhotos: false, TimeProvider.System);

        BenchComposition.AddTo(builder, photos, new WindowsPhotoViewer(), () => TextWriter.Null, picturesGoToTheAi,
            Untouched);

        Assert.That(builder.Services.Count(service => service.ServiceType == typeof(AgentHostContext)), Is.EqualTo(1));
    }

    /// <summary>
    /// The chat's limits are read as the chat starts and handed on. So a file that turns wrong while the Eye is being
    /// asked how it is never ends the chat in a crash.
    /// </summary>
    [Test]
    public void TheAgent_IsMade_WithoutReadingTheLimitsAgain()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Configuration.AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"));
        var changedSince = new Dictionary<string, string?>
        {
            ["PictureReading:ToldLines"] = "99",
            ["EyePhotos:ReplyBytes"] = "1",
            ["EyeHealth:ReplyBytes"] = "1",
            ["EventPhotos:Between"] = "00:00:01"
        };
        builder.Configuration.AddInMemoryCollection(changedSince);
        using var photos = PhotoFolder.Open(null, leavesItsPhotos: false, TimeProvider.System);

        Assert.DoesNotThrow(() => BenchComposition.AddTo(builder, photos, new WindowsPhotoViewer(),
            () => TextWriter.Null, picturesGoToTheAi: true, Untouched));
    }

    /// <summary>The Eye's address as the framework binds it, under the name its toolset is asked for by.</summary>
    private static Uri FrameworksAddress(IConfiguration settings)
    {
        var servers = settings.GetSection(McpServersOptions.Section).Get<McpServersOptions>()!;
        return new Uri(servers.Servers[BenchComposition.Eye].Address!);
    }
}
