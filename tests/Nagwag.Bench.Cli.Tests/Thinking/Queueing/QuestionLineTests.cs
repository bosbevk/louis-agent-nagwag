using Nagwag.Bench.Cli.Thinking.Queueing;

namespace Nagwag.Bench.Cli.Tests.Thinking.Queueing;

/// <summary>Whoever comes is told of first, so a movement's first look goes before all that wait.</summary>
public sealed class QuestionLineTests
{
    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(20);

    private readonly TaskCompletionSource _look = new();

    /// <summary>
    /// It goes before a packet that waited longer, and keeps that one waiting between two questions of its own. What is
    /// being answered is left alone.
    /// </summary>
    [Test]
    public async Task AFirstLook_GoesBeforeTheOthers_UntilItIsDone()
    {
        var line = new QuestionLine();
        await line.EnterAsync(null, CancellationToken.None);
        var packet = line.EnterAsync(null, CancellationToken.None);
        var story = line.EnterAsync(_look.Task, CancellationToken.None);
        Assert.That(story.IsCompleted, Is.False, "the place is taken");

        line.Leave();
        await story.WaitAsync(Soon);
        line.Leave();
        Assert.That(packet.IsCompleted, Is.False, "the look isn't done");
        await line.EnterAsync(_look.Task, CancellationToken.None).WaitAsync(Soon);
        _look.SetResult();
        Assert.That(packet.IsCompleted, Is.False, "its last question is still being answered");
        line.Leave();

        await packet.WaitAsync(Soon);
    }

    /// <summary>A look that failed or was stopped while it waited holds nobody up.</summary>
    [Test]
    public async Task ALookThatEndsBadly_LetsTheOthersGoOn()
    {
        var line = new QuestionLine();
        var look = new TaskCompletionSource();
        using var stop = new CancellationTokenSource();
        await line.EnterAsync(null, CancellationToken.None);
        var story = line.EnterAsync(look.Task, stop.Token);
        var packet = line.EnterAsync(null, CancellationToken.None);

        await stop.CancelAsync();
        Assert.That(async () => await story.WaitAsync(Soon), Throws.InstanceOf<OperationCanceledException>());
        look.SetException(new InvalidOperationException());
        line.Leave();

        await packet.WaitAsync(Soon);
    }
}
