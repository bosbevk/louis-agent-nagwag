using LouisAgent.Core.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Nagwag.Bench.Cli.Bar;
using Nagwag.Bench.Testing.Chat;

namespace Nagwag.Bench.Testing.Awake;

/// <summary>The program's own bar over a chat's own spending and photos, on a screen of the test's.</summary>
public sealed class ShownBar : IAsyncDisposable
{
    private readonly BottomBar _bar;
    private readonly Lock _gate = new();
    private string _line = "";
    private long _lookedAt = TimeProvider.System.GetTimestamp();
    private TimeSpan _longest;

    /// <summary>One that is started, as when the chat opens.</summary>
    public ShownBar(BenchChat chat)
    {
        var host = chat.Services!.GetRequiredService<AgentHostContext>();
        var photos = new WatchPhotoCount(() => chat.Pack!.PhotoCount);
        _bar = new BottomBar(() => SessionSpending.Of(host.Spending, host.Prices, host.Display).Describe, photos,
            TrySet, NoteLook, TimeProvider.System);
        _bar.Start();
    }

    /// <summary>What it shows now.</summary>
    public string Line
    {
        get
        {
            lock (_gate) return _line;
        }
    }

    /// <summary>The longest time between two of its looks, the one that still goes on too.</summary>
    public TimeSpan LongestBetweenLooks
    {
        get
        {
            lock (_gate) return FindLongest();
        }
    }

    /// <summary>Ends it, as the end of the chat does.</summary>
    public ValueTask DisposeAsync() => _bar.DisposeAsync();

    /// <summary>The screen's place for it.</summary>
    private bool TrySet(string line)
    {
        lock (_gate) _line = line;
        return true;
    }

    /// <summary>It asks how big the window is at each look, so that is when it looked.</summary>
    private (int Width, int Height) NoteLook()
    {
        lock (_gate)
        {
            _longest = FindLongest();
            _lookedAt = TimeProvider.System.GetTimestamp();
        }

        return (120, 40);
    }

    /// <summary>The longest time so far. The gate is held.</summary>
    private TimeSpan FindLongest()
    {
        var now = TimeProvider.System.GetElapsedTime(_lookedAt);
        return now > _longest ? now : _longest;
    }
}
