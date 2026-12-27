using System.ComponentModel;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Speaking.Voices.Piper;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices.Piper;

/// <summary>
/// Whatever goes wrong while a Piper is ended, it is never lost, only kept until it is seen gone. The voice's own tests
/// hold the rest: one that goes in time, and one that doesn't.
/// </summary>
public class PiperReaperTests
{
    /// <summary>How long a call that should end may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private FakeTimeProvider _clock = null!;
    private PiperReaper _reaper = null!;

    /// <summary>A reaper with the time a program gives it, on a clock the test moves.</summary>
    [SetUp]
    public void MakeTheReaper()
    {
        _clock = new FakeTimeProvider();
        _reaper = new PiperReaper(VoiceLimits.Default.ReapBound, _clock);
    }

    /// <summary>Lets go of the reaper and of what it kept.</summary>
    [TearDown]
    public void LetGo() => _reaper.Dispose();

    /// <summary>
    /// When ending a Piper fails, or waiting for its end does, nobody saw it go. So it is kept, nothing is thrown, and
    /// it is let go of once it has gone.
    /// </summary>
    [Test]
    public async Task APiperWhoseEndingFails_IsKept_UntilItIsGone([Values] bool atTheKill)
    {
        var failure = new NotSupportedException();
        var piper = new FakePiper([])
        {
            ShrugsOffKill = true,
            KillFailure = atTheKill ? failure : null,
            WaitFailure = atTheKill ? null : failure
        };

        var isGone = await _reaper.EndAsync(piper).WaitAsync(Patience);
        var isKept = _reaper.HoldsAChild;
        var isLetGoTooSoon = piper.IsLetGo;
        piper.End(exitCode: 0);

        Assert.Multiple(() =>
        {
            Assert.That(isGone, Is.False);
            Assert.That(isKept, Is.True);
            Assert.That(isLetGoTooSoon, Is.False);
            Assert.That(_reaper.HoldsAChild, Is.False);
            Assert.That(piper.IsLetGo, Is.True);
        });
    }

    /// <summary>A Piper may still run until the system can confirm that it has gone.</summary>
    [Test]
    public async Task APiperWhoseExitCannotBeChecked_IsKeptUntilItsExitIsConfirmed()
    {
        var piper = new FakePiper([]) { KillFailure = new InvalidOperationException() };
        await _reaper.EndAsync(piper).WaitAsync(Patience);
        piper.End(exitCode: 0);

        Exception[] failures = [new InvalidOperationException(), new Win32Exception(), new NotSupportedException()];
        foreach (var failure in failures)
        {
            piper.ExitCheckFailure = failure;
            Assert.That(_reaper.HoldsAChild, Is.True);
            Assert.That(piper.IsLetGo, Is.False);
        }

        piper.ExitCheckFailure = null;
        Assert.That(_reaper.HoldsAChild, Is.False);
        Assert.That(piper.IsLetGo, Is.True);
    }

    /// <summary>One that won't go after the reaper itself was let go of isn't kept: nobody would look.</summary>
    [Test]
    public async Task APiperThatWontGo_AfterTheReaperIsLetGo_IsNotKept()
    {
        var piper = new FakePiper([]) { ShrugsOffKill = true };

        var ending = _reaper.EndAsync(piper);
        _reaper.Dispose();
        _clock.Advance(VoiceLimits.Default.ReapBound);
        var isGone = await ending.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(isGone, Is.False);
            Assert.That(piper.IsLetGo, Is.True);
            Assert.That(_reaper.HoldsAChild, Is.False);
        });
    }
}
