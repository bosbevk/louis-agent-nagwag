using System.Globalization;
using System.Text;
using LouisAgent.Abstractions.Logging;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages.LinesLog;
using Nagwag.Bench.Cli.Messages.LinesLog.Holes;

namespace Nagwag.Bench.Cli.Reaching;

/// <summary>
/// What ssh wrote and what became of the line, for the log and never the screen. Until there is a log it is held back.
/// </summary>
internal sealed class SshWords
{
    /// <summary>The most letters of one line of ssh's that are kept.</summary>
    private const int Letters = 300;

    /// <summary>The most lines held while there is no log yet.</summary>
    private const int Held = 20;

    private readonly Lock _turn = new();
    private readonly List<string> _waiting = [];
    private ILogger? _log;

    /// <summary>What ssh's words say of why it gave up.</summary>
    public static LineOutcome Explain(IReadOnlyCollection<string> said)
    {
        bool Says(string words) => said.Any(line => line.Contains(words, StringComparison.OrdinalIgnoreCase));

        if (Says("Host key verification failed")) return LineOutcome.HostKeyUnknown;
        if (Says("Permission denied (")) return LineOutcome.KeyRefused;

        var isPortTaken = Says("bind [") || Says("cannot listen to port") || Says("request local forwarding");
        return isPortTaken ? LineOutcome.PortTaken : LineOutcome.NotReached;
    }

    /// <summary>Takes a line ssh wrote, with whatever would drive a screen taken out of it.</summary>
    public void Heard(string line)
    {
        var clean = string.Concat(line.EnumerateRunes().Take(Letters)
            .Select(letter => IsHidden(letter) ? " " : letter.ToString()));
        lock (_turn)
        {
            if (_log is { } log) Write(log, clean);
            else if (_waiting.Count < Held) _waiting.Add(clean);
        }
    }

    /// <summary>Writes what became of the line.</summary>
    public void Note(LinesLogMessage what)
    {
        lock (_turn) _log?.Log(LogLevel.Information, what);
    }

    /// <summary>Writes what was held back, and each later line as it comes.</summary>
    public void WriteTo(ILogger log)
    {
        lock (_turn)
        {
            _log = log;
            foreach (var line in _waiting)
                Write(log, line);
            _waiting.Clear();
        }
    }

    private static void Write(ILogger log, string line)
    {
        var said = new SshSaidHoles(line);
        log.Log(LogLevel.Information, LinesLogMessage.SshSaid, said);
    }

    private static bool IsHidden(Rune letter) => Rune.GetUnicodeCategory(letter) is UnicodeCategory.Control
        or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;
}
