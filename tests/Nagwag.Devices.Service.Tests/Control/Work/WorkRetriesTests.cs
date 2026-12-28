using Nagwag.Devices.Service.Control.Work;

namespace Nagwag.Devices.Service.Tests.Control.Work;

/// <summary>
/// After a state's work fails, it is tried again after 1, 2 and 4 seconds; tried again three times, as by default, the
/// fourth failure holds it, and a count that isn't a failure is refused.
/// </summary>
public class WorkRetriesTests
{
    /// <summary>How often failed work is tried again unless set.</summary>
    private const int TriesAgain = 3;

    /// <summary>The first three failures each earn a pause, twice as long each time.</summary>
    [TestCase(1, 1)]
    [TestCase(2, 2)]
    [TestCase(3, 4)]
    public void AFailureBeforeTheFourth_EarnsAPause(int failures, int seconds)
    {
        var retried = WorkRetries.TryFindPause(failures, TriesAgain, out var pause);

        Assert.Multiple(() =>
        {
            Assert.That(retried, Is.True);
            Assert.That(pause, Is.EqualTo(TimeSpan.FromSeconds(seconds)));
        });
    }

    /// <summary>The fourth failure, and any after it, earns no pause: the work is held.</summary>
    [TestCase(4)]
    [TestCase(5)]
    public void TheFourthFailure_HoldsTheWork(int failures)
    {
        var retried = WorkRetries.TryFindPause(failures, TriesAgain, out var pause);

        Assert.Multiple(() =>
        {
            Assert.That(retried, Is.False);
            Assert.That(pause, Is.EqualTo(TimeSpan.Zero));
        });
    }

    /// <summary>A count of no failures, or fewer, isn't a failure to retry, and is refused naming it.</summary>
    [TestCase(0)]
    [TestCase(-1)]
    public void ACountThatIsntAFailure_IsRefused(int failures)
    {
        var refusal = Assert.Throws<ArgumentOutOfRangeException>(
            () => WorkRetries.TryFindPause(failures, TriesAgain, out _));

        Assert.That(refusal?.ParamName, Is.EqualTo("failures"));
    }
}
