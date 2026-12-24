using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Drivers.Tests.Motors.Loop;

/// <summary>
/// The head's tests move their clock on only between two of the loop's passes, so a slow machine can't make a pass read
/// a later time than the test meant.
/// </summary>
public sealed class HeadLoopTests
{
    /// <summary>
    /// The rig waits for all a pass does and not only for its reads, here in a pass whose first pulse hangs. Once that
    /// one is let go both motors have been told everything, with nothing left to wait for.
    /// </summary>
    [Test]
    public async Task APassOfTheRig_EndsOnlyOnceTheLoopsPassHas()
    {
        await using var rig = new HeadRig(AimAngles.Home);
        await rig.StartAsync();
        var hung = rig.Pan.HangWrite();
        var turn = rig.AimAsync(30, 10);

        var pass = rig.PassAsync(1);
        await Task.WhenAny(hung.Reached, Task.Delay(HeadRig.Patience));
        await Task.Delay(200);
        bool endedEarly = pass.IsCompleted;
        hung.LetGo();
        await pass;

        Assert.That((rig.Pan.Writes.Count, rig.Tilt.Writes.Count), Is.EqualTo((2, 2)), "as the pass ended");
        Assert.That(endedEarly, Is.False, "The rig's pass ended while the loop's still hung.");
        Assert.That(await rig.FinishTurnAsync(turn), Is.Null);
    }

    /// <summary>
    /// The rig lets no pass go by once a turn has ended, however late its caller hears of it. So the time by then is
    /// the one in the turn's own note, twenty times in a row.
    /// </summary>
    [Test]
    public async Task TheRigsTurn_EndsInThePassThatEndsIt()
    {
        await using var rig = new HeadRig(AimAngles.Home);
        await rig.StartAsync();

        for (int turn = 1; turn <= 20; turn++)
        {
            int way = turn % 2 == 0 ? -1 : 1;
            Assert.That(await rig.TurnAsync(30 * way, 10 * way), Is.Null, $"turn {turn}");

            var note = rig.Journal.WaitForTurns(turn)[turn - 1];
            Assert.That(note.EndedUtc, Is.EqualTo(rig.Clock.GetUtcNow()), $"turn {turn}");
        }
    }
}
