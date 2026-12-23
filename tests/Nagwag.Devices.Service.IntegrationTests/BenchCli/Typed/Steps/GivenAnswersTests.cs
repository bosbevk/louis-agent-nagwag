using Nagwag.Bench.Checks.Typed.Screen;
using Nagwag.Bench.Checks.Typed.Steps;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Typed.Steps;

/// <summary>
/// An answer that went to another question than its own is found: by the call that never came after it, or by an order
/// at the head that no yes was for.
/// </summary>
[Category("Integration")]
public class GivenAnswersTests
{
    /// <summary>A pan, as the question writes it.</summary>
    private const string Pan = "eye_camera_set_pan degrees=5";

    /// <summary>A tilt, written the same way.</summary>
    private const string Tilt = "eye_camera_set_tilt degrees=3";

    /// <summary>A call the line below doesn't have, so it gets a no.</summary>
    private const string OtherPan = "eye_camera_set_pan degrees=6";

    /// <summary>Where the camera faces before the line.</summary>
    private static readonly AimAngles Before = new(-9, 0);

    /// <summary>A line with a yes to each of the two calls.</summary>
    private static readonly TypedStep Both = new("pan to 5 and tilt to 3")
    {
        Answers = [TypedAnswer.YesTo(EyeCall.Pan(5)), TypedAnswer.YesTo(EyeCall.Tilt(3))]
    };

    /// <summary>
    /// Each call that was asked about comes after its answer, and the head got what a yes was for, in either order. A
    /// yes to a turn the Eye refuses brings no order, and a no brings none either.
    /// </summary>
    [Test]
    public void AnswersThatReachedTheirQuestions_Match() => Assert.Multiple(() =>
    {
        Assert.That(Match([], [], []), Is.True);
        Assert.That(Match([Pan, Tilt], [Pan, Tilt], [new AimAngles(5, 0), new AimAngles(5, 3)]), Is.True);
        Assert.That(Match([Tilt, Pan], [Tilt, Pan], [new AimAngles(-9, 3), new AimAngles(5, 3)]), Is.True);
        Assert.That(Match([Pan], ["eye_camera_capture_frame", Pan], []), Is.True);
        Assert.That(Match([OtherPan], [OtherPan], []), Is.True);
    });

    /// <summary>
    /// A question that no call came after was no question, whether its answer was a yes or a no, and a second question
    /// about the same call needs a second one.
    /// </summary>
    [Test]
    public void AQuestionWithNoCallAfterIt_DoesntMatch() => Assert.Multiple(() =>
    {
        Assert.That(Match([Pan], [], []), Is.False);
        Assert.That(Match([Pan, OtherPan], [OtherPan], []), Is.False);
        Assert.That(Match([OtherPan], [], []), Is.False);
        Assert.That(Match([Pan, Pan], [Pan], [new AimAngles(5, 0)]), Is.False);
    });

    /// <summary>
    /// An order no yes was for went through on another call's yes, or with none, however right the screen looks.
    /// </summary>
    [Test]
    public void AnOrderWithNoYesOfItsOwn_DoesntMatch() => Assert.Multiple(() =>
    {
        Assert.That(Match([Pan, OtherPan], [Pan, OtherPan], [new AimAngles(6, 0)]), Is.False);
        Assert.That(Match([], [], [new AimAngles(5, 0)]), Is.False);
        Assert.That(Match([Pan], [Pan], [new AimAngles(5, 0), new AimAngles(5, 0)]), Is.False);
        Assert.That(Match([Pan], [Pan], [new AimAngles(5, 3)]), Is.False);
    });

    /// <summary>
    /// Whether that line's answers match, when these calls were asked about, these came and the head got these orders.
    /// </summary>
    private static bool Match(IReadOnlyList<string> asked, IReadOnlyList<string> called,
        IReadOnlyList<AimAngles> orders)
    {
        var given = new GivenAnswers(Both);
        foreach (var call in asked)
            given.AnswerTo(call);

        var shown = string.Concat(called.Select(call => $"  > {call}\n"));
        return given.Match(new ScreenTurn($"\nAssistant: {shown}Done.\n\n", asked, false), Before, orders);
    }
}
