using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Power;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Rigs;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat;

/// <summary>
/// The two things a camera says of its own heat: how warm its chip is, with each photo, and whether it has its power.
/// What it doesn't say, or nobody can read, is not known.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: the same tests run against a device and its pretend twin</seealso>
[TestFixture(typeof(PretendCameraReadingsRig))]
[TestFixture(typeof(RealCameraReadingsRig))]
public sealed class CameraReadingsTests<TRig> where TRig : ICameraReadingsRig, new()
{
    /// <summary>How long, in real time, a call may take that never comes near it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan OneTick = TimeSpan.FromTicks(1);

    private FakeTimeProvider _clock = null!;
    private TRig _rig = default!;
    private CameraPowerReader _power = null!;

    /// <summary>A camera nobody has asked anything yet.</summary>
    [SetUp]
    public void FitTheCamera()
    {
        _clock = new FakeTimeProvider();
        _rig = new TRig();
        _power = new CameraPowerReader(_rig.Power, _clock);
    }

    /// <summary>Lets go of a read that still hangs.</summary>
    [TearDown]
    public void LetTheCameraGo() => _rig.Dispose();

    /// <summary>A photo carries its own temperature. One without any says so, and never gives the last one.</summary>
    [Test]
    public async Task APhotoWithNoNumber_GivesNone_NeverTheLastOne()
    {
        var warm = await _rig.TakeStillAsync(46);
        Assert.That(warm.SensorCelsius, Is.EqualTo(46));

        var silent = await _rig.TakeStillAsync(null);
        Assert.That(silent.SensorCelsius, Is.Null);
        Assert.That(silent.Jpeg, Is.Not.Empty, "the photo is still good");
    }

    /// <summary>
    /// A switch that can be read is on or off. One that refuses or throws is neither, and most of all not off, since
    /// the camera may be on.
    /// </summary>
    [Test]
    public async Task ThePower_IsOnOrOff_AndOtherwiseNotKnown()
    {
        _rig.SwitchOn();
        Assert.That(await ReadAsync(), Is.EqualTo(CameraPowerStatus.On), "switched on");

        _rig.SwitchOff();
        Assert.That(await ReadAsync(), Is.EqualTo(CameraPowerStatus.Off), "switched off");

        _rig.Refuse();
        Assert.That(await ReadAsync(), Is.EqualTo(CameraPowerStatus.NotKnown), "a refusal");

        _rig.SwitchOff();
        _rig.FailReads();
        Assert.That(await ReadAsync(), Is.EqualTo(CameraPowerStatus.NotKnown), "a throw");
    }

    /// <summary>
    /// A read that hangs is not known after 2 s, not sooner and not later. While it still hangs no other begins beside
    /// it, and once it has come back the switch is read again.
    /// </summary>
    [Test]
    public async Task AReadThatHangs_IsNotKnownAfterTwoSeconds()
    {
        _rig.SwitchOff();
        var hang = _rig.HangNextRead();
        var asked = _power.ReadStatusAsync(CancellationToken.None);
        await Task.WhenAny(hang, Task.Delay(Patience));
        Assert.That(hang.IsCompleted, Is.True, "the read that hangs is in");

        _clock.Advance(TimeSpan.FromSeconds(2) - OneTick);
        await Task.WhenAny(asked, Task.Delay(50));
        Assert.That(asked.IsCompleted, Is.False, "a tick before its 2 s");
        _clock.Advance(OneTick);
        Assert.That(await EndAsync(asked), Is.EqualTo(CameraPowerStatus.NotKnown), "at its 2 s");

        // The clock stands still from here on, so an ask that waited for the one that hangs would never end.
        Assert.That(await ReadAsync(), Is.EqualTo(CameraPowerStatus.NotKnown), "while it still hangs");
        Assert.That(_rig.StartedReads, Is.EqualTo(1), "reads begun while one hangs");

        _rig.LetGo();
        Assert.That(await ReadAnewAsync(), Is.EqualTo(CameraPowerStatus.Off), "once it has come back");
    }

    /// <summary>One who gives up hears that and no status, so nobody takes it for an unreadable switch.</summary>
    [Test]
    public async Task ACallerWhoGivesUp_HearsNoStatus()
    {
        using var givingUp = new CancellationTokenSource();
        var hang = _rig.HangNextRead();
        var asked = _power.ReadStatusAsync(givingUp.Token);
        await Task.WhenAny(hang, Task.Delay(Patience));

        await givingUp.CancelAsync();
        await Task.WhenAny(asked, Task.Delay(Patience));

        Assert.That(asked.IsCanceled, Is.True);
    }

    /// <summary>Asks, and waits for the answer with the clock standing still.</summary>
    private Task<CameraPowerStatus> ReadAsync() => EndAsync(_power.ReadStatusAsync(CancellationToken.None));

    /// <summary>Asks until the answer is from a second read, which begins only once the first has come back.</summary>
    private async Task<CameraPowerStatus> ReadAnewAsync()
    {
        long since = TimeProvider.System.GetTimestamp();
        var status = await ReadAsync();
        while (_rig.StartedReads == 1 && TimeProvider.System.GetElapsedTime(since) < Patience)
            status = await ReadAsync();

        Assert.That(_rig.StartedReads, Is.EqualTo(2), "a read of its own");
        return status;
    }

    /// <summary>Waits for an ask to end, and says so when it doesn't.</summary>
    private static async Task<CameraPowerStatus> EndAsync(Task<CameraPowerStatus> asked)
    {
        await Task.WhenAny(asked, Task.Delay(Patience));
        Assert.That(asked.IsCompleted, Is.True, "The ask never ended.");
        return await asked;
    }
}
