using System.Runtime.InteropServices;
using System.Text;
using LouisAgent.Cli.Lines;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Bench.Cli.Telling.Drawing;
using Nagwag.Bench.Cli.Telling.Drawing.Bottom;
using Nagwag.Bench.Cli.Typing.Answering;

namespace Nagwag.Bench.Cli.Launching;

/// <summary>
/// The terminal while the chat is open: our lines drawn as ours, and the window in the chat's own background. Closing
/// it puts back what was there, and so does every other end of the program that .NET lets us see.
/// </summary>
/// <remarks>
/// It stands in front of the console's own writer before the framework takes that, so the framework's lock over what a
/// person types also guards what is drawn here.
/// </remarks>
internal sealed class ChatTerminal : IDisposable
{
    private const int StandardOutput = -11;

    /// <summary>The console obeys codes for colours and the like.</summary>
    private const uint ObeysCodes = 0x0004;

    private readonly TextWriter _before;
    private readonly Encoding? _encoding;
    private readonly uint? _mode;
    private readonly ChatPainter _painter;
    private readonly LastRow _lastRow;

    /// <summary>Whose background the window has now. Several threads change it, each in one step.</summary>
    private Background _window = Background.Theirs;

    /// <summary>One for a screen that is known; the program asks the console with <see cref="Open"/>.</summary>
    internal ChatTerminal(bool isTerminal, bool hasColour)
    {
        if (isTerminal && OperatingSystem.IsWindows())
        {
            // The writer keeps the encoding it was made with, and the old ones have no letter for our signs.
            if (Console.OutputEncoding is not (UTF8Encoding or UnicodeEncoding))
            {
                _encoding = Console.OutputEncoding;
                Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            }

            var screen = GetStdHandle(StandardOutput);
            if (hasColour && GetConsoleMode(screen, out var mode) && SetConsoleMode(screen, mode | ObeysCodes))
                _mode = mode;
            hasColour = _mode is not null;
        }

        _before = Console.Out;
        // A screen without colour obeys no code, so there the line has no place.
        _lastRow = new LastRow(_before, () => isTerminal && hasColour ? FindSize() : null);
        _painter = new ChatPainter(_lastRow, hasColour, () => isTerminal ? Find(() => Console.WindowWidth) : null,
            TimeProvider.System)
        {
            FindHeight = () => isTerminal ? Find(() => Console.WindowHeight) - _lastRow.Taken : null
        };
        Console.SetOut(_painter);
        TakeWindow();
        AppDomain.CurrentDomain.ProcessExit += OnEnd;
        Console.CancelKeyPress += OnCancel;
    }

    /// <summary>
    /// Makes the terminal ready for a chat. An output that goes to a file, or a person who wants no colour, gets the
    /// same rows and not one code.
    /// </summary>
    public static ChatTerminal Open() => new(isTerminal: !Console.IsOutputRedirected, !ConsoleWindow.IsPlain());

    /// <summary>The chat's place for a line of the program's own.</summary>
    public ShowLine ShowIn(ChatLines lines) =>
        _painter.Draw(text => lines.TryShow(text, out var line) ? line.TryReplace : null);

    /// <summary>Keeps this on the window's last row. It says no where a terminal can't do that.</summary>
    public bool TrySetLastRow(string line) => _lastRow.TrySet(line);

    /// <summary>Clears that row, so the program's last words stand alone under the chat.</summary>
    public void HideLastRow() => _lastRow.Hide();

    /// <summary>Where the AI's answers are written.</summary>
    public IAnswerPlace Answers => _painter;

    /// <summary>What the chat opens with, broken between two words where the window ends.</summary>
    public static string Fit(string opening) =>
        ChatRows.Fit(opening, Console.IsOutputRedirected ? null : Find(() => Console.WindowWidth));

    /// <summary>Puts all of it back.</summary>
    public void Dispose()
    {
        AppDomain.CurrentDomain.ProcessExit -= OnEnd;
        Console.CancelKeyPress -= OnCancel;
        OnEnd(this, EventArgs.Empty);
        Console.SetOut(_before);
        if (_mode is { } mode) SetConsoleMode(GetStdHandle(StandardOutput), mode);
        if (_encoding is not null) Console.OutputEncoding = _encoding;
    }

    /// <summary>Writes what still waits, and gives the window back for good.</summary>
    private void OnEnd(object? sender, EventArgs ended)
    {
        _painter.WriteWaiting();
        _lastRow.Hide();
        if (Interlocked.Exchange(ref _window, Background.Closed) is Background.Ours)
            _painter.WriteCode(ChatColours.CloseWindow);
    }

    /// <summary>
    /// Ctrl+C ends the program, or only a reply, and nobody can say which yet. So the window is given back at once, and
    /// taken again if the program is still there a moment later.
    /// </summary>
    private void OnCancel(object? sender, ConsoleCancelEventArgs pressed)
    {
        if (Interlocked.CompareExchange(ref _window, Background.Theirs, Background.Ours) is Background.Ours)
        {
            _lastRow.Hide();
            _painter.WriteCode(ChatColours.CloseWindow);
        }

        Task.Delay(TimeSpan.FromSeconds(1)).ContinueWith(_ => TakeWindow(), TaskScheduler.Default);
    }

    /// <summary>Gives the window the chat's background and last line, unless it has them or is closed.</summary>
    private void TakeWindow()
    {
        if (Interlocked.CompareExchange(ref _window, Background.Ours, Background.Theirs) is not Background.Theirs)
            return;

        _painter.WriteCode(ChatColours.OpenWindow);
        _lastRow.Show();
    }

    /// <summary>The window as it is now; none where nobody can say.</summary>
    private static (int Width, int Height)? FindSize() =>
        Find(() => Console.WindowWidth) is { } width && Find(() => Console.WindowHeight) is { } height
            ? (width, height)
            : null;

    /// <summary>A size of the window as it is now; none where nobody can say.</summary>
    private static int? Find(Func<int> read)
    {
        try
        {
            return read() is > 0 and var cells ? cells : null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    /// <summary>Whose background a window has.</summary>
    private enum Background
    {
        /// <summary>The person's own.</summary>
        Theirs,

        /// <summary>The chat's.</summary>
        Ours,

        /// <summary>The person's own again, for good.</summary>
        Closed
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern nint GetStdHandle(int number);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetConsoleMode(nint screen, out uint mode);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetConsoleMode(nint screen, uint mode);
}
