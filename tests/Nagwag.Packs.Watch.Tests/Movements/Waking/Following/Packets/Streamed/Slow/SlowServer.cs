using Nagwag.Packs.Watch.Reading.Turns;
using Nagwag.Testing.Clocks;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed.Slow;

/// <summary>
/// A model's server that answers one question at a time on the test's clock, each in the time a real one needs. A
/// look's questions go before the others that wait.
/// </summary>
internal sealed class SlowServer(DeadlineClock clock)
{
    private readonly Lock _gate = new();
    private readonly List<(TaskCompletionSource Turn, bool IsFirst)> _line = [];
    private bool _isBusy;

    /// <summary>Waits for a turn and then for as long as the answer takes.</summary>
    public async Task AnswerAsync(TimeSpan takes)
    {
        await LineUp(FirstInLine.Look is not null).ConfigureAwait(false);
        try
        {
            await Task.Delay(takes, clock).ConfigureAwait(false);
        }
        finally
        {
            GiveToTheNext();
        }
    }

    /// <summary>A place in the line, which is done when its turn comes.</summary>
    private Task LineUp(bool isFirst)
    {
        lock (_gate)
        {
            if (!_isBusy)
            {
                _isBusy = true;
                return Task.CompletedTask;
            }

            var turn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _line.Add((turn, isFirst));
            return turn.Task;
        }
    }

    private void GiveToTheNext()
    {
        lock (_gate)
        {
            if (_line.Count == 0)
            {
                _isBusy = false;
                return;
            }

            var next = Math.Max(0, _line.FindIndex(one => one.IsFirst));
            _line[next].Turn.SetResult();
            _line.RemoveAt(next);
        }
    }
}
