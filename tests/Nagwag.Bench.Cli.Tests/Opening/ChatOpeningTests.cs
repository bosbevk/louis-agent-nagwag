using Nagwag.Bench.Cli.Opening;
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
        Assert.That(ChatOpening.Describe(Eye, picturesGoToClaude: true, On), Is.EqualTo(
            $"{OpeningLine.Of(Eye)}\nPictures:GoToClaude is on: when you ask what the camera sees, one new picture " +
            "goes to Claude."));

    /// <summary>With no picture for Claude, and photos that open, it says which Eye it is, and nothing more.</summary>
    [Test]
    public void WhereNothingIsOutOfTheOrdinary_OnlyTheEyeIsTold() =>
        Assert.That(ChatOpening.Describe(Eye, picturesGoToClaude: false, On), Is.EqualTo(OpeningLine.Of(Eye)));

    /// <summary>That no photo opens by itself is the last line, since whoever waits for one would never know.</summary>
    [TestCase(true, "Photos don't open by themselves here: that switch is off.")]
    [TestCase(false, "Photos don't open by themselves here: I can't read that switch, Pictures:OpenByThemselves. " +
                     "Only the word true turns it on.")]
    public void ThatNoPhotoOpensByItself_IsSaid_AndWhy(bool readable, string line)
    {
        var off = new EventPhotoSwitch(IsOn: false, readable);

        Assert.That(ChatOpening.Describe(Eye, picturesGoToClaude: false, off),
            Is.EqualTo($"{OpeningLine.Of(Eye)}\n{line}"));
    }
}
