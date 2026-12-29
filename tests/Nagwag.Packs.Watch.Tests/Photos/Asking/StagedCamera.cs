using System.Collections.Concurrent;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Photos.Asking;
using Nagwag.Testing.Clocks;

namespace Nagwag.Packs.Watch.Tests.Photos.Asking;

/// <summary>
/// An Eye's camera on a clock the test moves. A still goes on when its caller has left, whoever asks meanwhile hears
/// that it is busy, and a slowed one rests for 10 seconds after each still.
/// </summary>
internal sealed class StagedCamera
{
    /// <summary>When every test begins.</summary>
    private static readonly DateTimeOffset Began = new(2027, 1, 10, 18, 0, 0, TimeSpan.Zero);

    /// <summary>How long a test waits in real time for what should come at once.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private static readonly TimeSpan Rest = TimeSpan.FromSeconds(10);

    private readonly ConcurrentQueue<DateTimeOffset> _stills = new();
    private int _asks;
    private int _busyAnswers;
    private bool _isAtWork;
    private DateTimeOffset? _endedAt;

    /// <summary>A camera on this clock, or on one of its own.</summary>
    public StagedCamera(DeadlineClock? clock = null) => Clock = clock ?? new DeadlineClock(Began);

    /// <summary>A whole JPEG, the smallest there is.</summary>
    public static byte[] Picture { get; } = [0xFF, 0xD8, 0xFF, 1, 2, 3, 0xFF, 0xD9];

    /// <summary>What all of it runs on.</summary>
    public DeadlineClock Clock { get; }

    /// <summary>What a still is, which a test that tells of a strip makes as high as its photo and strip.</summary>
    public byte[] Still { get; set; } = Picture;

    /// <summary>What it tells of the strip under its stills; nothing until a test says so.</summary>
    public StripReply? Strip { get; set; }

    /// <summary>What it answers first, one to an ask, before it takes any still.</summary>
    public Queue<CallToolResult> Refusals { get; } = new();

    /// <summary>How long a still takes.</summary>
    public TimeSpan StillTakes { get; set; }

    /// <summary>How long the next connection takes to open, once.</summary>
    public TimeSpan OpeningTakes { get; set; }

    /// <summary>After how long the Eye's state breaks off the next still, once; none when it doesn't.</summary>
    public TimeSpan? BreaksOffAfter { get; set; }

    /// <summary>Whether the heat slows it.</summary>
    public bool IsSlowed { get; set; }

    /// <summary>Whether the next ask never ends, whatever it is told, once.</summary>
    public bool HangsOnce { get; set; }

    /// <summary>How many of the next stills are taken and then never arrive, since the line breaks.</summary>
    public int LosesPhotos { get; set; }

    /// <summary>How often it was asked.</summary>
    public int Asks => Volatile.Read(ref _asks);

    /// <summary>How often it said that it is busy.</summary>
    public int BusyAnswers => Volatile.Read(ref _busyAnswers);

    /// <summary>When each still began.</summary>
    public IReadOnlyList<DateTimeOffset> Stills => [.. _stills];

    /// <summary>An answer that refuses with this code, and these seconds left when there are any.</summary>
    public static CallToolResult RefusalWith(ToolRefusal? code, int? secondsLeft = null) => new()
    {
        IsError = true,
        Content = [new TextContentBlock { Text = "Not now." }],
        Meta = code is { } known ? RefusalNote.MetaOf(known, secondsLeft) : null
    };

    /// <summary>Opens a connection to it.</summary>
    public async Task<IPhotoLine> OpenAsync(CancellationToken ending)
    {
        var takes = OpeningTakes;
        OpeningTakes = TimeSpan.Zero;
        await Task.Delay(takes, Clock, ending);
        return new Line(this);
    }

    /// <summary>Waits until something runs that takes exactly this long, and lets that time pass.</summary>
    public async Task PassAsync(TimeSpan time)
    {
        await UntilAsync(() => Clock.Runs(time), $"Something that takes {time}");
        Clock.Advance(time);
    }

    /// <summary>Waits until this holds, and fails naming it when it never does.</summary>
    public async Task UntilAsync(Func<bool> holds, string what)
    {
        using var over = new CancellationTokenSource(Patience);
        while (!holds())
        {
            if (over.IsCancellationRequested) Assert.Fail($"{what} never came. Asked {Asks} times.");
            await Task.Delay(TimeSpan.FromMilliseconds(2), CancellationToken.None);
        }
    }

    /// <summary>Answers one ask.</summary>
    private async Task<CallToolResult> AnswerAsync()
    {
        Interlocked.Increment(ref _asks);
        if (HangsOnce)
        {
            HangsOnce = false;
            await Task.Delay(Timeout.InfiniteTimeSpan, CancellationToken.None);
        }

        if (Refusals.TryDequeue(out var refusal)) return refusal;
        if (_isAtWork)
        {
            Interlocked.Increment(ref _busyAnswers);
            return RefusalWith(ToolRefusal.CameraBusy);
        }

        var left = IsSlowed && _endedAt is { } ended ? ended + Rest - Clock.GetUtcNow() : TimeSpan.Zero;
        if (left > TimeSpan.Zero) return RefusalWith(ToolRefusal.TooSoon, (int)Math.Ceiling(left.TotalSeconds));

        var breaksOffAfter = BreaksOffAfter;
        BreaksOffAfter = null;
        _isAtWork = true;
        _stills.Enqueue(Clock.GetUtcNow());
        await Task.Delay(breaksOffAfter ?? StillTakes, Clock, CancellationToken.None);
        _endedAt = Clock.GetUtcNow();
        _isAtWork = false;

        return breaksOffAfter is null ? Taken() : RefusalWith(ToolRefusal.StateChanged);
    }

    /// <summary>The answer that a picture was taken.</summary>
    private CallToolResult Taken()
    {
        var link = new ResourceLinkBlock
        {
            Uri = Line.Address,
            Name = "one",
            Size = Still.Length
        };
        if (Strip is { } strip)
        {
            var reply = new FrameReply(Clock.GetUtcNow(), null, IsAdjusted: false, PictureReading.NotSaid, strip);
            link.Meta = reply.WriteMeta();
        }

        return new CallToolResult { Content = [link, new TextContentBlock { Text = "Taken just now." }] };
    }

    /// <summary>One connection to it.</summary>
    private sealed class Line(StagedCamera camera) : IPhotoLine
    {
        /// <summary>Where every picture is.</summary>
        public const string Address = "nagwag://camera/staged/frames/one";

        /// <inheritdoc />
        public Task<CallToolResult> AskAsync(CancellationToken ending) => camera.AnswerAsync();

        /// <inheritdoc />
        public Task<ReadResourceResult> FetchAsync(string address, CancellationToken ending)
        {
            if (camera.LosesPhotos > 0)
            {
                camera.LosesPhotos--;
                return Task.FromException<ReadResourceResult>(new IOException());
            }

            return Task.FromResult(new ReadResourceResult
            {
                Contents = [BlobResourceContents.FromBytes(camera.Still, address, "image/jpeg")]
            });
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
