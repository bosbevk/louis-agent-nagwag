using Nagwag.Devices.Contract.Testing.Presence.Rigs;

namespace Nagwag.Devices.Contract.Testing.Presence;

/// <summary>
/// What every presence sensor keeps of its heat sensor's new movements: each one counts once, whether or not anybody
/// read the sensor in between.
/// </summary>
public static class PresenceMovementContract
{
    /// <summary>Every check of the movements, each a case under its own name.</summary>
    public static IEnumerable<TestCaseData> Cases =>
    [
        new TestCaseData<Func<IPresenceMovementRig, Task>>(TwoMovementsBetweenTwoReads_AreBothCounted)
            .SetName(nameof(TwoMovementsBetweenTwoReads_AreBothCounted)),
        new TestCaseData<Func<IPresenceMovementRig, Task>>(AMovementThatGoesOn_IsCountedOnce)
            .SetName(nameof(AMovementThatGoesOn_IsCountedOnce))
    ];

    /// <summary>Two movements with a rest between them are two, though no read saw the rest.</summary>
    public static async Task TwoMovementsBetweenTwoReads_AreBothCounted(IPresenceMovementRig rig)
    {
        await rig.RestAsync();
        var before = await CountAsync(rig);

        await rig.MoveAsync();
        await rig.RestAsync();
        await rig.MoveAsync();

        Assert.That(await CountAsync(rig) - before, Is.EqualTo(2));
    }

    /// <summary>A heat sensor that goes on feeling somebody makes one movement, however often it is read.</summary>
    public static async Task AMovementThatGoesOn_IsCountedOnce(IPresenceMovementRig rig)
    {
        await rig.RestAsync();
        var before = await CountAsync(rig);

        await rig.MoveAsync();
        var first = await CountAsync(rig);
        await rig.MoveAsync();
        var second = await CountAsync(rig);

        Assert.That((first - before, second - before), Is.EqualTo((1L, 1L)));
    }

    /// <summary>How many new movements the sensor counts now.</summary>
    private static async Task<long> CountAsync(IPresenceMovementRig rig)
    {
        var reading = await rig.Sensor.ReadAsync(CancellationToken.None).WaitAsync(PresenceSensorContract.ReadDeadline);
        return reading.HeatMovements;
    }
}
