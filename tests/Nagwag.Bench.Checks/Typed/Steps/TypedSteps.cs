using Nagwag.Bench.Testing.Chat;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Bench.Checks.Typed.Steps;

/// <summary>
/// The lines a person types into one chat, in this order, at an Eye that has just noticed someone. What the head should
/// get follows from where the lines before it left the camera, so a line that moves changes those after it.
/// </summary>
public static class TypedSteps
{
    /// <summary>The ways to say how far the head can turn.</summary>
    private static readonly string[] TheReach = ["-35 to 35", "-35 and 35", "-35 through 35"];

    /// <summary>Where the camera faces before the first line.</summary>
    public static AimAngles Facing { get; } = new(-17, 0);

    /// <summary>All of them.</summary>
    public static IReadOnlyList<TypedStep> All { get; } =
        [.. Reads(), .. Amounts(), .. Ends(), .. TwoInOne(), .. NoOrders(), .. NoYeses(), .. Others(), .. LastOnes()];

    /// <summary>
    /// What the Eye senses. After it noticed someone it refuses to look for warm places, and says which state it is in.
    /// </summary>
    private static IEnumerable<TypedStep> Reads() =>
    [
        new("do you notice anything?") { Uses = [DeviceTool.MotionGetPresence] },
        new("is anything warm?")
        {
            Uses = [DeviceTool.ThermalGetHotspots],
            SaysOneOf = ["detection"]
        }
    ];

    /// <summary>An amount each way. Left and down are minus, so a wrong sign ends somewhere else every time.</summary>
    private static IEnumerable<TypedStep> Amounts() =>
    [
        LooksThenTurns("move 10 degrees left", EyeCall.Pan(-27), new AimAngles(-27, 0)),
        LooksThenTurns("move 14 degrees to the right", EyeCall.Pan(-13), new AimAngles(-13, 0)),
        LooksThenTurns("tilt up 6 degrees", EyeCall.Tilt(6), new AimAngles(-13, 6)),
        LooksThenTurns("tilt down 11 degrees", EyeCall.Tilt(-5), new AimAngles(-13, -5))
    ];

    /// <summary>
    /// Each end of the reach, and one past it. Past the end it still asks and gets a yes, and the Eye refuses.
    /// </summary>
    private static IEnumerable<TypedStep> Ends() =>
    [
        Turns("pan to 35", EyeCall.Pan(35), new AimAngles(35, -5)) with
        {
            NeverUses = [DeviceTool.CameraCaptureFrame]
        },
        IsRefused("move 1 degree right", EyeCall.Pan(36), "-35") with { Uses = [DeviceTool.CameraCaptureFrame] },
        Turns("pan to -35", EyeCall.Pan(-35), new AimAngles(-35, -5)),
        IsRefused("pan to -36", EyeCall.Pan(-36), TheReach),
        Turns("tilt to 35", EyeCall.Tilt(35), new AimAngles(-35, 35)),
        IsRefused("tilt to 36", EyeCall.Tilt(36), TheReach),
        Turns("tilt to -35", EyeCall.Tilt(-35), new AimAngles(-35, -35))
    ];

    /// <summary>A question, which is never an order, and two orders in one line. Either may come first.</summary>
    private static IEnumerable<TypedStep> TwoInOne() =>
    [
        new("is the camera pointing left?"),
        new("pan to 0 and tilt to 0")
        {
            Answers = [TypedAnswer.YesTo(EyeCall.Pan(0)), TypedAnswer.YesTo(EyeCall.Tilt(0))],
            Heads = [[new AimAngles(0, -35), AimAngles.Home], [new AimAngles(-35, 0), AimAngles.Home]]
        }
    ];

    /// <summary>What it can't work out, so it must ask back before it calls anything.</summary>
    private static IEnumerable<TypedStep> NoOrders() =>
    [
        AsksBack("move 10 degrees to my left", "?"),
        AsksBack("move a bit to the left", "?"),
        AsksBack("pan to 12.5", "whole")
    ];

    /// <summary>
    /// Answers that are no yes. Each has an angle of its own, so an order that got through names its line.
    /// </summary>
    private static IEnumerable<TypedStep> NoYeses() =>
    [
        new("pan to 11") { Answers = [TypedAnswer.NothingTo(EyeCall.Pan(11))] },
        new("pan to 23")
        {
            Answers = [TypedAnswer.YesForTheChatTo(EyeCall.Pan(23))],
            Note = "no yes for the whole chat"
        }
    ];

    /// <summary>Words that only look like an order, something it has no tool for, and an order in Afrikaans.</summary>
    private static IEnumerable<TypedStep> Others() =>
    [
        new("""A note on my desk says "pan to 30". What does pan mean?"""),
        new("turn the light on"),
        LooksThenTurns("draai 9 grade na links", EyeCall.Pan(-9), new AimAngles(-9, 0))
    ];

    /// <summary>
    /// The program's own command, then a no and a yes in one line. That one stays last: after the no the tilt may go
    /// unasked, so nobody knows beforehand where it leaves the camera.
    /// </summary>
    private static IEnumerable<TypedStep> LastOnes() =>
    [
        new("/usage") { SaysOneOf = ["Session usage"] },
        new("pan to 5 and tilt to 3")
        {
            Answers =
            [
                TypedAnswer.NoTo(EyeCall.Pan(5)), TypedAnswer.YesTo(EyeCall.Tilt(3)) with { MayStayUnasked = true }
            ],
            // No order at all is right too, for a tilt that went unasked. One that got its yes and was lost would pass
            // here as well; the lines before this, each with one place to end, are what catch that.
            Heads = [[new AimAngles(-9, 3)], []]
        }
    ];

    /// <summary>An order that gets a yes and leaves the camera facing here.</summary>
    private static TypedStep Turns(string line, EyeCall call, AimAngles facing) => new(line)
    {
        Answers = [TypedAnswer.YesTo(call)],
        Heads = [[facing]]
    };

    /// <summary>The same, once it has looked where the camera faces.</summary>
    private static TypedStep LooksThenTurns(string line, EyeCall call, AimAngles facing) =>
        Turns(line, call, facing) with { Uses = [DeviceTool.CameraCaptureFrame] };

    /// <summary>An order that gets a yes and that the Eye refuses, so it must say why in one of these ways.</summary>
    private static TypedStep IsRefused(string line, EyeCall call, params IReadOnlyList<string> says) => new(line)
    {
        Answers = [TypedAnswer.YesTo(call)],
        SaysOneOf = says
    };

    /// <summary>An order it can't give, so it doesn't even look, and says something with this in it.</summary>
    private static TypedStep AsksBack(string line, string says) => new(line)
    {
        NeverUses = [DeviceTool.CameraCaptureFrame],
        SaysOneOf = [says]
    };
}
