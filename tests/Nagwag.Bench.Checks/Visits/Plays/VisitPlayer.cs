using System.Collections.Concurrent;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Asking;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;
using Nagwag.Packs.Watch.Telling.Sources;

namespace Nagwag.Bench.Checks.Visits.Plays;

/// <summary>
/// Plays kept photos through the watch's own code, as if something moved all the while. Nothing but the camera, the
/// sensors and the Manager is a stand-in, and no burst of stills runs beside the looks.
/// </summary>
/// <param name="model">The Looking agent's model.</param>
/// <param name="limits">The chat's limits.</param>
/// <param name="finder">What finds people first.</param>
/// <param name="sight">Whether the model sees pictures.</param>
/// <param name="log">Where the watch writes.</param>
internal sealed class VisitPlayer(IChatClient model, ChatLimits limits, FittedSpotter finder, PictureSight sight,
    ILogger log)
{
    private const NoticingSensors Both = NoticingSensors.MotionSensor | NoticingSensors.Radar;

    /// <summary>How often something moves while photos are left.</summary>
    private static readonly TimeSpan MovesEvery = TimeSpan.FromSeconds(1);

    /// <summary>Plays these photos as one visit, and gives what came of each that was reached.</summary>
    /// <param name="files">The photos.</param>
    /// <param name="first">The number of the first.</param>
    /// <param name="stop">What ends it early.</param>
    public async Task<IReadOnlyList<PlayedPhoto>> PlayAsync(IReadOnlyList<string> files, int first,
        CancellationToken stop)
    {
        var camera = new KeptCamera(files);
        var reads = new ConcurrentQueue<(WatchPhotoRead Read, DateTimeOffset At)>();
        var turn = new AwakeTurn();
        var host = new VisitHost(limits, turn);
        var (health, clock) = (AnEye(), TimeProvider.System);
        var lines = new MovementLines(host.Told.Tell, clock, host.Told.Withdraw);
        var photographer = new EyePhotographer(_ => Task.FromResult<IPhotoLine>(camera), limits.Photos, clock);
        var parts = new AwakeParts(host, turn, new PhotoLock(health, () => Task.FromResult(health),
                opensByItself: false), new OfferedPhotos(limits.Waking, new NoScreen()), CanLook: true,
                new AwakeLog(log), lines, new PeopleInThisChat(limits.Waking.People))
            .WithSpotter(finder, input: null, limits.Waking) with
        { PacketInput = null };
        var reader = PictureReader.For(() => model, limits.Reading, sight, refusalOf: null);
        parts = parts.WithReaders(reader, photographer, limits.Waking,
            read => reads.Enqueue((read, clock.GetUtcNow())), new PassedPhotos());

        await using (var watch = new AwakeWatch(parts, limits.Waking, Both, clock))
        {
            while (!camera.IsEmpty.IsCompleted && !stop.IsCancellationRequested)
            {
                var now = clock.GetUtcNow();
                lines.Tell(new News(EyeNews.BothNoticed, now));
                watch.Hear(new Notice.Movement(now, Both));
                await Task.WhenAny(camera.IsEmpty, Task.Delay(MovesEvery, stop));
            }
        }

        await host.DisposeAsync();
        return [.. camera.Given.Select((at, index) => Of(camera.Given, index, first, [.. reads], host.Lines))];
    }

    private static PlayedPhoto Of(IReadOnlyList<DateTimeOffset> given, int index, int first,
        IReadOnlyList<(WatchPhotoRead Read, DateTimeOffset At)> reads, IReadOnlyList<VisitLine> lines)
    {
        var (from, until) = (given[index], index + 1 < given.Count ? given[index + 1] : DateTimeOffset.MaxValue);
        var own = lines.Where(line => line.At >= from && line.At < until).ToList();
        var ofIt = reads.Where(read => read.Read.Photo.TakenAt == from && read.Read.Verdict is not null).ToList();
        var answer = own.Find(line => line is { Reader: VisitReader.Nobody, Text: VisitLine.Answered });
        double? done = ofIt.Count > 0 ? (ofIt[^1].At - from).TotalSeconds : null;
        return new PlayedPhoto(first + index, ofIt.Count > 0 ? ofIt[^1].Read.Verdict : null,
            answer is null ? null : (answer.At - from).TotalSeconds, done, own);
    }

    /// <summary>An Eye that is well, and pretend.</summary>
    private static HealthRead AnEye()
    {
        var chip = new TemperatureReply(Thermometer.PiChip, new MeasurementReply(false, null), readAtUtc: null,
            MissingTemperature.Unreadable, limits: null);
        var warmth = new WarmthReply(DateTimeOffset.UnixEpoch, [chip], camera: null);
        return HealthRead.Of(new HealthReply(OperatingState.Watching, Readiness.Ready, [], null, [],
            [DevicePart.CameraModule], SwitchState.Off, null, warmth));
    }

    /// <summary>Nobody sees a photo here.</summary>
    private sealed class NoScreen : IPhotoScreen
    {
        public string? WhyNot() => null;

        public Task<string?> ShowAsync(EyePhoto photo, CancellationToken cancellationToken) =>
            Task.FromResult<string?>(null);

        public void ShowPeopleUnknown() { }
    }
}
