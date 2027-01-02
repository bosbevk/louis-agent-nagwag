using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Nagwag.Bench.Cli.Photos;
using Nagwag.Bench.Cli.Photos.Viewing;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Cli.Starting.Sections.Finding;
using Nagwag.Bench.Cli.Starting.Sections.Keeping;
using Nagwag.Bench.Cli.Starting.Sections.Reaching;
using Nagwag.Bench.Cli.Starting.Sections.Scenes;
using Nagwag.Bench.Cli.Starting.Sections.Warming;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Settings;

/// <summary>
/// The chat's appsettings.json is the one place a person sees its settings: every setting the chat can take stands in
/// it, but a secret, and nothing else does. What the chat can take is what it asks for as it is put together, and what
/// stands there is the framework's default unless it is a choice of ours.
/// </summary>
public sealed class EverySettingTests
{
    /// <summary>The ends of a key's name that mark its value as a secret: a committed file's, and many keys.</summary>
    private static readonly string[] SecretEndings = [.. BenchSettingsTests.NeverCommitted, "Keys"];

    /// <summary>The other keys asked for that the file doesn't give, each with why.</summary>
    private static readonly Dictionary<string, string> LeftOut = new(StringComparer.OrdinalIgnoreCase)
    {
        ["servicesStartConcurrently"] = ".NET's own, of any host",
        ["servicesStopConcurrently"] = ".NET's own, of any host",
        ["shutdownTimeoutSeconds"] = ".NET's own, of any host",
        ["startupTimeoutSeconds"] = ".NET's own, of any host",
        ["Agent:DefaultVoice"] = "no setting: the framework takes it from its catalogue",
        ["Agent:KeepsRecordings"] = "no setting: the framework works it out from ReplayDirectory",
        ["Agent:SkillAuthorityAddress"] = "no setting: the framework works it out from SkillAuthority",
        ["Agent:Scripts:Account"] = "no setting: the framework works it out from RunAs"
    };

    /// <summary>
    /// The settings where the file says what we want, whatever the framework would take without them. Every other
    /// value in it is the framework's own default.
    /// </summary>
    private static readonly string[] OurChoices =
    [
        "Agent:WorkspaceRoot",
        "Agent:LogDirectory",
        "Agent:LogContent",
        "Agent:ConsoleLog",
        "Agent:PricesFile",
        "Agent:ToolSearch",
        "Llm:Profile",
        "Llm:Profiles:anthropic:Provider",
        "Llm:Profiles:anthropic:Model",
        "Llm:Profiles:anthropic:Alias",
        "Llm:Profiles:anthropic:Endpoint",
        "Llm:Profiles:anthropic:Thinking",
        "Llm:Profiles:sonnet",
        "Llm:Profiles:ollama",
        "Llm:Profiles:gemma",
        "ModelPictures",
        "ModelScenes",
        "ModelServers",
        "Pictures:GoToTheAi",
        "Pictures:StayHere",
        "Pictures:OpenByThemselves",
        "Pictures:LookByThemselves",
        "EyeParts",
        "McpServers:Servers:eye:Address",
        "McpServers:Servers:eye:Trusted",
        "McpServers:Servers:eye:Tools",
        "McpServers:Servers:eye:ReadsLinks",
        "EyeWithMotors:Tools"
    ];

    /// <summary>The maps with no entry, which stand in the file as an empty object.</summary>
    private static readonly string[] EmptyMaps = ["Agent:AgentPeers", "Agent:LookupLlms"];

    private IReadOnlyCollection<string> _asked = [];

    /// <summary>Each key of the committed file, a section's too, with what stands there.</summary>
    private Dictionary<string, string?> _file = [];

    /// <summary>The committed file.</summary>
    private static string SettingsFile => RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json");

    /// <summary>Both sides of every comparison are read once: the file, and what the chat asks for.</summary>
    [OneTimeSetUp]
    public void ReadTheFile_AndPutTheChatTogether()
    {
        _file = new ConfigurationBuilder().AddJsonFile(SettingsFile).Build().AsEnumerable()
            .ToDictionary(StringComparer.OrdinalIgnoreCase);
        _asked = ReadAsked();
    }

    /// <summary>A setting nobody can see in the file is one nobody knows about.</summary>
    [Test]
    public void EverySettingTheChatAsksFor_StandsInTheFile()
    {
        var missing = _asked.Where(key => !IsSecret(key) && !LeftOut.ContainsKey(key) && !_file.ContainsKey(key))
            .Order().ToList();

        Assert.That(missing, Is.Empty,
            $"Put these in src/Nagwag.Bench.Cli/appsettings.json at what the chat uses: {string.Join(", ", missing)}");
    }

    /// <summary>A key nothing reads, a misspelt one among them, would look like a setting and change nothing.</summary>
    [Test]
    public void EveryKeyInTheFile_IsOneTheChatAsksFor()
    {
        var unread = _file.Keys.Where(key => !_asked.Any(asked => IsAtOrUnder(asked, key)));

        Assert.That(unread.Order(), Is.Empty);
    }

    /// <summary>A secret stays out, not even empty, and so does every key left out.</summary>
    [Test]
    public void NoSecret_AndNoKeyLeftOut_IsInTheFile()
    {
        var there = _file.Keys.Where(key => IsSecret(key) || LeftOut.ContainsKey(key));

        Assert.That(there.Order(), Is.Empty);
    }

    /// <summary>
    /// A secret is told by its name, so a new one that is skipped is looked at first. CarriesToken is a yes or no,
    /// and stays out with them since a committed file may hold no key that ends so.
    /// </summary>
    [Test]
    public void TheKeysSkippedAsSecrets_AreThese()
    {
        Assert.That(_asked.Where(IsSecret), Is.EquivalentTo(new[]
        {
            "Agent:AuditHashKey",
            "Agent:DefaultPeerApiKey",
            "Agent:GoogleSearchApiKey",
            "Agent:PeerKeys",
            "Agent:SkillAuthorityApiKey",
            "Agent:TavilyApiKey",
            "Llm:Profiles:anthropic:ApiKey",
            "Llm:Profiles:gemma:ApiKey",
            "Llm:Profiles:ollama:ApiKey",
            "Llm:Profiles:sonnet:ApiKey",
            "McpServers:Servers:eye:CarriesToken",
            "McpServers:Servers:eye:Hash",
            "EyeWithoutMotors:Hash"
        }));
    }

    /// <summary>A key the chat no longer asks for leaves the list.</summary>
    [Test]
    public void EveryKeyLeftOut_IsStillAskedFor() => Assert.That(LeftOut.Keys, Is.SubsetOf(_asked));

    /// <summary>
    /// The chat asks for nothing inside a section that is empty, so an empty one would hide its settings from the
    /// tests above.
    /// </summary>
    [Test]
    public void NoSectionStandsEmpty_ButAMapWithNoEntry()
    {
        var empty = _file.Where(setting => setting.Value is null &&
                                           !_file.Keys.Any(key => key != setting.Key && IsAtOrUnder(key, setting.Key)))
            .Select(setting => setting.Key);

        Assert.That(empty, Is.SubsetOf(EmptyMaps));
    }

    /// <summary>
    /// A value copied into the file that the framework later changes would hold its new default back, and nobody would
    /// know. So without any one of them the chat is put together the same.
    /// </summary>
    [Test]
    public void EveryValueThatIsNoChoiceOfOurs_IsTheFrameworksDefault()
    {
        var whole = ReadBound(_file);
        var ours = _file.Keys.Where(key => !OurChoices.Any(choice => IsAtOrUnder(key, choice)));

        var held = ours.Where(key => !_file.Keys.Any(under => under != key && IsAtOrUnder(under, key)))
            .Where(key => ReadBound(FileWithout(key)) != whole)
            .Order()
            .ToList();

        Assert.That(held, Is.Empty,
            $"Not the framework's default, so put it back or add it to OurChoices: {string.Join(", ", held)}");
    }

    /// <summary>A choice the file no longer makes leaves the list.</summary>
    [Test]
    public void EveryChoiceOfOurs_IsStillInTheFile() => Assert.That(OurChoices, Is.SubsetOf(_file.Keys));

    /// <summary>
    /// The file with this value taken out, and with it each section that held nothing else. A section left with nothing
    /// in it is one a person emptied, and the chat refuses it.
    /// </summary>
    private IEnumerable<KeyValuePair<string, string?>> FileWithout(string key) =>
        _file.Where(setting => !IsAtOrUnder(key, setting.Key) ||
                               _file.Keys.Any(other => IsAtOrUnder(other, setting.Key) && !IsAtOrUnder(key, other)));

    /// <summary>Whether this key is that one or stands under it.</summary>
    private static bool IsAtOrUnder(string key, string section) =>
        key.Equals(section, StringComparison.OrdinalIgnoreCase) ||
        key.StartsWith($"{section}:", StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether this key's name says its value is a secret.</summary>
    private static bool IsSecret(string key) =>
        SecretEndings.Any(ending => key.EndsWith(ending, StringComparison.OrdinalIgnoreCase));

    /// <summary>The keys the chat asks for as it is put together over the committed file.</summary>
    private static IReadOnlyCollection<string> ReadAsked()
    {
        // Added last, so it is asked first for every key, one that stands nowhere too.
        var recorded = new RecordedSettings();
        PutTheChatTogether(settings => settings.AddJsonFile(SettingsFile).Add(recorded));

        // An Eye without motors has a yes of its own, asked for only when the chat is with one.
        var recordedWithoutMotors = new RecordedSettings();
        PutTheChatTogether(settings => settings.AddJsonFile(SettingsFile).Add(recordedWithoutMotors),
            hasNoMotors: true);
        return recorded.Asked.Union(recordedWithoutMotors.Asked, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Everything the chat binds its settings into, over these, as one text to compare.</summary>
    private static string ReadBound(IEnumerable<KeyValuePair<string, string?>> values)
    {
        // A section that holds keys has no value of its own in a file, so none is made up for it here: a null there
        // is one a person wrote, and the chat refuses it.
        var written = values.ToList();
        var asInTheFile = written.Where(setting => setting.Value is not null ||
            !written.Any(under => under.Key != setting.Key && IsAtOrUnder(under.Key, setting.Key)));
        var bound = PutTheChatTogether(settings => settings.AddInMemoryCollection(asInTheFile));

        // .NET's own options hold code, not settings of ours, and can't be written as text.
        return JsonSerializer.Serialize(bound.Where(options =>
            !options.GetType().Namespace!.StartsWith("Microsoft.", StringComparison.Ordinal)));
    }

    /// <summary>
    /// Puts the chat together over these settings, as the program does, and gives each options object it bound. None
    /// of .NET's own sources are read, so nothing of this machine's is, and its Logging settings are never asked for.
    /// </summary>
    private static List<object> PutTheChatTogether(Action<IConfigurationBuilder> addSettings, bool hasNoMotors = false)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        addSettings(builder.Configuration);

        // What Program.cs reads for itself, in its order, around the agent it adds.
        BenchComposition.HasModel(builder.Configuration);
        BenchComposition.FindMissingKey(builder.Configuration);
        BenchComposition.FindAddressToAsk(builder.Configuration);
        var limits = ChatLimits.ReadFrom(builder.Configuration);
        EyeLineOptions.ReadFrom(builder.Configuration);
        SpotterOptions.ReadFrom(builder.Configuration);
        MaybePersonOptions.ReadFrom(builder.Configuration);
        KeptPhotosOptions.ReadFrom(builder.Configuration);
        var picturesGoToTheAi = PictureConsent.IsGiven(builder.Configuration);
        PictureConsent.StaysHere(builder.Configuration);
        ModelPictures.RequireReadable(builder.Configuration);
        ModelScenes.RequireReadable(builder.Configuration);
        ModelServers.RequireReadable(builder.Configuration);
        ModelWarmthOptions.RequireReadable(builder.Configuration);
        EventPhotoSwitch.ReadFrom(builder.Configuration);
        LookSwitch.IsOn(builder.Configuration);
        // With no place for them no folder is made or cleared.
        using var photos = PhotoFolder.Open(null, leavesItsPhotos: false, TimeProvider.System);
        BenchComposition.AddTo(builder, photos, new WindowsPhotoViewer(), () => TextWriter.Null, picturesGoToTheAi,
            limits, hasNoMotors: hasNoMotors);

        using var host = builder.Build();
        return ReadEveryOption(builder.Services, host.Services);
    }

    /// <summary>
    /// Reads each options type the chat registered, since a section that is bound only when somebody wants it is asked
    /// for only then.
    /// </summary>
    private static List<object> ReadEveryOption(IServiceCollection registered, IServiceProvider services) =>
    [
        .. registered.Select(service => service.ServiceType)
            .Where(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IConfigureOptions<>))
            .Select(type => typeof(IOptions<>).MakeGenericType(type.GetGenericArguments()))
            .Distinct()
            .Select(type => type.GetProperty(nameof(IOptions<object>.Value))!
                .GetValue(services.GetRequiredService(type))!)
    ];
}
