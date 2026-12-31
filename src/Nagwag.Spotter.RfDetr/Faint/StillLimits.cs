namespace Nagwag.Spotter.RfDetr.Faint;

/// <summary>When a faint find counts as still, each number held to the side where it calls too often.</summary>
public sealed record StillLimits
{
    /// <summary>Refuses a number outside its range.</summary>
    /// <param name="same">The share of its first place a find has to cover; 0.8 when none is given.</param>
    /// <param name="forgottenAfter">How long an unseen spot is remembered; ten minutes when none is given.</param>
    /// <param name="most">How many spots are remembered.</param>
    /// <exception cref="ArgumentOutOfRangeException">A number is outside its range.</exception>
    public StillLimits(double same = 0.8, TimeSpan? forgottenAfter = null, int most = 50)
    {
        Same = RfDetrRanges.SameSpot.Hold(same);
        ForgottenAfter = RfDetrRanges.ForgottenAfter.Hold(
            forgottenAfter ?? RfDetrRanges.ForgottenAfter.Most, nameof(forgottenAfter));
        Most = RfDetrRanges.MostSpots.Hold(most);
    }

    /// <summary>The share of its first place a find must still cover to be the same still one.</summary>
    public double Same { get; }

    /// <summary>How long a spot is remembered once it isn't found any more.</summary>
    public TimeSpan ForgottenAfter { get; }

    /// <summary>How many spots are remembered. With them all taken, the one not found for longest gives way.</summary>
    public int Most { get; }
}
