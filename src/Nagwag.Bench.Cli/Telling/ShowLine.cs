using Nagwag.Bench.Cli.Telling.Drawing;

namespace Nagwag.Bench.Cli.Telling;

/// <summary>
/// Gives the open chat a line. It may block as long as the terminal does. What comes back puts another text in that
/// line's place, and says no once the line has been shown; none comes back while no chat is open.
/// </summary>
internal delegate Func<ChatText, bool>? ShowLine(ChatText text);
