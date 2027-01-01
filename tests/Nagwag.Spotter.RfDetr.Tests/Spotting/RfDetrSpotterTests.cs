using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Pictures.Opening;
using Nagwag.Pictures.Pressing;
using Nagwag.Spotter.RfDetr.Native;
using Nagwag.Spotter.RfDetr.Numbers;
using Nagwag.Spotter.RfDetr.Pieces;
using Nagwag.Spotter.RfDetr.Running;
using Nagwag.Spotter.RfDetr.Tests.Numbers;

namespace Nagwag.Spotter.RfDetr.Tests.Spotting;

/// <summary>One look runs the model on the places asked for and answers with all of them, or not at all.</summary>
public sealed class RfDetrSpotterTests
{
    private const int Person = 1;

    private SpotterRig _rig = null!;

    [SetUp]
    public void SetUp() => _rig = new SpotterRig();

    [TearDown]
    public void TearDown() => _rig.Dispose();

    /// <summary>A stop that comes during a run is heard before the next one.</summary>
    [Test]
    public void AStop_IsHeardBetweenTwoPieces()
    {
        using var stop = new CancellationTokenSource();
        _rig.Calls.OnInfer = stop.Cancel;

        Assert.That(
            async () => await _rig.LookAsync(cancellationToken: stop.Token),
            Throws.InstanceOf<OperationCanceledException>());
        Assert.That(_rig.Runs, Is.EqualTo(1));
    }

    /// <summary>A look of all pieces runs the whole view and the five, and joins what they found.</summary>
    [Test]
    public async Task ALookAtAllPieces_RunsSixTimes_AndAnswersWithBoxes()
    {
        _rig.Finds(OnePersonInTheMiddle());

        var spotted = await _rig.LookAsync();

        Assert.That(_rig.Runs, Is.EqualTo(6));
        Assert.That(spotted.Boxes, Is.Not.Empty);
    }

    /// <summary>A car is in the answer, and it is no box, calls for no look and costs no run of its own.</summary>
    [Test]
    public async Task ACar_IsNoBox_AndCostsNoRun()
    {
        const int car = 3;
        _rig.Finds(new Outputs().Box(0, 0.5, 0.5, 0.3, 0.4).Score(0, car, 0.9));

        var spotted = await _rig.LookAsync();

        Assert.That((_rig.Runs, spotted.Boxes.Count, spotted.CallsForALook), Is.EqualTo((6, 0, false)));
        Assert.That(spotted.Vehicles, Is.Not.Empty);
    }

    /// <summary>
    /// A chair found by all six runs is among the things, calls for no look, also outside the view, and costs no run.
    /// </summary>
    [TestCase(0.5, true)]
    [TestCase(9.5, false)]
    public async Task AChair_IsAThing_AndNothingMore(double middle, bool isInView)
    {
        const int chair = 62;
        _rig.Finds(new Outputs().Box(0, middle, 0.5, 0.3, 0.4).Score(0, chair, 0.9));

        var spotted = await _rig.LookAsync();

        Assert.That((_rig.Runs, spotted.Boxes.Count, spotted.CallsForALook), Is.EqualTo((6, 0, false)));
        Assert.That(spotted.Vehicles, Is.Empty);
        Assert.That(spotted.Things.Any(one => one.Kind is ThingKind.Chair), Is.EqualTo(isInView));
    }

    /// <summary>What a person set for the joining is what a look joins by.</summary>
    [Test]
    public async Task ALook_JoinsByTheLimitsItWasGiven()
    {
        // Two people nearly in one place, in each run.
        var finds = new Outputs()
            .Box(0, 0.50, 0.5, 0.3, 0.4).Score(0, Person, 0.9)
            .Box(1, 0.52, 0.5, 0.3, 0.4).Score(1, Person, 0.8);
        var apart = new JoinLimits(sameInOneRun: 0.95, sameAcrossRuns: 0.95);
        using var strict = new SpotterRig(new RfDetrLimits(join: apart));
        _rig.Finds(finds);
        strict.Finds(finds);

        var usual = await _rig.LookAsync();
        var kept = await strict.LookAsync();

        Assert.That(kept.Boxes, Has.Count.EqualTo(usual.Boxes.Count * 2));
    }

    /// <summary>
    /// A look at the next piece runs the whole view and one piece, 1, 3, 5, 2 and 4 in turn. The box every run finds
    /// in its middle tells which piece it was.
    /// </summary>
    [Test]
    public async Task NextPiece_GoesThroughAllFiveInTurn()
    {
        _rig.Finds(OnePersonInTheMiddle());
        var middles = new List<double>();

        for (var look = 0; look < 6; look++)
        {
            var spotted = await _rig.LookAsync(SpotterCare.NextPiece);
            var piece = spotted.Boxes.Single(box => box.Area.Width < 0.1).Area;
            middles.Add(piece.Left + (piece.Width / 2));
        }

        Assert.That(_rig.Runs, Is.EqualTo(12));
        Assert.That(middles, Is.EqualTo(new[] { 1, 3, 5, 2, 4, 1 }.Select(piece => piece / 6.0)).Within(1e-6));
    }

    /// <summary>
    /// The answer says which places were gone through: somebody small at an edge would show only in a look that took
    /// that edge's piece, and somebody large in any.
    /// </summary>
    [Test]
    public async Task TheAnswer_SaysWhereItLooked_AndHowSmall()
    {
        var smallAtTheRight = new ViewArea(0.95, 0.5, 0.02, 0.1);
        var large = new ViewArea(0.4, 0.2, 0.2, 0.7);

        var looks = new List<(int Places, bool Small, bool Large)>();
        foreach (var care in new[] { SpotterCare.NextPiece, SpotterCare.NextPiece, SpotterCare.NextPiece,
                     SpotterCare.AllPieces })
        {
            var spotted = await _rig.LookAsync(care);
            looks.Add((spotted.Looked.Count, spotted.WouldShow(smallAtTheRight), spotted.WouldShow(large)));
        }

        Assert.That(looks, Is.EqualTo(new[] { (2, false, true), (2, false, true), (2, true, true), (6, true, true) }));
    }

    /// <summary>A find with its box outside the view leaves the look standing, and asks for another.</summary>
    [Test]
    public async Task ABoxOutsideTheView_CallsForALook_AndFailsNothing()
    {
        _rig.Finds(OnePersonInTheMiddle().Box(1, 0.5, 1.5, 0.2, 0.4).Score(1, Person, 0.9));

        var spotted = await _rig.LookAsync(SpotterCare.NextPiece);

        Assert.That(spotted.Boxes, Is.Not.Empty);
        Assert.That(spotted.CallsForALook, Is.True);
    }

    /// <summary>Told to forget, it calls again for what stayed put.</summary>
    [Test]
    public async Task AfterForgetting_WhatStayedPut_CallsAgain()
    {
        _rig.Finds(new Outputs().Box(0, 0.5, 0.5, 0.2, 0.4).Score(0, Person, 0.2));
        Assert.That((await _rig.LookAsync()).CallsForALook, Is.True);
        Assert.That((await _rig.LookAsync()).CallsForALook, Is.False);

        _rig.Spotter.Forget();

        Assert.That((await _rig.LookAsync()).CallsForALook, Is.True);
    }

    /// <summary>A photo looked at while it forgets leaves no still spot behind either.</summary>
    [Test]
    public async Task ForgettingDuringALook_ForgetsWhatThatLookSaw()
    {
        _rig.Finds(new Outputs().Box(0, 0.5, 0.5, 0.2, 0.4).Score(0, Person, 0.2));
        _rig.Calls.OnInfer = _rig.Spotter.Forget;
        await _rig.LookAsync();
        _rig.Calls.OnInfer = null;

        Assert.That((await _rig.LookAsync()).CallsForALook, Is.True);
        Assert.That((await _rig.LookAsync()).CallsForALook, Is.False);
    }

    /// <summary>A run that fails fails the whole look, and the next one works.</summary>
    [Test]
    public async Task AFailedRun_ThrowsAndTheNextLookWorks()
    {
        _rig.Calls.FailsAt = "Infer";

        Assert.That(async () => await _rig.LookAsync(), Throws.TypeOf<OpenVinoException>());
        _rig.Calls.FailsAt = null;

        Assert.That((await _rig.LookAsync()).Boxes, Is.Empty);
    }

    /// <summary>A look called off after its last run notes nothing as seen, so the next one still calls.</summary>
    [Test]
    public async Task ALookCalledOffAtItsEnd_ForgetsWhatItSaw()
    {
        _rig.Finds(new Outputs().Box(0, 0.5, 0.5, 0.2, 0.4).Score(0, Person, 0.2));
        using var stop = new CancellationTokenSource();
        _rig.Calls.OnInfer = () =>
        {
            if (_rig.Runs == 6)
                stop.Cancel();
        };

        Assert.That(
            async () => await _rig.LookAsync(cancellationToken: stop.Token),
            Throws.InstanceOf<OperationCanceledException>());

        Assert.That((await _rig.LookAsync()).CallsForALook, Is.True);
        Assert.That((await _rig.LookAsync()).CallsForALook, Is.False);
    }

    /// <summary>The strip under a photo is cut off before the model sees it.</summary>
    [Test]
    public async Task TheStrip_IsNeverRunOn()
    {
        var picture = new PictureToRead(SpotterRig.Photo.Jpeg, new StripReply(StripOutcome.PutOn, 100, 200));
        var runs = new List<float[]>();
        _rig.Calls.OnInfer = () => runs.Add(_rig.Calls.RanOn);

        await _rig.Spotter.LookAsync(new PhotoToSpot(1, picture, null), CancellationToken.None);

        var pressed = PicturePresser.Press(picture.Jpeg.ToArray(), 100, LoadedModel.Side, [LookPieces.All[0]]);
        Assert.That(runs[0], Is.EqualTo(InputNumbers.From(pressed[0])));
    }

    /// <summary>A picture that can't be opened is a failed look, never an empty answer.</summary>
    [Test]
    public void APhotoThatCantBeOpened_FailsTheLook()
    {
        var damaged = new PhotoToSpot(1, new PictureToRead(new byte[] { 1 }, Strip: null), null);

        Assert.That(
            async () => await _rig.Spotter.LookAsync(damaged, CancellationToken.None),
            Throws.TypeOf<PictureRefusedException>());
        Assert.That(_rig.Runs, Is.Zero);
    }

    /// <summary>A person in the middle of whatever a run looks at, four tenths as wide and as high.</summary>
    private static Outputs OnePersonInTheMiddle() =>
        new Outputs().Box(0, 0.5, 0.5, 0.2, 0.4).Score(0, Person, 0.9);
}
