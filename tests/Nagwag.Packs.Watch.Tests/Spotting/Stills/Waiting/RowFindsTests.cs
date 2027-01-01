using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Tracks;
using Nagwag.Packs.Watch.Tests.Movements.Keeping;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Tests.Speaking.Voices;

namespace Nagwag.Packs.Watch.Tests.Spotting.Stills.Waiting;

/// <summary>
/// What the row finds is kept with each photo as its look ends, and the log says what only the row found.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class RowFindsTests : ISpotter
{
    private const string OnlyTheRow = "Only the row ";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly FakeTimeProvider _clock = new(DateTimeOffset.UnixEpoch.AddHours(1));
    private readonly TaskCompletionSource _mayLook = new();
    private readonly KeptLog<AwakeLog> _log = new();
    private readonly NotedPhotos _disk = new();
    private readonly PassedPhotos _passed = new();
    private readonly StillBook _book;
    private readonly PhotoJudge _judge;

    private Func<long, SpotterAnswer> _says = number => Found(number);

    public RowFindsTests()
    {
        _book = new StillBook(this, new LocalTracker(new TrackLimits(), _clock));
        _judge = new PhotoJudge(_book, SpotLimits.Default, new AwakeLog(_log), _clock);
        (_passed.Keeper, _passed.Finder) = (_disk, _judge.Photos);
    }

    /// <summary>
    /// The keeper has the answer for each photo that was looked at: of the watch, asked for, empty, and of a visit that
    /// is over. One the finder broke on is not said to be empty.
    /// </summary>
    [Test]
    public async Task EachLookThatEnds_IsKeptWithItsPhoto()
    {
        _says = number => number switch
        {
            1 => Found(number, JudgeRig.Person),
            4 => throw new InvalidOperationException(),
            _ => Found(number)
        };
        await _passed.StoreAsync(Photo(1), 0, CancellationToken.None);
        _passed.KeepAskedFor(Photo(2));
        _judge.BeginVisit();
        await _passed.StoreAsync(Photo(3), 0, CancellationToken.None);
        await _passed.StoreAsync(Photo(4), 0, CancellationToken.None);

        await EndAsync();

        Assert.That(_disk.Found.OrderBy(one => one.Photo.CaptureSequence)
                .Select(one => (one.Photo.CaptureSequence, one.Found.Boxes.Count)),
            Is.EqualTo(new[] { (1L, 1), (2L, 0), (3L, 0) }));
    }

    /// <summary>A person or an animal that only the row found has a line, with the photo's time and how late.</summary>
    [Test]
    public async Task SomebodyOnlyTheRowFound_IsInTheLog()
    {
        var cat = JudgeRig.Person with { Kind = SpottedKind.Animal };
        _says = number => number == 1 ? Found(number, JudgeRig.Person, cat) : Found(number);
        await _passed.StoreAsync(Photo(1), 0, CancellationToken.None);
        await _passed.StoreAsync(Photo(2), 0, CancellationToken.None);
        _clock.Advance(TimeSpan.FromSeconds(12.5));

        await EndAsync();

        Assert.That(Lines(), Is.EqualTo(new[]
        {
            $"{OnlyTheRow}of waiting photos found somebody in the photo of 1970-01-01T01:00:01.000Z: people 1, " +
            "animals 1. That was 12.5 seconds after it came in."
        }));
    }

    /// <summary>
    /// A look that somebody waited for has them already, so the row has nothing to say. One they gave up waiting for
    /// is the row's.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task SomebodyALookWaitedFor_IsNoneOfTheRows(bool gaveUp)
    {
        _says = number => Found(number, JudgeRig.Person);
        var photo = Photo(1);
        var look = _book.LookWithinAsync(photo, TimeSpan.FromSeconds(1), _clock, CancellationToken.None);
        await _passed.StoreAsync(photo, 0, CancellationToken.None);
        if (gaveUp)
        {
            _clock.Advance(TimeSpan.FromSeconds(2));
            Assert.That(await look.WaitAsync(Patience), Is.Null);
        }

        await EndAsync();

        Assert.That(Lines(), Has.Length.EqualTo(gaveUp ? 1 : 0));
    }

    /// <inheritdoc />
    async Task<SpotterAnswer> ISpotter.LookAsync(PhotoToSpot photo, CancellationToken cancellationToken)
    {
        await _mayLook.Task.WaitAsync(cancellationToken);
        return _says(photo.Number);
    }

    /// <summary>The finder may go on, until it is done with all of them.</summary>
    private async Task EndAsync()
    {
        var count = _judge.Photos.EndMovement();
        _mayLook.SetResult();
        var began = TimeProvider.System.GetTimestamp();
        while (!count.Done.IsCompleted && TimeProvider.System.GetElapsedTime(began) < Patience)
        {
            // Time passes only for what has to be tried again.
            await Task.Delay(20);
            if (!count.Done.IsCompleted) _clock.Advance(TimeSpan.FromSeconds(0.1));
        }

        Assert.That(count.Done.IsCompleted, Is.True, "photos still wait");
    }

    private string[] Lines() =>
        [.. _log.Lines.Select(line => line.Text).Where(line => line.StartsWith(OnlyTheRow, StringComparison.Ordinal))];

    private static SpotterAnswer Found(long number, params SpottedBox[] boxes) =>
        new Spotted(number, null, boxes, CallsForALook: false, SpotterCare.AllPieces, []);

    private EyePhoto Photo(long number) => new(new byte[] { 1 }, "")
    {
        CaptureSequence = number,
        CameAt = _clock.GetTimestamp(),
        TakenAt = DateTimeOffset.UnixEpoch.AddHours(1).AddSeconds(number)
    };
}
