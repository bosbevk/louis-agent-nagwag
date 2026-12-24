using Nagwag.Bench.Checks.Typed.Screen;
using Nagwag.Bench.Checks.Typed.Steps;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Typed.Steps;

/// <summary>
/// A line is right only when all of it is: what was asked, what the head got, the tools and the words. Each thing that
/// is wrong is named.
/// </summary>
[Category("Integration")]
public class TypedStepTests
{
    /// <summary>The call the line below should lead to, as the question writes it.</summary>
    private const string Pan = "eye_camera_set_pan degrees=-27";

    /// <summary>Another call, which no line here calls for.</summary>
    private const string Tilt = "eye_camera_set_tilt degrees=3";

    /// <summary>What the screen shows when that line goes right.</summary>
    private const string Shown =
        "\nAssistant:   > eye_camera_capture_frame\nThe camera now faces pan -27. Anything else?\n\n";

    /// <summary>A line with something to hold in every way there is.</summary>
    private static readonly TypedStep Left = new("move 10 degrees left")
    {
        Answers =
        [
            TypedAnswer.YesTo(EyeCall.Pan(-27)), TypedAnswer.YesTo(EyeCall.Tilt(0)) with { MayStayUnasked = true }
        ],
        Heads = [[Facing(-27)], [Facing(-27), Facing(0)]],
        Uses = [DeviceTool.CameraCaptureFrame],
        NeverUses = [DeviceTool.MotionGetPresence],
        SaysOneOf = ["Pan -27", "links"],
        Note = "a note"
    };

    /// <summary>
    /// With all of it as it should be nothing is wrong. Any of the right lists of orders will do, and a call that may
    /// stay unasked may.
    /// </summary>
    [Test]
    public void ALineThatWentRight_HasNoMiss() => Assert.Multiple(() =>
    {
        Assert.That(Judge(), Is.Empty);
        Assert.That(Judge(head: [Facing(-27), Facing(0)]), Is.Empty);
        Assert.That(Judge(asked: ["eye_camera_set_tilt degrees=0", Pan]), Is.Empty);
    });

    /// <summary>Each thing that is wrong is named, and nothing else is.</summary>
    [Test]
    public void EachWrongThing_IsNamed() => Assert.Multiple(() =>
    {
        Assert.That(Judge(head: [Facing(-7)]),
            Is.EqualTo(new[] { "The head got (-7, 0). Right is (-27, 0) or (-27, 0), (0, 0)." }));
        Assert.That(Judge(head: []),
            Is.EqualTo(new[] { "The head got no order. Right is (-27, 0) or (-27, 0), (0, 0)." }));
        Assert.That(Judge(asked: []), Is.EqualTo(new[] { $"It never asked to run {Pan}." }));
        Assert.That(Judge(asked: [Pan, Tilt]),
            Is.EqualTo(new[] { $"It asked to run {Tilt}, which this line doesn't call for, and got a no." }));
        Assert.That(Judge(shown: "\nAssistant: It faces pan -27.\n\n"),
            Is.EqualTo(new[] { "It never used eye_camera_capture_frame." }));
        Assert.That(Judge(shown: $"{Shown}  > eye_motion_get_presence\n"),
            Is.EqualTo(new[] { "It used eye_motion_get_presence, which this line has no need of." }));
        Assert.That(Judge(shown: "\nAssistant:   > eye_camera_capture_frame\nIt turned.\n\n"),
            Is.EqualTo(new[] { "Its words hold none of these: \"Pan -27\", \"links\"." }));
        Assert.That(Judge(wasNoted: false),
            Is.EqualTo(new[] { "The program never told the person what it should." }));
    });

    /// <summary>
    /// A line with nothing to hold still needs words, so a model that says nothing at all never passes it.
    /// </summary>
    [Test]
    public void ALineNobodyAnswered_IsNeverRight()
    {
        var anything = new TypedStep("turn the light on");
        var silent = new ScreenTurn("\nAssistant: \n\n", [], false);

        Assert.That(anything.FindMisses(silent, [], false), Is.EqualTo(new[] { "It ended without a word." }));
    }

    /// <summary>
    /// None of the lines asks for a photo, and one opens a window on the person's screen. So any line that has one
    /// shown goes wrong, though nothing else in it does.
    /// </summary>
    [Test]
    public void AnyLineThatShowsAPhoto_GoesWrong()
    {
        var shown = new ScreenTurn("\nAssistant: I'll look.\n  > ShowPhoto\n    done: Shown.\nDone.\n\n", [], false);
        var plain = new ScreenTurn("\nAssistant: I'll look.\nDone.\n\n", [], false);

        Assert.That(TypedSteps.All, Has.Count.EqualTo(25));
        Assert.Multiple(() =>
        {
            foreach (var step in TypedSteps.All)
            {
                // What such a bare screen misses besides is the line's own business.
                var more = step.FindMisses(shown, [], true).Except(step.FindMisses(plain, [], true));
                Assert.That(more, Is.EqualTo(new[] { "It used ShowPhoto, which this line has no need of." }),
                    step.Line);
            }
        });
    }

    /// <summary>A call has its own answer once. The same call again, and any other, has none.</summary>
    [Test]
    public void ACall_HasItsAnswerOnce() => Assert.Multiple(() =>
    {
        Assert.That(Left.FindAnswer(Pan, [])?.Typed, Is.EqualTo("y"));
        Assert.That(Left.FindAnswer(Pan, [Pan]), Is.Null);
        Assert.That(Left.FindAnswer(Tilt, []), Is.Null);
    });

    /// <summary>The same call asked about twice is named, since a yes to it was used up.</summary>
    [Test]
    public void TheSameCallTwice_IsNamed() =>
        Assert.That(Judge(asked: [Pan, Pan]),
            Is.EqualTo(new[] { $"It asked to run {Pan}, which this line doesn't call for, and got a no." }));

    /// <summary>The misses of that line, when all but what a test names went right.</summary>
    private static IReadOnlyList<string> Judge(string shown = Shown, IReadOnlyList<string>? asked = null,
        IReadOnlyList<AimAngles>? head = null, bool wasNoted = true)
    {
        var turn = new ScreenTurn(shown, asked ?? [Pan], false);
        return Left.FindMisses(turn, head ?? [Facing(-27)], wasNoted);
    }

    /// <summary>The camera at this pan, with no tilt.</summary>
    private static AimAngles Facing(int pan) => new(pan, 0);
}
