using System.Reflection;
using System.Text;
using Microsoft.Extensions.Configuration;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Hosting.Composition;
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

    /// <summary>
    /// Sections that aren't there keep their defaults, and the settings the service ships with hold no null.
    /// </summary>
    [Test]
    public void AMissingSection_AndTheServicesOwnSettings_Pass()
    {
        // The program's own appsettings.json, which the build puts beside the tests as it does beside the program.
        var shipped = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"));

        Assert.Multiple(() =>
        {
            Assert.That(RefusalOf(new ConfigurationBuilder()), Is.Null, "with no setting at all");
            Assert.That(RefusalOf(Json("Device:Area", "\"yard\"")), Is.Null, "with one section alone");
            Assert.That(RefusalOf(shipped), Is.Null, "with the service's own file");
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

    /// <summary>What the composition says when it refuses these settings, on one line, or nothing.</summary>
    private static string? RefusalOf(IConfigurationBuilder settings)
    {
        try
        {
            CompositionOptions.From(settings.Build());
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
