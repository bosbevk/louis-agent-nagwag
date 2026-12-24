using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Hardware.Temperature;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Emulators.Tests.Head;

/// <summary>
/// The pretend probe says what a test shows it, and misbehaves only when it is told to.
/// </summary>
public sealed class PretendTemperatureProbeTests
{
    /// <summary>How long, in real time, a call may take that never comes near it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private PretendTemperatureProbe _probe = null!;

    /// <summary>A new probe.</summary>
    [SetUp]
    public void SetUp() => _probe = new PretendTemperatureProbe();

    /// <summary>A new probe is on a motor that any head's limits call cool.</summary>
    [Test]
    public async Task ANewProbe_IsCool() =>
        Assert.That((await ReadAsync()).Celsius, Is.LessThan(HeadLimits.Provisional.TooWarmCelsius));

    /// <summary>It gives the temperature or the fault it was last shown, until it is shown another.</summary>
    [Test]
    public async Task ItGives_WhatItWasLastShown()
    {
        _probe.Show(44.9375);
        Assert.That(await ReadAsync(), Is.EqualTo(new TemperatureReading(44.9375)));

        _probe.Refuse(TemperatureFault.LineDead);
        Assert.That(await ReadAsync(), Is.EqualTo(new TemperatureReading(TemperatureFault.LineDead)));

        _probe.Show(30);
        Assert.That(await ReadAsync(), Is.EqualTo(new TemperatureReading(30)));
    }

    /// <summary>Its failing reads throw and are still counted as answered, until it is shown a temperature.</summary>
    [Test]
    public async Task FailingReads_ThrowUntilItIsShownATemperature()
    {
        _probe.FailReads();
        Assert.That(ReadAsync, Throws.InstanceOf<IOException>());
        Assert.That(ReadAsync, Throws.InstanceOf<IOException>());
        Assert.That((_probe.StartedReads, _probe.AnsweredReads), Is.EqualTo((2, 2)));

        _probe.Show(30);
        Assert.That(await ReadAsync(), Is.EqualTo(new TemperatureReading(30)));
    }

    /// <summary>
    /// A read that hangs holds its caller's thread, whatever its token says, and only that one: the read after it
    /// answers. Let go, it says what the probe is shown by then.
    /// </summary>
    [Test]
    public async Task AReadThatHangs_HoldsItsCallerUntilItIsLetGo()
    {
        var hung = _probe.HangRead();
        var first = Task.Run(() => _probe.ReadAsync(new CancellationToken(canceled: true)));
        await hung.Reached.WaitAsync(Patience);
        Assert.That((_probe.IsHanging, first.IsCompleted), Is.EqualTo((true, false)));

        Assert.That(await ReadAsync(), Is.Not.Null, "the read after it");
        Assert.That((_probe.StartedReads, _probe.AnsweredReads), Is.EqualTo((2, 1)));

        _probe.Show(30);
        hung.LetGo();
        Assert.That(await first.WaitAsync(Patience), Is.EqualTo(new TemperatureReading(30)));
        Assert.That(_probe.IsHanging, Is.False);
    }

    /// <summary>A read that was let go hangs no more, though it hasn't answered yet.</summary>
    [Test]
    public async Task AReadThatWasLetGo_HangsNoMore_BeforeItHasAnswered()
    {
        var mayAnswer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _probe.RunBeforeEachAnswer(() => mayAnswer.Task.Wait(Patience));
        var hung = _probe.HangRead();
        var read = ReadAsync();
        await hung.Reached.WaitAsync(Patience);
        Assert.That(_probe.IsHanging, Is.True, "before it was let go");

        hung.LetGo();
        var (isHanging, answered) = (_probe.IsHanging, _probe.AnsweredReads);
        mayAnswer.SetResult();
        Assert.That((isHanging, answered), Is.EqualTo((false, 0)), "on its way back");
        Assert.That(await read, Is.Not.Null);
    }

    /// <summary>With two reads held at once, the probe hangs until both were let go, the later one first too.</summary>
    [Test]
    public async Task TwoReadsThatHang_HangUntilBothAreLetGo()
    {
        var earlier = _probe.HangRead();
        var first = ReadAsync();
        await earlier.Reached.WaitAsync(Patience);
        var later = _probe.HangRead();
        var second = ReadAsync();
        await later.Reached.WaitAsync(Patience);

        later.LetGo();
        bool isHanging = _probe.IsHanging;
        earlier.LetGo();
        await Task.WhenAll(first, second);

        Assert.That(isHanging, Is.True, "with the earlier one still held");
        Assert.That(_probe.IsHanging, Is.False, "with both let go");
    }

    /// <summary>Reads it as the driver does, on a thread to spare.</summary>
    private Task<TemperatureReading> ReadAsync() =>
        Task.Run(() => _probe.ReadAsync(CancellationToken.None)).WaitAsync(Patience);
}
