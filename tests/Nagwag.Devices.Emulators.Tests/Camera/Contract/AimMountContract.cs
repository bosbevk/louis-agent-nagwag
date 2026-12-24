using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Tests.Camera.Rigs;

namespace Nagwag.Devices.Emulators.Tests.Camera.Contract;

/// <summary>
/// What every mount with a head that turns keeps: it starts where its head rests, faces each aim inside its reach
/// exactly, refuses past it on its own, and stays where it was when an aim is cancelled or its head fails or loses
/// where it is. Every angle comes from the mount's own reach or its rig, so it runs only on a head that turns.
/// </summary>
[TestFixture(typeof(PretendCameraRig))]
[TestFixture(typeof(HeadDriverRig))]
public sealed class AimMountContract<TRig> where TRig : IAimMountRig, new()
{
    /// <summary>How long a health check may take: the device service's check deadline, as it is by default.</summary>
    private static readonly TimeSpan CheckWait = TimeSpan.FromSeconds(5);

    /// <summary>How long an aim may take, in real time: more than any head needs, or any rig waits for one.</summary>
    private static readonly TimeSpan AimWait = TimeSpan.FromSeconds(15);

    /// <summary>How long making a rig may take, in real time: more than any rig itself waits for its head.</summary>
    private static readonly TimeSpan RigWait = TimeSpan.FromSeconds(15);

    /// <summary>How far past an end the far aim asks, well beyond any reach a head could have.</summary>
    private const int FarPast = 400;

    /// <summary>
    /// A mount just set up faces where its head rests, can move on both axes, and answers its head ok.
    /// </summary>
    [Test]
    public async Task ANewMount_FacesWhereItsHeadRests_WithTravelOnBothAxes_AndItsHeadOk()
    {
        await using var rig = await NewRigAsync();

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
    [Test]
    public async Task AimedAtEachCornerOfItsReach_ItFacesIt()
    {
        await using var rig = await NewRigAsync();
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
    [Test]
    public async Task AnAimPastAnyEnd_IsRefusedNamingTheAim_AndNeitherAxisMoves()
    {
        await using var rig = await NewRigAsync();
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
    [Test]
    public async Task AnAimAlreadyCancelled_Throws_AndNeitherAxisMoves()
    {
        await using var rig = await NewRigAsync();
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
    [Test]
    public async Task WithItsHeadFailed_AnAimFailsNamingTheHead_AndNeitherAxisMoves()
    {
        await using var rig = await NewRigAsync();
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
    [Test]
    public async Task WithItsPositionLost_EveryAimFailsAsPositionLost_AndItsHealthStaysLost()
    {
        await using var rig = await NewRigAsync();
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

    /// <summary>A new rig, or a failed test when it is never ready, so no test hangs without a name.</summary>
    private static Task<TRig> NewRigAsync() => Task.Run(() => new TRig()).WaitAsync(RigWait);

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
    private static async Task<AimAngles> AimedInside(TRig rig)
    {
        var inside = Inside(rig.Mount.Reach);
        await AimAsync(rig, inside, CancellationToken.None);
        return rig.Mount.Aim;
    }

    /// <summary>
    /// The head's failure each of these aims ends in, in turn; an aim that ends any other way fails the test.
    /// </summary>
    private static IReadOnlyList<PartFailedException?> FailuresOf(TRig rig, params AimAngles[] aims)
    {
        var failures = new List<PartFailedException?>();
        foreach (var aim in aims)
            failures.Add(Assert.ThrowsAsync<PartFailedException>(() => AimAsync(rig, aim, CancellationToken.None)));
        return failures;
    }

    /// <summary>One aim, which fails the test when it never ends, so no test hangs without a name.</summary>
    private static Task AimAsync(TRig rig, AimAngles aim, CancellationToken cancellationToken) =>
        rig.Mount.AimAtAsync(aim, cancellationToken).WaitAsync(AimWait, CancellationToken.None);

    /// <summary>What the mount's health says of its head now.</summary>
    private static async Task<PartHealth> HeadHealthOf(TRig rig)
    {
        var health = await rig.Mount.CheckHealthAsync(CancellationToken.None).WaitAsync(CheckWait);
        return health.Single(part => part.Part == DevicePart.HeadPosition);
    }
}
