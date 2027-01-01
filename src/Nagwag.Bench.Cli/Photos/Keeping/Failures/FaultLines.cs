using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages.Keeping;
using Nagwag.Bench.Cli.Messages.Keeping.Holes;

namespace Nagwag.Bench.Cli.Photos.Keeping.Failures;

/// <summary>Says that photos can't be kept: each time in the log, and once to the person.</summary>
/// <param name="root">The folder of all events.</param>
/// <param name="findLog">Gives the log, asked for each line.</param>
internal sealed class FaultLines(string root, Func<ILogger> findLog)
{
    private int _hasFailed;

    /// <summary>Where the person's one line goes; none once nobody reads it any more.</summary>
    public Action<string>? Say { get; set; }

    /// <summary>Writes in the log what went wrong, by the kind of failure alone.</summary>
    public void Log(KeepingLogMessage what, Exception failure)
    {
        var fault = new KeepingFaultHoles(failure.GetType().Name);
        findLog().Log(LogLevel.Warning, what, fault);
    }

    /// <summary>Tells the person that photos can't be kept, the first time one can't.</summary>
    public void TellOnce()
    {
        if (Say is not { } say || Interlocked.Exchange(ref _hasFailed, 1) != 0) return;

        var where = new NotKeptHoles(root);
        say(MessageText.Format(KeepingUserText.NotKept, where));
    }

    /// <summary>Does this, and says whether it went well. If not, the log and the person hear of it.</summary>
    public bool Try(Action write)
    {
        try
        {
            write();
            return true;
        }
        catch (Exception failure)
        {
            Log(KeepingLogMessage.NotWritten, failure);
            TellOnce();
            return false;
        }
    }
}
