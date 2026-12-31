using LouisAgent.Cli.Lines;
using LouisAgent.Core.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Nagwag.Bench.Cli.Bar;

/// <summary>
/// Keeps one line at the bottom of the open chat: what it cost so far, and how its photos fared. A chat with no place
/// for it, such as a plain one, goes on without.
/// </summary>
/// <param name="listen">Begins counting what is spent, and gives what says it. It is asked at the start.</param>
/// <param name="photos">How the photos fared.</param>
/// <param name="trySet">The chat's place for the line, which says no when there is none.</param>
/// <param name="width">How many letters fit on a row of the window now.</param>
/// <param name="clock">The time.</param>
internal sealed class BottomBar(Func<Func<string>> listen, IPhotoCount photos, Func<string, bool> trySet,
    Func<int> width, TimeProvider clock) : IAsyncDisposable
{
    /// <summary>How often it looks for a change, and so the most often it is drawn.</summary>
    private static readonly TimeSpan BetweenLooks = TimeSpan.FromSeconds(1);

    private readonly CancellationTokenSource _end = new();
    private Task _keeping = Task.CompletedTask;
    private string? _shown;

    /// <summary>The bar of this program's chat, not started yet.</summary>
    public static BottomBar For(IServiceProvider services, ChatLines lines, IPhotoCount photos) =>
        new(() =>
        {
            var host = services.GetRequiredService<AgentHostContext>();
            return SessionSpending.Of(host.Spending, host.Prices, host.Display).Describe;
        }, photos, lines.TrySetBottomLine, FindWidth, TimeProvider.System);

    /// <summary>Starts it, once the chat is open. It never holds the chat up.</summary>
    public void Start()
    {
        // Counted from here, not from the first look, so no request in between is missed.
        var describeSpent = listen();
        _keeping = Task.Run(() => KeepAsync(describeSpent));
    }

    /// <summary>Ends it with the chat, which takes the line away itself.</summary>
    public async ValueTask DisposeAsync()
    {
        await _end.CancelAsync();
        await _keeping.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    /// <summary>Looks each second whether the line says something new, until the chat ends.</summary>
    private async Task KeepAsync(Func<string> describeSpent)
    {
        using var seconds = new PeriodicTimer(BetweenLooks, clock);
        do Show(BarWords.Write(describeSpent(), photos.Read(), width()));
        while (await seconds.WaitForNextTickAsync(_end.Token));
    }

    /// <summary>Gives the chat a new line. One it had no place for is given again at the next look.</summary>
    private void Show(string line)
    {
        if (line != _shown && trySet(line)) _shown = line;
    }

    /// <summary>
    /// The window's width, or no limit where nobody can tell, since the chat leaves out what doesn't fit.
    /// </summary>
    private static int FindWidth()
    {
        try
        {
            return Console.WindowWidth;
        }
        catch (Exception unread) when (unread is IOException or PlatformNotSupportedException)
        {
            return int.MaxValue;
        }
    }
}
