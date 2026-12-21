using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.Presence.HeatSensor;

namespace Nagwag.Devices.Drivers.Tests.Presence.HeatSensor;

/// <summary>
/// The window counts only the faults younger than itself, so faults spread further apart than it never lock the
/// sensor out, and one exactly a window old has left it.
/// </summary>
public sealed class FaultWindowTests
{
    private static readonly TimeSpan Window = TimeSpan.FromHours(24);
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>Two faults don't fill a window that needs three, and a third inside it does.</summary>
    [Test]
    public void ThreeFaultsInsideTheWindow_FillIt() =>
        Assert.That(Fills(TimeSpan.Zero, TimeSpan.FromHours(1), Window - Tick),
            Is.EqualTo(new[] { false, false, true }));

    /// <summary>A fault exactly one window old no longer counts with the one that comes then.</summary>
    [Test]
    public void AFaultExactlyAWindowOld_NoLongerCounts() =>
        Assert.That(Fills(TimeSpan.Zero, TimeSpan.FromHours(1), Window), Is.EqualTo(new[] { false, false, false }));

    /// <summary>Faults each further apart than the window never fill it, however many there are.</summary>
    [Test]
    public void FaultsFurtherApartThanTheWindow_NeverFillIt() =>
        Assert.That(Fills(TimeSpan.Zero, Window + Tick, (Window + Tick) * 2, (Window + Tick) * 3),
            Is.EqualTo(new[] { false, false, false, false }));

    /// <summary>
    /// Adds a fault at each time from the start, on a window of a day that needs three, and says after each whether
    /// the window is full.
    /// </summary>
    private static bool[] Fills(params TimeSpan[] times)
    {
        var time = new FakeTimeProvider();
        var start = time.GetTimestamp();
        var window = new FaultWindow(Window, 3, time);
        var full = new List<bool>();

        foreach (var at in times)
        {
            time.Advance(at - time.GetElapsedTime(start));
            window.Add(time.GetTimestamp());
            full.Add(window.IsFull);
        }

        return [.. full];
    }
}
