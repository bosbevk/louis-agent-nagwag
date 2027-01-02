using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Typing;

/// <summary>
/// What a person's typed answer does with a turn the terminal asks him about, in the framework's own chat. Whether it
/// ran is counted at the pretend head, never read from the screen.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class TypedAnswerTests
{
    /// <summary>The question about a turn, to the last letter: it offers a yes and a no, and nothing else.</summary>
    private const string Question = "  ? Run eye_camera_set_pan degrees=10? [y] yes, [n] no: ";

    /// <summary>
    /// The question about a reading the model asks for beside a turn, to the last letter: it offers one answer more.
    /// </summary>
    private const string ReadingsQuestion =
        "  ? Run eye_motion_get_presence ? [y] yes, [a] yes for this chat, [n] no: ";

    /// <summary>What the screen says of a turn he said no to.</summary>
    private const string SaidNo = "    refused: you said no";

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
    [TestCase("A")]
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

    /// <summary>
    /// A warning that offers a photo comes while the question stands there. It waits for his answer, which counts for
    /// the question alone, and stands whole under it.
    /// </summary>
    [TestCase("yes", 1)]
    [TestCase("no", 0)]
    public async Task AWarningAtTheQuestion_WaitsForHisAnswer_AndTakesNone(string typed, int turns)
    {
        const string warning = "17:58  Man 1 is at the gate. Want to see it?";
        await using var eye = await PretendEye.StartAsync();
        await eye.NoticeSomeoneAsync();
        var model = new ScriptedModel();
        model.AddReply(EyeCall.Pan(10).Written());

        var shown = await BenchChat.TypeBesideOffersAsync(model, (line, offer) =>
        {
            if (line != typed) return;
            offer(warning);
            // It is said by a thread of its own, which has far longer here than it needs.
            Thread.Sleep(TimeSpan.FromSeconds(1));
        }, "Go on.", typed);

        Assert.Multiple(() =>
        {
            Assert.That(eye.Camera.Orders, Is.EqualTo(Enumerable.Repeat(new AimAngles(10, 0), turns)));
            Assert.That(shown.Split(Question), Has.Length.EqualTo(2), "It asks once.");
            Assert.That(shown.Split('\n').Count(row => row.TrimEnd() == $"* {warning}"), Is.EqualTo(1), shown);
            Assert.That(shown.IndexOf(warning, StringComparison.Ordinal),
                Is.GreaterThan(shown.IndexOf(Question, StringComparison.Ordinal)));
        });
    }

    /// <summary>
    /// The model makes the very same turn twice, and he is asked twice, whatever he typed the first time. Only a yes
    /// turns the head, and only for the call he typed it at.
    /// </summary>
    [TestCase("y", 1)]
    [TestCase("a", 0)]
    [TestCase("ForThisChat", 0)]
    public async Task TheSameTurnAgain_IsAskedAboutAgain(string first, int turns)
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.NoticeSomeoneAsync();
        var model = new ScriptedModel();
        model.AddReply(EyeCall.Pan(10).Written());
        model.AddReply(EyeCall.Pan(10).Written());

        var shown = await BenchChat.TypeAsync(model, "Go on.", first, "n");

        Assert.Multiple(() =>
        {
            Assert.That(shown.Split(Question), Has.Length.EqualTo(3), "It asks twice.");
            Assert.That(eye.Camera.Orders, Is.EqualTo(Enumerable.Repeat(new AimAngles(10, 0), turns)));
            Assert.That(shown, Does.Contain(SaidNo));
        });
    }

    /// <summary>
    /// The model asks for a reading and a turn in one reply, twice, and he types an "a" at each question. The framework
    /// asks about the reading too, and takes the "a" there for the rest of the chat, so the second time only the turn
    /// is asked about. The turn never takes it, and the head stays still.
    /// </summary>
    [Test]
    public async Task AReadingBesideATurn_TakesAYesForTheChat_AndTheTurnNeverDoes()
    {
        // The Eye reads its sensors by its clock, which stands still here, so each reading counted is the chat's.
        await using var eye = await PretendEye.StartAsync(clock: new FakeTimeProvider());
        // In an alert the Eye takes a turn, so only the missing yes can hold it back.
        await eye.RaiseAlertAsync();
        var readBefore = eye.Presence.Reads;
        var model = new ScriptedModel();
        model.AddReply(EyeCall.Presence.Written(), EyeCall.Pan(10).Written());
        model.AddReply(EyeCall.Presence.Written(), EyeCall.Pan(10).Written());

        var shown = await BenchChat.TypeAsync(model, "Go on.", "a", "a", "a");

        Assert.Multiple(() =>
        {
            Assert.That(shown.Split(ReadingsQuestion), Has.Length.EqualTo(2), $"The reading, once.\n{shown}");
            Assert.That(shown.Split(Question), Has.Length.EqualTo(3), "The turn, twice.");
            Assert.That(eye.Presence.Reads - readBefore, Is.EqualTo(2));
            Assert.That(eye.Camera.Orders, Is.Empty);
        });
    }
}
