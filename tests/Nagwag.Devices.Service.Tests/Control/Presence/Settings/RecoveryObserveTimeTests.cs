using Microsoft.Extensions.DependencyInjection;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Health.Noticed;
using Nagwag.Devices.Service.Tests.Control.Presence.Unnoticed;
using Nagwag.Devices.Service.Tests.State;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Settings;

/// <summary>
/// How long the camera holds its view in Recovery, before it turns home, changes nothing of who is noticed or when.
/// </summary>
public sealed class RecoveryObserveTimeTests
{
    /// <summary>How long the sensors are read for at a time.</summary>
    private static readonly TimeSpan OneReading = TimeSpan.FromSeconds(0.5);

    /// <summary>How long each person stays, in readings.</summary>
    private const int Stay = 6;

    /// <summary>
    /// How long nobody is there after each person, in readings. Recovery begins after twenty of them, so whoever comes
    /// next comes half a second, two seconds and four seconds into it, and the last one after it.
    /// </summary>
    private static readonly int[] Quiet = [21, 24, 28, 90];

    /// <summary>
    /// The same evening at one second and at three, over the whole service, on an Eye with a head and on a fixed one:
    /// each person has an event at the same reading, and the camera is in the same state at every reading.
    /// </summary>
    [Test]
    public async Task OneSecondOrThree_GiveTheSameEvents_AtTheSameTimes([Values] bool hasHead)
    {
        // The test's clock knows a wait by its length alone, so a second exactly would pass for a read at work. A delay
        // counts in whole milliseconds, so one more tells them apart.
        var evenings = await Task.WhenAll(
            EveningOfAsync("00:00:01.0010000", hasHead), EveningOfAsync("00:00:03", hasHead));
        var (atOne, atThree) = (evenings[0], evenings[1]);

        Assert.Multiple(() =>
        {
            Assert.That(atThree.Events, Has.Count.EqualTo(Quiet.Length + 1), "Somebody had no event.");
            Assert.That(atThree.States, Has.Member(OperatingState.Recovery));
            Assert.That(atOne.Events, Is.EqualTo(atThree.Events));
            Assert.That(atOne.States, Is.EqualTo(atThree.States));
        });
    }

    /// <summary>One evening of five people with this observe time.</summary>
    private static async Task<Evening> EveningOfAsync(string observeTime, bool hasHead)
    {
        await using var eye = new UncountedDrive(new CameraScenario(
            hasHead ? new PretendCamera() : PretendCamera.WithoutMotors(),
            $"--Controller:RecoveryObserveTime={observeTime}"));
        await eye.StartAsync();

        var events = new List<int>();
        var states = new List<OperatingState>();
        var newestEvent = eye.Scenario.Server.Services.GetRequiredService<NewestEvent>();
        DeviceEventId? newest = null;
        foreach (var isThere in Readings())
        {
            await eye.ReadForAsync(isThere ? UncountedDrive.Moving() : Nobody(), OneReading);

            // The reading is stamped a moment after it is taken, and only then has the controller anything to hear.
            await Task.Delay(TimeSpan.FromMilliseconds(1));
            await eye.SettleAsync();

            var state = eye.Scenario.States.Current;
            if (newestEvent.In(state)?.EventId is { } id && id != newest)
            {
                newest = id;
                events.Add(states.Count);
            }

            states.Add(state);
        }

        return new Evening(events, states);
    }

    /// <summary>Whether somebody is there, reading by reading: each person, the quiet after, and one more.</summary>
    private static IEnumerable<bool> Readings() =>
    [
        .. Quiet.SelectMany(quiet => Enumerable.Repeat(true, Stay).Concat(Enumerable.Repeat(false, quiet))),
        .. Enumerable.Repeat(true, Stay)
    ];

    /// <summary>The readings that opened an event, and the camera's state after each reading.</summary>
    private sealed record Evening(IReadOnlyList<int> Events, IReadOnlyList<OperatingState> States);
}
