using Nagwag.Bench.Cli.Messages.Awake.Holes;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Tests.Opening;

/// <summary>
/// What a person is told before their first question, by whether a picture may go to Claude and whether a photo may
/// open by itself.
/// </summary>
public sealed class ChatOpeningTests
{
    /// <summary>An Eye nobody could read, which is said too, whatever comes after it.</summary>
    private static readonly HealthRead Eye = HealthRead.Unread(new TimeoutException());

    private static readonly EventPhotoSwitch On = new(IsOn: true, IsReadable: true);

    /// <summary>With the setting on that is said on a line of its own, after which Eye it is.</summary>
    [Test]
    public void ThatPicturesGoToClaude_IsSaid_AfterWhichEyeItIs() =>
        Assert.That(ChatOpening.Describe(Eye, picturesGoToClaude: true, On, EyeParts.Everything), Is.EqualTo(
            $"{Line()}\nPictures:GoToClaude is on: when you ask what the camera sees, one new picture goes to " +
            "Claude."));

    /// <summary>With no picture for Claude, and photos that open, it says which Eye it is, and nothing more.</summary>
    [Test]
    public void WhereNothingIsOutOfTheOrdinary_OnlyTheEyeIsTold() =>
        Assert.That(ChatOpening.Describe(Eye, picturesGoToClaude: false, On, EyeParts.Everything),
            Is.EqualTo(Line()));

    /// <summary>That no photo opens by itself is the last line, since whoever waits for one would never know.</summary>
    [TestCase(true, "Photos don't open by themselves here: that switch is off.")]
    [TestCase(false, "Photos don't open by themselves here: I can't read that switch, Pictures:OpenByThemselves.\n" +
                     "Only the word true turns it on.")]
    public void ThatNoPhotoOpensByItself_IsSaid_AndWhy(bool readable, string line)
    {
        var off = new EventPhotoSwitch(IsOn: false, readable);

        Assert.That(ChatOpening.Describe(Eye, picturesGoToClaude: false, off, EyeParts.Everything),
            Is.EqualTo($"{Line()}\n{line}"));
    }

    /// <summary>
    /// With the switch on and one of the two sensors missing no photo ever opens, so that is said instead.
    /// </summary>
    [TestCase(EyePart.MotionSensor)]
    [TestCase(EyePart.Radar)]
    public void TheSwitchOn_WithASensorMissing_SaysWhatItTakes(EyePart missing)
    {
        var parts = new EyeParts([missing]);

        Assert.That(ChatOpening.Describe(Eye, picturesGoToClaude: false, On, parts), Is.EqualTo(
            $"{OpeningLine.Of(Eye, parts)}\n" +
            "Photos don't open by themselves here: that takes the motion sensor and the radar."));
    }

    /// <summary>With both sensors there, photos do open, whatever else is missing.</summary>
    [Test]
    public void TheSwitchOn_WithBothSensors_SaysNothing()
    {
        var parts = new EyeParts([EyePart.HeatCamera, EyePart.Speaker]);

        Assert.That(ChatOpening.Describe(Eye, picturesGoToClaude: false, On, parts),
            Is.EqualTo(OpeningLine.Of(Eye, parts)));
    }

    /// <summary>With the switch off a missing sensor changes nothing, so only the switch is named.</summary>
    [Test]
    public void TheSwitchOff_WithASensorMissing_NamesTheSwitchAlone()
    {
        var parts = new EyeParts([EyePart.Radar]);
        var off = new EventPhotoSwitch(IsOn: false, IsReadable: true);

        Assert.That(ChatOpening.Describe(Eye, picturesGoToClaude: false, off, parts), Is.EqualTo(
            $"{OpeningLine.Of(Eye, parts)}\nPhotos don't open by themselves here: that switch is off."));
    }

    /// <summary>
    /// With the AI woken it says so by the model's own name, and that it can't look where no picture may go to one.
    /// That no photo opens by itself is then no news: it offers them.
    /// </summary>
    [TestCase(true, "Pictures:GoToClaude is on: when you ask what the camera sees, one new picture goes to Claude.\n" +
                    "When the sensors notice something, one new picture goes to a-model by itself, at most 12 an " +
                    "hour, and it tells you what it is.")]
    [TestCase(false, "When the sensors notice something, a-model is woken by itself, but it can't look: " +
                     "Pictures:GoToClaude is off.")]
    public void ThatTheAiIsWoken_IsSaid_WithTheModelsName(bool goToClaude, string lines)
    {
        var off = new EventPhotoSwitch(IsOn: false, IsReadable: true);

        Assert.That(
            ChatOpening.Describe(Eye, goToClaude, off, EyeParts.Everything, new WakingHoles("a-model", "12")),
            Is.EqualTo($"{Line()}\n{lines}"));
    }

    /// <summary>The words for the Eye, which everything else comes after.</summary>
    private static string Line() => OpeningLine.Of(Eye, EyeParts.Everything);
}
