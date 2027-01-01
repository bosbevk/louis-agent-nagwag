using LouisAgent.Core.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Nagwag.Bench.Cli.Bar;

/// <summary>
/// Keeps one line on the last row of the open chat's window: what it cost so far, and how its photos fared. A chat with
/// no place for it, such as a plain one, goes on without.
/// </summary>
/// <param name="listen">Begins counting what is spent, and gives what says it. It is asked at the start.</param>
/// <param name="photos">How the photos fared.</param>
/// <param name="trySet">The chat's place for the line, or no when there is none. An empty text clears it.</param>
/// <param name="findSize">How many letters fit on a row of the window now, and how many rows it has.</param>
/// <param name="clock">The time.</param>
internal sealed class BottomBar(Func<Func<string>> listen, IPhotoCount photos, Func<string, bool> trySet,
    Func<(int Width, int Height)> findSize, TimeProvider clock) : IAsyncDisposable
{
    /// <summary>How often it looks for a change, and so the most often it is drawn.</summary>
    private static readonly TimeSpan BetweenLooks = TimeSpan.FromSeconds(1);

    private readonly CancellationTokenSource _end = new();
    private Task _keeping = Task.CompletedTask;

    /// <summary>What stands there, and in how big a window it was put; none while nothing does.</summary>
    private (string Line, (int Width, int Height) Size)? _shown;

    /// <summary>The bar of this program's chat, not started yet.</summary>
    public static BottomBar For(IServiceProvider services, Func<string, bool> trySet, IPhotoCount photos) =>
        new(() =>
        {
            var host = services.GetRequiredService<AgentHostContext>();
            return SessionSpending.Of(host.Spending, host.Prices, host.Display).Describe;
        }, photos, trySet, FindSize, TimeProvider.System);

    /// <summary>Starts it, once the chat is open. It never holds the chat up.</summary>
    public void Start()
    {
        // Counted from here, not from the first look, so no request in between is missed.
        var describeSpent = listen();
        _keeping = Task.Run(() => KeepAsync(describeSpent));
    }

    /// <summary>Ends it with the chat, and clears its row.</summary>
    public async ValueTask DisposeAsync()
    {
        await _end.CancelAsync();
        await _keeping.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (_shown is not null) trySet("");
        _shown = null;
    }

    /// <summary>Looks each second whether the line says something new, until the chat ends.</summary>
    private async Task KeepAsync(Func<string> describeSpent)
    {
        using var seconds = new PeriodicTimer(BetweenLooks, clock);
        do
        {
            var size = findSize();
            Show(BarWords.Write(describeSpent(), photos.Read(), size.Width), size);
        } while (await seconds.WaitForNextTickAsync(_end.Token));
    }

    /// <summary>
    /// Gives the chat a new line, or the same one once the window has another last row. One it had no place for is
    /// given again at the next look.
    /// </summary>
    private void Show(string line, (int Width, int Height) size)
    {
        if ((line, size) != _shown && trySet(line)) _shown = (line, size);
    }

    /// <summary>The window's size, or no limit where nobody can tell: the chat leaves out what doesn't fit.</summary>
    private static (int Width, int Height) FindSize()
    {
        try
        {
            return (Console.WindowWidth, Console.WindowHeight);
        }
        catch (Exception unread) when (unread is IOException or PlatformNotSupportedException)
        {
            return (int.MaxValue, int.MaxValue);
        }
    }
}
