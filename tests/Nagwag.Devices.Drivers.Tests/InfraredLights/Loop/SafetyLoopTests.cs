using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.InfraredLights.Loop;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Loop;

/// <summary>The safety loop runs a pass every period on the clock it is given, and says when it has ended.</summary>
public sealed class SafetyLoopTests
{
    private static readonly TimeSpan Period = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan LetGoWait = TimeSpan.FromSeconds(2);

    private FakeTimeProvider _time = null!;

    /// <summary>A fresh clock for each test.</summary>
    [SetUp]
    public void StartFresh() => _time = new FakeTimeProvider();

    /// <summary>Each period on the fake clock runs one pass.</summary>
    [Test]
    public async Task EachPeriod_RunsOnePass()
    {
        var passes = 0;
        await using var loop = new SafetyLoop(_time, Period, LetGoWait, _ =>
        {
            Interlocked.Increment(ref passes);
            return Task.CompletedTask;
        });
        loop.Start();

        for (var expected = 1; expected <= 3; expected++)
        {
            _time.Advance(Period);
            await LightsBench.EventuallyAsync(() => Volatile.Read(ref passes) == expected);
        }

        Assert.That(loop.HasEnded, Is.False);
    }

    /// <summary>A pass that throws ends the loop, and the loop says so.</summary>
    [Test]
    public async Task APassThatThrows_EndsTheLoop()
    {
        await using var loop = new SafetyLoop(_time, Period, LetGoWait, _ => throw new InvalidOperationException());
        loop.Start();

        _time.Advance(Period);

        await LightsBench.EventuallyAsync(() => loop.HasEnded);
    }

    /// <summary>A loop not yet started hasn't ended.</summary>
    [Test]
    public async Task ALoopNotStarted_HasntEnded()
    {
        await using var loop = new SafetyLoop(_time, Period, LetGoWait, _ => Task.CompletedTask);

        Assert.That(loop.HasEnded, Is.False);
    }
}
