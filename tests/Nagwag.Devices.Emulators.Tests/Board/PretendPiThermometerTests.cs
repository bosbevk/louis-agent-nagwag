using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Emulators.Board;

namespace Nagwag.Devices.Emulators.Tests.Board;

/// <summary>The pretend thermometer says what a test shows it, and misbehaves only when it is told to.</summary>
public sealed class PretendPiThermometerTests
{
    /// <summary>How long, in real time, a call may take that never comes near it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private PretendPiThermometer _thermometer = null!;

    /// <summary>A new thermometer.</summary>
    [SetUp]
    public void MakeTheThermometer() => _thermometer = new PretendPiThermometer();

    /// <summary>A new one is in a chip that is as warm as a real one can be.</summary>
    [Test]
    public async Task ANewThermometer_GivesAPossibleTemperature() =>
        Assert.That(await ReadAsync() is { } celsius && ThermometerRange.Includes(Thermometer.PiChip, celsius),
            Is.True);

    /// <summary>
    /// It gives what it was last shown, a number no Pi can have too, and none once it refuses, until it is shown
    /// another.
    /// </summary>
    [Test]
    public async Task ItGives_WhatItWasLastShown()
    {
        _thermometer.Show(58.532);
        Assert.That(await ReadAsync(), Is.EqualTo(58.532));

        _thermometer.Show(250);
        Assert.That(await ReadAsync(), Is.EqualTo(250));

        _thermometer.Refuse();
        Assert.That(await ReadAsync(), Is.Null);

        _thermometer.Show(41.318);
        Assert.That(await ReadAsync(), Is.EqualTo(41.318));
    }

    /// <summary>
    /// Its failing reads throw and are still counted as answered, until it is shown a temperature or refuses.
    /// </summary>
    [Test]
    public async Task FailingReads_ThrowUntilItIsToldOtherwise()
    {
        _thermometer.FailReads();
        Assert.That(ReadAsync, Throws.InstanceOf<IOException>());
        Assert.That(ReadAsync, Throws.InstanceOf<IOException>());
        Assert.That((_thermometer.StartedReads, _thermometer.AnsweredReads), Is.EqualTo((2, 2)));

        _thermometer.Show(41.318);
        Assert.That(await ReadAsync(), Is.EqualTo(41.318));

        _thermometer.FailReads();
        _thermometer.Refuse();
        Assert.That(await ReadAsync(), Is.Null);
    }

    /// <summary>
    /// A read that hangs holds its caller's thread, whatever its token says, and only that one: the read after it
    /// answers. Let go, it says what the thermometer is shown by then.
    /// </summary>
    [Test]
    public async Task AReadThatHangs_HoldsItsCallerUntilItIsLetGo()
    {
        var hung = _thermometer.HangRead();
        var first = Task.Run(() => _thermometer.ReadCelsiusAsync(new CancellationToken(canceled: true)));
        await Task.WhenAny(hung.Reached, Task.Delay(Patience));
        Assert.That((hung.Reached.IsCompleted, first.IsCompleted), Is.EqualTo((true, false)));

        Assert.That(await ReadAsync(), Is.Not.Null, "the read after it");
        Assert.That((_thermometer.StartedReads, _thermometer.AnsweredReads), Is.EqualTo((2, 1)));

        _thermometer.Show(41.318);
        hung.LetGo();
        Assert.That(await first.WaitAsync(Patience), Is.EqualTo(41.318));
    }

    /// <summary>Reads it as the drivers do, on a thread to spare.</summary>
    private Task<double?> ReadAsync() =>
        Task.Run(() => _thermometer.ReadCelsiusAsync(CancellationToken.None)).WaitAsync(Patience);
}
