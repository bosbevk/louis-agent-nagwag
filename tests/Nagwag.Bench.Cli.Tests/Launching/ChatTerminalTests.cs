using Nagwag.Bench.Cli.Launching;

namespace Nagwag.Bench.Cli.Tests.Launching;

/// <summary>The window has the chat's background while the chat is open, and the person's own after it.</summary>
[NonParallelizable]
public sealed class ChatTerminalTests
{
    [TestCase(true, "\e]10;rgb:ff/ff/ff\e\\\e]11;rgb:11/0a/40\e\\", "\e]110\e\\\e]111\e\\")]
    [TestCase(false, "", "")]
    public void TheBackground_IsTakenAndPutBack(bool hasColour, string opened, string closed)
    {
        var before = Console.Out;
        using var screen = new StringWriter();
        Console.SetOut(screen);
        try
        {
            var terminal = new ChatTerminal(isTerminal: false, hasColour);
            var atTheStart = screen.ToString();
            terminal.Dispose();

            Assert.That((atTheStart, screen.ToString()), Is.EqualTo((opened, $"{opened}{closed}")));
        }
        finally
        {
            Console.SetOut(before);
        }
    }
}
