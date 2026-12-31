using System.Runtime.CompilerServices;
using Nagwag.Devices.Contract.Kept;
using static Nagwag.Devices.Service.Tests.Kept.KeptScene;

namespace Nagwag.Devices.Service.Tests.Kept;

/// <summary>
/// How long a watch's photos stay in the Eye's memory and how much of it they take: never over the limit, and never
/// longer than they must.
/// </summary>
public class KeptRoomTests
{
    private static readonly TimeSpan TenMinutes = TimeSpan.FromMinutes(10);

    private KeptScene _scene = null!;

    /// <summary>An empty queue with the real limits.</summary>
    [SetUp]
    public void SetUp() => _scene = new KeptScene();

    /// <summary>The queue goes with its test.</summary>
    [TearDown]
    public void TearDown() => _scene.Dispose();

    /// <summary>A photo larger than all the room is told as that, and pushes nothing out.</summary>
    [Test]
    public void APhotoLargerThanTheRoom_IsMissing_AndPushesNothingOut()
    {
        _scene.AddDrawn();
        _scene.AddUndrawn(12 * MiB + 1);

        var group = _scene.Pictures.ReadAfter(null, 4);

        Assert.Multiple(() =>
        {
            Assert.That(PlacesIn(group), Is.EqualTo(new[] { 1 }));
            Assert.That(GapsIn(group), Is.EqualTo(new[] { (2L, 2L, GapReason.TooLarge) }));
        });
    }

    /// <summary>A strip makes its photo larger, and the oldest goes for that room too.</summary>
    [Test]
    public void AStripThatNeedsRoom_PushesOutTheOldest()
    {
        _scene.AddDrawn(6 * MiB);
        _scene.AddUndrawn(6 * MiB);
        Assert.That(_scene.Pictures.TotalBytes, Is.EqualTo(12L * MiB));

        _scene.DrawNext(more: 1);

        var group = _scene.Pictures.ReadAfter(null, 4);
        Assert.Multiple(() =>
        {
            Assert.That(PlacesIn(group), Is.EqualTo(new[] { 2 }));
            Assert.That(GapsIn(group), Is.EqualTo(new[] { (1L, 1L, GapReason.QueueFull) }));
            Assert.That(_scene.Pictures.TotalBytes, Is.EqualTo(6L * MiB + 1));
        });
    }

    /// <summary>A photo that only its strip makes too large is told as that, and the others stay.</summary>
    [Test]
    public void AStripThatMakesItsPhotoTooLarge_LosesThatOneAlone()
    {
        _scene.AddDrawn();
        _scene.AddUndrawn(11 * MiB);

        _scene.DrawNext(more: 2 * MiB);

        var group = _scene.Pictures.ReadAfter(null, 4);
        Assert.Multiple(() =>
        {
            Assert.That(PlacesIn(group), Is.EqualTo(new[] { 1 }));
            Assert.That(GapsIn(group), Is.EqualTo(new[] { (2L, 2L, GapReason.TooLarge) }));
            Assert.That(_scene.Pictures.TotalBytes, Is.EqualTo(100));
        });
    }

    /// <summary>
    /// A photo goes after ten minutes with nobody asking for anything, and a clock that is set back meanwhile keeps it
    /// no longer.
    /// </summary>
    [Test]
    public void AfterTenMinutes_APhotoGoesByItself()
    {
        _scene.AddDrawn();
        _scene.Clock.Advance(TimeSpan.FromMinutes(1));
        _scene.AddDrawn();
        _scene.Clock.Jump(TimeSpan.FromHours(-1));

        _scene.Clock.Advance(TenMinutes - TimeSpan.FromMinutes(1) - TimeSpan.FromTicks(1));
        var heldJustBefore = _scene.Pictures.TotalBytes;
        _scene.Clock.Advance(TimeSpan.FromTicks(1));
        var heldAtTen = _scene.Pictures.TotalBytes;
        _scene.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Multiple(() =>
        {
            Assert.That((heldJustBefore, heldAtTen), Is.EqualTo((200L, 100L)));
            Assert.That(_scene.Pictures.TotalBytes, Is.Zero);
            Assert.That(GapsIn(_scene.Pictures.ReadAfter(null, 4)), Is.EqualTo(new[] { (1L, 2L, GapReason.TooOld) }));
        });
    }

    /// <summary>A photo past its time isn't given, even when the timer that lets it go comes late.</summary>
    [Test]
    public void APhotoPastItsTime_IsNotGiven_ThoughTheTimerIsLate()
    {
        _scene.AddDrawn();

        _scene.Clock.Drift(TenMinutes);

        Assert.That(GapsIn(_scene.Pictures.ReadAfter(null, 4)), Is.EqualTo(new[] { (1L, 1L, GapReason.TooOld) }));
    }

    /// <summary>A strip that comes back past its photo's time, before the late timer, breaks nothing.</summary>
    [Test]
    public void AStripPastItsPhotosTime_BreaksNothing()
    {
        _scene.AddUndrawn();
        Assert.That(_scene.Pictures.TryTakeForStrip(out var number, out var frame), Is.True);
        _scene.Clock.Drift(TenMinutes + TimeSpan.FromSeconds(1));

        Assert.That(() => _scene.Pictures.FinishStrip(number!, WithStrip(frame!)), Throws.Nothing);
        Assert.That(GapsIn(_scene.Pictures.ReadAfter(null, 4)),
            Is.EqualTo(new[] { (1L, 1L, GapReason.StripFailed) }));
    }

    /// <summary>
    /// A strip that comes for a photo already gone, for one nobody took, or for another start's changes nothing.
    /// </summary>
    [Test]
    public void AStripNobodyWaitsFor_ChangesNothing()
    {
        _scene.AddUndrawn(7 * MiB);
        Assert.That(_scene.Pictures.TryTakeForStrip(out var gone, out var frame), Is.True);
        _scene.AddUndrawn(7 * MiB);
        var strip = WithStrip(frame!);

        _scene.Pictures.FinishStrip(gone!, strip);
        _scene.Pictures.NoteStripFailed(gone!);
        _scene.Pictures.FinishStrip(_scene.NumberAt(2), strip);
        _scene.Pictures.NoteStripFailed(new KeptNumber(StartName.New(), 2));

        var before = _scene.Pictures.ReadAfter(null, 4);
        _scene.DrawNext();
        var after = _scene.Pictures.ReadAfter(null, 4);
        Assert.Multiple(() =>
        {
            Assert.That(before.Pictures, Is.Empty);
            Assert.That(GapsIn(before), Is.EqualTo(new[] { (1L, 1L, GapReason.QueueFull) }));
            Assert.That(PlacesIn(after), Is.EqualTo(new[] { 2 }));
            Assert.That(_scene.Pictures.TotalBytes, Is.EqualTo(7L * MiB));
        });
    }

    /// <summary>Each photo is handed out for its strip once, the oldest first.</summary>
    [Test]
    public void EachPhoto_IsTakenForItsStripOnce_OldestFirst()
    {
        _scene.AddUndrawn();
        _scene.AddUndrawn();

        var taken = new List<long?>();
        for (var count = 0; count < 3; count++)
        {
            _scene.Pictures.TryTakeForStrip(out var number, out _);
            taken.Add(number?.Place);
        }

        Assert.That(taken, Is.EqualTo(new long?[] { 1, 2, null }));
    }

    /// <summary>Once the service lets the queue go, no photo is held or taken in any more.</summary>
    [Test]
    public void AClosedQueue_HoldsNothing()
    {
        _scene.AddDrawn();
        _scene.AddUndrawn();
        Assert.That(_scene.Pictures.TryTakeForStrip(out var number, out var frame), Is.True);

        _scene.Pictures.Dispose();
        _scene.Pictures.FinishStrip(number!, WithStrip(frame!));

        Assert.Multiple(() =>
        {
            Assert.That(_scene.Pictures.TotalBytes, Is.Zero);
            Assert.That(_scene.Pictures.TryTakeForStrip(out _, out _), Is.False);
            Assert.That(() => _scene.AddUndrawn(), Throws.InstanceOf<ObjectDisposedException>());
            Assert.That(() => _scene.Pictures.ReadAfter(null, 4), Throws.InstanceOf<ObjectDisposedException>());
        });
    }

    /// <summary>
    /// The photo without its strip is out of memory once the one with it is there, and that one once it is pushed out.
    /// </summary>
    [Test]
    public void AGonePhotosBytes_AreHeldByNobody()
    {
        var (raw, drawn) = DrawOne();
        Collect();
        var rawIsHeld = raw.IsAlive;
        var drawnIsHeld = drawn.IsAlive;

        _scene.AddUndrawn(12 * MiB);
        Collect();

        Assert.Multiple(() =>
        {
            Assert.That((rawIsHeld, drawnIsHeld), Is.EqualTo((false, true)));
            Assert.That(drawn.IsAlive, Is.False);
        });
        GC.KeepAlive(_scene);
    }

    /// <summary>Puts in one photo and draws it, and gives back only what tells if each of the two is held.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private (WeakReference Raw, WeakReference Drawn) DrawOne()
    {
        var shot = _scene.Shot();
        _scene.Pictures.Add(shot);
        _scene.Pictures.TryTakeForStrip(out var number, out _);
        var withStrip = WithStrip(shot.Frame);
        _scene.Pictures.FinishStrip(number ?? _scene.NumberAt(1), withStrip);
        return (new WeakReference(shot.Frame), new WeakReference(withStrip.Frame));
    }

    /// <summary>Has the memory of everything nobody holds taken back.</summary>
    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
}
