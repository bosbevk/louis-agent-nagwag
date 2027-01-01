using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages.Finding;
using Nagwag.Bench.Cli.Messages.Finding.Holes;
using Nagwag.Packs.Watch.Spotting.Recovery;
using Nagwag.Spotter.RfDetr.Engines;
using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Spotter.RfDetr.Warming;

namespace Nagwag.Bench.Cli.Warming;

/// <summary>
/// Tells what becomes of the person finder: each change in the log, and in the chat once that it isn't working and once
/// that it is again. The same for the graphics card it looks on.
/// </summary>
internal sealed class FinderNews
{
    private readonly Lock _gate = new();
    private ILogger? _log;
    private Action<string>? _say;
    private FinderNewsHoles? _last;
    private bool _isSaidBroken;
    private CardNewsHoles? _lastOfCard;
    private bool _hasUsedCard;

    /// <summary>What the person was told of a card that doesn't look, or none while it does.</summary>
    private FinderUserText? _cardSaidOff;

    /// <summary>From now on it is told here.</summary>
    /// <param name="log">The chat's log.</param>
    public void TellIn(ILogger log)
    {
        lock (_gate) _log = log;
    }

    /// <summary>From now on the person is told here, and at once when it isn't working already.</summary>
    /// <param name="say">Where a line for the person goes.</param>
    public void SayIn(Action<string> say)
    {
        lock (_gate)
        {
            _say = say;
            if (_isSaidBroken) say(MessageText.Format(FinderUserText.NotWorking));
            if (_cardSaidOff is { } off) say(MessageText.Format(off));
        }
    }

    /// <summary>
    /// Takes whether the graphics card looks for it, which the person reads only when that stops or comes back.
    /// </summary>
    public void HearCard(CardNews news, Exception? why)
    {
        var isUsed = news == CardNews.Used;
        lock (_gate)
        {
            // The person first, since a log that can't be written throws.
            if (FindCardLine(isUsed) is { } line) _say?.Invoke(MessageText.Format(line));

            var told = new CardNewsHoles(
                MessageText.Format(isUsed ? FinderLogMessage.OnTheCard : FinderLogMessage.OnTheProcessor),
                NameOf(why));
            if (told == _lastOfCard) return;

            _lastOfCard = told;
            _log?.Log(LogLevel.Information, FinderLogMessage.Card, told);
        }
    }

    /// <summary>Takes a piece of news, which may come again and again since a start is tried again and again.</summary>
    public void Hear(RecoveryNews news, Exception? why)
    {
        lock (_gate)
        {
            // The person first, since a log that can't be written throws.
            if (FindLine(news) is { } line) _say?.Invoke(MessageText.Format(line));
            Write(news, why);
        }
    }

    /// <summary>
    /// Writes how a new one's look at an empty picture went, in the log alone: whether it works is news of its own.
    /// </summary>
    public void HearWarmUp(WarmUpEnd end)
    {
        var why = end switch
        {
            { Why: null } => MessageText.Format(FinderLogMessage.NoCause),
            { Cause: { } cause } => NameOf(cause),
            _ => Enum.GetName(end.Why.Value) ?? ""
        };
        var told = new WarmedUpHoles((long)end.Took.TotalMilliseconds,
            MessageText.Format(end.Why is null ? FinderLogMessage.WentWell : FinderLogMessage.WentWrong), why);
        lock (_gate) _log?.Log(LogLevel.Information, FinderLogMessage.WarmedUp, told);
    }

    /// <summary>
    /// What the person reads of it, if anything. One that hung is no news yet, since another mostly looks in seconds.
    /// </summary>
    private FinderUserText? FindLine(RecoveryNews news)
    {
        var isBroken = news switch
        {
            RecoveryNews.NotMade or RecoveryNews.GivenUp => true,
            RecoveryNews.Remade => false,
            _ => _isSaidBroken
        };
        if (isBroken == _isSaidBroken) return null;

        _isSaidBroken = isBroken;
        return isBroken ? FinderUserText.NotWorking : FinderUserText.WorksAgain;
    }

    /// <summary>What the person reads of the card, if anything. A start on it that worked is no news.</summary>
    private FinderUserText? FindCardLine(bool isUsed)
    {
        var wasSaidOff = _cardSaidOff is not null;
        if (isUsed)
        {
            (_hasUsedCard, _cardSaidOff) = (true, null);
            return wasSaidOff ? FinderUserText.CardIsBack : null;
        }

        if (wasSaidOff) return null;

        _cardSaidOff = _hasUsedCard ? FinderUserText.CardStopped : FinderUserText.NoCard;
        return _cardSaidOff;
    }

    /// <summary>Writes what became of it, once until it changes.</summary>
    private void Write(RecoveryNews news, Exception? why)
    {
        var message = news switch
        {
            RecoveryNews.Hung => FinderLogMessage.Hung,
            RecoveryNews.Remade => FinderLogMessage.Looks,
            RecoveryNews.NotMade => FinderLogMessage.NotStarted,
            _ => FinderLogMessage.GivenUp
        };
        var told = new FinderNewsHoles(MessageText.Format(message), NameOf(why));
        if (told == _last) return;

        _last = told;
        _log?.Log(LogLevel.Information, FinderLogMessage.News, told);
    }

    /// <summary>The fault by its kind, and the file of ours it is about, never by its own words.</summary>
    private static string NameOf(Exception? why) => why switch
    {
        null => MessageText.Format(FinderLogMessage.NoCause),
        PinnedFileException file => $"{Enum.GetName(file.Fault)} {file.FileName}".TrimEnd(),
        _ => why.GetType().Name
    };
}
