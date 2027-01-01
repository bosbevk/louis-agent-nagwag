using System.Threading.Channels;

namespace Nagwag.Bench.Cli.Telling.Turns;

/// <summary>
/// Takes a typed word's turn, and waits a moment for it, so its answer stands before the chat asks for the next line. A
/// screen that blocks keeps nobody.
/// </summary>
/// <param name="turns">The queue of whoever has the door and the screen.</param>
/// <param name="takeTurn">Does one turn, whose fault costs that turn alone.</param>
/// <param name="longest">The longest it waits.</param>
internal sealed class AnsweredTurn(ChannelWriter<Action> turns, Action<Action> takeTurn, TimeSpan longest)
{
    /// <summary>Does this in its turn.</summary>
    public void Take(Action turn)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        // With the loop at its end nobody else is at the door or the screen, so this turn is taken beside it.
        if (!turns.TryWrite(Run)) Task.Run(() => takeTurn(Run));
        done.Task.Wait(longest);
        return;

        void Run()
        {
            try
            {
                turn();
            }
            finally
            {
                done.SetResult();
            }
        }
    }
}
