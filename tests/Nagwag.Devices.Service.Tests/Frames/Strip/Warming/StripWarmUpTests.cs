using Nagwag.Devices.Service.Frames.Strip;
using Nagwag.Devices.Service.Frames.Strip.Drawing;
using Nagwag.Devices.Service.Frames.Strip.Warming;
using Nagwag.Devices.Service.Frames.Strip.Words;
using Nagwag.Devices.Service.Tests.Clocks;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Health.Fakes;

namespace Nagwag.Devices.Service.Tests.Frames.Strip.Warming;

/// <summary>
/// The strip's drawing is warmed up on made-up pictures until it is steady or five were drawn, and nothing that goes
/// wrong with it reaches anybody but the log.
/// </summary>
public sealed class StripWarmUpTests
{
    private SteppedClock _clock = null!;
    private RecordingLogger<StripWarmUp> _log = null!;

    /// <summary>A clock and a log of its own for each test.</summary>
    [SetUp]
    public void SetUp() => (_clock, _log) = (new SteppedClock(), new RecordingLogger<StripWarmUp>());

    /// <summary>It stops once a drawing is hardly faster than the one before, and at the fifth in any case.</summary>
    [TestCase(new[] { 1180, 700, 690, 1 }, 3)]
    [TestCase(new[] { 1600, 800, 400, 200, 100, 50 }, 5)]
    public async Task ItDraws_UntilItIsSteady_OrFiveWereDrawn(int[] milliseconds, int drawn)
    {
        var next = 0;
        var painter = new StandInPainter(_ =>
        {
            _clock.Advance(TimeSpan.FromMilliseconds(milliseconds[next++]));
            return FrameStripRig.Painted;
        });

        await Create(painter).WarmAsync(() => false, CancellationToken.None);

        Assert.That(painter.Calls, Is.EqualTo(drawn));
        Assert.That(_log.Lines.Single().Text.ReplaceLineEndings(" "), Does.EndWith(
            $"{drawn} drawn, the first in {milliseconds[0]} ms, the last in {milliseconds[drawn - 1]} ms."));
    }

    /// <summary>A real photo that waits comes first, so nothing is drawn before it.</summary>
    [Test]
    public async Task ARealPhotoThatWaits_ComesFirst()
    {
        var painter = new StandInPainter(_ => FrameStripRig.Painted);

        await Create(painter).WarmAsync(() => true, CancellationToken.None);

        Assert.That(painter.Calls, Is.Zero);
    }

    /// <summary>A drawing that hangs is given up on after ten seconds, with one line in the log and no error.</summary>
    [Test]
    public async Task ADrawingThatHangs_IsGivenUpOn()
    {
        using var hold = new ManualResetEventSlim();
        var painter = new StandInPainter(_ =>
        {
            hold.Wait(FrameStripRig.Hold);
            return FrameStripRig.Painted;
        });
        var warming = Create(painter).WarmAsync(() => false, CancellationToken.None);
        await painter.WaitUntilBegunAsync();

        _clock.Advance(TimeSpan.FromSeconds(10));
        await warming.WaitAsync(FrameStripRig.Patience);
        hold.Set();

        Assert.That(_log.Lines.Single().Text, Does.StartWith("The strip's drawing couldn't be warmed up"));
    }

    /// <summary>
    /// The made-up picture is of the camera's size and about as heavy as its photos, and the real painter joins a strip
    /// to it as to any other, so warming up does the real work.
    /// </summary>
    [Test]
    public void TheMadeUpPicture_IsDrawnUnderLikeARealOne()
    {
        var photo = MadeUpPhoto.Make(2304, 1296);

        var painted = new JoinedStripPainter().Paint(photo, new StripWords("1 January 1970, 00:00", true),
            CancellationToken.None);

        Assert.That((painted.PhotoRows, painted.StripRows), Is.EqualTo((1296, 61)));
        Assert.That(photo, Has.Length.InRange(500_000, 1_500_000));
    }

    /// <summary>A warm-up of small pictures with this painter.</summary>
    private StripWarmUp Create(IStripPainter painter) => new(painter, 32, 32, _clock, _log);
}
