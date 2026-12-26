using System.Text;
using Microsoft.Extensions.Configuration;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Service.Gate.Actions;

namespace Nagwag.Devices.Service.Tests.Gate.Actions;

/// <summary>
/// How the picture switch's setting is read: on only for the word true beside the pretend flow and no real motor, and
/// off, saying why, for everything else. A word nobody can read leaves it off, and a key nobody knows is refused.
/// </summary>
public class PictureSwitchTests
{
    /// <summary>The switch's own key.</summary>
    private const string Key = "Bench:PicturesInWatching";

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
        var pictures = PictureSwitch.From(Saying(word), flowIsPretend: true, hasARealMotor: false);

        AssertStands(pictures, state);
    }

    /// <summary>With no setting at all it is off, as nobody turned it on.</summary>
    [Test]
    public void NoSetting_IsOff()
    {
        var none = new ConfigurationBuilder().Build();

        AssertStands(PictureSwitch.From(none, flowIsPretend: true, hasARealMotor: false), SwitchState.Off);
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

        AssertStands(PictureSwitch.From(settings, flowIsPretend: true, hasARealMotor: false),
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

        AssertStands(PictureSwitch.From(settings, flowIsPretend: true, hasARealMotor: false),
            SwitchState.OffUnreadable);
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
        AssertStands(PictureSwitch.From(Saying("true"), flowIsPretend, hasARealMotor), state);

    /// <summary>Never turned on, or unreadable, it says that, whatever the device's parts are.</summary>
    [TestCase("false", SwitchState.Off)]
    [TestCase("yes", SwitchState.OffUnreadable)]
    public void NotTurnedOn_ItsWordIsTheReason(string word, SwitchState state) =>
        AssertStands(PictureSwitch.From(Saying(word), flowIsPretend: false, hasARealMotor: true), state);

    /// <summary>A key the section hasn't is refused, naming it, so a misspelt switch is never taken for one.</summary>
    [Test]
    public void AKeyNobodyKnows_IsRefused_NamingIt()
    {
        var misspelt = new Dictionary<string, string?> { ["Bench:PictureInWatching"] = "true" };
        var settings = new ConfigurationBuilder().AddInMemoryCollection(misspelt).Build();

        var refusal = Assert.Throws<InvalidOperationException>(() =>
            PictureSwitch.From(settings, flowIsPretend: true, hasARealMotor: false));

        Assert.That(refusal?.Message, Does.Contain("PictureInWatching"));
    }

    /// <summary>Settings that give the switch this word.</summary>
    private static IConfiguration Saying(string word)
    {
        var words = new Dictionary<string, string?> { [Key] = word };
        return new ConfigurationBuilder().AddInMemoryCollection(words).Build();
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
