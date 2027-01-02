using System.Text.Json;
using Nagwag.Devices.Contract.Camera.Watching;
using Nagwag.Devices.Contract.Tests.Kept;

namespace Nagwag.Devices.Contract.Tests.Camera.Watching;

/// <summary>What a program that asks for a watch reads: a state, the reason if it isn't open, and since when.</summary>
public class WatchReplyTests
{
    private static readonly DateTimeOffset Since = new(2026, 12, 31, 21, 30, 5, TimeSpan.Zero);

    /// <summary>An answer is written exactly so, and comes back the same.</summary>
    [Test]
    public void AnAnswer_IsWrittenAndReadBack()
    {
        var reply = new WatchReply(WatchState.NotAllowed, WatchReason.NoSign, Since);

        var json = JsonSerializer.Serialize(reply, KeptWire.Options);

        Assert.Multiple(() =>
        {
            Assert.That(json,
                Is.EqualTo("""{"state":"not_allowed","reason":"no_sign","sinceUtc":"2026-12-31T21:30:05Z"}"""));
            Assert.That(JsonSerializer.Deserialize<WatchReply>(json, KeptWire.Options), Is.EqualTo(reply));
        });
    }

    /// <summary>Whatever isn't open says why, and an open camera has nothing to explain.</summary>
    [Test]
    public void OnlyOpen_HasNoReason() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => new WatchReply(WatchState.Open, null, Since), Throws.Nothing);
            Assert.That(() => new WatchReply(WatchState.Open, WatchReason.Heat, Since), Throws.ArgumentException);
            Assert.That(() => new WatchReply(WatchState.Slowed, null, Since), Throws.ArgumentException);
            Assert.That(() => new WatchReply(WatchState.Stopped, null, Since), Throws.ArgumentException);
            Assert.That(() => new WatchReply(WatchState.NotAllowed, null, Since), Throws.ArgumentException);
        });

    /// <summary>These are the names a program reads, and there is no state or reason without one.</summary>
    [Test]
    public void EveryStateAndReason_HasItsName() =>
        Assert.Multiple(() =>
        {
            Assert.That(JsonSerializer.Serialize(Enum.GetValues<WatchState>(), KeptWire.Options),
                Is.EqualTo("""["not_allowed","open","slowed","stopped"]"""));
            Assert.That(Enum.GetValues<WatchReason>().Select(one => JsonSerializer.Serialize(one, KeptWire.Options)),
                Is.EqualTo(new[]
                {
                    "\"heat\"", "\"heat_unread\"", "\"device_state\"", "\"not_renewed\"", "\"no_sign\"",
                    "\"one_sensor_alone\"", "\"one_sensor_used_up\"", "\"sensors_not_counted\""
                }));
        });
}
