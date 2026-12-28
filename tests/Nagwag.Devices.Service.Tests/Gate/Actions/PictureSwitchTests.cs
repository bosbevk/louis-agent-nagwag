using System.Text;
using Microsoft.Extensions.Configuration;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Service.Gate.Actions;

namespace Nagwag.Devices.Service.Tests.Gate.Actions;

/// <summary>
/// How the picture switch's setting is read: on for the word true, or no setting at all, beside the pretend flow and no
/// real motor, and off, saying why, for everything else. A word nobody can read leaves it off, and a key nobody knows
/// is refused.
/// </summary>
public class PictureSwitchTests
{
    /// <summary>The switch's own key.</summary>
    private const string Key = "Bench:PicturesInWatching";

    /// <summary>A settings file that turns the switch on.</summary>
    private const string TurnedOn = """{ "Bench": { "PicturesInWatching": true } }""";

    /// <summary>Each word, on a device with the pretend flow and no real motor.</summary>
    [TestCase("true", SwitchState.On)]
    [TestCase("True", SwitchState.On)]
    [TestCase("TRUE", SwitchState.On)]
    [TestCase(" true ", SwitchState.On)]
    [TestCase("false", SwitchState.Off)]
    [TestCase("False", SwitchState.Off)]
    [TestCase("", SwitchState.OffUnreadable)]
    [TestCase("  ", SwitchState.OffUnreadable)]
    [TestCase("1", SwitchState.OffUnreadable)]
    [TestCase("yes", SwitchState.OffUnreadable)]
    [TestCase("on", SwitchState.OffUnreadable)]
    [TestCase("ture", SwitchState.OffUnreadable)]
    [TestCase("\"true\"", SwitchState.OffUnreadable)]
    [TestCase("true false", SwitchState.OffUnreadable)]
    public void EachWord_IsReadAsTheTableSays(string word, SwitchState state)
    {
        var pictures = PictureSwitch.ReadFrom(Saying(word), flowIsPretend: true, hasARealMotor: false);

        AssertStands(pictures, state);
    }

    /// <summary>With no setting at all it is on, as the switch is on unless somebody writes otherwise.</summary>
    [Test]
    public void NoSetting_IsOn()
    {
        var none = new ConfigurationBuilder().Build();

        AssertStands(PictureSwitch.ReadFrom(none, flowIsPretend: true, hasARealMotor: false), SwitchState.On);
    }

    /// <summary>At its default too, a real motor or a flow that isn't the pretend one keeps it off.</summary>
    [TestCase(true, true, SwitchState.OffWithAMotor)]
    [TestCase(false, false, SwitchState.OffBesideThisFlow)]
    public void AtItsDefault_ARealMotorOrAnotherFlow_KeepsItOff(
        bool flowIsPretend, bool hasARealMotor, SwitchState state)
    {
        var none = new ConfigurationBuilder().Build();

        AssertStands(PictureSwitch.ReadFrom(none, flowIsPretend, hasARealMotor), state);
    }

    /// <summary>
    /// A null, a list or an object where the word belongs is off as unreadable, over a file that says true too, and
    /// never stops the start.
    /// </summary>
    [TestCase("null")]
    [TestCase("[]")]
    [TestCase("[true]")]
    [TestCase("{}")]
    [TestCase("""{ "On": true }""")]
    public void AValueThatIsNoWord_IsOff(string value)
    {
        var settings = new ConfigurationBuilder()
            .AddConfiguration(Saying("true"))
            .AddJsonStream(Json($$"""{ "Bench": { "PicturesInWatching": {{value}} } }"""))
            .Build();

        AssertStands(PictureSwitch.ReadFrom(settings, flowIsPretend: true, hasARealMotor: false),
            SwitchState.OffUnreadable);
    }

    /// <summary>
    /// A word or an empty list where the whole section belongs is off as unreadable too, over a file that says true.
    /// </summary>
    [TestCase("\"false\"")]
    [TestCase("[]")]
    public void ASectionThatIsAValue_IsOff(string value)
    {
        var settings = new ConfigurationBuilder()
            .AddConfiguration(Saying("true"))
            .AddJsonStream(Json($$"""{ "Bench": {{value}} }"""))
            .Build();

        AssertStands(PictureSwitch.ReadFrom(settings, flowIsPretend: true, hasARealMotor: false),
            SwitchState.OffUnreadable);
    }

    /// <summary>
    /// A null or an empty object where the whole section belongs is off as unreadable in any of the files, whichever
    /// of them says true and whatever comes after it.
    /// </summary>
    [TestCase(TurnedOn, """{ "Bench": null }""")]
    [TestCase(TurnedOn, """{ "Bench": {} }""")]
    [TestCase("""{ "Bench": null }""", TurnedOn)]
    [TestCase("""{ "Bench": {} }""", TurnedOn)]
    [TestCase("""{ "Bench": null }""")]
    [TestCase("""{ "Bench": {} }""")]
    [TestCase(TurnedOn, """{ "Bench": "false" }""", """{ "Bench": {} }""")]
    public void AnEmptySection_InAnyFile_IsOff(params string[] files) =>
        AssertStands(PictureSwitch.ReadFrom(Files(files), flowIsPretend: true, hasARealMotor: false),
            SwitchState.OffUnreadable);

    /// <summary>A later file that doesn't name the section takes nothing away.</summary>
    [Test]
    public void AFileWithoutTheSection_LeavesItOn()
    {
        var settings = Files(TurnedOn, """{ "Device": { "Area": "front-yard" } }""");

        AssertStands(PictureSwitch.ReadFrom(settings, flowIsPretend: true, hasARealMotor: false), SwitchState.On);
    }

    /// <summary>The program's own settings file turns it on, and a file over it that says false turns it off.</summary>
    [Test]
    public void TheProgramsOwnFile_TurnsItOn_UntilAFileOverItSaysFalse()
    {
        // The build puts the program's appsettings.json beside the tests as it does beside the program.
        var shipped = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "appsettings.json"));
        const string turnedOff = """{ "Bench": { "PicturesInWatching": false } }""";

        var alone = PictureSwitch.ReadFrom(Files(shipped), flowIsPretend: true, hasARealMotor: false);
        var overIt = PictureSwitch.ReadFrom(Files(shipped, turnedOff), flowIsPretend: true, hasARealMotor: false);

        AssertStands(alone, SwitchState.On);
        AssertStands(overIt, SwitchState.Off);
    }

    /// <summary>
    /// Turned on, it stays off with a real motor and beside any flow but the pretend one, naming the motor first.
    /// </summary>
    [TestCase(true, true, SwitchState.OffWithAMotor)]
    [TestCase(false, true, SwitchState.OffWithAMotor)]
    [TestCase(false, false, SwitchState.OffBesideThisFlow)]
    [TestCase(true, false, SwitchState.On)]
    public void TurnedOn_ARealMotorOrAnotherFlow_KeepsItOff(
        bool flowIsPretend, bool hasARealMotor, SwitchState state) =>
        AssertStands(PictureSwitch.ReadFrom(Saying("true"), flowIsPretend, hasARealMotor), state);

    /// <summary>Never turned on, or unreadable, it says that, whatever the device's parts are.</summary>
    [TestCase("false", SwitchState.Off)]
    [TestCase("yes", SwitchState.OffUnreadable)]
    public void NotTurnedOn_ItsWordIsTheReason(string word, SwitchState state) =>
        AssertStands(PictureSwitch.ReadFrom(Saying(word), flowIsPretend: false, hasARealMotor: true), state);

    /// <summary>A key the section hasn't is refused, naming it, so a misspelt switch is never taken for one.</summary>
    [Test]
    public void AKeyNobodyKnows_IsRefused_NamingIt()
    {
        var misspelt = new Dictionary<string, string?> { ["Bench:PictureInWatching"] = "true" };
        var settings = new ConfigurationBuilder().AddInMemoryCollection(misspelt).Build();

        var refusal = Assert.Throws<InvalidOperationException>(() =>
            PictureSwitch.ReadFrom(settings, flowIsPretend: true, hasARealMotor: false));

        Assert.That(refusal?.Message, Does.Contain("PictureInWatching"));
    }

    /// <summary>Settings that give the switch this word.</summary>
    private static IConfiguration Saying(string word)
    {
        var words = new Dictionary<string, string?> { [Key] = word };
        return new ConfigurationBuilder().AddInMemoryCollection(words).Build();
    }

    /// <summary>
    /// The settings of these files, each over the one before. Each is a source of its own, since settings chained in
    /// from others lose a null.
    /// </summary>
    private static IConfiguration Files(params string[] files)
    {
        var builder = new ConfigurationBuilder();
        foreach (var file in files)
            builder.AddJsonStream(Json(file));

        return builder.Build();
    }

    /// <summary>This JSON as a file's bytes.</summary>
    private static MemoryStream Json(string text) => new(Encoding.UTF8.GetBytes(text));

    /// <summary>The switch stands like this, and is on in no other way.</summary>
    private static void AssertStands(PictureSwitch pictures, SwitchState state) =>
        Assert.Multiple(() =>
        {
            Assert.That(pictures.State, Is.EqualTo(state));
            Assert.That(pictures.IsOn, Is.EqualTo(state == SwitchState.On));
        });
}
