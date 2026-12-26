using System.Reflection;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Hosting.Composition;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Bench;

namespace Nagwag.Devices.Service.Tests.Guards;

/// <summary>
/// A setting of the service's own that is there but holds nothing stops the composition in words that name its whole
/// key. A setting left out, one that is an empty text, the bench's switches and .NET's own settings go on as they are.
/// </summary>
public sealed class NullSettingGuardTests
{
    /// <summary>The constant an options type names its section with.</summary>
    private const string SectionConstant = "Section";

    /// <summary>The setting that picks the driver the radar and the heat sensor run on.</summary>
    private const string PresenceDriver = "Composition:Presence";

    /// <summary>
    /// Each setting that any options type of the service takes, but the bench's switches, is refused when it is null. A
    /// new type is found by itself, so it fails here until its section is one of the service's own.
    /// </summary>
    [TestCaseSource(nameof(EveryKeyOfOurs))]
    public void EverySettingOfOurs_GivenNull_StopsTheComposition_NamingIt(string key) =>
        Assert.That(RefusalOf(Json(key, "null")), Is.EqualTo(NothingIn(key)));

    /// <summary>
    /// The builder refuses the same nulls by itself, so a device put together by hand, with no composition to look, is
    /// held to them too.
    /// </summary>
    [TestCaseSource(nameof(EveryKeyOfOurs))]
    public void EverySettingOfOurs_GivenNull_StopsTheBuild_NamingIt(string key)
    {
        var builder = CompleteCamera.Create(new PretendCamera());
        ((IConfigurationBuilder)builder.Configuration).AddJsonStream(Json(key, "null"));

        var refused = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.That(refused.Message.ReplaceLineEndings(" "), Is.EqualTo(NothingIn(key)));
    }

    /// <summary>
    /// The settings tried above come from every section there is but the bench's, one deep inside its section among
    /// them, so none is passed over unseen.
    /// </summary>
    [Test]
    public void TheSettingsTried_ComeFromEverySectionButTheBenchs()
    {
        var keys = EveryKeyOfOurs().ToList();

        Assert.That(keys, Is.SupersetOf(new[] { "PresenceWiring:HeatSensorPin", "Camera:Pan:MinDegrees" }));
        Assert.That(keys.Select(key => key.Split(':')[0]).Distinct().Append("Bench"),
            Is.EquivalentTo(OptionsTypes().Select(SectionOf)));
    }

    /// <summary>
    /// A bench switch, or its whole section, that holds nothing stops no composition. It is one nobody can read, so it
    /// is off.
    /// </summary>
    [Test]
    public void ABenchSwitchThatHoldsNothing_Passes_AndIsOff(
        [Values("Bench", "Bench:PicturesInWatching")] string key, [Values("null", "{}")] string nothing)
    {
        var settings = new ConfigurationBuilder().AddJsonStream(Json(key, nothing)).Build();

        var pictures = PictureSwitch.ReadFrom(settings, flowIsPretend: true, hasARealMotor: false);

        Assert.Multiple(() =>
        {
            Assert.That(RefusalOf(Json(key, nothing)), Is.Null);
            Assert.That(pictures.State, Is.EqualTo(SwitchState.OffUnreadable));
        });
    }

    /// <summary>A null over the real driver an earlier source chose never puts the pretend one in its place.</summary>
    [Test]
    public void ANullOverRealPresence_StopsTheComposition()
    {
        var settings = new ConfigurationBuilder()
            .AddInMemoryCollection([new(PresenceDriver, "Real")])
            .AddJsonStream(Json(PresenceDriver, "null"));

        Assert.That(RefusalOf(settings), Is.EqualTo(NothingIn(PresenceDriver)));
    }

    /// <summary>An empty object is as empty as a null, for one setting, a group of them or a whole section.</summary>
    [TestCase("CameraStill:Settle")]
    [TestCase("Camera:Pan")]
    [TestCase("Presence")]
    public void AnEmptyObject_IsRefused(string key) =>
        Assert.That(RefusalOf(Json(key, "{}")), Is.EqualTo(NothingIn(key)));

    /// <summary>
    /// A null or an empty object over a section or a group that the service's own file fills is refused too. .NET would
    /// keep the earlier values and say nothing, so whoever wrote it would believe it changed something.
    /// </summary>
    [Test]
    public void NothingOverWhatTheServicesFileFills_IsRefused(
        [Values("Composition", "Camera:Pan", "PresenceWiring")] string key, [Values("null", "{}")] string nothing) =>
        Assert.That(RefusalOf(ShippedSettings().AddJsonStream(Json(key, nothing))), Is.EqualTo(NothingIn(key)));

    /// <summary>
    /// A null is found with a stray key beneath it too, by the composition and by the builder, so it never puts the
    /// pretend sensors in place of the real ones an earlier source chose.
    /// </summary>
    [TestCase(PresenceDriver, "Real")]
    [TestCase("Camera:Pan:MinDegrees", "-10")]
    public void ANullWithAKeyBeneathIt_IsRefused(string key, string earlier)
    {
        var builder = CompleteCamera.Create(new PretendCamera());

        var composed = RefusalOf(LaidOn(new ConfigurationBuilder()));
        LaidOn((IConfigurationBuilder)builder.Configuration);

        Assert.That(composed, Is.EqualTo(NothingIn(key)));
        var refused = Assert.Throws<InvalidOperationException>(() => builder.Build());
        Assert.That(refused.Message.ReplaceLineEndings(" "), Is.EqualTo(NothingIn(key)));
        return;

        // Three sources, each over the one before: the value, a null in its place, and a key under that null.
        IConfigurationBuilder LaidOn(IConfigurationBuilder settings) => settings
            .AddInMemoryCollection([new(key, earlier)])
            .AddJsonStream(Json(key, "null"))
            .AddInMemoryCollection([new($"{key}:Stray", "x")]);
    }

    /// <summary>One null among settings that hold a value is found, and named by its whole key.</summary>
    [Test]
    public void ANullDeepInASection_IsNamedByItsWholeKey()
    {
        const string settings = """
            { "Device": { "Area": "yard" }, "Camera": { "Pan": { "MaxDegrees": 35, "MinDegrees": null } } }
            """;

        Assert.That(RefusalOf(Bytes(settings)), Is.EqualTo(NothingIn("Camera:Pan:MinDegrees")));
    }

    /// <summary>A key is the same key in any case, as .NET reads it.</summary>
    [Test]
    public void ANullInAnotherCase_IsRefused() =>
        Assert.That(RefusalOf(Json("presencewiring:heatsensorpin", "null")),
            Is.EqualTo(NothingIn("presencewiring:heatsensorpin")));

    /// <summary>A null that a later source gives a value is no null, so the later word counts.</summary>
    [Test]
    public void ANullALaterSourceFills_Passes()
    {
        var settings = new ConfigurationBuilder()
            .AddJsonStream(Json(PresenceDriver, "null"))
            .AddInMemoryCollection([new(PresenceDriver, "Real")])
            .Build();

        Assert.That(CompositionOptions.From(settings).Presence, Is.EqualTo(DriverSource.Real));
    }

    /// <summary>Sections that aren't there keep their defaults.</summary>
    [Test]
    public void AMissingSection_Passes()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RefusalOf(new ConfigurationBuilder()), Is.Null, "with no setting at all");
            Assert.That(RefusalOf(Json("Device:Area", "\"yard\"")), Is.Null, "with one section alone");
        });
    }

    /// <summary>
    /// The settings the service ships with pass by themselves, with the three that stand there as an empty text for
    /// somebody to fill elsewhere.
    /// </summary>
    [Test]
    public void TheServicesOwnFile_WithItsEmptyTexts_Passes()
    {
        var shipped = ShippedSettings().Build();
        string[] empty = ["Device:Area", "Lights:HistoryFolder", "CameraStill:LensDioptres"];

        Assert.That(empty.Select(key => shipped[key]), Is.All.EqualTo(string.Empty));
        Assert.That(RefusalOf(ShippedSettings()), Is.Null);
    }

    /// <summary>
    /// A list or a text with nothing in it where a group belongs, and a time written as an object, count as left out:
    /// neither stops the composition, and the values an earlier source gave stand.
    /// </summary>
    [Test]
    public void AnEmptyGroup_OrATimeAsAnObject_CountsAsLeftOut([Values("[]", "\"\"")] string group)
    {
        var later = $$"""{ "Camera": { "Pan": {{group}}, "CaptureDeadline": { "Seconds": 2 } } }""";
        var settings = new ConfigurationBuilder()
            .AddInMemoryCollection([new("Camera:Pan:MaxDegrees", "20"), new("Camera:CaptureDeadline", "00:00:08")])
            .AddJsonStream(Bytes(later))
            .Build();

        var refusal = RefusalOf(settings);
        var services = new ServiceCollection().AddSingleton<IConfiguration>(settings);
        CameraOptions.AddTo(services);
        using var provider = services.BuildServiceProvider();
        var camera = provider.GetRequiredService<IOptions<CameraOptions>>().Value;

        Assert.Multiple(() =>
        {
            Assert.That(refusal, Is.Null);
            Assert.That(camera.Pan.MaxDegrees, Is.EqualTo(20));
            Assert.That(camera.CaptureDeadline, Is.EqualTo(TimeSpan.FromSeconds(8)));
        });
    }

    /// <summary>A null among .NET's own settings is .NET's business.</summary>
    [Test]
    public void ANullInLogging_Passes() =>
        Assert.That(RefusalOf(Json("Logging:LogLevel:Default", "null")), Is.Null);

    /// <summary>An empty text is a value somebody gave, so each setting's own check judges it.</summary>
    [Test]
    public void AnEmptyText_Passes() =>
        Assert.That(RefusalOf(Json("Lights:HistoryFolder", "\"\"")), Is.Null);

    /// <summary>The guard looks only through the sections it is asked about, and says which key it found.</summary>
    [TestCase("Ours", true, "Ours:Pin")]
    [TestCase("Other", false, "")]
    public void TheGuard_LooksOnlyWhereItIsAsked(string section, bool isFound, string found)
    {
        var settings = new ConfigurationBuilder().AddJsonStream(Json("Ours:Pin", "null")).Build();

        var answer = NullSettingGuard.TryFindNull(settings, [section], out var key);

        Assert.That((answer, key), Is.EqualTo((isFound, found)));
    }

    /// <summary>
    /// The whole key of every setting the service's options types take, a group's own one by one, but the bench's
    /// switches: one of those that nobody can read is off, and stops nothing.
    /// </summary>
    private static IEnumerable<string> EveryKeyOfOurs() =>
        OptionsTypes()
            .Where(type => type != typeof(BenchOptions))
            .SelectMany(type => KeysOf(type, SectionOf(type)!));

    /// <summary>Every type of the service that names a section of the settings.</summary>
    private static IEnumerable<Type> OptionsTypes() =>
        typeof(CompositionOptions).Assembly.GetTypes().Where(type => SectionOf(type) is not null);

    /// <summary>The section a type names, or none.</summary>
    private static string? SectionOf(Type type) =>
        type.GetField(SectionConstant, BindingFlags.Public | BindingFlags.Static)?.GetRawConstantValue() as string;

    /// <summary>The keys under this one that .NET fills on this type.</summary>
    private static IEnumerable<string> KeysOf(Type type, string under) =>
        type.GetProperties().Where(property => property.CanWrite).SelectMany(property =>
        {
            var key = $"{under}:{property.Name}";
            var isAGroup = property.PropertyType.IsClass && property.PropertyType != typeof(string);
            return isAGroup ? KeysOf(property.PropertyType, key) : [key];
        });

    /// <summary>
    /// The program's own appsettings.json, which the build puts beside the tests as it does beside the program.
    /// </summary>
    private static IConfigurationBuilder ShippedSettings() =>
        new ConfigurationBuilder().AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"));

    /// <summary>What the composition says when it refuses the settings these sources give, or nothing.</summary>
    private static string? RefusalOf(IConfigurationBuilder sources) => RefusalOf(sources.Build());

    /// <summary>What the composition says when it refuses these settings, on one line, or nothing.</summary>
    private static string? RefusalOf(IConfiguration settings)
    {
        try
        {
            CompositionOptions.From(settings);
            return null;
        }
        catch (InvalidOperationException refusal)
        {
            return refusal.Message.ReplaceLineEndings(" ");
        }
    }

    /// <summary>The same for settings from this JSON alone.</summary>
    private static string? RefusalOf(Stream json) => RefusalOf(new ConfigurationBuilder().AddJsonStream(json));

    /// <summary>
    /// How a setting that holds nothing is refused, on one line and written out here so the words can't change unseen.
    /// </summary>
    private static string NothingIn(string key) =>
        $"""
         The setting {key} holds nothing: it is null or an empty object. .NET would read that as zero or as the first
         choice, never as the default, so the device service did not start. Give it a value, or leave it out for its
         default.
         """.ReplaceLineEndings(" ");

    /// <summary>JSON that gives this whole key this value, written as JSON, and holds nothing else.</summary>
    private static MemoryStream Json(string key, string value) =>
        Bytes(key.Split(':').Reverse().Aggregate(value, (inner, name) => $$"""{ "{{name}}": {{inner}} }"""));

    /// <summary>This text, as a file's bytes.</summary>
    private static MemoryStream Bytes(string text) => new(Encoding.UTF8.GetBytes(text));
}
