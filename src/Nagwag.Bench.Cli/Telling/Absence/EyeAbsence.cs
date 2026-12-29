using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;

namespace Nagwag.Bench.Cli.Telling.Absence;

/// <summary>
/// Sees to it that the person reads one line when the Eye goes away and one when it is back. The listening finds that
/// out by the Eye's silence and the watchman by a look that failed, and neither knows what the other said.
/// </summary>
/// <remarks>The one reader of the chat's own lines alone uses it, in the order those are said.</remarks>
/// <param name="clock">The time.</param>
internal sealed class EyeAbsence(TimeProvider clock)
{
    private readonly ReturnWords _words = new(clock);

    /// <summary>When a failed look said that the Eye is away, until something says that it is back.</summary>
    private DateTimeOffset? _saidByALookAt;

    /// <summary>Whether the person knows that the listening can't hear the Eye, and not yet that it can.</summary>
    private bool _isUnheard;

    /// <summary>Whether that the Eye is back was the last they read of it, with no look that failed since.</summary>
    private bool _isBackSaid;

    /// <summary>
    /// Whether the listening's line is still to be said. It isn't when a look failed after the Eye's last answer and
    /// said so, since that is the same absence.
    /// </summary>
    public bool Lets(News? line, GatheredNews? message)
    {
        foreach (var entry in message?.Entries ?? []) Note(entry.Now);
        var isKnown = line is { Kind: EyeNews.EyeLost } && _saidByALookAt >= line.When;
        if (line is not null) Note(line.Kind);
        return !isKnown;
    }

    /// <summary>
    /// The watchman's line as it is said now; none when the person knows it already from the listening.
    /// </summary>
    /// <param name="text">The line as he has it.</param>
    /// <param name="news">What it is about; none for a line that is no news of his.</param>
    public string? Fit(string text, AwakeNews? news)
    {
        if (news?.Why is not { } why) return text;
        if (why is NoLook.SeesAgain) return FitReturn(text, news);
        var isAway = why is NoLook.EyeAway or NoLook.NoAnswer;
        if (_isUnheard && (isAway || why is NoLook.PhotoLost or NoLook.NoPhoto)) return null;

        _isBackSaid = false;
        if (isAway) _saidByALookAt = clock.GetUtcNow();
        return text;
    }

    /// <summary>
    /// A look works again. After an absence the line that the Eye is back says so, whoever's it is, and only a
    /// movement that was missed meanwhile is left to tell.
    /// </summary>
    private string? FitReturn(string text, AwakeNews news)
    {
        // The listening hears the same answer within a moment and has the line for it.
        if (_isUnheard || _isBackSaid) return _words.Write(news, saysBack: false);
        if (_saidByALookAt is null) return text;

        Note(EyeNews.EyeHeard);
        return _words.Write(news, saysBack: true);
    }

    /// <summary>The person reads how the Eye stands.</summary>
    private void Note(EyeNews now)
    {
        if (now is EyeNews.EyeLost) (_isUnheard, _isBackSaid) = (true, false);
        if (now is EyeNews.EyeHeard) (_saidByALookAt, _isUnheard, _isBackSaid) = (null, false, true);
    }
}
