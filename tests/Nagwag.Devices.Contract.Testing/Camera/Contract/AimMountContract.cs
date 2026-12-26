using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Testing.Camera.Rigs;

namespace Nagwag.Devices.Contract.Testing.Camera.Contract;

/// <summary>
/// What every mount with a head that turns keeps: it starts where its head rests, faces each aim inside its reach
/// exactly, refuses past it on its own, and stays where it was when an aim is cancelled or its head fails or loses
/// where it is. Every angle comes from the mount's own reach or its rig, which whoever runs a check makes and lets go.
/// </summary>
public static class AimMountContract
{
    /// <summary>How long a health check may take: the device service's check deadline, as it is by default.</summary>
    private static readonly TimeSpan CheckWait = TimeSpan.FromSeconds(5);

    /// <summary>How long an aim may take, in real time: more than any head needs, or any rig waits for one.</summary>
    private static readonly TimeSpan AimWait = TimeSpan.FromSeconds(15);

    /// <summary>How far past an end the far aim asks, well beyond any reach a head could have.</summary>
    private const int FarPast = 400;

    /// <summary>Every check a mount with a head that turns must pass, each a case under its own name.</summary>
    public static IEnumerable<TestCaseData> Cases =>
    [
        new TestCaseData<Func<IAimMountRig, Task>>(ANewMount_FacesWhereItsHeadRests_WithTravelOnBothAxes_AndItsHeadOk)
            .SetName(nameof(ANewMount_FacesWhereItsHeadRests_WithTravelOnBothAxes_AndItsHeadOk)),
        new TestCaseData<Func<IAimMountRig, Task>>(AimedAtEachCornerOfItsReach_ItFacesIt)
            .SetName(nameof(AimedAtEachCornerOfItsReach_ItFacesIt)),
        new TestCaseData<Func<IAimMountRig, Task>>(AnAimPastAnyEnd_IsRefusedNamingTheAim_AndNeitherAxisMoves)
            .SetName(nameof(AnAimPastAnyEnd_IsRefusedNamingTheAim_AndNeitherAxisMoves)),
        new TestCaseData<Func<IAimMountRig, Task>>(AnAimAlreadyCancelled_Throws_AndNeitherAxisMoves)
            .SetName(nameof(AnAimAlreadyCancelled_Throws_AndNeitherAxisMoves)),
        new TestCaseData<Func<IAimMountRig, Task>>(WithItsHeadFailed_AnAimFailsNamingTheHead_AndNeitherAxisMoves)
            .SetName(nameof(WithItsHeadFailed_AnAimFailsNamingTheHead_AndNeitherAxisMoves)),
        new TestCaseData<Func<IAimMountRig, Task>>(
                WithItsPositionLost_EveryAimFailsAsPositionLost_AndItsHealthStaysLost)
            .SetName(nameof(WithItsPositionLost_EveryAimFailsAsPositionLost_AndItsHealthStaysLost))
    ];

    /// <summary>
    /// A mount just set up faces where its head rests, can move on both axes, and answers its head ok.
    /// </summary>
    public static async Task ANewMount_FacesWhereItsHeadRests_WithTravelOnBothAxes_AndItsHeadOk(IAimMountRig rig)
    {
        var reach = rig.Mount.Reach;
        var health = await rig.Mount.CheckHealthAsync(CancellationToken.None).WaitAsync(CheckWait);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Mount.Aim, Is.EqualTo(rig.Resting));
            Assert.That(reach.Pan.MinDegrees, Is.LessThan(reach.Pan.MaxDegrees));
            Assert.That(reach.Tilt.MinDegrees, Is.LessThan(reach.Tilt.MaxDegrees));
            Assert.That(health.Where(part => part.Part == DevicePart.HeadPosition),
                Is.EqualTo(new[] { PartHealth.Ok(DevicePart.HeadPosition) }));
        });
    }

    /// <summary>Aimed at each corner of its reach and at a point inside it, the mount faces each exactly.</summary>
    public static async Task AimedAtEachCornerOfItsReach_ItFacesIt(IAimMountRig rig)
    {
        AimAngles[] asked = [.. Corners(rig.Mount.Reach), Inside(rig.Mount.Reach)];

        var faced = new List<AimAngles>();
        foreach (var aim in asked)
        {
            await AimAsync(rig, aim, CancellationToken.None);
            faced.Add(rig.Mount.Aim);
        }

        Assert.That(faced, Is.EqualTo(asked));
    }

    /// <summary>
    /// Asked one degree past any of its four ends, or far past one, the mount refuses on its own, naming the aim, and
    /// neither axis moves.
    /// </summary>
    public static async Task AnAimPastAnyEnd_IsRefusedNamingTheAim_AndNeitherAxisMoves(IAimMountRig rig)
    {
        var start = await AimedInside(rig);

        var refusals = new List<Exception>();
        foreach (var aim in PastEachEnd(rig.Mount.Reach, start))
            refusals.Add(Assert.CatchAsync(() => AimAsync(rig, aim, CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(refusals, Has.All.InstanceOf<ArgumentOutOfRangeException>()
                .And.All.Property(nameof(ArgumentException.ParamName)).EqualTo("aim"));
            Assert.That(rig.Mount.Aim, Is.EqualTo(start));
        });
    }

    /// <summary>An aim whose caller has already given up is not started, and the mount stays where it was.</summary>
    public static async Task AnAimAlreadyCancelled_Throws_AndNeitherAxisMoves(IAimMountRig rig)
    {
        var start = await AimedInside(rig);
        var givenUp = new CancellationToken(canceled: true);

        AsyncTestDelegate aim = async () => await AimAsync(rig, Corners(rig.Mount.Reach)[0], givenUp);

        await Assert.ThatAsync(aim, Throws.InstanceOf<OperationCanceledException>());
        Assert.That(rig.Mount.Aim, Is.EqualTo(start));
    }

    /// <summary>
    /// With its head failed, an aim inside the reach and one past it each fail naming the head, for the reason its
    /// health says, and neither axis moves.
    /// </summary>
    public static async Task WithItsHeadFailed_AnAimFailsNamingTheHead_AndNeitherAxisMoves(IAimMountRig rig)
    {
        var start = await AimedInside(rig);
        rig.FailHead();

        var failures = FailuresOf(rig, Corners(rig.Mount.Reach)[0], PastEachEnd(rig.Mount.Reach, start)[0]);
        var head = await HeadHealthOf(rig);

        Assert.Multiple(() =>
        {
            Assert.That(failures.Select(failure => failure?.Part), Has.All.EqualTo(DevicePart.HeadPosition));
            Assert.That(failures.Select(failure => failure?.Reason), Has.All.EqualTo(head.Reason));
            Assert.That(head.Condition, Is.Not.EqualTo(PartCondition.Ok));
            Assert.That(rig.Mount.Aim, Is.EqualTo(start));
        });
    }

    /// <summary>
    /// A head that lost where it is fails every aim as PositionLost, at home, inside its reach and past it, moves
    /// neither axis, and goes on answering PositionLost after the aims.
    /// </summary>
    public static async Task WithItsPositionLost_EveryAimFailsAsPositionLost_AndItsHealthStaysLost(IAimMountRig rig)
    {
        var start = await AimedInside(rig);
        rig.LoseHeadPosition();

        var past = PastEachEnd(rig.Mount.Reach, start);
        var failures = FailuresOf(rig, AimAngles.Home, Corners(rig.Mount.Reach)[0], past[0], past[3]);
        var head = await HeadHealthOf(rig);

        Assert.Multiple(() =>
        {
            Assert.That(failures.Select(failure => failure?.Part), Has.All.EqualTo(DevicePart.HeadPosition));
            Assert.That(failures.Select(failure => failure?.Reason), Has.All.EqualTo(PartReason.PositionLost));
            Assert.That(rig.Mount.Aim, Is.EqualTo(start));
            Assert.That((head.Condition, head.Reason),
                Is.EqualTo((PartCondition.Unavailable, PartReason.PositionLost)));
        });
    }

    /// <summary>The four corners of a reach, each end of the pan with each end of the tilt.</summary>
    private static AimAngles[] Corners(AimReach reach) =>
    [
        new(reach.Pan.MinDegrees, reach.Tilt.MinDegrees),
        new(reach.Pan.MinDegrees, reach.Tilt.MaxDegrees),
        new(reach.Pan.MaxDegrees, reach.Tilt.MinDegrees),
        new(reach.Pan.MaxDegrees, reach.Tilt.MaxDegrees)
    ];

    /// <summary>A point inside a reach, a quarter in from the pan's low end and from the tilt's high end.</summary>
    private static AimAngles Inside(AimReach reach) =>
        new(reach.Pan.MinDegrees + (reach.Pan.MaxDegrees - reach.Pan.MinDegrees) / 4,
            reach.Tilt.MaxDegrees - (reach.Tilt.MaxDegrees - reach.Tilt.MinDegrees) / 4);

    /// <summary>
    /// One degree past each end, the pan's high and low then the tilt's high and low, and far past the pan's low end,
    /// each keeping the other axis where it starts.
    /// </summary>
    private static AimAngles[] PastEachEnd(AimReach reach, AimAngles start) =>
    [
        start with { PanDegrees = reach.Pan.MaxDegrees + 1 },
        start with { PanDegrees = reach.Pan.MinDegrees - 1 },
        start with { TiltDegrees = reach.Tilt.MaxDegrees + 1 },
        start with { TiltDegrees = reach.Tilt.MinDegrees - 1 },
        start with { PanDegrees = reach.Pan.MinDegrees - FarPast }
    ];

    /// <summary>The mount aimed at a point inside its reach, so a test can see that neither axis moved after.</summary>
    private static async Task<AimAngles> AimedInside(IAimMountRig rig)
    {
        var inside = Inside(rig.Mount.Reach);
        await AimAsync(rig, inside, CancellationToken.None);
        return rig.Mount.Aim;
    }

    /// <summary>
    /// The head's failure each of these aims ends in, in turn; an aim that ends any other way fails the test.
    /// </summary>
    private static IReadOnlyList<PartFailedException?> FailuresOf(IAimMountRig rig, params AimAngles[] aims)
    {
        var failures = new List<PartFailedException?>();
        foreach (var aim in aims)
            failures.Add(Assert.ThrowsAsync<PartFailedException>(() => AimAsync(rig, aim, CancellationToken.None)));
        return failures;
    }

    /// <summary>One aim, which fails the test when it never ends, so no test hangs without a name.</summary>
    private static Task AimAsync(IAimMountRig rig, AimAngles aim, CancellationToken cancellationToken) =>
        rig.Mount.AimAtAsync(aim, cancellationToken).WaitAsync(AimWait, CancellationToken.None);

    /// <summary>What the mount's health says of its head now.</summary>
    private static async Task<PartHealth> HeadHealthOf(IAimMountRig rig)
    {
        var health = await rig.Mount.CheckHealthAsync(CancellationToken.None).WaitAsync(CheckWait);
        return health.Single(part => part.Part == DevicePart.HeadPosition);
    }
}
