using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Kept;

namespace Nagwag.Devices.Service.Tests.FastPhotos.Keeping;

/// <summary>
/// Which photos of an open camera are kept: one every half second, each one missing told with its reason, and none that
/// the Eye's state no longer allows.
/// </summary>
public sealed class HeldPhotosTests
{
    private WatchedRig _rig = null!;

    /// <summary>A watch that has just opened the camera.</summary>
    [SetUp]
    public void SetUp()
    {
        _rig = new WatchedRig();
        _rig.Held.Begin(_rig.In(7200));
    }

    /// <summary>Lets the rig go.</summary>
    [TearDown]
    public void TearDown() => _rig.Dispose();

    /// <summary>A camera that gives ten photos a second has one kept every half second, and none missing.</summary>
    [Test]
    public void AFasterCamera_HasOneKeptEveryHalfSecond()
    {
        for (var photo = 0; photo < 19; photo++)
        {
            Take();
            _rig.Pass(0.1);
        }

        AssertKept([1, 2, 3, 4]);
    }

    /// <summary>The camera skipped a second and a half, so the two photos between are told as missing.</summary>
    [Test]
    public void PhotosThatDidntCome_AreToldAsMissing()
    {
        Take();
        _rig.Pass(1.5);
        Take();

        AssertKept([1, 4], (2, 3, GapReason.CameraFailed));
    }

    /// <summary>
    /// A photo came too early to be the next one and was passed over, and then the one that was due didn't come. The
    /// early one takes its place, so nothing is told as lost that the camera gave.
    /// </summary>
    [TestCase(0.37, 0.5)]
    [TestCase(0.25, 0.5)]
    public void AnEarlyPhoto_TakesThePlaceOfOneThatDidntCome(double early, double thenNone)
    {
        Take();
        _rig.Pass(early);
        Take();
        _rig.Pass(thenNone);
        Take();
        _rig.Kept.DrawNext();

        AssertKept([1, 2, 3]);
    }

    /// <summary>An early photo fills one place and no more, and what else didn't come is told.</summary>
    [Test]
    public void AnEarlyPhoto_FillsOnePlaceOnly()
    {
        Take();
        _rig.Pass(0.25);
        Take();
        _rig.Pass(1.25);
        Take();
        _rig.Kept.DrawNext();

        AssertKept([1, 2, 4], (3, 3, GapReason.CameraFailed));
    }

    /// <summary>
    /// A camera that gives none is told by its reason for each photo that was due, and an hour's sleep never as an
    /// hour of them.
    /// </summary>
    [TestCase(1.7, 3)]
    [TestCase(3600, 20)]
    public void WithNoPhotosAtAll_EachThatWasDueIsMissing(double seconds, int missing)
    {
        _rig.Pass(seconds);

        _rig.Held.NoteNone(GapReason.CameraClosed);

        AssertKept([], (1, missing, GapReason.CameraClosed));
    }

    /// <summary>
    /// The first photo may come before anybody looked again. What was due until then is the camera's opening.
    /// </summary>
    [Test]
    public void WhatWasDueBeforeTheFirstPhoto_IsTheOpening()
    {
        _rig.Pass(1.5);
        Take();

        AssertKept([3], (1, 2, GapReason.CameraOpening));
    }

    /// <summary>
    /// A watch that ends while the camera still opens lost nothing by a fault, and one whose camera failed since the
    /// last telling says so, though no whole photo was due by then.
    /// </summary>
    [TestCase(null, 1.0, 2, GapReason.CameraOpening)]
    [TestCase(GapReason.CameraOpening, 1.0, 2, GapReason.CameraOpening)]
    [TestCase(GapReason.CameraFailed, 0.1, 1, GapReason.CameraFailed)]
    public void AnEndWithoutAPhoto_IsToldByWhatTheCameraDid(GapReason? noted, double seconds, int missing,
        GapReason told)
    {
        _rig.Pass(seconds);
        if (noted is { } why) _rig.Held.NoteNone(why);

        _rig.Held.End(isByHeat: false);

        AssertKept([], (1, missing, told));
    }

    /// <summary>
    /// The watch ends as it should, a little after the newest photo. Whether another would have come nobody can tell,
    /// so none is told as missing.
    /// </summary>
    [TestCase(0.5)]
    [TestCase(1.4)]
    public void ANormalEndAfterPhotos_MissesNone(double seconds)
    {
        Take();
        _rig.Pass(seconds);

        _rig.Held.End(isByHeat: false);

        AssertKept([1]);
    }

    /// <summary>
    /// After its photos the camera fell silent for longer than an end explains, or failed just before it. Both are told
    /// as a failure.
    /// </summary>
    [TestCase(null, 1.5, 3)]
    [TestCase(GapReason.CameraFailed, 0.1, 1)]
    [TestCase(GapReason.CameraFailed, 0.5, 1)]
    public void ACameraThatBrokeBeforeTheEnd_IsStillTold(GapReason? noted, double seconds, int missing)
    {
        Take();
        _rig.Pass(seconds);
        if (noted is { } why) _rig.Held.NoteNone(why);

        _rig.Held.End(isByHeat: false);

        AssertKept([1], (2, 1 + missing, GapReason.CameraFailed));
    }

    /// <summary>A failure that was told already isn't told once more at the end.</summary>
    [Test]
    public void AFailureThatWasTold_IsNotToldAgainAtTheEnd()
    {
        _rig.Pass(0.5);
        _rig.Held.NoteNone(GapReason.CameraFailed);

        _rig.Held.End(isByHeat: false);

        AssertKept([], (1, 1, GapReason.CameraFailed));
    }

    /// <summary>An end by the heat is told though no photo was due yet, and nothing after it is kept.</summary>
    [Test]
    public void AnEndByHeat_IsAlwaysTold()
    {
        _rig.Held.End(isByHeat: true);
        Take();

        AssertKept([], (1, 1, GapReason.Heat));
    }

    /// <summary>
    /// The camera may stay open after a watch. A photo taken once the watch was over is kept by nobody, though no look
    /// has ended it yet, and one that was taken before and only had to wait is kept.
    /// </summary>
    [Test]
    public void APhotoTakenAfterTheWatch_IsKeptByNobody()
    {
        _rig.Held.Begin(_rig.In(1));
        _rig.Pass(0.9);
        var before = _rig.Photo();
        _rig.Pass(0.3);

        _rig.Held.Keep(before);
        _rig.Kept.DrawNext();
        _rig.Pass(0.5);
        Take();

        AssertKept([2], (1, 1, GapReason.CameraOpening));
    }

    /// <summary>A photo that comes just after the Eye's state stopped allowing any is kept by nobody.</summary>
    [Test]
    public void APhotoTheStateNoLongerAllows_IsKeptByNobody()
    {
        _rig.States.TryChange(StateInput.RequiredLost(afterFirstCheck: true), out _);
        _rig.States.TryChange(StateInput.FaultCleared(), out _);

        Take();

        AssertKept([]);
    }

    /// <summary>The camera gives one photo now, and its strip is drawn at once if it was kept.</summary>
    private void Take()
    {
        _rig.Held.Keep(_rig.Photo());
        _rig.Kept.DrawNext();
    }

    /// <summary>Fails unless exactly these numbers have a photo and these are told as missing.</summary>
    private void AssertKept(long[] places, params (long First, long Last, GapReason Reason)[] gaps)
    {
        var group = _rig.Kept.Pictures.ReadAfter(null, 4);
        Assert.That(KeptScene.PlacesIn(group), Is.EqualTo(places));
        Assert.That(KeptScene.GapsIn(group), Is.EqualTo(gaps));
    }
}
