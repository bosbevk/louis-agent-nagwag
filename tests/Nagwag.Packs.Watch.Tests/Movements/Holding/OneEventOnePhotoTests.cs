using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Tests.Movements.Holding;

/// <summary>
/// The Eye opens an event for each visit, and one event brings one photo at most, whatever the chat itself takes for a
/// new movement.
/// </summary>
public sealed class OneEventOnePhotoTests
{
    private const string Used = "not asked for, since the Eye's newest event already had its one try.";
    private const string None = "not asked for, since the Eye opened no event for it.";

    private static readonly TimeSpan LongAfter = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Somebody who stays is one visit to the Eye, though the chat hears a second movement long after the minute.
    /// </summary>
    [Test]
    public async Task OneEvent_GivesOnePhoto()
    {
        await using var rig = new EventPhotosRig();
        var first = rig.Move();
        await rig.UntilUsedAsync(1);

        rig.Clock.Advance(LongAfter);
        rig.MoveWithNoNewEvent();
        await rig.PassTheLooksAsync();
        await rig.UntilSaidAsync(2);

        Assert.That(rig.Uses.Select(use => use.MovementAt), Is.EqualTo(new[] { first }));
        Assert.That(rig.Asked, Is.EqualTo(1));
        Assert.That(rig.Log.Lines[1].Text, Does.EndWith(Used));
    }

    /// <summary>
    /// A new visit within the minute gets no photo. It uses nothing either, so a later movement of that same visit
    /// still opens its one.
    /// </summary>
    [Test]
    public async Task ANewEvent_WithinTheMinute_GetsNoPhoto_AndUsesNoEvent()
    {
        await using var rig = new EventPhotosRig();
        var first = rig.Move();
        await rig.UntilUsedAsync(1);
        rig.Clock.Advance(TimeSpan.FromSeconds(30));
        rig.Move();
        await rig.UntilAsync(() => !rig.Photos.HasOneWaiting, "The look at the one that came too soon");

        rig.Clock.Advance(TimeSpan.FromSeconds(30));
        var later = rig.MoveWithNoNewEvent();
        await rig.UntilUsedAsync(2);

        Assert.That(rig.Uses.Select(use => use.MovementAt), Is.EqualTo(new[] { first, later }));
    }

    /// <summary>
    /// The state the Eye is in decides nothing: a new event brings a photo in every one of them, Fault too, and a used
    /// one in none.
    /// </summary>
    [Test]
    public async Task TheChat_GoesByTheEvent_NotByTheState([Values] OperatingState state)
    {
        await using var rig = new EventPhotosRig();
        rig.Health = () => Task.FromResult(rig.Healthy(state));
        rig.Move();
        await rig.UntilUsedAsync(1);
        rig.Clock.Advance(LongAfter);

        rig.MoveWithNoNewEvent();
        await rig.PassTheLooksAsync();
        await rig.UntilSaidAsync(2);

        Assert.That(rig.Uses.Single().End, Is.EqualTo(PhotoEnd.Opened));
        Assert.That(rig.Log.Lines[1].Text, Does.EndWith(Used));
    }

    /// <summary>
    /// The Eye notices by its own rules, so its event may come a little after the chat heard the movement, up to the
    /// very last look. The photo still comes, for the movement's own time.
    /// </summary>
    [TestCase(1)]
    [TestCase(3)]
    public async Task TheEyeOpensItsEvent_AfterOurAsk_AndThePhotoStillComes(int secondsLater)
    {
        await using var rig = new EventPhotosRig();
        var moved = rig.MoveWithNoNewEvent();
        for (var second = 1; second <= secondsLater; second++)
        {
            await rig.UntilPausedAsync(second);
            if (second == secondsLater) rig.OpenAnEvent();
            rig.Clock.Advance(TimeSpan.FromSeconds(1));
        }

        await rig.UntilUsedAsync(1);

        Assert.That(rig.Uses.Single(),
            Is.EqualTo(new PhotoUse(moved, PhotoEnd.Opened, Tries: 1, moved.AddSeconds(secondsLater))));
        Assert.That(rig.HealthReads, Is.EqualTo(secondsLater + 1));
    }

    /// <summary>
    /// However many looks there were, the log has one line for the movement. A look that found nothing used nothing and
    /// starts no minute, so the next movement brings a photo at once.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task NoEventOrAUsedOne_IsOneLineEach(bool isUsed)
    {
        var there = EventPhotosRig.AnEvent();
        await using var rig = new EventPhotosRig(opening: EventPhotosRig.HealthWith(Parts, isUsed ? there : null));
        rig.Health = () => Task.FromResult(EventPhotosRig.HealthWith(Parts, isUsed ? there : null));
        rig.MoveWithNoNewEvent();
        await rig.PassTheLooksAsync();
        await rig.UntilSaidAsync(1);
        var (looks, lines) = (rig.HealthReads, rig.Log.Lines.Select(line => line.Text).ToList());

        rig.Health = () => Task.FromResult(rig.Healthy());
        rig.Move();
        await rig.UntilUsedAsync(1);

        Assert.That(looks, Is.EqualTo(4), "at once, and after each of three seconds");
        Assert.That(lines, Is.EqualTo(new[]
        {
            $"The photo by itself for the movement of 2027-01-10T18:00:00.000Z: {(isUsed ? Used : None)}"
        }));
        Assert.That(rig.Log.Lines, Has.Count.EqualTo(2), "that line, and the one of the photo that opened");
    }

    /// <summary>
    /// An event that was open when the chat opened is somebody who was there already, so it brings nothing. An Eye that
    /// had none then has its first one bring a photo.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task AtTheOpening_AnOpenEventIsUsed_AndNoEventUsesNothing(bool wasOpen)
    {
        var there = EventPhotosRig.AnEvent();
        var opening = EventPhotosRig.HealthWith(Parts, wasOpen ? there : null);
        await using var rig = new EventPhotosRig(opening);
        rig.Health = () => Task.FromResult(EventPhotosRig.HealthWith(Parts, there));

        rig.MoveWithNoNewEvent();
        if (wasOpen) await rig.PassTheLooksAsync();
        await rig.UntilSaidAsync(1);

        Assert.That(rig.Asked, Is.EqualTo(wasOpen ? 0 : 1));
        Assert.That(rig.Log.Lines.Single().Text, Does.EndWith(wasOpen ? Used : ": opened."));
    }

    /// <summary>An Eye that started again has forgotten its events, and the first it opens brings a photo.</summary>
    [Test]
    public async Task ARestartedEye_ItsFirstEventGetsAPhoto()
    {
        await using var rig = new EventPhotosRig();
        rig.Move();
        await rig.UntilUsedAsync(1);
        rig.Clock.Advance(LongAfter);

        rig.ForgetTheEvents();
        var moved = rig.MoveWithNoNewEvent();
        await rig.UntilPausedAsync(1);
        rig.OpenAnEvent();
        rig.Clock.Advance(TimeSpan.FromSeconds(1));
        await rig.UntilUsedAsync(2);

        Assert.That(rig.Uses[1].MovementAt, Is.EqualTo(moved));
        Assert.That(rig.Uses[1].End, Is.EqualTo(PhotoEnd.Opened));
    }

    /// <summary>
    /// An event is used once the camera was asked for it, also when the Eye said no. One whose time was over before
    /// that, or whose Eye couldn't be reached any more, is still good for a photo, with no minute to wait.
    /// </summary>
    [TestCase(null, true, null)]
    [TestCase(PhotoFailure.TimedOut, false, "not asked for, since its time was over before its turn came.")]
    [TestCase(PhotoFailure.TimedOut, true, "not asked for, since its time was over before its turn came.")]
    [TestCase(PhotoFailure.EyeLost, true, "not asked for, since the Eye couldn't be reached.")]
    public async Task ARefusedPhoto_UsesItsEvent_OneNeverAskedDoesNot(PhotoFailure? never, bool afterTheLook,
        string? said)
    {
        await using var rig = new EventPhotosRig();
        rig.Camera = _ => throw new PhotoFailedException(PhotoFailure.Refused);
        rig.NeverAsked = never is { } why ? (why, afterTheLook) : null;
        rig.Move();
        await rig.UntilSaidAsync(1);
        if (said is not null) Assert.That(rig.Log.Lines[0].Text, Does.EndWith(said));

        rig.Camera = _ => Task.FromResult(EventPhotosRig.APhoto);
        rig.NeverAsked = null;
        // The minute is over where there is one, and must not be needed where there is none.
        if (never is null) rig.Clock.Advance(LongAfter);
        rig.MoveWithNoNewEvent();
        if (never is null) await rig.PassTheLooksAsync();
        await rig.UntilSaidAsync(2);

        Assert.That(rig.Uses.Select(use => use.End),
            Is.EqualTo(new[] { never is null ? PhotoEnd.Refused : PhotoEnd.Opened }));
    }

    /// <summary>The parts of the pretend Eye here, the same all the while.</summary>
    private static IReadOnlyList<DevicePart> Parts => EventPhotosRig.Pretend.Health!.PretendParts;
}
