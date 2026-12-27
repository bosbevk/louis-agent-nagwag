using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Power;
using Nagwag.Devices.Emulators.Camera.Heat;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Power;

/// <summary>
/// Two who ask for the camera's power at the same moment begin one read between them, never two. One who asks right
/// after another's read has come back begins the next.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class CameraPowerReaderRaceTests
{
    /// <summary>How often the two meet.</summary>
    private const int Rounds = 2_000;

    /// <summary>How often one asks again at once.</summary>
    private const int Asks = 100_000;

    /// <summary>How long, in real time, a call may take that never comes near it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Over a switch that hangs, one of the two begins the read and the other hears that nobody knows, whichever comes
    /// first. The first is held up a little less each round until the second is, so the rounds pass over their meeting.
    /// </summary>
    [Test]
    public async Task TwoWhoAskAtOnce_BeginOneRead()
    {
        List<int> tooMany = [];
        var firstBegan = 0;
        for (var round = 0; round < Rounds; round++)
        {
            var (reads, answers) = await AskTogetherAsync(holdUp: Rounds / 2 - round);
            if (reads != 1) tooMany.Add(round);
            if (answers[0] is CameraPowerStatus.Off) firstBegan++;
        }

        Assert.Multiple(() =>
        {
            Assert.That(tooMany, Has.Count.EqualTo(0), "rounds with more than one read");
            Assert.That(firstBegan, Is.InRange(1, Rounds - 1), "rounds in which the first of them began it");
        });
    }

    /// <summary>
    /// One who asks again the moment an answer has come has a read of its own, however often it does so, for the read
    /// before is over by then.
    /// </summary>
    [Test]
    public async Task OneWhoAsksAgainAtOnce_HasAReadOfItsOwn()
    {
        var reader = new CameraPowerReader(new PretendCameraPower(), new FakeTimeProvider());
        var unknown = 0;
        for (var ask = 0; ask < Asks; ask++)
            if (await reader.ReadStatusAsync(CancellationToken.None) is CameraPowerStatus.NotKnown)
                unknown++;

        Assert.That(unknown, Is.Zero, "asks that heard that another read was still out");
    }

    /// <summary>
    /// Lets two ask at once while the switch hangs, one of them held up by this much, then lets the read go. Gives how
    /// many reads there were, and what each of the two heard.
    /// </summary>
    private static async Task<(int Reads, CameraPowerStatus[] Answers)> AskTogetherAsync(int holdUp)
    {
        var power = new PretendCameraPower();
        var reader = new CameraPowerReader(power, new FakeTimeProvider());
        var hang = power.HangRead();

        // Each ask has made up its mind by the time its call comes back, and its answer comes later.
        using var together = new Barrier(2);
        var other = Task.Run(() => Ask(-holdUp));
        var first = Ask(holdUp);
        var second = await other.WaitAsync(Patience);

        // The clock stands still, so only the read that comes back ends the wait of whoever began it.
        await hang.Reached.WaitAsync(Patience);
        hang.LetGo();
        var answers = await Task.WhenAll(first.Answer, second.Answer).WaitAsync(Patience);
        return (power.StartedReads, answers);

        Asked Ask(int spins)
        {
            together.SignalAndWait(Patience);
            Thread.SpinWait(Math.Max(spins, 0));
            return new Asked(reader.ReadStatusAsync(CancellationToken.None));
        }
    }

    /// <summary>An ask whose call has come back, with the answer it waits for.</summary>
    private sealed record Asked(Task<CameraPowerStatus> Answer);
}
