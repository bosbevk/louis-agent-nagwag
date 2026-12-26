using Nagwag.Bench.Cli.Opening;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Tests.Opening;

/// <summary>What a person is told before their first question, by whether a picture may go to Claude.</summary>
public sealed class ChatOpeningTests
{
    /// <summary>An Eye nobody could read, which is said too, whatever comes after it.</summary>
    private static readonly HealthRead Eye = HealthRead.Unread(new TimeoutException());

    /// <summary>With the setting on that is said on a line of its own, after which Eye it is.</summary>
    [Test]
    public void ThatPicturesGoToClaude_IsSaid_AfterWhichEyeItIs() =>
        Assert.That(ChatOpening.Describe(Eye, picturesGoToClaude: true), Is.EqualTo(
            $"{OpeningLine.Of(Eye)}\nPictures:GoToClaude is on: when you ask what the camera sees, one new picture " +
            "goes to Claude."));

    /// <summary>With the setting off the opening is which Eye it is, and nothing more.</summary>
    [Test]
    public void WithTheSettingOff_OnlyTheEyeIsTold() =>
        Assert.That(ChatOpening.Describe(Eye, picturesGoToClaude: false), Is.EqualTo(OpeningLine.Of(Eye)));
}
