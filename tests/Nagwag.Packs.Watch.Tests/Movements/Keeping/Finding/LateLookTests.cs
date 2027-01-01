using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Pretend;

namespace Nagwag.Packs.Watch.Tests.Movements.Keeping.Finding;

/// <summary>A kept photo that the person finder gave no answer for as it was taken, and that opens now.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class LateLookTests : IKeptPictures
{
    private static readonly SpottedBox Car =
        new(SpottedKind.Vehicle, new ViewArea(0.1, 0.2, 0.3, 0.4), 0.9) { Name = "car" };

    private const string HandedOver = "These photos were handed to the person's screen";

    private readonly FakeTimeProvider _clock = new();
    private readonly KeptScreen _screen = new() { TakesSeveral = true };
    private readonly PretendSpotter _finder;
    private readonly List<(int Number, FoundInPhoto Found)> _noted = [];
    private KeptSight?[] _sights = [null];

    /// <summary>A finder that sees a car on every photo.</summary>
    public LateLookTests() => _finder = new PretendSpotter(_clock) { Vehicles = [Car] };

    /// <summary>The finder looks at it now, and what it finds is kept with the photo.</summary>
    [Test]
    public async Task APhotoWithoutAnAnswer_IsLookedAtNow()
    {
        var told = await Open();

        Assert.That(told, Does.StartWith(HandedOver));
        Assert.That(_noted.Single().Number, Is.EqualTo(1));
        Assert.That(_noted.Single().Found.Vehicles!.Single().Kind, Is.EqualTo("car"));
    }

    /// <summary>Of several that open together, only those without an answer are looked at, each in its turn.</summary>
    [Test]
    public async Task APhotoItFoundNothingOn_IsNotLookedAtAgain()
    {
        _sights = [null, new KeptSight([], null), null];

        await Open();

        Assert.That(_noted.Select(one => one.Number), Is.EqualTo(new[] { 1, 3 }));
        Assert.That(_finder.Asked, Has.Count.EqualTo(2));
    }

    /// <summary>A finder that is too slow is waited for three seconds in all, and then the photos open plain.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task AFinderThatIsTooSlow_LeavesThemPlain(bool ignoresStop)
    {
        _sights = [null, null];
        (_finder.TakesToLook, _finder.IgnoresStop) = (TimeSpan.FromMinutes(1), ignoresStop);

        var opening = Open();
        SpinWait.SpinUntil(() => _finder.Asked.Count > 0, TimeSpan.FromSeconds(20));
        _clock.Advance(LateLook.Longest - TimeSpan.FromMilliseconds(1));
        var isWaiting = !opening.IsCompleted;
        _clock.Advance(TimeSpan.FromMilliseconds(1));
        var told = await opening.WaitAsync(TimeSpan.FromSeconds(20));

        Assert.That(isWaiting, Is.True);
        Assert.That(told, Does.StartWith(HandedOver));
        Assert.That(_noted, Is.Empty);
    }

    /// <summary>One that breaks costs the boxes and never the photo.</summary>
    [Test]
    public async Task AFinderThatBreaks_LeavesItPlain()
    {
        _finder.Failure = new InvalidOperationException();

        var told = await Open();

        Assert.That(told, Does.StartWith(HandedOver));
        Assert.That((_noted.Count, _screen.Handed.Count), Is.EqualTo((0, 1)));
    }

    private Task<string> Open() => new KeptPhotoTools(() => this, new PhotoOpener(_screen), () => null)
    {
        Late = new LateLook(_finder, _clock)
    }.ShowKeptPhotos();

    /// <inheritdoc />
    public FoundPhotos Find(PhotoSearch search, CancellationToken cancellationToken) => new(EventLookUp.Read,
    [
        .. _sights.Select((sight, at) => new FoundPhoto("one", at + 1, $"2026-12-31 20:15:0{at}", "",
            new EyePhoto(new byte[] { 1 }, "") { IsKept = true }, sight))
    ]);

    /// <inheritdoc />
    public FoundPhoto NoteFound(FoundPhoto photo, FoundInPhoto found)
    {
        _noted.Add((photo.Number, found));
        return photo;
    }
}
