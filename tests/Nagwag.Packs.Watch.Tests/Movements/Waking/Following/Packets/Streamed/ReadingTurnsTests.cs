using Nagwag.Packs.Watch.Movements.Waking.Following.Packets.Streamed;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed;

/// <summary>Whose packet is read next, when several movements wait for the one model.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class ReadingTurnsTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly ReadingTurns _turns = new(1);

    /// <summary>The newest movement goes first, whoever came first, and one at a time.</summary>
    [Test]
    public async Task TheNewestMovement_HasTheNextTurn()
    {
        await _turns.BeginAsync(2, CancellationToken.None);
        var (older, newer) = (LineUpAsync(1), LineUpAsync(3));
        _turns.End();
        await newer.WaitAsync(Patience);
        var hadToWait = !older.IsCompleted;
        _turns.End();
        await older.WaitAsync(Patience);

        Assert.That(hadToWait, Is.True);
    }

    /// <summary>One that was stopped while it waited is passed over, and holds up nobody.</summary>
    [Test]
    public async Task OneThatLeft_IsPassedOver()
    {
        using var stop = new CancellationTokenSource();
        await _turns.BeginAsync(1, CancellationToken.None);
        var left = _turns.BeginAsync(3, stop.Token);
        var stays = LineUpAsync(2);
        await stop.CancelAsync();
        Assert.CatchAsync<OperationCanceledException>(() => left.WaitAsync(Patience));
        _turns.End();
        await stays.WaitAsync(Patience);
        _turns.End();

        Assert.That(LineUpAsync(1).IsCompleted, Is.True, "the turn is free again");
    }

    /// <summary>A movement that wants a turn, and isn't stopped.</summary>
    private Task LineUpAsync(int movement) => _turns.BeginAsync(movement, CancellationToken.None);
}
