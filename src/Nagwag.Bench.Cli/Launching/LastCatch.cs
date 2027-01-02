using System.Globalization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes;

namespace Nagwag.Bench.Cli.Launching;

/// <summary>
/// The program's last catch. A failure nobody else caught is said in one sentence with where the log is, written whole
/// there, and the window waits to be read before it closes. A stop the person asked for is none of these.
/// </summary>
internal static class LastCatch
{
    /// <summary>Has each such failure from here on end the program in this way, as a run that failed.</summary>
    /// <param name="logFolder">Where the logs are by the time it happens.</param>
    /// <param name="clear">Takes off the screen what would stand in the way of the sentence.</param>
    public static void Listen(Func<string> logFolder, Action clear) =>
        AppDomain.CurrentDomain.UnhandledException += (_, crashed) =>
        {
            if (crashed.ExceptionObject is not Exception failure || failure is OperationCanceledException) return;

            var whole = failure.ToString();
            var folder = Write("crash", whole, logFolder()) ?? Write("crash", whole, Path.GetTempPath());
            var where = new CrashLogHoles(folder ?? "");
            clear();
            Console.Error.WriteLine();
            Console.Error.WriteLine(MessageText.Format(BenchUserText.Crashed, where));
            ConsoleWindow.HoldForItsLastWords();
            // Ends it here, so .NET prints nothing of the failure after our sentence.
            Environment.Exit(1);
        };

    /// <summary>
    /// Writes this to a log of its own in the folder, for what ends the program before the chat's log is open. Gives
    /// back the folder, or none when nothing can be written there.
    /// </summary>
    public static string? Write(string kind, string text, string folder)
    {
        try
        {
            var name = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmssfff'Z'", CultureInfo.InvariantCulture);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, $"{kind}-{name}.log"), text);
            return folder;
        }
        catch (Exception unwritable) when (unwritable is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
