using System.Collections.Concurrent;
using Microsoft.Extensions.AI;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.AwakeStage;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.Lanes;

/// <summary>
/// Plays the Manager the watch wakes, and whoever reads the photos, and leaves what the person types to the model's
/// script. A test holds its answer back and sees what became of it.
/// </summary>
internal sealed class WokenLane
{
    /// <summary>Man 1 as the person reads him, by what he wears; the Manager writes his number.</summary>
    private const string Him = "The man in the black coat";

    /// <summary>What the person reads of its first turn.</summary>
    public const string Said = $"{Him} sits at the desk, hands behind his head.";

    /// <summary>What they read of each later one, which is more than the program's own warning says.</summary>
    public const string SaidNext = $"{Him} climbs through the window and knocks over the lamp.";

    private readonly ConcurrentQueue<string> _asked = new();
    private readonly TaskCompletionSource _sign = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _open;
    private int _most;
    private int _brokenOff;

    /// <summary>What the reader says of a photo.</summary>
    public string Seen { get; set; } = OneMan();

    /// <summary>What it was asked each time, as one text.</summary>
    public IReadOnlyList<string> Asked => [.. _asked];

    /// <summary>The most requests of its own that were open at once.</summary>
    public int Most => Volatile.Read(ref _most);

    /// <summary>How many of them were broken off before their answer.</summary>
    public int BrokenOff => Volatile.Read(ref _brokenOff);

    /// <summary>Lets its answers through, those to come too.</summary>
    public void Release() => _sign.TrySetResult();

    /// <summary>Answers a request that isn't the person's; none for theirs.</summary>
    public Task<AIContent>? Answer(IReadOnlyList<ChatMessage> messages, ChatOptions? options, CancellationToken stop)
    {
        if (options?.Tools is not { Count: > 0 } tools) return Task.FromResult<AIContent>(new TextContent(Seen));

        return tools.Any(tool => tool.Name == "Conclude")
            ? ConcludeAsync(string.Join('\n', messages.Select(message => message.Text)), stop)
            : null;
    }

    /// <summary>Ends a turn once the test lets it.</summary>
    private async Task<AIContent> ConcludeAsync(string asked, CancellationToken stop)
    {
        var open = Interlocked.Increment(ref _open);
        // The lane has one request at a time, so nobody else writes the most here.
        if (open > _most) _most = open;
        var words = (_asked.IsEmpty ? Said : SaidNext).Replace(Him, "Man 1", StringComparison.Ordinal);
        _asked.Enqueue(asked);
        try
        {
            await _sign.Task.WaitAsync(stop);
            return End("SomethingNew", words);
        }
        catch (OperationCanceledException)
        {
            Interlocked.Increment(ref _brokenOff);
            throw;
        }
        finally
        {
            Interlocked.Decrement(ref _open);
        }
    }
}
