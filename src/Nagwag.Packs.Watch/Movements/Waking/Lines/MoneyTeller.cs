using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Movements.Waking.Lines;

/// <summary>
/// Tells the person when the model's provider has no money left for the looking and when it has again, and says how
/// long the next look rests after one that came to nothing. The waking's one loop alone uses it.
/// </summary>
/// <param name="parts">What the waking works with.</param>
/// <param name="visit">The visit that goes on.</param>
/// <param name="clock">The time, by its steady clock.</param>
/// <param name="tell">Tells the person one thing, with no photo.</param>
internal sealed class MoneyTeller(AwakeParts parts, VisitBook visit, TimeProvider clock, Action<AwakeNews> tell)
{
    /// <summary>Whether the model took a request of the last turn down, or gave it no answer.</summary>
    private bool _wasRefused;

    /// <summary>When the movement was whose turn first had no credit.</summary>
    private DateTimeOffset _began;

    /// <summary>In which visit and when the person was last told of that.</summary>
    private (int Visit, long At) _told;

    /// <summary>Whether the person hears once more that there is none: another visit goes on, or time passed.</summary>
    private bool IsDueAgain => _told.Visit != visit.Number ||
                               clock.GetElapsedTime(_told.At) >= WakeLimits.NoCreditToldAgainAfter;

    /// <summary>
    /// Whether the person was told that the provider has no credit for it or that its spending limit is reached, and
    /// not yet that it can look again.
    /// </summary>
    public bool IsOutOfCredit { get; private set; }

    /// <summary>Has the next look come by itself while somebody stays.</summary>
    /// <param name="now">The time now.</param>
    /// <param name="failed">Whether the last look came to nothing.</param>
    /// <param name="atOnce">Whether it doesn't wait as long as the settings say.</param>
    /// <param name="sawNothing">Whether the last look showed nobody and nothing new.</param>
    public void LookOn(DateTimeOffset now, bool failed, bool atOnce, bool sawNothing) =>
        visit.StillNoticed(now, RestAfter(failed) ?? (atOnce ? TimeSpan.Zero : null), sawNothing);

    /// <summary>With no credit, whatever moves next waits for the next try too, also when nobody stays.</summary>
    public void RestWithoutCredit()
    {
        if (IsOutOfCredit) visit.Rest(WakeLimits.AfterNoCredit);
    }

    /// <summary>
    /// How long the next look waits after a turn that came to nothing or was refused, whoever its photo showed; none
    /// after any other.
    /// </summary>
    private TimeSpan? RestAfter(bool failed)
    {
        if (!failed && !_wasRefused) return null;

        return IsOutOfCredit ? WakeLimits.AfterNoCredit : WakeLimits.AfterAFailure;
    }

    /// <summary>
    /// Takes in whether a turn was refused, and says once that it can look again. Only a turn the model answered shows
    /// that it can, so one that never got as far as asking it says nothing.
    /// </summary>
    /// <param name="movementAt">When the movement began that the turn was for.</param>
    /// <param name="refused">Why the model gave the turn no answer; none when it did.</param>
    /// <param name="wasAnswered">Whether the turn got as far as an answer of the model's.</param>
    public void TellCreditBack(DateTimeOffset movementAt, ModelRefusal? refused, bool wasAnswered)
    {
        _wasRefused = refused is not (null or ModelRefusal.NotRefused);
        if (!IsOutOfCredit || refused is not null || !wasAnswered) return;

        IsOutOfCredit = false;
        tell(new AwakeNews(movementAt, Said: null, NoLook.CreditBack));
    }

    /// <summary>
    /// Says that there is no money for looking, at the first try of each visit and once an hour within one, and has
    /// the sensors' own lines go on.
    /// </summary>
    public void TellNoCredit(DateTimeOffset movementAt)
    {
        parts.Lines.GiveUp();
        if (!IsOutOfCredit) _began = movementAt;
        if (!IsOutOfCredit || IsDueAgain)
        {
            var news = new AwakeNews(movementAt, Said: null, NoLook.NoCredit)
            {
                Since = IsOutOfCredit ? _began : null
            };
            tell(news);
            _told = (visit.Number, clock.GetTimestamp());
        }

        (IsOutOfCredit, _wasRefused) = (true, true);
        parts.Log.Write(movementAt, NoLook.NoCredit);
    }
}
