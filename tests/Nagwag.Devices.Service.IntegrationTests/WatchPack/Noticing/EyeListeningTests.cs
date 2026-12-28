using System.Diagnostics;
using LouisAgent.Choices;
using ModelContextProtocol.Client;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Noticing.Asking;
using Nagwag.Packs.Watch.Noticing.Logging;

namespace Nagwag.Devices.Service.IntegrationTests.WatchPack.Noticing;

/// <summary>
/// The listening at a whole Eye with pretend parts, over a real connection and on the real clock: what the Eye tells
/// is what the log gets, a refusal by its state is no silence, and nobody else who asks the Eye is held up.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class EyeListeningTests
{
    private const string SomethingNoticed = "The Eye noticed something at ";

    private static readonly string Presence = DeviceTool.MotionGetPresence.Wire();
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private static readonly PresenceReading NobodyThere = Reading(radar: false, heat: false);

    /// <summary>
    /// While the camera follows someone the Eye lets nobody read its sensors, for longer here than a silence takes. The
    /// Eye is there all the while, so the log says nothing.
    /// </summary>
    [Test]
    public async Task ARefusalByState_IsNotSilence()
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.TrackSomeoneAsync();
        var log = new LineLog();

        await using var listening = LoggedListening.Start(eye.Address, log);
        await Task.Delay(TimeSpan.FromSeconds(6));

        Assert.Multiple(() =>
        {
            Assert.That(eye.State, Is.EqualTo(OperatingState.Tracking));
            Assert.That(eye.Calls.CountOf(Presence), Is.GreaterThanOrEqualTo(5));
            Assert.That(log.Lines, Is.Empty);
        });
    }

    /// <summary>
    /// A movement as short as the motion sensor's yes is noticed every time, wherever between two asks it starts.
    /// </summary>
    [Test]
    public async Task AMovementOf2Point4Seconds_IsNoticed()
    {
        await using var eye = await PretendEye.StartAsync();
        var log = new LineLog();
        await using var listening = LoggedListening.Start(eye.Address, log);

        for (var movement = 0; movement < 10; movement++)
        {
            await PassAsksAsync(eye, 1);
            await Task.Delay(TimeSpan.FromSeconds(0.1 * movement));
            eye.Presence.Sense(Reading(radar: false, heat: true));
            await Task.Delay(TimeSpan.FromSeconds(2.4));
            eye.Presence.Sense(NobodyThere);
            // The second of these asks began after the end of the movement, so its no was heard.
            await PassAsksAsync(eye, 2);

            Assert.That(log.Lines.Count(line => line.StartsWith(SomethingNoticed)), Is.EqualTo(movement + 1),
                $"movement {movement + 1}, 0.{movement} s after an ask");
        }
    }

    /// <summary>The Eye's radar half goes to the radar, and its heat half to the motion sensor.</summary>
    [TestCase(true, false)]
    [TestCase(false, true)]
    public async Task EachHalfOfTheRealAnswer_GoesToItsSensor(bool radar, bool heat)
    {
        await using var eye = await PretendEye.StartAsync();
        await using var sensors = new EyeSensorReader(eye.Address, Patience);
        eye.Presence.Sense(Reading(radar, heat));

        var answer = await sensors.ReadAsync(CancellationToken.None);

        Assert.That(answer, Is.EqualTo(new PresenceAnswer(MotionSensor: heat, Radar: radar)));
    }

    /// <summary>
    /// An Eye that went away and came back, at the same address, is heard again by itself, and what it notices then is
    /// told. So a connection that broke is never the end of the listening.
    /// </summary>
    [Test]
    public async Task AnEyeThatComesBack_IsHeardAgain()
    {
        var log = new LineLog();
        await using var first = await PretendEye.StartAsync();
        await using var listening = LoggedListening.Start(first.Address, log);
        await PassAsksAsync(first, 2);

        await first.DisposeAsync();
        await log.WaitForAsync("No reading of the motion sensor and the radar since ");
        await using var second = await PretendEye.StartAsync();
        await log.WaitForAsync("There are readings of the motion sensor and the radar again, since ");
        second.Presence.Sense(Reading(radar: false, heat: true));

        await log.WaitForAsync(SomethingNoticed);
    }

    /// <summary>
    /// While each ask of the listening hangs at the Eye, another caller is answered as quickly as ever. At most two
    /// asks are ever held, the listening calls no other tool, and it still ends in time.
    /// </summary>
    [Test]
    public async Task AsksThatHang_HoldNobodyElseUp()
    {
        await using var eye = await PretendEye.StartAsync();
        await using var other = await McpClient.CreateAsync(
            new HttpClientTransport(new HttpClientTransportOptions { Endpoint = eye.Address }));
        var log = new LineLog();
        eye.Calls.Hold(Presence);
        var listening = LoggedListening.Start(eye.Address, log);
        await PassAsksAsync(eye, 1);

        var slowest = TimeSpan.Zero;
        var mostHeld = 0;
        for (var call = 0; call < 40; call++)
        {
            var began = Stopwatch.GetTimestamp();
            await other.ReadResourceAsync(HealthReply.Address).AsTask().WaitAsync(Patience);
            var took = Stopwatch.GetElapsedTime(began);
            slowest = took > slowest ? took : slowest;
            mostHeld = Math.Max(mostHeld, eye.Calls.Holding);
            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }

        var ending = Stopwatch.GetTimestamp();
        await listening.DisposeAsync();
        var toEnd = Stopwatch.GetElapsedTime(ending);
        Assert.Multiple(() =>
        {
            Assert.That(slowest, Is.LessThan(TimeSpan.FromSeconds(1)));
            Assert.That(mostHeld, Is.InRange(1, 2));
            Assert.That(eye.Calls.Names.Distinct(), Is.EqualTo(new[] { Presence }));
            Assert.That(toEnd, Is.LessThan(TimeSpan.FromSeconds(3)));
        });
    }

    /// <summary>Waits until the Eye was asked this many times more.</summary>
    private static async Task PassAsksAsync(PretendEye eye, int more)
    {
        var enough = eye.Calls.CountOf(Presence) + more;
        using var over = new CancellationTokenSource(Patience);
        while (eye.Calls.CountOf(Presence) < enough)
            await Task.Delay(TimeSpan.FromMilliseconds(5), over.Token);
    }

    /// <summary>What the two sensors read, with someone four metres off when the radar sees them.</summary>
    private static PresenceReading Reading(bool radar, bool heat) =>
        new(new RadarReading(radar, radar ? 4 : 0), new HeatReading(heat));
}
