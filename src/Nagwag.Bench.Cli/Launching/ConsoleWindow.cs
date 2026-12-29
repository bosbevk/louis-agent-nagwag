using System.Runtime.InteropServices;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages;

namespace Nagwag.Bench.Cli.Launching;

/// <summary>
/// The window the program runs in: its title, and for a window that closes with the program, a key before it goes.
/// </summary>
internal static class ConsoleWindow
{
    /// <summary>Only a window this program alone is in closes with it. A pipe has no window to close.</summary>
    public static bool WaitsForAKey(bool isWindows, bool isRedirected, int programsInTheWindow) =>
        isWindows && !isRedirected && programsInTheWindow == 1;

    /// <summary>Names the window, where there is one of Windows' to name.</summary>
    public static void Name(string title)
    {
        if (OperatingSystem.IsWindows() && !Console.IsOutputRedirected) Console.Title = title;
    }

    /// <summary>
    /// Whether the chat draws no colour, as when its output goes to a file or <c>NO_COLOR</c> is set. The framework's
    /// chat then keeps a line that comes by itself until the person presses Enter.
    /// </summary>
    /// <seealso href="https://no-color.org">NO_COLOR</seealso>
    public static bool IsPlain() => Console.IsOutputRedirected ||
                                    !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NO_COLOR"));

    /// <summary>
    /// Waits for a key after the program's last words, when the window would vanish before a double-click's owner had
    /// read them.
    /// </summary>
    public static void HoldForItsLastWords()
    {
        var isRedirected = Console.IsInputRedirected || Console.IsOutputRedirected || Console.IsErrorRedirected;
        if (!WaitsForAKey(OperatingSystem.IsWindows(), isRedirected, CountPrograms())) return;

        Console.Error.WriteLine(MessageText.Format(BenchUserText.PressAKey));
        Console.ReadKey(intercept: true);
    }

    /// <summary>How many programs share the console, or none where nobody can say.</summary>
    private static int CountPrograms() =>
        OperatingSystem.IsWindows() ? (int)GetConsoleProcessList(new uint[1], 1) : 0;

    /// <summary>Lists the console's processes, and says how many there are even when the list is too short.</summary>
    /// <seealso href="https://learn.microsoft.com/windows/console/getconsoleprocesslist">
    /// Microsoft: GetConsoleProcessList
    /// </seealso>
    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern uint GetConsoleProcessList(uint[] processes, uint count);
}
