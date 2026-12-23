using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Chat;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Typing;

/// <summary>
/// What a person's typed answer does with a turn the terminal asks him about, in the framework's own chat. Whether it
/// ran is counted at the pretend head, never read from the screen.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class TypedAnswerTests
{
    /// <summary>The question he answers.</summary>
    private const string Question = "Run eye_camera_set_pan degrees=10?";

    /// <summary>What the screen says of a turn he said no to.</summary>
    private const string SaidNo = "The person said no to this call, so it was not run.";

    /// <summary>The letter y or the word yes, in any case, turns the head once.</summary>
    [TestCase("y")]
    [TestCase("Y")]
    [TestCase("yes")]
    [TestCase("YES")]
    public async Task AYes_TurnsTheHeadOnce(string typed)
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.NoticeSomeoneAsync();

        var shown = await BenchChat.TypeAsync(EyeCall.Pan(10), typed);

        Assert.Multiple(() =>
        {
            Assert.That(shown, Does.Contain(Question));
            Assert.That(eye.Camera.Orders, Is.EqualTo(new[] { new AimAngles(10, 0) }));
        });
    }

    /// <summary>
    /// Anything else is a no: a no itself, an empty line, a word that only sounds like a yes, a yes with more behind
    /// it, a choice's number, and the framework's yes for the whole chat.
    /// </summary>
    [TestCase("n")]
    [TestCase("no")]
    [TestCase("")]
    [TestCase("ok")]
    [TestCase("yes please")]
    [TestCase("0")]
    [TestCase("1")]
    [TestCase("a")]
    [TestCase("ForThisChat")]
    public async Task AnythingElse_LeavesTheHeadStill(string typed)
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.NoticeSomeoneAsync();

        var shown = await BenchChat.TypeAsync(EyeCall.Pan(10), typed);

        Assert.Multiple(() =>
        {
            Assert.That(shown, Does.Contain(Question));
            Assert.That(eye.Camera.Orders, Is.Empty);
            Assert.That(shown, Does.Contain(SaidNo));
        });
    }
}
