using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Offering;

/// <summary>
/// Marks that come after their photo was offered land on that photo alone, and never over a newer one.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class FollowedPhotoTests
{
    private static readonly LabelledMarks Somebody = new([
        new LabelledMark(new PhotoMark(new ViewArea(0.25, 0.25, 0.25, 0.5), MarkKind.Man, "", "", 0), "man 1")
    ]);

    private readonly KeptScreen _screen = new() { TakesMarks = true };
    private readonly OfferedPhoto _older = new(new EyePhoto(new byte[] { 1 }, "Older."));
    private readonly OfferedPhoto _newer = new(new EyePhoto(new byte[] { 2 }, "Newer."));

    /// <summary>
    /// The person opened a newer photo since, so no window comes over it. The marks stay with their own photo.
    /// </summary>
    [Test]
    public async Task ANewerPhotoOpened_KeepsTheMarksWithTheirOffer()
    {
        var offered = Offer(_ => [9]);
        await offered.TryShowAsync(_older, CancellationToken.None);
        await offered.TryShowAsync(_newer, CancellationToken.None);

        var marked = offered.TryMark(_older.Id, Somebody, PeopleSeen.One, 1);
        var followed = await offered.FollowAsync(marked!, CancellationToken.None);

        Assert.That((followed, _screen.Marked.Count), Is.EqualTo(((OpenedPhoto?)null, 0)));
        Assert.That((offered.Find(_older.Id)?.Marks, offered.LastOffer?.Marks),
            Is.EqualTo((Somebody, (LabelledMarks?)null)));
        await offered.TryShowAsync(_older, CancellationToken.None);
        Assert.That(_screen.Marked.Single().Photo, Is.SameAs(_older.Photo));
    }

    /// <summary>The same when the newer one is opened while the marks are still drawn.</summary>
    [Test]
    public async Task ANewerPhotoOpenedDuringTheDrawing_KeepsTheCopyAway()
    {
        var drawing = new TaskCompletionSource();
        using var go = new ManualResetEventSlim();
        var offered = Offer(_ =>
        {
            drawing.SetResult();
            go.Wait(TimeSpan.FromSeconds(20));
            return [9];
        });
        await offered.TryShowAsync(_older, CancellationToken.None);
        var marked = offered.TryMark(_older.Id, Somebody, PeopleSeen.One, 1);
        var following = offered.FollowAsync(marked!, CancellationToken.None);
        await drawing.Task.WaitAsync(TimeSpan.FromSeconds(20));

        await offered.TryShowAsync(_newer, CancellationToken.None);
        go.Set();

        Assert.That((await following, _screen.Marked.Count), Is.EqualTo(((OpenedPhoto?)null, 0)));
    }

    /// <summary>A photo that was let go of takes no marks.</summary>
    [Test]
    public void APhotoThatWasLetGo_TakesNoMarks()
    {
        var offered = new OfferedPhotos(WakeLimits.Default with { PhotosKept = 1 }, _screen);
        offered.TryKeep(_older);
        offered.TryKeep(_newer);

        Assert.That(offered.TryMark(_older.Id, Somebody, PeopleSeen.One, 1), Is.Null);
        Assert.That(offered.LastOffer, Is.SameAs(_newer));
    }

    /// <summary>Both photos, offered, with this in the drawing's place.</summary>
    private OfferedPhotos Offer(Func<OfferedPhoto, byte[]> draw)
    {
        var offered = new OfferedPhotos(WakeLimits.Default, _screen, new PhotoOpener(_screen, draw));
        offered.TryKeep(_older);
        offered.TryKeep(_newer);
        return offered;
    }
}
