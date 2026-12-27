using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Emulators.Camera.Heat;

namespace Nagwag.Devices.Emulators.Tests.Camera.Heat;

/// <summary>The pretend switch of the camera's power says what it is shown, and goes wrong only when told to.</summary>
public sealed class PretendCameraPowerTests
{
    /// <summary>How long, in real time, a call may take that never comes near it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private PretendCameraPower _power = null!;

    /// <summary>A new switch.</summary>
    [SetUp]
    public void MakeTheSwitch() => _power = new PretendCameraPower();

    /// <summary>A new one is off, as a resting camera's is. After that it says what it was last shown.</summary>
    [Test]
    public async Task ItSays_WhatItWasLastShown()
    {
        Assert.That(await ReadAsync(), Is.EqualTo(CameraPowerStatus.Off), "a new one");

        foreach (var status in Enum.GetValues<CameraPowerStatus>())
        {
            _power.Show(status);
            Assert.That(await ReadAsync(), Is.EqualTo(status));
        }
    }

    /// <summary>Its failing reads throw and are still counted, until it is shown again.</summary>
    [Test]
    public async Task FailingReads_ThrowUntilItIsShownAgain()
    {
        _power.FailReads();
        Assert.That(ReadAsync, Throws.InstanceOf<IOException>());
        Assert.That(ReadAsync, Throws.InstanceOf<IOException>());
        Assert.That(_power.StartedReads, Is.EqualTo(2));

        _power.Show(CameraPowerStatus.On);
        Assert.That(await ReadAsync(), Is.EqualTo(CameraPowerStatus.On));
    }

    /// <summary>
    /// A read that hangs holds its caller's thread, whatever its token says, and only that one: the read after it
    /// answers. Let go, it says what the switch is shown by then.
    /// </summary>
    [Test]
    public async Task AReadThatHangs_HoldsItsCallerUntilItIsLetGo()
    {
        var hung = _power.HangRead();
        var first = Task.Run(() => _power.ReadStatusAsync(new CancellationToken(canceled: true)));
        await Task.WhenAny(hung.Reached, Task.Delay(Patience));
        Assert.That((hung.Reached.IsCompleted, first.IsCompleted), Is.EqualTo((true, false)));

        Assert.That(await ReadAsync(), Is.EqualTo(CameraPowerStatus.Off), "the read after it");
        Assert.That(_power.StartedReads, Is.EqualTo(2));

        _power.Show(CameraPowerStatus.On);
        hung.LetGo();
        Assert.That(await first.WaitAsync(Patience), Is.EqualTo(CameraPowerStatus.On));
    }

    /// <summary>Reads it as the drivers do, on a thread to spare.</summary>
    private Task<CameraPowerStatus> ReadAsync() =>
        Task.Run(() => _power.ReadStatusAsync(CancellationToken.None)).WaitAsync(Patience);
}
