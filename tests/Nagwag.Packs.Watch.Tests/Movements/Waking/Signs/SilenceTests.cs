using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Noticing.State;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Signs;

/// <summary>The log keeps how long the person saw nothing while a sensor noticed something.</summary>
public sealed class SilenceTests
{
    /// <summary>A line ends a silence, and the longest of the visit is written once the visit is over.</summary>
    [Test]
    public async Task AVisitThatIsOver_HasItsLongestSilence()
    {
        // No second look begins here. The clock would jump past its time while its model still asks for the photo.
        await using var rig = new AwakeRig(WakeLimits.Default with { NextLookAfter = TimeSpan.FromMinutes(30) });
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Clock.Advance(TimeSpan.FromSeconds(40));
        rig.Move();
        await rig.UntilToldAsync(1);
        rig.Clock.Advance(TimeSpan.FromSeconds(10));
        rig.Watch.Hear(SensorsNow.Nothing);
        var beforeItsEnd = Silences(rig);
        rig.Clock.Advance(rig.Limits.VisitOverAfter);

        Assert.Multiple(() =>
        {
            Assert.That(beforeItsEnd, Is.Empty);
            Assert.That(Silences(rig), Is.EqualTo((string[])[Silence(40000)]));
        });
    }

    /// <summary>A chat that ends in the middle of a visit writes what it has.</summary>
    [Test]
    public async Task AChatThatEnds_WritesTheSilenceSoFar()
    {
        var rig = new AwakeRig();
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Clock.Advance(TimeSpan.FromSeconds(30));
        await rig.DisposeAsync();

        Assert.That(Silences(rig), Is.EqualTo((string[])[Silence(30000)]));
    }

    /// <summary>While the person asks for quiet, no silence is counted.</summary>
    [Test]
    public async Task Quiet_IsNoSilence()
    {
        var rig = new AwakeRig();
        rig.Watch.SetQuiet(true);
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Clock.Advance(TimeSpan.FromSeconds(30));
        await rig.DisposeAsync();

        Assert.That(Silences(rig), Is.Empty);
    }

    private static string Silence(int milliseconds) =>
        "A visit ended. The longest the person saw no line while a sensor noticed something was " +
        $"{milliseconds} ms.";

    private static IReadOnlyList<string> Silences(AwakeRig rig) =>
    [
        .. rig.Log.Lines.Select(line => line.Text)
            .Where(text => text.StartsWith("A visit ended", StringComparison.Ordinal))
    ];
}
